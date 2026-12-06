using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NUnit.Framework;
using SaveSystem.Cloud;
using SaveSystem.Core;
using SaveSystem.Encryption;
using SaveSystem.Models;
using SaveSystem.Serialization;
using SaveSystem.Storage;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tests
{
    [TestFixture]
    public class SaveSystemResilienceTests
    {
        private const string TestKey = "MySuperSecretKeyForSaveFile12345";
        private const string TestIv = "MySuperSecretIV0";

        private string _tempDir;
        private JsonSerializer _serializer;
        private AesEncryptor _encryptor;

        private sealed class MockCloudSyncService : ICloudSyncService
        {
            public readonly Dictionary<string, string> Store = new Dictionary<string, string>();
            public bool FailDownloads { get; set; }
            public bool FailUploads { get; set; }
            public bool ThrowOnUpload { get; set; }
            public int UploadAttempts { get; private set; }

            private static string Key(string userId, string saveName) => $"{userId}::{saveName}";

            public Task<string> DownloadSaveAsync(string userId, string saveName)
            {
                if (FailDownloads)
                {
                    throw new IOException("Simulated network failure on download.");
                }

                Store.TryGetValue(Key(userId, saveName), out string value);
                return Task.FromResult(value);
            }

            public Task<bool> UploadSaveAsync(string userId, string saveName, string encryptedContent)
            {
                UploadAttempts++;

                if (ThrowOnUpload)
                {
                    throw new IOException("Simulated network failure on upload.");
                }

                if (FailUploads)
                {
                    return Task.FromResult(false);
                }

                Store[Key(userId, saveName)] = encryptedContent;
                return Task.FromResult(true);
            }

            public bool TryGet(string userId, string saveName, out string value)
            {
                return Store.TryGetValue(Key(userId, saveName), out value);
            }

            public Task<bool> DeleteUserAccountDataAsync(string userId)
            {
                var keysToRemove = new List<string>();
                string prefix = $"{userId}::";
                foreach (var k in Store.Keys)
                {
                    if (k.StartsWith(prefix, StringComparison.Ordinal))
                    {
                        keysToRemove.Add(k);
                    }
                }
                for (int i = 0; i < keysToRemove.Count; i++)
                {
                    Store.Remove(keysToRemove[i]);
                }
                return Task.FromResult(true);
            }
        }

        [SetUp]
        public void SetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), $"MergeShooterSaveTests_{Guid.NewGuid():N}");
            Directory.CreateDirectory(_tempDir);
            _serializer = new JsonSerializer();
            _encryptor = new AesEncryptor(TestKey, TestIv);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                if (Directory.Exists(_tempDir))
                {
                    Directory.Delete(_tempDir, recursive: true);
                }
            }
            catch
            {
                // Ignore temp cleanup races
            }
        }

        // ====================================================================
        // B15 — Şifreleme Rastgele IV, HMAC Bütünlük ve Legacy V1 Uyumluluğu
        // ====================================================================

        [Test]
        public void AesEncryptor_V2_UsesRandomIV_DetectsTampering_AndDecryptsLegacyV1()
        {
            const string plain = "{\"Currency\":420,\"Gems\":55}";

            string cipher1 = _encryptor.Encrypt(plain);
            string cipher2 = _encryptor.Encrypt(plain);

            Assert.IsTrue(cipher1.StartsWith("V2:", StringComparison.Ordinal), "V2 öneki bulunmalı.");
            Assert.AreNotEqual(cipher1, cipher2, "Her şifrelemede rastgele IV üretilmelidir (B15).");
            Assert.AreEqual(plain, _encryptor.Decrypt(cipher1));
            Assert.AreEqual(plain, _encryptor.Decrypt(cipher2));

            // Tek byte bozulma (tampering) HMAC tarafından yakalanmalı
            LogAssert.Expect(LogType.Error, new Regex("HMAC"));
            byte[] rawPayload = Convert.FromBase64String(cipher1.Substring(3));
            rawPayload[rawPayload.Length - 1] ^= 0xFF;
            string tampered = "V2:" + Convert.ToBase64String(rawPayload);
            Assert.IsNull(_encryptor.Decrypt(tampered), "Değiştirilmiş veri HMAC doğrulamasından geçmemeli.");

            // Kesik ve geçersiz Base64 reddedilmeli
            LogAssert.Expect(LogType.Error, new Regex("V2"));
            Assert.IsNull(_encryptor.Decrypt(cipher1.Substring(0, 15)));
            LogAssert.Expect(LogType.Error, new Regex("V2"));
            Assert.IsNull(_encryptor.Decrypt("V2:@@@INVALID_BASE64@@@"));

            // Legacy V1 (sabit IV) geriye dönük uyumluluk
            string legacyV1 = EncryptLegacyV1Helper(plain, TestKey, TestIv);
            Assert.AreEqual(plain, _encryptor.Decrypt(legacyV1), "Eski V1 kayıtları geriye dönük çözülebilmeli.");
        }

        // ====================================================================
        // B04 — Atomik Yazma, .bak Yedeğinden Kurtarma ve Karantina
        // ====================================================================

        [Test]
        public void DiskSaveStorage_MissingPrimary_RecoversFromBackup()
        {
            var disk = new DiskSaveStorage(_tempDir);
            var saveSystem = new DefaultSaveSystem(_serializer, _encryptor, disk);

            SaveTwoRevisions(saveSystem, "PlayerData_u1", rev1Currency: 111, rev2Currency: 222);

            // Ana dosyayı sil (.bak üzerinde rev1Currency=111 kalır)
            string primaryPath = disk.GetFilePath("PlayerData_u1");
            File.Delete(primaryPath);
            Assert.IsFalse(File.Exists(primaryPath));
            Assert.IsTrue(disk.Exists("PlayerData_u1"), ".bak varken Exists true dönmeli.");

            PlayerData loaded = saveSystem.Load<PlayerData>("PlayerData_u1");

            Assert.AreEqual(SaveLoadStatus.RecoveredFromBackup, saveSystem.LastLoadStatus);
            Assert.AreEqual(111, loaded.Currency, "Ana dosya eksik olduğunda .bak yedeğinden kurtarılmalı.");
            Assert.IsTrue(File.Exists(primaryPath), "Kurtarılan yedek ana dosyaya geri yazılmalı.");
        }

        [Test]
        public void DiskSaveStorage_TruncatedPrimary_QuarantinesAndRecoversFromBackup()
        {
            var disk = new DiskSaveStorage(_tempDir);
            var saveSystem = new DefaultSaveSystem(_serializer, _encryptor, disk);

            SaveTwoRevisions(saveSystem, "PlayerData_u2", rev1Currency: 300, rev2Currency: 400);

            string primaryPath = disk.GetFilePath("PlayerData_u2");
            string content = File.ReadAllText(primaryPath);
            File.WriteAllText(primaryPath, content.Substring(0, Math.Min(12, content.Length)));

            LogAssert.Expect(LogType.Error, new Regex("Şifre çözme hatası"));
            PlayerData loaded = saveSystem.Load<PlayerData>("PlayerData_u2");

            Assert.AreEqual(SaveLoadStatus.RecoveredFromBackup, saveSystem.LastLoadStatus);
            Assert.AreEqual(300, loaded.Currency);
            Assert.IsFalse(string.IsNullOrEmpty(saveSystem.LastQuarantinedPath));
            Assert.IsTrue(File.Exists(saveSystem.LastQuarantinedPath), "Kesik dosya karantina klasörüne taşınmalı.");
        }

        [Test]
        public void DiskSaveStorage_InvalidBase64Primary_QuarantinesAndRecoversFromBackup()
        {
            var disk = new DiskSaveStorage(_tempDir);
            var saveSystem = new DefaultSaveSystem(_serializer, _encryptor, disk);

            SaveTwoRevisions(saveSystem, "PlayerData_u3", rev1Currency: 550, rev2Currency: 660);

            File.WriteAllText(disk.GetFilePath("PlayerData_u3"), "V2:!!!NOT_VALID_BASE64!!!");

            LogAssert.Expect(LogType.Error, new Regex("Şifre çözme hatası"));
            PlayerData loaded = saveSystem.Load<PlayerData>("PlayerData_u3");

            Assert.AreEqual(SaveLoadStatus.RecoveredFromBackup, saveSystem.LastLoadStatus);
            Assert.AreEqual(550, loaded.Currency);
            Assert.IsTrue(File.Exists(saveSystem.LastQuarantinedPath), "Geçersiz Base64 dosyası karantinaya alınmalı.");
        }

        [Test]
        public void DiskSaveStorage_InvalidJsonInsideValidEncryption_QuarantinesAndRecoversFromBackup()
        {
            var disk = new DiskSaveStorage(_tempDir);
            var saveSystem = new DefaultSaveSystem(_serializer, _encryptor, disk);

            SaveTwoRevisions(saveSystem, "PlayerData_u4", rev1Currency: 777, rev2Currency: 888);

            // Şifreleme ve HMAC geçerli ama içerideki JSON bozuk
            string encryptedBadJson = _encryptor.Encrypt("{ \"Currency\": 999, BROKEN_JSON ");
            File.WriteAllText(disk.GetFilePath("PlayerData_u4"), encryptedBadJson);

            PlayerData loaded = saveSystem.Load<PlayerData>("PlayerData_u4");

            Assert.AreEqual(SaveLoadStatus.RecoveredFromBackup, saveSystem.LastLoadStatus);
            Assert.AreEqual(777, loaded.Currency, "Bozuk JSON tespit edilip .bak yedeğinden kurtarılmalı.");
            Assert.IsTrue(File.Exists(saveSystem.LastQuarantinedPath));
        }

        [Test]
        public void DiskSaveStorage_BothPrimaryAndBackupCorrupt_QuarantinesBothWithoutCreatingNewFile()
        {
            var disk = new DiskSaveStorage(_tempDir);
            var saveSystem = new DefaultSaveSystem(_serializer, _encryptor, disk);

            SaveTwoRevisions(saveSystem, "PlayerData_u5", rev1Currency: 100, rev2Currency: 200);

            File.WriteAllText(disk.GetFilePath("PlayerData_u5"), "CORRUPT_PRIMARY");
            File.WriteAllText(disk.GetBackupFilePath("PlayerData_u5"), "CORRUPT_BACKUP");

            LogAssert.Expect(LogType.Error, new Regex("Şifre çözme hatası"));
            LogAssert.Expect(LogType.Error, new Regex("Şifre çözme hatası"));
            LogAssert.Expect(LogType.Error, new Regex("\\.bak yedeği de bozuk"));
            PlayerData loaded = saveSystem.Load<PlayerData>("PlayerData_u5");

            Assert.AreEqual(SaveLoadStatus.CorruptedQuarantined, saveSystem.LastLoadStatus);
            Assert.IsNotNull(loaded);
            Assert.IsFalse(File.Exists(disk.GetFilePath("PlayerData_u5")), "Bozuk kayıt üzerine sessizce yeni dosya yazılmamalı.");
            string[] quarantined = Directory.GetFiles(disk.GetQuarantineDirectoryPath(), "*.corrupt");
            Assert.AreEqual(2, quarantined.Length, "Hem ana hem yedek bozuk dosyalar karantinada saklanmalı.");
        }

        // ====================================================================
        // B02 & B01 — Hesap Ayrımı (A->B->A), Çakışma Çözümü ve Retry Kuyruğu
        // ====================================================================

        [Test]
        public void CloudSyncStorage_AccountSwitch_A_B_A_IsolatesLocalFiles()
        {
            string activeUid = "userA";
            var disk = new DiskSaveStorage(_tempDir);
            var cloud = new MockCloudSyncService();
            var storage = new CloudSyncStorage(disk, cloud, () => activeUid);
            var saveSystem = new DefaultSaveSystem(_serializer, _encryptor, storage);

            // 1. User A kaydeder
            var dataA = new PlayerData
            {
                OwnerPlayerId = "userA",
                Revision = 1,
                LastModifiedUtc = new DateTime(2026, 12, 6, 10, 0, 0, DateTimeKind.Utc),
                Currency = 500,
                Gems = 50
            };
            Assert.IsTrue(RunSync(() => saveSystem.SaveAsync(dataA, nameof(PlayerData))));
            Assert.IsTrue(File.Exists(disk.GetFilePath("PlayerData_userA")), "PlayerData_userA.save dosyası oluşmalı.");

            // 2. User B'ye geçiş -> A'nın verisi gelmemeli
            activeUid = "userB";
            PlayerData loadedB = RunSync(() => saveSystem.LoadAsync<PlayerData>(nameof(PlayerData)));
            Assert.AreEqual(SaveLoadStatus.NotFound, saveSystem.LastLoadStatus);
            Assert.AreEqual(0, loadedB.Currency, "User B, User A'nın parasını görmemeli.");

            loadedB.OwnerPlayerId = "userB";
            loadedB.Revision = 1;
            loadedB.LastModifiedUtc = new DateTime(2026, 12, 6, 10, 5, 0, DateTimeKind.Utc);
            loadedB.Currency = 999;
            Assert.IsTrue(RunSync(() => saveSystem.SaveAsync(loadedB, nameof(PlayerData))));
            Assert.IsTrue(File.Exists(disk.GetFilePath("PlayerData_userB")), "PlayerData_userB.save dosyası oluşmalı.");

            // 3. Tekrar User A'ya dönüş -> A'nın 500 altını eksiksiz dönmeli
            activeUid = "userA";
            PlayerData reloadedA = RunSync(() => saveSystem.LoadAsync<PlayerData>(nameof(PlayerData)));
            Assert.AreEqual(500, reloadedA.Currency, "A->B->A geçişinde User A verisi korunmalı.");
            Assert.AreEqual("userA", reloadedA.OwnerPlayerId);
        }

        [Test]
        public void CloudSyncStorage_ConflictResolution_OfflineLocalNewerRevision_WinsAndSyncsCloud()
        {
            const string uid = "playerConflict1";
            var disk = new DiskSaveStorage(_tempDir);
            var cloud = new MockCloudSyncService();
            var storage = new CloudSyncStorage(disk, cloud, () => uid);
            var saveSystem = new DefaultSaveSystem(_serializer, _encryptor, storage);

            // Bulutta eski revizyon (Rev 5)
            var cloudData = new PlayerData
            {
                OwnerPlayerId = uid,
                Revision = 5,
                LastModifiedUtc = new DateTime(2026, 12, 6, 10, 0, 0, DateTimeKind.Utc),
                Currency = 100
            };
            cloud.Store[$"{uid}::{nameof(PlayerData)}"] = EncryptData(cloudData);

            // Cihaz çevrimdışı oynayıp Rev 6'ya yükseldi
            cloud.FailUploads = true;
            var localData = new PlayerData
            {
                OwnerPlayerId = uid,
                Revision = 6,
                LastModifiedUtc = new DateTime(2026, 12, 6, 10, 5, 0, DateTimeKind.Utc),
                Currency = 350,
                PendingCloudSync = true
            };
            RunSync(() => saveSystem.SaveAsync(localData, nameof(PlayerData)));

            // İnternet geri gelir ve LoadAsync çağrılır
            cloud.FailUploads = false;
            PlayerData resolved = RunSync(() => saveSystem.LoadAsync<PlayerData>(nameof(PlayerData)));

            Assert.AreEqual(350, resolved.Currency, "Daha yüksek revizyonlu çevrimdışı yerel kayıt eski bulutla ezilmemeli.");
            Assert.AreEqual(6, resolved.Revision);

            // Bulutun da Rev 6 ile güncellendiğini doğrula
            Assert.IsTrue(cloud.TryGet(uid, nameof(PlayerData), out string syncedCloudCipher));
            PlayerData syncedCloud = _serializer.Deserialize<PlayerData>(_encryptor.Decrypt(syncedCloudCipher));
            Assert.AreEqual(350, syncedCloud.Currency);
            Assert.AreEqual(6, syncedCloud.Revision);
        }

        [Test]
        public void CloudSyncStorage_ConflictResolution_CloudNewerRevision_WinsAndUpdatesLocal()
        {
            const string uid = "playerConflict2";
            var disk = new DiskSaveStorage(_tempDir);
            var cloud = new MockCloudSyncService();
            var storage = new CloudSyncStorage(disk, cloud, () => uid);
            var saveSystem = new DefaultSaveSystem(_serializer, _encryptor, storage);

            // Yerel eski (Rev 5)
            cloud.FailUploads = true;
            var localData = new PlayerData
            {
                OwnerPlayerId = uid,
                Revision = 5,
                LastModifiedUtc = new DateTime(2026, 12, 6, 10, 0, 0, DateTimeKind.Utc),
                Currency = 100
            };
            RunSync(() => saveSystem.SaveAsync(localData, nameof(PlayerData)));

            // Başka cihaz bulutu Rev 7'ye çıkardı
            cloud.FailUploads = false;
            var cloudData = new PlayerData
            {
                OwnerPlayerId = uid,
                Revision = 7,
                LastModifiedUtc = new DateTime(2026, 12, 6, 10, 20, 0, DateTimeKind.Utc),
                Currency = 777
            };
            cloud.Store[$"{uid}::{nameof(PlayerData)}"] = EncryptData(cloudData);

            PlayerData resolved = RunSync(() => saveSystem.LoadAsync<PlayerData>(nameof(PlayerData)));

            Assert.AreEqual(SaveLoadStatus.LoadedFromCloud, saveSystem.LastLoadStatus);
            Assert.AreEqual(777, resolved.Currency);
            Assert.AreEqual(7, resolved.Revision);

            // Yerel dosyanın da güncellendiğini doğrula
            PlayerData localNow = saveSystem.Load<PlayerData>(nameof(PlayerData));
            Assert.AreEqual(777, localNow.Currency);
        }

        [Test]
        public void CloudSyncStorage_ConflictResolution_EqualRevision_UsesUtcTimestampTieBreaker()
        {
            const string uid = "playerTieBreak";
            var disk = new DiskSaveStorage(_tempDir);
            var cloud = new MockCloudSyncService();
            var storage = new CloudSyncStorage(disk, cloud, () => uid);
            var saveSystem = new DefaultSaveSystem(_serializer, _encryptor, storage);

            // Yerel: Rev 6 @ 10:05
            cloud.FailUploads = true;
            var localData = new PlayerData
            {
                OwnerPlayerId = uid,
                Revision = 6,
                LastModifiedUtc = new DateTime(2026, 12, 6, 10, 5, 0, DateTimeKind.Utc),
                Currency = 600
            };
            RunSync(() => saveSystem.SaveAsync(localData, nameof(PlayerData)));

            // Bulut: Rev 6 @ 10:15 (daha yeni UTC zaman damgası)
            cloud.FailUploads = false;
            var cloudData = new PlayerData
            {
                OwnerPlayerId = uid,
                Revision = 6,
                LastModifiedUtc = new DateTime(2026, 12, 6, 10, 15, 0, DateTimeKind.Utc),
                Currency = 888
            };
            cloud.Store[$"{uid}::{nameof(PlayerData)}"] = EncryptData(cloudData);

            PlayerData resolved = RunSync(() => saveSystem.LoadAsync<PlayerData>(nameof(PlayerData)));

            Assert.AreEqual(SaveLoadStatus.LoadedFromCloud, saveSystem.LastLoadStatus);
            Assert.AreEqual(888, resolved.Currency, "Revizyon eşitliğinde daha yeni UTC zaman damgasına sahip kayıt kazanmalı.");
        }

        [Test]
        public void CloudSyncStorage_FailedUpload_RetryQueuePreservesOriginalAccount()
        {
            string activeUid = "userA";
            var disk = new DiskSaveStorage(_tempDir);
            var cloud = new MockCloudSyncService { ThrowOnUpload = true };
            var storage = new CloudSyncStorage(disk, cloud, () => activeUid);
            var saveSystem = new DefaultSaveSystem(_serializer, _encryptor, storage);

            var dataA = new PlayerData
            {
                OwnerPlayerId = "userA",
                Revision = 2,
                LastModifiedUtc = DateTime.UtcNow,
                Currency = 450
            };

            Assert.IsTrue(RunSync(() => saveSystem.SaveAsync(dataA, nameof(PlayerData))));
            Assert.AreEqual(1, storage.PendingUploadCount, "Başarısız bulut yüklemesi kuyruğa alınmalı.");
            Assert.IsFalse(cloud.TryGet("userA", nameof(PlayerData), out _));

            // Kullanıcı B'ye geçilse bile kuyruk Flush edildiğinde A'nın verisi SADECE userA'ya yazılmalı
            activeUid = "userB";
            cloud.ThrowOnUpload = false;

            int flushed = RunSync(() => storage.FlushPendingUploadsAsync());

            Assert.AreEqual(1, flushed);
            Assert.AreEqual(0, storage.PendingUploadCount);
            Assert.IsTrue(cloud.TryGet("userA", nameof(PlayerData), out string uploadedForA));
            Assert.IsFalse(cloud.TryGet("userB", nameof(PlayerData), out _), "Kuyruktaki veri asla başka hesaba yazılmamalı.");

            PlayerData decoded = _serializer.Deserialize<PlayerData>(_encryptor.Decrypt(uploadedForA));
            Assert.AreEqual(450, decoded.Currency);
        }

        [Test]
        public void CloudSyncStorage_NewDevice_LoadsCloudOrBlocksOverwriteOnNetworkError()
        {
            const string uid = "newDeviceUser";
            var disk = new DiskSaveStorage(_tempDir);
            var cloud = new MockCloudSyncService();
            var storage = new CloudSyncStorage(disk, cloud, () => uid);
            var saveSystem = new DefaultSaveSystem(_serializer, _encryptor, storage);

            // Senaryo 1: Yeni cihazda ağ hatası -> CloudErrorNoLocalData dönmeli
            cloud.FailDownloads = true;
            RunSync(() => saveSystem.LoadAsync<PlayerData>(nameof(PlayerData)));
            Assert.AreEqual(SaveLoadStatus.CloudErrorNoLocalData, saveSystem.LastLoadStatus);

            // Senaryo 2: Ağ düzelince yerel dosya olmasa da buluttan indirip lokale yazmalı (B01)
            cloud.FailDownloads = false;
            var cloudData = new PlayerData
            {
                OwnerPlayerId = uid,
                Revision = 4,
                LastModifiedUtc = DateTime.UtcNow,
                Currency = 1234
            };
            cloud.Store[$"{uid}::{nameof(PlayerData)}"] = EncryptData(cloudData);

            PlayerData loaded = RunSync(() => saveSystem.LoadAsync<PlayerData>(nameof(PlayerData)));
            Assert.AreEqual(SaveLoadStatus.LoadedFromCloud, saveSystem.LastLoadStatus);
            Assert.AreEqual(1234, loaded.Currency);
            Assert.IsTrue(File.Exists(disk.GetFilePath($"PlayerData_{uid}")));
        }

        [Test]
        public void CloudSyncStorage_DeleteAccountStorage_ClearsCloudDiskBackupTempQuarantineAndQueue()
        {
            const string uid = "deleteUser123";
            var disk = new DiskSaveStorage(_tempDir);
            var cloud = new MockCloudSyncService();
            var storage = new CloudSyncStorage(disk, cloud, () => uid);
            var saveSystem = new DefaultSaveSystem(_serializer, _encryptor, storage);

            // 2 revizyon yaz (.save ve .bak oluşsun), ardından başarısız upload ile kuyruğa ekle
            SaveTwoRevisions(saveSystem, saveSystem.GetType().Name, 100, 200); // dummy
            Assert.IsTrue(RunSync(() => saveSystem.SaveAsync(new PlayerData { OwnerPlayerId = uid, Currency = 500, Revision = 1 }, nameof(PlayerData))));
            Assert.IsTrue(RunSync(() => saveSystem.SaveAsync(new PlayerData { OwnerPlayerId = uid, Currency = 800, Revision = 2 }, nameof(PlayerData))));
            Assert.IsTrue(File.Exists(disk.GetFilePath($"PlayerData_{uid}")));
            Assert.IsTrue(File.Exists(disk.GetBackupFilePath($"PlayerData_{uid}")));
            Assert.IsTrue(cloud.TryGet(uid, nameof(PlayerData), out _));

            // Kuyruğa başarısız bir yükleme bırak
            cloud.ThrowOnUpload = true;
            Assert.IsTrue(RunSync(() => saveSystem.SaveAsync(new PlayerData { OwnerPlayerId = uid, Currency = 900, Revision = 3 }, nameof(PlayerData))));
            Assert.AreEqual(1, storage.PendingUploadCount);

            cloud.ThrowOnUpload = false;
            bool deleted = RunSync(() => storage.DeleteAccountStorageAsync(nameof(PlayerData), uid));

            Assert.IsTrue(deleted);
            Assert.AreEqual(0, storage.PendingUploadCount, "Bekleyen bulut yükleme kuyruğu temizlenmelidir.");
            Assert.IsFalse(File.Exists(disk.GetFilePath($"PlayerData_{uid}")), ".save dosyası silinmelidir.");
            Assert.IsFalse(File.Exists(disk.GetBackupFilePath($"PlayerData_{uid}")), ".bak dosyası silinmelidir.");
            Assert.IsFalse(cloud.TryGet(uid, nameof(PlayerData), out _), "Bulut kaydı silinmelidir.");
        }

        // ====================================================================
        // Helpers
        // ====================================================================

        private static T RunSync<T>(Func<Task<T>> asyncWork)
        {
            return Task.Run(asyncWork).GetAwaiter().GetResult();
        }

        private void SaveTwoRevisions(DefaultSaveSystem saveSystem, string saveName, int rev1Currency, int rev2Currency)
        {
            var rev1 = new PlayerData
            {
                Revision = 1,
                LastModifiedUtc = DateTime.UtcNow.AddMinutes(-5),
                Currency = rev1Currency
            };
            Assert.IsTrue(saveSystem.Save(rev1, saveName));

            var rev2 = new PlayerData
            {
                Revision = 2,
                LastModifiedUtc = DateTime.UtcNow,
                Currency = rev2Currency
            };
            Assert.IsTrue(saveSystem.Save(rev2, saveName));
        }

        private string EncryptData(PlayerData data)
        {
            string json = _serializer.Serialize(data);
            return _encryptor.Encrypt(json);
        }

        private static string EncryptLegacyV1Helper(string plainText, string keyString, string ivString)
        {
            byte[] key = new byte[32];
            byte[] iv = new byte[16];
            byte[] keySrc = Encoding.UTF8.GetBytes(keyString);
            byte[] ivSrc = Encoding.UTF8.GetBytes(ivString);
            Array.Copy(keySrc, key, Math.Min(keySrc.Length, 32));
            Array.Copy(ivSrc, iv, Math.Min(ivSrc.Length, 16));

            using (Aes aes = Aes.Create())
            {
                aes.Key = key;
                aes.IV = iv;
                using (var encryptor = aes.CreateEncryptor(aes.Key, aes.IV))
                using (var ms = new MemoryStream())
                {
                    using (var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                    using (var sw = new StreamWriter(cs))
                    {
                        sw.Write(plainText);
                    }
                    return Convert.ToBase64String(ms.ToArray());
                }
            }
        }
    }
}
