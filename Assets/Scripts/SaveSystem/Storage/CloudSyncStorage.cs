using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SaveSystem.Cloud;
using UnityEngine;

namespace SaveSystem.Storage
{
    /// <summary>
    /// Decorator pattern kullanılarak Local Storage'ı (DiskSaveStorage) sarmalar:
    /// - Yerel kayıtları kullanıcı kimliğine göre ayırır (PlayerData_{uid}.save) (B02).
    /// - Bulut/yerel çakışmasında sahiplik, revizyon ve UTC zaman damgasına göre karar verir (B02).
    /// - Başarısız bulut yüklemelerini kullanıcı bazlı kuyruğa alıp yeniden dener (B02).
    /// - Bozuk yerel kayıtları .bak yedeği veya buluttan kurtarır (B01, B04).
    /// </summary>
    public class CloudSyncStorage : IValidatedSaveStorage
    {
        private sealed class PendingCloudUpload
        {
            public string UserId;
            public string SaveName;
            public string Content;
            public DateTime QueuedAtUtc;
        }

        private readonly ISaveStorage _localStorage;
        private readonly ICloudSyncService _cloudService;
        private readonly Func<string> _userIdProvider;

        private readonly object _queueLock = new object();
        private readonly Dictionary<string, PendingCloudUpload> _pendingUploads = new Dictionary<string, PendingCloudUpload>();

        public int PendingUploadCount
        {
            get
            {
                lock (_queueLock)
                {
                    return _pendingUploads.Count;
                }
            }
        }

        public CloudSyncStorage(ISaveStorage localStorage, ICloudSyncService cloudService, Func<string> userIdProvider)
        {
            _localStorage = localStorage ?? throw new ArgumentNullException(nameof(localStorage));
            _cloudService = cloudService ?? throw new ArgumentNullException(nameof(cloudService));
            _userIdProvider = userIdProvider ?? throw new ArgumentNullException(nameof(userIdProvider));
        }

        public string GetCurrentLocalSaveName(string saveName)
        {
            string userId = GetActiveUserId();
            return SaveKeyHelper.GetScopedLocalSaveName(saveName, userId);
        }

        public void Delete(string saveName)
        {
            string userId = GetActiveUserId();
            string localSaveName = SaveKeyHelper.GetScopedLocalSaveName(saveName, userId);
            _localStorage.Delete(localSaveName);
            RemovePendingUpload(userId, saveName);
        }

        public bool Exists(string saveName)
        {
            string userId = GetActiveUserId();
            string localSaveName = SaveKeyHelper.GetScopedLocalSaveName(saveName, userId);
            return _localStorage.Exists(localSaveName);
        }

        public string Read(string saveName)
        {
            SaveReadResult result = ReadValidated(saveName, null);
            return result.Content;
        }

        public SaveReadResult ReadValidated(string saveName, Func<string, SaveContentMetadata> inspector)
        {
            string userId = GetActiveUserId();
            string localSaveName = SaveKeyHelper.GetScopedLocalSaveName(saveName, userId);
            return ReadLocalScoped(localSaveName, saveName, userId, inspector);
        }

        public void Write(string saveName, string content)
        {
            string userId = GetActiveUserId();
            string localSaveName = SaveKeyHelper.GetScopedLocalSaveName(saveName, userId);

            // Önce kullanıcıya özel yerel dosyaya atomik yaz (OnApplicationQuit garantisi)
            _localStorage.Write(localSaveName, content);

            if (!string.IsNullOrEmpty(userId))
            {
                EnqueuePendingUpload(userId, saveName, content);
                _ = TryUploadQueuedEntryAsync(userId, saveName, content);
            }
        }

        public async Task<string> ReadAsync(string saveName)
        {
            SaveReadResult result = await ReadValidatedAsync(saveName, null).ConfigureAwait(false);
            return result.Content;
        }

        public async Task<SaveReadResult> ReadValidatedAsync(string saveName, Func<string, SaveContentMetadata> inspector)
        {
            string userId = GetActiveUserId();
            string localSaveName = SaveKeyHelper.GetScopedLocalSaveName(saveName, userId);

            // 1. Önce aktif kullanıcının yerel kaydını (yedek kurtarma ve karantina dahil) oku
            SaveReadResult localResult = await ReadLocalScopedAsync(localSaveName, saveName, userId, inspector).ConfigureAwait(false);
            SaveContentMetadata localMeta = localResult.HasContent
                ? InspectSafe(localResult.Content, inspector)
                : SaveContentMetadata.Invalid();

            // Oturum açılmamışsa yalnızca yerel kayıt kullanılır
            if (string.IsNullOrEmpty(userId))
            {
                return localResult;
            }

            // 2. Buluttan bu kullanıcının kaydını çekmeyi dene (ağ hatası ile "kayıt yok" ayrımı)
            string cloudContent = null;
            bool cloudFetchFailed = false;
            try
            {
                cloudContent = await _cloudService.DownloadSaveAsync(userId, saveName).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                cloudFetchFailed = true;
                Debug.LogWarning($"[CloudSyncStorage] Bulut okuma başarısız ({userId}/{saveName}): {ex.Message}");
            }

            SaveContentMetadata cloudMeta = !string.IsNullOrEmpty(cloudContent)
                ? InspectSafe(cloudContent, inspector)
                : SaveContentMetadata.Invalid();

            // 3. Çakışma çözümü (sahiplik + revizyon + UTC zaman damgası)
            SaveConflictDecision decision = SaveConflictResolver.Resolve(localMeta, cloudMeta, userId);

            switch (decision)
            {
                case SaveConflictDecision.UseCloudAndUpdateLocal:
                case SaveConflictDecision.UseCloud:
                    Debug.Log($"[CloudSyncStorage] '{saveName}' için bulut kaydı seçildi (uid={userId}). Yerel kopya güncelleniyor.");
                    await _localStorage.WriteAsync(localSaveName, cloudContent).ConfigureAwait(false);
                    RemovePendingUpload(userId, saveName);
                    return new SaveReadResult
                    {
                        Content = cloudContent,
                        Status = SaveLoadStatus.LoadedFromCloud,
                        QuarantinedPath = localResult.QuarantinedPath
                    };

                case SaveConflictDecision.UseLocalAndSyncCloud:
                    Debug.Log($"[CloudSyncStorage] '{saveName}' için yerel kayıt daha güncel (uid={userId}). Bulut senkronizasyonu kuyruğa alınıyor.");
                    if (cloudFetchFailed)
                    {
                        EnqueuePendingUpload(userId, saveName, localResult.Content);
                    }
                    else
                    {
                        await UploadOrQueueAsync(userId, saveName, localResult.Content).ConfigureAwait(false);
                    }

                    return new SaveReadResult
                    {
                        Content = localResult.Content,
                        Status = cloudFetchFailed
                            ? SaveLoadStatus.CloudErrorFallbackToLocal
                            : (localResult.WasRecoveredFromBackup ? SaveLoadStatus.RecoveredFromBackup : SaveLoadStatus.LoadedFromLocal),
                        WasRecoveredFromBackup = localResult.WasRecoveredFromBackup,
                        QuarantinedPath = localResult.QuarantinedPath,
                        NeedsCloudUpload = cloudFetchFailed
                    };

                case SaveConflictDecision.UseLocal:
                    return new SaveReadResult
                    {
                        Content = localResult.Content,
                        Status = cloudFetchFailed
                            ? SaveLoadStatus.CloudErrorFallbackToLocal
                            : (localResult.WasRecoveredFromBackup ? SaveLoadStatus.RecoveredFromBackup : SaveLoadStatus.LoadedFromLocal),
                        WasRecoveredFromBackup = localResult.WasRecoveredFromBackup,
                        QuarantinedPath = localResult.QuarantinedPath
                    };

                case SaveConflictDecision.UseNone:
                default:
                    if (cloudFetchFailed)
                    {
                        Debug.LogWarning($"[CloudSyncStorage] Yerel kayıt yok ve buluta erişilemedi ({userId}/{saveName}). Boş kayıtla bulut ezilmeyecek.");
                        return new SaveReadResult
                        {
                            Content = null,
                            Status = SaveLoadStatus.CloudErrorNoLocalData,
                            QuarantinedPath = localResult.QuarantinedPath
                        };
                    }

                    if (localResult.Status == SaveLoadStatus.CorruptedQuarantined)
                    {
                        return localResult;
                    }

                    // Yerel dosya başka bir hesaba ait olduğu için reddedildiyse açıkça bildir
                    if (localResult.HasContent && localMeta.IsValid && !string.IsNullOrEmpty(localMeta.OwnerPlayerId) &&
                        !string.Equals(localMeta.OwnerPlayerId, userId, StringComparison.Ordinal))
                    {
                        Debug.LogWarning($"[CloudSyncStorage] Yerel dosya sahip uyuşmazlığı: beklenen={userId}, dosya={localMeta.OwnerPlayerId}");
                        return new SaveReadResult
                        {
                            Content = null,
                            Status = SaveLoadStatus.AccountMismatch
                        };
                    }

                    return new SaveReadResult
                    {
                        Content = null,
                        Status = SaveLoadStatus.NotFound
                    };
            }
        }

        public async Task WriteAsync(string saveName, string content)
        {
            string userId = GetActiveUserId();
            string localSaveName = SaveKeyHelper.GetScopedLocalSaveName(saveName, userId);

            // 1. Önce kullanıcıya özel yerel dosyaya atomik olarak kaydet
            await _localStorage.WriteAsync(localSaveName, content).ConfigureAwait(false);

            // 2. Sonra buluta yükle; başarısız olursa yeniden deneme kuyruğuna ekle
            if (!string.IsNullOrEmpty(userId))
            {
                bool uploaded = await UploadOrQueueAsync(userId, saveName, content).ConfigureAwait(false);
                if (uploaded && PendingUploadCount > 0)
                {
                    await FlushPendingUploadsAsync().ConfigureAwait(false);
                }
            }
        }

        /// <summary>
        /// Kuyrukta bekleyen başarısız bulut yüklemelerini, her kaydın kendi kullanıcı kimliği altında yeniden dener (B02).
        /// </summary>
        public async Task<int> FlushPendingUploadsAsync()
        {
            List<KeyValuePair<string, PendingCloudUpload>> snapshot;
            lock (_queueLock)
            {
                if (_pendingUploads.Count == 0)
                    return 0;

                snapshot = new List<KeyValuePair<string, PendingCloudUpload>>(_pendingUploads);
            }

            int flushedCount = 0;
            foreach (var entry in snapshot)
            {
                PendingCloudUpload item = entry.Value;
                if (string.IsNullOrEmpty(item.UserId))
                {
                    RemovePendingUploadIfSameContent(entry.Key, item.Content);
                    continue;
                }

                try
                {
                    bool uploaded = await _cloudService.UploadSaveAsync(item.UserId, item.SaveName, item.Content).ConfigureAwait(false);
                    if (uploaded)
                    {
                        RemovePendingUploadIfSameContent(entry.Key, item.Content);
                        flushedCount++;
                        Debug.Log($"[CloudSyncStorage] Kuyruktaki bulut kaydı yüklendi: {item.UserId}/{item.SaveName}");
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[CloudSyncStorage] Kuyruktaki bulut yüklemesi tekrar başarısız ({item.UserId}/{item.SaveName}): {ex.Message}");
                }
            }

            return flushedCount;
        }

        /// <summary>
        /// Hesap silme sırasında ilgili kullanıcıya ait bekleyen kuyruğu, yerel dosyaları ve bulut verilerini temizler.
        /// </summary>
        public async Task<bool> DeleteAccountStorageAsync(string baseSaveName, string userId)
        {
            ClearPendingUploadsForUser(userId);

            string scopedName = SaveKeyHelper.GetScopedLocalSaveName(baseSaveName, userId);
            _localStorage.Delete(scopedName);

            // Misafir / yerel hesap siliniyorsa legacy unscoped dosyayı da temizle
            if (string.IsNullOrEmpty(userId) || userId.StartsWith("guest_", StringComparison.Ordinal))
            {
                _localStorage.Delete(SaveKeyHelper.GetScopedLocalSaveName(baseSaveName, string.Empty));
                _localStorage.Delete(baseSaveName);
            }

            if (string.IsNullOrEmpty(userId))
            {
                return true;
            }

            try
            {
                return await _cloudService.DeleteUserAccountDataAsync(userId).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CloudSyncStorage] Bulut hesap verisi silinemedi ({userId}): {ex.Message}");
                return false;
            }
        }

        public void ClearPendingUploadsForUser(string userId)
        {
            string prefix = string.IsNullOrEmpty(userId) ? "::" : $"{userId}::";
            lock (_queueLock)
            {
                var keysToRemove = new List<string>();
                foreach (var kvp in _pendingUploads)
                {
                    if (string.IsNullOrEmpty(userId) || kvp.Key.StartsWith(prefix, StringComparison.Ordinal))
                    {
                        keysToRemove.Add(kvp.Key);
                    }
                }

                for (int i = 0; i < keysToRemove.Count; i++)
                {
                    _pendingUploads.Remove(keysToRemove[i]);
                }
            }
        }

        private SaveReadResult ReadLocalScoped(
            string localSaveName,
            string baseSaveName,
            string userId,
            Func<string, SaveContentMetadata> inspector)
        {
            SaveReadResult result = _localStorage is IValidatedSaveStorage validated
                ? validated.ReadValidated(localSaveName, inspector)
                : WrapLegacyRead(_localStorage.Read(localSaveName));

            // Yalnızca oturumsuz (misafir) modda eski PlayerData.save dosyasından tek seferlik geriye dönük okuma
            if (!result.HasContent && result.Status == SaveLoadStatus.NotFound &&
                string.IsNullOrEmpty(userId) && !string.Equals(localSaveName, baseSaveName, StringComparison.Ordinal))
            {
                SaveReadResult legacy = _localStorage is IValidatedSaveStorage validatedLegacy
                    ? validatedLegacy.ReadValidated(baseSaveName, inspector)
                    : WrapLegacyRead(_localStorage.Read(baseSaveName));

                if (legacy.HasContent)
                {
                    SaveContentMetadata legacyMeta = InspectSafe(legacy.Content, inspector);
                    if (legacyMeta.IsValid && string.IsNullOrEmpty(legacyMeta.OwnerPlayerId))
                    {
                        return legacy;
                    }
                }
            }

            return result;
        }

        private async Task<SaveReadResult> ReadLocalScopedAsync(
            string localSaveName,
            string baseSaveName,
            string userId,
            Func<string, SaveContentMetadata> inspector)
        {
            SaveReadResult result = _localStorage is IValidatedSaveStorage validated
                ? await validated.ReadValidatedAsync(localSaveName, inspector).ConfigureAwait(false)
                : WrapLegacyRead(await _localStorage.ReadAsync(localSaveName).ConfigureAwait(false));

            if (!result.HasContent && result.Status == SaveLoadStatus.NotFound &&
                string.IsNullOrEmpty(userId) && !string.Equals(localSaveName, baseSaveName, StringComparison.Ordinal))
            {
                SaveReadResult legacy = _localStorage is IValidatedSaveStorage validatedLegacy
                    ? await validatedLegacy.ReadValidatedAsync(baseSaveName, inspector).ConfigureAwait(false)
                    : WrapLegacyRead(await _localStorage.ReadAsync(baseSaveName).ConfigureAwait(false));

                if (legacy.HasContent)
                {
                    SaveContentMetadata legacyMeta = InspectSafe(legacy.Content, inspector);
                    if (legacyMeta.IsValid && string.IsNullOrEmpty(legacyMeta.OwnerPlayerId))
                    {
                        return legacy;
                    }
                }
            }

            return result;
        }

        private async Task<bool> UploadOrQueueAsync(string userId, string saveName, string content)
        {
            try
            {
                bool uploaded = await _cloudService.UploadSaveAsync(userId, saveName, content).ConfigureAwait(false);
                if (uploaded)
                {
                    RemovePendingUpload(userId, saveName);
                    Debug.Log($"[CloudSyncStorage] {saveName} başarıyla Cloud'a yüklendi (uid={userId}).");
                    return true;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CloudSyncStorage] Cloud yüklemesi başarısız, kuyruğa alınıyor ({userId}/{saveName}): {ex.Message}");
            }

            EnqueuePendingUpload(userId, saveName, content);
            return false;
        }

        private async Task TryUploadQueuedEntryAsync(string userId, string saveName, string content)
        {
            try
            {
                bool uploaded = await _cloudService.UploadSaveAsync(userId, saveName, content).ConfigureAwait(false);
                if (uploaded)
                {
                    RemovePendingUploadIfSameContent(GetQueueKey(userId, saveName), content);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CloudSyncStorage] Arka plan bulut yüklemesi başarısız, kuyrukta kalıyor ({userId}/{saveName}): {ex.Message}");
            }
        }

        private void EnqueuePendingUpload(string userId, string saveName, string content)
        {
            string key = GetQueueKey(userId, saveName);
            lock (_queueLock)
            {
                _pendingUploads[key] = new PendingCloudUpload
                {
                    UserId = userId,
                    SaveName = saveName,
                    Content = content,
                    QueuedAtUtc = DateTime.UtcNow
                };
            }
        }

        private void RemovePendingUpload(string userId, string saveName)
        {
            string key = GetQueueKey(userId, saveName);
            lock (_queueLock)
            {
                _pendingUploads.Remove(key);
            }
        }

        private void RemovePendingUploadIfSameContent(string key, string content)
        {
            lock (_queueLock)
            {
                if (_pendingUploads.TryGetValue(key, out PendingCloudUpload existing) &&
                    string.Equals(existing.Content, content, StringComparison.Ordinal))
                {
                    _pendingUploads.Remove(key);
                }
            }
        }

        private static string GetQueueKey(string userId, string saveName)
        {
            return $"{userId}::{saveName}";
        }

        private string GetActiveUserId()
        {
            return _userIdProvider != null ? (_userIdProvider() ?? string.Empty) : string.Empty;
        }

        private static SaveContentMetadata InspectSafe(string content, Func<string, SaveContentMetadata> inspector)
        {
            if (string.IsNullOrWhiteSpace(content))
                return SaveContentMetadata.Invalid();

            if (inspector == null)
                return new SaveContentMetadata { IsValid = true };

            try
            {
                return inspector(content) ?? SaveContentMetadata.Invalid();
            }
            catch
            {
                return SaveContentMetadata.Invalid();
            }
        }

        private static SaveReadResult WrapLegacyRead(string content)
        {
            return string.IsNullOrEmpty(content)
                ? new SaveReadResult { Status = SaveLoadStatus.NotFound }
                : new SaveReadResult { Content = content, Status = SaveLoadStatus.LoadedFromLocal };
        }
    }
}
