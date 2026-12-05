using System;
using System.Threading.Tasks;
using SaveSystem.Serialization;
using SaveSystem.Encryption;
using SaveSystem.Storage;
using SaveSystem.Data;
using SaveSystem.Models;
using UnityEngine;

namespace SaveSystem.Core
{
    public class DefaultSaveSystem : ISaveSystem
    {
        private readonly ISerializer _serializer;
        private readonly ISaveEncryptor _encryptor;
        private readonly ISaveStorage _storage;

        public SaveLoadStatus LastLoadStatus { get; private set; } = SaveLoadStatus.None;
        public string LastQuarantinedPath { get; private set; }

        public DefaultSaveSystem(
            ISerializer serializer,
            ISaveEncryptor encryptor,
            ISaveStorage storage)
        {
            _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
            _encryptor = encryptor ?? throw new ArgumentNullException(nameof(encryptor));
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        }

        private string GetDefaultSaveName<T>()
        {
            return typeof(T).Name;
        }

        public bool Delete(string saveName)
        {
            if (string.IsNullOrEmpty(saveName)) return false;
            _storage.Delete(saveName);
            return true;
        }

        public bool Exists(string saveName)
        {
            if (string.IsNullOrEmpty(saveName)) return false;
            return _storage.Exists(saveName);
        }

        public T Load<T>(string saveName = null) where T : class, new()
        {
            saveName = saveName ?? GetDefaultSaveName<T>();
            LastLoadStatus = SaveLoadStatus.None;
            LastQuarantinedPath = null;

            try
            {
                SaveReadResult readResult;
                if (_storage is IValidatedSaveStorage validatedStorage)
                {
                    readResult = validatedStorage.ReadValidated(saveName, InspectContent<T>);
                }
                else
                {
                    if (!_storage.Exists(saveName))
                    {
                        LastLoadStatus = SaveLoadStatus.NotFound;
                        return new T();
                    }

                    string raw = _storage.Read(saveName);
                    readResult = string.IsNullOrEmpty(raw)
                        ? new SaveReadResult { Status = SaveLoadStatus.NotFound }
                        : new SaveReadResult { Content = raw, Status = SaveLoadStatus.LoadedFromLocal };
                }

                LastLoadStatus = readResult.Status;
                LastQuarantinedPath = readResult.QuarantinedPath;

                if (!readResult.HasContent)
                {
                    return new T();
                }

                T data = TryDecryptAndDeserialize<T>(readResult.Content);
                if (data == null)
                {
                    Debug.LogWarning($"[SaveSystem] Kayıt çözümlenemedi ({saveName}). Yeni veri üretiliyor.");
                    LastLoadStatus = SaveLoadStatus.CorruptedQuarantined;
                    return new T();
                }

                ApplyMigrationIfNeeded(data);
                return data;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Load işlemi sırasında hata: {saveName}: {ex.Message}");
                LastLoadStatus = SaveLoadStatus.CorruptedQuarantined;
                return new T();
            }
        }

        public async Task<T> LoadAsync<T>(string saveName = null) where T : class, new()
        {
            saveName = saveName ?? GetDefaultSaveName<T>();
            LastLoadStatus = SaveLoadStatus.None;
            LastQuarantinedPath = null;

            try
            {
                // CloudSyncStorage / DiskSaveStorage doğrulama, yedek kurtarma ve çakışma çözümünü yürütür.
                SaveReadResult readResult;
                if (_storage is IValidatedSaveStorage validatedStorage)
                {
                    readResult = await validatedStorage.ReadValidatedAsync(saveName, InspectContent<T>).ConfigureAwait(false);
                }
                else
                {
                    string raw = await _storage.ReadAsync(saveName).ConfigureAwait(false);
                    readResult = string.IsNullOrEmpty(raw)
                        ? new SaveReadResult { Status = SaveLoadStatus.NotFound }
                        : new SaveReadResult { Content = raw, Status = SaveLoadStatus.LoadedFromLocal };
                }

                LastLoadStatus = readResult.Status;
                LastQuarantinedPath = readResult.QuarantinedPath;

                if (!readResult.HasContent)
                {
                    return new T();
                }

                T data = await Task.Run(() => TryDecryptAndDeserialize<T>(readResult.Content)).ConfigureAwait(false);
                if (data == null)
                {
                    Debug.LogWarning($"[SaveSystem] Asenkron kayıt çözümlenemedi ({saveName}). Yeni veri üretiliyor.");
                    LastLoadStatus = SaveLoadStatus.CorruptedQuarantined;
                    return new T();
                }

                ApplyMigrationIfNeeded(data);
                return data;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Asenkron Load işlemi sırasında hata: {saveName}: {ex.Message}");
                LastLoadStatus = SaveLoadStatus.CorruptedQuarantined;
                return new T();
            }
        }

        public bool Save<T>(T data, string saveName = null) where T : class
        {
            if (data == null) return false;

            saveName = saveName ?? GetDefaultSaveName<T>();

            try
            {
                PrepareDataForSave(data);

                string jsonData = _serializer.Serialize(data);
                string encryptedData = _encryptor.Encrypt(jsonData);
                if (string.IsNullOrEmpty(encryptedData))
                {
                    Debug.LogError($"[SaveSystem] Şifreleme boş sonuç döndü: {saveName}");
                    return false;
                }

                _storage.Write(saveName, encryptedData);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Save işlemi başarısız {saveName}: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> SaveAsync<T>(T data, string saveName = null) where T : class
        {
            if (data == null) return false;

            saveName = saveName ?? GetDefaultSaveName<T>();

            try
            {
                PrepareDataForSave(data);

                string jsonData = await Task.Run(() => _serializer.Serialize(data)).ConfigureAwait(false);
                string encryptedData = await Task.Run(() => _encryptor.Encrypt(jsonData)).ConfigureAwait(false);
                if (string.IsNullOrEmpty(encryptedData))
                {
                    Debug.LogError($"[SaveSystem] Asenkron şifreleme boş sonuç döndü: {saveName}");
                    return false;
                }

                await _storage.WriteAsync(saveName, encryptedData).ConfigureAwait(false);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Asenkron Save işlemi başarısız {saveName}: {ex.Message}");
                return false;
            }
        }

        private SaveContentMetadata InspectContent<T>(string encryptedData) where T : class, new()
        {
            if (string.IsNullOrWhiteSpace(encryptedData))
                return SaveContentMetadata.Invalid();

            T data = TryDecryptAndDeserialize<T>(encryptedData);
            if (data == null)
                return SaveContentMetadata.Invalid();

            var meta = new SaveContentMetadata { IsValid = true };
            if (data is ISaveMetadata saveMeta)
            {
                meta.OwnerPlayerId = saveMeta.OwnerPlayerId ?? string.Empty;
                meta.Revision = saveMeta.Revision;
                meta.LastModifiedUtc = saveMeta.LastModifiedUtc;
                meta.PendingCloudSync = saveMeta.PendingCloudSync;
            }

            if (meta.LastModifiedUtc == DateTime.MinValue && data is PlayerData playerData && playerData.LastExitTime != DateTime.MinValue)
            {
                meta.LastModifiedUtc = playerData.LastExitTime.Kind == DateTimeKind.Utc
                    ? playerData.LastExitTime
                    : playerData.LastExitTime.ToUniversalTime();
            }

            return meta;
        }

        private T TryDecryptAndDeserialize<T>(string encryptedData) where T : class
        {
            try
            {
                string jsonData = _encryptor.Decrypt(encryptedData);
                if (string.IsNullOrWhiteSpace(jsonData))
                    return null;

                return _serializer.Deserialize<T>(jsonData);
            }
            catch
            {
                return null;
            }
        }

        private static void ApplyMigrationIfNeeded<T>(T data)
        {
            if (data is IMigratable migratableData && migratableData.Version < migratableData.CurrentVersion)
            {
                migratableData.Migrate();
            }
        }

        private static void PrepareDataForSave<T>(T data)
        {
            if (data is IMigratable migratableData)
            {
                migratableData.Version = migratableData.CurrentVersion;
            }

            if (data is ISaveMetadata metadata && metadata.LastModifiedUtc == DateTime.MinValue)
            {
                metadata.LastModifiedUtc = DateTime.UtcNow;
            }
        }
    }
}
