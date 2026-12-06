using System;
using System.Threading.Tasks;
using UnityEngine;
using Authentication.Managers;
using Authentication.Models;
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

        private DefaultSaveSystem _defaultSaveSystem;
        private ISaveSystem _saveSystem;
        private CloudSyncStorage _cloudSyncStorage;
        private ITimeProvider _timeProvider;

        public PlayerData CurrentPlayerData { get; private set; } = new PlayerData();
        public bool IsLoaded => _isLoaded;
        public string LoadedUserId => _loadedUserId;
        public SaveLoadStatus LastLoadStatus => _lastLoadStatus;
        public bool HasUnresolvedCloudError => _hasUnresolvedCloudError;
        public int PendingCloudUploadCount => _cloudSyncStorage != null ? _cloudSyncStorage.PendingUploadCount : 0;

        /// <summary>
        /// Kayıt başarıyla yüklendiğinde (açılış veya hesap değişimi sonrası) tetiklenir (İ06).
        /// </summary>
        public event Action<PlayerData> OnPlayerDataLoaded;
        public static event Action<PlayerData> OnAnyPlayerDataLoaded;

        private bool _isLoaded = false;
        private bool _hasUnresolvedCloudError = false;
        private string _loadedUserId = string.Empty;
        private SaveLoadStatus _lastLoadStatus = SaveLoadStatus.None;

        private bool _isSaving = false;
        private bool _pendingSaveRequested = false;

        // NOT: Canlıya (Production) alırken bu key'leri güvenli anahtar deposundan yüklemek önerilir (B15).
        private const string ENCRYPTION_KEY = "MySuperSecretKeyForSaveFile12345";
        private const string ENCRYPTION_IV = "MySuperSecretIV0";

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                if (Application.isPlaying)
                {
                    DontDestroyOnLoad(gameObject);
                }
                InitializeSystem();
            }
            else if (Instance != this)
            {
                // Managers gibi birden fazla yönetici bileşeni taşıyan GameObject'i yok etmemek için yalnızca bu bileşeni kaldır
                if (GetComponents<Component>().Length > 2)
                {
                    Destroy(this);
                }
                else
                {
                    Destroy(gameObject);
                }
            }
        }

        private void OnEnable()
        {
            if (AuthenticationManager.Instance != null)
            {
                AuthenticationManager.Instance.OnAuthenticationStateChanged += HandleAuthStateChanged;
            }
        }

        private void OnDisable()
        {
            if (AuthenticationManager.Instance != null)
            {
                AuthenticationManager.Instance.OnAuthenticationStateChanged -= HandleAuthStateChanged;
            }
        }

        private void InitializeSystem()
        {
            ISerializer serializer = new JsonSerializer();
            ISaveEncryptor encryptor = new AesEncryptor(ENCRYPTION_KEY, ENCRYPTION_IV);

            // Atomik yazma, .bak kurtarma ve karantina destekli yerel disk depolama (B04)
            ISaveStorage localStorage = new DiskSaveStorage();

            // Cloud (Firebase) senkronizasyon sistemi
            Cloud.ICloudSyncService cloudService = new Cloud.FirebaseRealtimeSyncService();

            // Decorator: Kullanıcı bazlı yerel dosya ayrımı (PlayerData_{uid}.save), çakışma çözümü ve retry kuyruğu (B02)
            _cloudSyncStorage = new CloudSyncStorage(localStorage, cloudService, GetActiveUserId);

            _timeProvider = new WorldTimeApiProvider();
            _defaultSaveSystem = new DefaultSaveSystem(serializer, encryptor, _cloudSyncStorage);
            _saveSystem = _defaultSaveSystem;
        }

        private async void Start()
        {
            if (AuthenticationManager.Instance != null)
            {
                AuthenticationManager.Instance.OnAuthenticationStateChanged -= HandleAuthStateChanged;
                AuthenticationManager.Instance.OnAuthenticationStateChanged += HandleAuthStateChanged;
            }

            await LoadGameAsync();
        }

        private void HandleAuthStateChanged(AuthenticationState newState)
        {
            if (newState == AuthenticationState.SignedOut)
            {
                // Hesap çıkışında önceki kullanıcının RAM verisini temizle (A -> B geçişinde veri karışmasını önle)
                _isLoaded = false;
                _hasUnresolvedCloudError = false;
                _loadedUserId = string.Empty;
                _lastLoadStatus = SaveLoadStatus.None;
                CurrentPlayerData = new PlayerData();
                Debug.Log("[SaveManager] Oturum kapatıldı, bellek içi oyuncu verisi sıfırlandı.");
            }
        }

        public string GetCurrentLocalSaveName()
        {
            return SaveKeyHelper.GetScopedLocalSaveName(nameof(PlayerData), GetActiveUserId());
        }

        public async Task LoadGameAsync()
        {
            string activeUserId = GetActiveUserId();
            Debug.Log($"[SaveManager] Oyun yükleniyor... (uid={(string.IsNullOrEmpty(activeUserId) ? "local" : activeUserId)})");

            // Yükleme süresince eşzamanlı kaydetmeyi engelle
            _isLoaded = false;
            _hasUnresolvedCloudError = false;

            PlayerData loadedData = null;
            try
            {
                if (_saveSystem != null)
                {
                    loadedData = await _saveSystem.LoadAsync<PlayerData>(nameof(PlayerData));
                    _lastLoadStatus = _defaultSaveSystem != null ? _defaultSaveSystem.LastLoadStatus : SaveLoadStatus.Success;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] Yükleme sırasında hata: {ex.Message}");
                _lastLoadStatus = SaveLoadStatus.CorruptedQuarantined;
            }

            // Yeni cihazda yerel kayıt yokken bulut ağı hata verdiyse boş veriyle üzerine yazmaya izin verme (B01/B02)
            if (_lastLoadStatus == SaveLoadStatus.CloudErrorNoLocalData)
            {
                CurrentPlayerData = new PlayerData { OwnerPlayerId = activeUserId };
                _loadedUserId = activeUserId;
                _hasUnresolvedCloudError = true;
                _isLoaded = false;
                Debug.LogWarning("[SaveManager] Bulut bağlantısı kurulamadı ve yerel kayıt bulunamadı. Mevcut bulut verisini korumak için otomatik kayıt geçici olarak kilitlendi.");
                return;
            }

            CurrentPlayerData = loadedData ?? new PlayerData();

            if (!string.IsNullOrEmpty(activeUserId) && string.IsNullOrEmpty(CurrentPlayerData.OwnerPlayerId))
            {
                CurrentPlayerData.OwnerPlayerId = activeUserId;
            }

            _loadedUserId = activeUserId;
            _isLoaded = true;

            Debug.Log($"[SaveManager] Yükleme tamamlandı (Durum: {_lastLoadStatus}, Rev: {CurrentPlayerData.Revision}, Lvl: {CurrentPlayerData.HighestUnlockedLevel}, Currency: {CurrentPlayerData.Currency})");

            if (CurrentPlayerData.LastExitTime != DateTime.MinValue)
            {
                Debug.Log($"[SaveManager] Son çıkış zamanı: {CurrentPlayerData.LastExitTime:u}");
            }

            OnPlayerDataLoaded?.Invoke(CurrentPlayerData);
            OnAnyPlayerDataLoaded?.Invoke(CurrentPlayerData);

            // Kuyrukta bekleyen başarısız bulut yüklemeleri varsa çevrimiçiyken gönder
            if (PendingCloudUploadCount > 0 && Application.internetReachability != NetworkReachability.NotReachable)
            {
                _ = FlushPendingCloudSyncAsync();
            }
        }

        /// <summary>
        /// Bölüm zaferini (yıldız + açılan en yüksek seviye) PlayerData üzerine kaydeder (İ06).
        /// </summary>
        public void RecordLevelVictory(int levelNumber, int stars, bool autoSave = true)
        {
            if (CurrentPlayerData == null) return;
            CurrentPlayerData.RecordLevelCompletion(levelNumber, stars);

            if (autoSave && _isLoaded && !_hasUnresolvedCloudError)
            {
                _ = SaveGameAsync();
            }
        }

        /// <summary>
        /// Kalıcı meta yükseltme seviyesini PlayerData üzerinde günceller (İ06).
        /// </summary>
        public void SetPermanentUpgradeLevel(string upgradeKey, int level, bool autoSave = true)
        {
            if (CurrentPlayerData == null || string.IsNullOrWhiteSpace(upgradeKey)) return;
            CurrentPlayerData.SetPermanentUpgradeLevel(upgradeKey, level);

            if (autoSave && _isLoaded && !_hasUnresolvedCloudError)
            {
                _ = SaveGameAsync();
            }
        }

        public int GetPermanentUpgradeLevel(string upgradeKey)
        {
            return CurrentPlayerData != null ? CurrentPlayerData.GetPermanentUpgradeLevel(upgradeKey) : 0;
        }

        public async Task SaveGameAsync()
        {
            if (!_isLoaded || _hasUnresolvedCloudError || CurrentPlayerData == null || _saveSystem == null)
            {
                Debug.LogWarning("[SaveManager] Veriler hazır olmadığı veya bulut yükleme hatası aktif olduğu için kayıt işlemi atlandı.");
                return;
            }

            string activeUserId = GetActiveUserId();
            if (!ValidateAccountOwnershipForSave(activeUserId))
            {
                return;
            }

            if (_isSaving)
            {
                _pendingSaveRequested = true;
                return;
            }

            _isSaving = true;
            try
            {
                do
                {
                    _pendingSaveRequested = false;

                    activeUserId = GetActiveUserId();
                    if (!ValidateAccountOwnershipForSave(activeUserId))
                    {
                        break;
                    }

                    DateTime timestampUtc = DateTime.UtcNow;

                    // Zaman API'si yalnızca yardımcı zaman damgası olarak (1.5 sn timeout ile) sorgulanır (B03/B15)
                    if (_timeProvider != null && Application.internetReachability != NetworkReachability.NotReachable)
                    {
                        try
                        {
                            Task<DateTime> timeTask = _timeProvider.GetCurrentUtcTimeAsync();
                            Task completed = await Task.WhenAny(timeTask, Task.Delay(1500));
                            if (completed == timeTask && !timeTask.IsFaulted && !timeTask.IsCanceled)
                            {
                                DateTime apiTime = await timeTask;
                                timestampUtc = apiTime.Kind == DateTimeKind.Utc ? apiTime : apiTime.ToUniversalTime();
                            }
                        }
                        catch (Exception ex)
                        {
                            Debug.LogWarning($"[SaveManager] Zaman sağlayıcısından saat alınamadı, yerel UTC kullanılıyor: {ex.Message}");
                        }
                    }

                    CurrentPlayerData.OwnerPlayerId = _loadedUserId;
                    CurrentPlayerData.Revision++;
                    CurrentPlayerData.LastExitTime = timestampUtc;
                    CurrentPlayerData.LastModifiedUtc = timestampUtc;
                    CurrentPlayerData.PendingCloudSync = !string.IsNullOrEmpty(_loadedUserId);

                    bool success = await _saveSystem.SaveAsync(CurrentPlayerData, nameof(PlayerData));
                    if (success)
                    {
                        if (!string.IsNullOrEmpty(_loadedUserId) && PendingCloudUploadCount == 0)
                        {
                            CurrentPlayerData.LastSyncedUtc = DateTime.UtcNow;
                            CurrentPlayerData.PendingCloudSync = false;
                        }

                        Debug.Log($"[SaveManager] Kayıt Başarılı! (Rev: {CurrentPlayerData.Revision}, PendingCloud: {PendingCloudUploadCount})");
                    }
                    else
                    {
                        Debug.LogError("[SaveManager] Kayıt Başarısız!");
                    }
                }
                while (_pendingSaveRequested);
            }
            finally
            {
                _isSaving = false;
            }
        }

        public async Task<int> FlushPendingCloudSyncAsync()
        {
            if (_cloudSyncStorage == null) return 0;

            int flushed = await _cloudSyncStorage.FlushPendingUploadsAsync();
            if (flushed > 0 && CurrentPlayerData != null && PendingCloudUploadCount == 0)
            {
                CurrentPlayerData.LastSyncedUtc = DateTime.UtcNow;
                CurrentPlayerData.PendingCloudSync = false;
            }

            return flushed;
        }

        /// <summary>
        /// Hesap silme işleminde kullanıcının bulut verilerini, disk dosyalarını, önbelleğini ve PlayerPrefs kayıtlarını tamamen siler.
        /// </summary>
        public async Task<bool> DeleteAllAccountDataAsync(string explicitUserId = null)
        {
            string targetUid = !string.IsNullOrEmpty(explicitUserId) ? explicitUserId : GetActiveUserId();
            bool cloudDeleted = true;

            _isSaving = false;
            _pendingSaveRequested = false;

            if (_cloudSyncStorage != null)
            {
                cloudDeleted = await _cloudSyncStorage.DeleteAccountStorageAsync(nameof(PlayerData), targetUid);
            }
            else if (_saveSystem != null)
            {
                _saveSystem.Delete(nameof(PlayerData));
            }

            CurrentPlayerData = new PlayerData();
            _isLoaded = false;
            _hasUnresolvedCloudError = false;
            _loadedUserId = string.Empty;
            _lastLoadStatus = SaveLoadStatus.None;

            if (Game.CurrencyManager.Instance != null)
            {
                Game.CurrencyManager.Instance.ResetCurrencies(clearPrefs: true);
            }
            else
            {
                PlayerPrefs.DeleteKey("Player_Gold");
                PlayerPrefs.DeleteKey("Player_Gems");
                PlayerPrefs.Save();
            }

            Debug.Log($"[SaveManager] Kullanıcıya ait tüm yerel ve bulut kayıtları temizlendi (uid={(string.IsNullOrEmpty(targetUid) ? "local" : targetUid)}).");
            return cloudDeleted;
        }

        private bool ValidateAccountOwnershipForSave(string activeUserId)
        {
            if (!string.Equals(activeUserId, _loadedUserId, StringComparison.Ordinal))
            {
                Debug.LogError($"[SaveManager] Hesap uyuşmazlığı nedeniyle kayıt iptal edildi! Yüklenen hesap='{_loadedUserId}', aktif hesap='{activeUserId}'. Önce LoadGameAsync çağrılmalıdır.");
                return false;
            }

            if (!string.IsNullOrEmpty(activeUserId) &&
                !string.IsNullOrEmpty(CurrentPlayerData.OwnerPlayerId) &&
                !string.Equals(CurrentPlayerData.OwnerPlayerId, activeUserId, StringComparison.Ordinal))
            {
                Debug.LogError($"[SaveManager] Veri sahibi uyuşmazlığı nedeniyle kayıt iptal edildi! Veri sahibi='{CurrentPlayerData.OwnerPlayerId}', aktif hesap='{activeUserId}'.");
                return false;
            }

            return true;
        }

        private static string GetActiveUserId()
        {
            return AuthenticationManager.Instance != null
                ? (AuthenticationManager.Instance.PlayerId ?? string.Empty)
                : string.Empty;
        }

        private void OnApplicationQuit()
        {
            // Uygulama kapanırken ağ beklemeden senkron atomik yerel kayıt garantisi (B03/B04).
            // CloudSyncStorage.Write yerel dosyayı atomik yazar ve buluta arka planda yüklemeyi tetikler.
            string activeUserId = GetActiveUserId();
            if (_isLoaded && !_hasUnresolvedCloudError && CurrentPlayerData != null && _saveSystem != null && ValidateAccountOwnershipForSave(activeUserId))
            {
                DateTime nowUtc = DateTime.UtcNow;
                CurrentPlayerData.OwnerPlayerId = _loadedUserId;
                CurrentPlayerData.Revision++;
                CurrentPlayerData.LastExitTime = nowUtc;
                CurrentPlayerData.LastModifiedUtc = nowUtc;
                CurrentPlayerData.PendingCloudSync = !string.IsNullOrEmpty(_loadedUserId);
                _saveSystem.Save(CurrentPlayerData, nameof(PlayerData));
            }
        }

        private async void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                await SaveGameAsync();
            }
            else if (PendingCloudUploadCount > 0 && Application.internetReachability != NetworkReachability.NotReachable)
            {
                await FlushPendingCloudSyncAsync();
            }
        }
    }
}
