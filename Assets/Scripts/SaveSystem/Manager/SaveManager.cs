using System.Threading.Tasks;
using UnityEngine;
using SaveSystem.Core;
using SaveSystem.Encryption;
using SaveSystem.Serialization;
using SaveSystem.Storage;
using SaveSystem.Time;
using SaveSystem.Models;

namespace SaveSystem
{
    public class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance { get; private set; }

        private ISaveSystem _saveSystem;
        private ITimeProvider _timeProvider;

        public PlayerData CurrentPlayerData { get; private set; } = new PlayerData();
        private bool _isLoaded = false;

        // NOT: Canlıya (Production) alırken bu key'leri daha güvenli bir şekilde saklayabilirsin
        private const string ENCRYPTION_KEY = "MySuperSecretKeyForSaveFile12345";
        private const string ENCRYPTION_IV = "MySuperSecretIV0";

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeSystem();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void InitializeSystem()
        {
            ISerializer serializer = new JsonSerializer();
            ISaveEncryptor encryptor = new AesEncryptor(ENCRYPTION_KEY, ENCRYPTION_IV);
            
            // Lokal disk depolama sistemi
            ISaveStorage localStorage = new DiskSaveStorage();
            
            // Cloud (Firebase) senkronizasyon sistemi
            SaveSystem.Cloud.ICloudSyncService cloudService = new SaveSystem.Cloud.FirebaseRealtimeSyncService();
            
            // Decorator: Disk depolamayı bulut depolamayla sarıyoruz
            ISaveStorage storage = new CloudSyncStorage(
                localStorage, 
                cloudService, 
                () => Authentication.Managers.AuthenticationManager.Instance != null 
                        ? Authentication.Managers.AuthenticationManager.Instance.PlayerId 
                        : string.Empty
            );
            
            _timeProvider = new WorldTimeApiProvider();
            
            _saveSystem = new DefaultSaveSystem(serializer, encryptor, storage);
        }

        private async void Start()
        {
            await LoadGameAsync();
        }

        public async Task LoadGameAsync()
        {
            Debug.Log("[SaveManager] Oyun yükleniyor...");
            try
            {
                if (_saveSystem != null)
                {
                    PlayerData loadedData = await _saveSystem.LoadAsync<PlayerData>();
                    if (loadedData != null)
                    {
                        CurrentPlayerData = loadedData;
                    }
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[SaveManager] Yükleme sırasında hata veya dosya bulunamadı: {ex.Message}");
            }

            if (CurrentPlayerData == null)
            {
                CurrentPlayerData = new PlayerData();
            }

            _isLoaded = true;
            Debug.Log($"[SaveManager] Yükleme Başarılı! Currency: {CurrentPlayerData.Currency}");
            
            if (CurrentPlayerData.LastExitTime != System.DateTime.MinValue)
            {
                Debug.Log($"[SaveManager] Son çıkış zamanı: {CurrentPlayerData.LastExitTime}");
            }
        }

        public async Task SaveGameAsync()
        {
            if (!_isLoaded || CurrentPlayerData == null || _saveSystem == null)
            {
                Debug.LogWarning("[SaveManager] Veriler henüz yüklenmediği için kayıt işlemi atlandı.");
                return;
            }

            Debug.Log("[SaveManager] Oyun kaydediliyor...");
            if (_timeProvider != null)
            {
                try
                {
                    CurrentPlayerData.LastExitTime = await _timeProvider.GetCurrentUtcTimeAsync();
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning($"[SaveManager] Zaman sağlayıcısından saat alınamadı, yerel UTC kullanılıyor: {ex.Message}");
                    CurrentPlayerData.LastExitTime = System.DateTime.UtcNow;
                }
            }
            else
            {
                CurrentPlayerData.LastExitTime = System.DateTime.UtcNow;
            }

            bool success = await _saveSystem.SaveAsync(CurrentPlayerData);
            
            if (success)
                Debug.Log("[SaveManager] Kayıt Başarılı!");
            else
                Debug.LogError("[SaveManager] Kayıt Başarısız!");
        }

        private async void OnApplicationQuit()
        {
            await SaveGameAsync();
        }

        private async void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                await SaveGameAsync();
            }
        }
    }
}
