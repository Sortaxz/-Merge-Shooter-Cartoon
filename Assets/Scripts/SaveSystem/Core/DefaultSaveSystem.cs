using System;
using System.Threading.Tasks;
using SaveSystem.Serialization;
using SaveSystem.Encryption;
using SaveSystem.Storage;
using SaveSystem.Data;
using UnityEngine;

namespace SaveSystem.Core
{
    public class DefaultSaveSystem : ISaveSystem
    {
        private readonly ISerializer _serializer;
        private readonly ISaveEncryptor _encryptor;
        private readonly ISaveStorage _storage;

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

            if (!_storage.Exists(saveName))
            {
                return new T();
            }

            try
            {
                string encryptedData = _storage.Read(saveName);
                if (string.IsNullOrEmpty(encryptedData)) return new T();

                string jsonData = _encryptor.Decrypt(encryptedData);
                if (string.IsNullOrEmpty(jsonData))
                {
                    Debug.LogWarning($"[SaveSystem] Şifre çözme bozuk döndü: {saveName}. Yeni veri üretiliyor.");
                    return new T();
                }

                T data = _serializer.Deserialize<T>(jsonData);
                if (data == null)
                {
                    Debug.LogWarning($"[SaveSystem] Deserialization null döndü: {saveName}. Yeni veri üretiliyor.");
                    return new T();
                }

                if (data is IMigratable migratableData)
                {
                    if (migratableData.Version < migratableData.CurrentVersion)
                    {
                        migratableData.Migrate();
                    }
                }

                return data;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Load işlemi sırasında hata: {saveName}: {ex.Message}");
                return new T(); 
            }
        }

        public async Task<T> LoadAsync<T>(string saveName = null) where T : class, new()
        {
            saveName = saveName ?? GetDefaultSaveName<T>();

            try
            {
                // CloudSyncStorage gibi decorator katmanları yerel dosya yokken buluttan okuyabilsin diye
                // Exists() ön kontrolü yerine doğrudan ReadAsync çağrılır.
                string encryptedData = await _storage.ReadAsync(saveName);
                if (string.IsNullOrEmpty(encryptedData)) return new T();

                string jsonData = await Task.Run(() => _encryptor.Decrypt(encryptedData));
                if (string.IsNullOrEmpty(jsonData))
                {
                    Debug.LogWarning($"[SaveSystem] Şifre çözme bozuk döndü: {saveName}. Yeni veri üretiliyor.");
                    return new T();
                }

                T data = await Task.Run(() => _serializer.Deserialize<T>(jsonData));
                if (data == null)
                {
                    Debug.LogWarning($"[SaveSystem] Deserialization null döndü: {saveName}. Yeni veri üretiliyor.");
                    return new T();
                }

                if (data is IMigratable migratableData)
                {
                    if (migratableData.Version < migratableData.CurrentVersion)
                    {
                        migratableData.Migrate();
                    }
                }

                return data;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Asenkron Load işlemi sırasında hata: {saveName}: {ex.Message}");
                return new T();
            }
        }

        public bool Save<T>(T data, string saveName = null) where T : class
        {
            if (data == null) return false;

            saveName = saveName ?? GetDefaultSaveName<T>();

            try
            {
                if (data is IMigratable migratableData)
                {
                    migratableData.Version = migratableData.CurrentVersion;
                }

                string jsonData = _serializer.Serialize(data);
                string encryptedData = _encryptor.Encrypt(jsonData);
                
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
                if (data is IMigratable migratableData)
                {
                    migratableData.Version = migratableData.CurrentVersion;
                }

                string jsonData = await Task.Run(() => _serializer.Serialize(data));
                string encryptedData = await Task.Run(() => _encryptor.Encrypt(jsonData));
                
                await _storage.WriteAsync(saveName, encryptedData);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Asenkron Save işlemi başarısız {saveName}: {ex.Message}");
                return false;
            }
        }
    }
}
