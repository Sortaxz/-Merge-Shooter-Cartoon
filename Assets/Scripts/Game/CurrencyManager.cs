using System;
using UnityEngine;
using Game.Data;
using SaveSystem;
using SaveSystem.Models;
using SaveSystem.Models;

namespace Game
{
    /// <summary>
    /// Oyuncunun Altın (Gold/Currency) ve Elmas (Gems) varlıklarını yöneten merkezi sınıf.
    /// SaveManager ile senkronize çalışır, eventler yayınlar ve harcama/kazanma kontrolleri sağlar.
    /// </summary>
    public class CurrencyManager : MonoBehaviour
    {
        public static CurrencyManager Instance { get; set; }

        [Header("Ekonomi Konfigürasyonu")]
        [Tooltip("Oyunun merkezi ekonomi ayarlarını barındıran EconomySettings ScriptableObject. Boş bırakılırsa Resources altından yüklenir.")]
        [SerializeField] private EconomySettingsSO economySettings;

        [Header("Başlangıç / Test Değerleri")]
        [Tooltip("Save dosyası yoksa veya editör testlerinde kullanılacak varsayılan altın miktarı.")]
        [SerializeField] private int initialGold = 100;
        [Tooltip("Save dosyası yoksa veya editör testlerinde kullanılacak varsayılan elmas miktarı.")]
        [SerializeField] private int initialGems = 10;

        [Header("Çalışma Zamanı Bakiyesi")]
        [SerializeField] private int currentGold;
        [SerializeField] private int currentGems;

        #region Events
        /// <summary>
        /// Altın miktarı değiştiğinde tetiklenir: (int yeniMiktar, int fark/delta).
        /// </summary>
        public static event Action<int, int> OnGoldChanged;

        /// <summary>
        /// Elmas miktarı değiştiğinde tetiklenir: (int yeniMiktar, int fark/delta).
        /// </summary>
        public static event Action<int, int> OnGemsChanged;
        #endregion

        public int CurrentGold => currentGold;
        public int CurrentGems => currentGems;

        public EconomySettingsSO EconomySettings
        {
            get
            {
                if (economySettings == null)
                {
                    economySettings = EconomySettingsSO.LoadDefault();
                }
                return economySettings;
            }
            set => economySettings = value;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            LoadCurrencies();
        }

        private void Start()
        {
            // İlk açılışta UI'ların güncellenebilmesi için bildirim yayınla
            NotifyCurrencies();
        }

        private void OnEnable()
        {
            SaveManager.OnAnyPlayerDataLoaded += ApplyFromPlayerData;
        }

        private void OnDisable()
        {
            SaveManager.OnAnyPlayerDataLoaded -= ApplyFromPlayerData;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>
        /// SaveManager yüklemesi tamamlandığında bakiyeyi PlayerData'dan geri kurar ve HUD'u günceller (İ06).
        /// </summary>
        public void ApplyFromPlayerData(PlayerData data)
        {
            if (data == null) return;

            int prevGold = currentGold;
            int prevGems = currentGems;

            // Hiç kaydedilmemiş sıfır hesapta başlangıç bakiyesini EconomySettings'ten ata
            if (data.Revision == 0 && data.Currency == 0 && data.Gems == 0)
            {
                EconomySettingsSO settings = EconomySettings;
                data.Currency = settings != null ? settings.StartingGold : initialGold;
                data.Gems = settings != null ? settings.StartingGems : initialGems;
            }

            currentGold = Mathf.Max(0, data.Currency);
            currentGems = Mathf.Max(0, data.Gems);

            PlayerPrefs.SetInt("Player_Gold", currentGold);
            PlayerPrefs.SetInt("Player_Gems", currentGems);
            PlayerPrefs.Save();

            OnGoldChanged?.Invoke(currentGold, currentGold - prevGold);
            OnGemsChanged?.Invoke(currentGems, currentGems - prevGems);
        }

        /// <summary>
        /// SaveManager üzerinden veya yerel kayıttan para birimlerini yükler.
        /// </summary>
        public void LoadCurrencies()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.IsLoaded && SaveManager.Instance.CurrentPlayerData != null)
            {
                ApplyFromPlayerData(SaveManager.Instance.CurrentPlayerData);
            }
            else
            {
                // Fallback / Yerel PlayerPrefs (EconomySettings varsa başlangıç değerini oradan al)
                EconomySettingsSO settings = EconomySettings;
                int defaultGold = settings != null ? settings.StartingGold : initialGold;
                int defaultGems = settings != null ? settings.StartingGems : initialGems;
                currentGold = Mathf.Max(0, PlayerPrefs.GetInt("Player_Gold", defaultGold));
                currentGems = Mathf.Max(0, PlayerPrefs.GetInt("Player_Gems", defaultGems));
            }
        }

        /// <summary>
        /// Mevcut bakiyeyi SaveManager ve PlayerPrefs'e kaydeder.
        /// </summary>
        public void SyncToSaveSystem(bool triggerAutoSave = false)
        {
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentPlayerData != null)
            {
                SaveManager.Instance.CurrentPlayerData.Currency = currentGold;
                SaveManager.Instance.CurrentPlayerData.Gems = currentGems;

                if (triggerAutoSave)
                {
                    _ = SaveManager.Instance.SaveGameAsync();
                }
            }

            PlayerPrefs.SetInt("Player_Gold", currentGold);
            PlayerPrefs.SetInt("Player_Gems", currentGems);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Hesap silme veya çıkış durumunda altın/elmas bakiyesini ve ilgili PlayerPrefs anahtarlarını sıfırlar.
        /// </summary>
        public void ResetCurrencies(bool clearPrefs = true)
        {
            int prevGold = currentGold;
            int prevGems = currentGems;
            currentGold = 0;
            currentGems = 0;

            if (clearPrefs)
            {
                PlayerPrefs.DeleteKey("Player_Gold");
                PlayerPrefs.DeleteKey("Player_Gems");
                PlayerPrefs.Save();
            }

            OnGoldChanged?.Invoke(currentGold, -prevGold);
            OnGemsChanged?.Invoke(currentGems, -prevGems);
        }

        #region Altın (Gold) İşlemleri
        /// <summary>
        /// Kasaya altın ekler.
        /// </summary>
        public void AddGold(int amount, bool saveImmediately = false)
        {
            if (amount <= 0) return;

            currentGold += amount;
            Debug.Log($"[{nameof(CurrencyManager)}] +{amount} Altın eklendi! Toplam Altın: {currentGold}");

            SyncToSaveSystem(saveImmediately);
            OnGoldChanged?.Invoke(currentGold, amount);
        }

        /// <summary>
        /// Yeterli altın olup olmadığını kontrol eder.
        /// </summary>
        public bool HasEnoughGold(int amount)
        {
            return amount <= 0 || currentGold >= amount;
        }

        /// <summary>
        /// Kasadan altın harcar. Yetersiz bakiye durumunda işlem yapmaz ve false döner.
        /// Bakiyenin asla eksiye düşmemesini garanti eder.
        /// </summary>
        public bool SpendGold(int amount, bool saveImmediately = true)
        {
            if (amount <= 0) return true;

            if (!HasEnoughGold(amount))
            {
                Debug.LogWarning($"[{nameof(CurrencyManager)}] Yetersiz Altın! İstenen: {amount}, Mevcut: {currentGold}");
                return false;
            }

            currentGold = Mathf.Max(0, currentGold - amount);
            Debug.Log($"[{nameof(CurrencyManager)}] -{amount} Altın harcandı! Kalan Altın: {currentGold}");

            SyncToSaveSystem(saveImmediately);
            OnGoldChanged?.Invoke(currentGold, -amount);
            return true;
        }
        #endregion

        #region Elmas (Gems) İşlemleri
        /// <summary>
        /// Kasaya elmas ekler.
        /// </summary>
        public void AddGems(int amount, bool saveImmediately = false)
        {
            if (amount <= 0) return;

            currentGems += amount;
            Debug.Log($"[{nameof(CurrencyManager)}] +{amount} ELMAS EKLENDİ! Toplam Elmas: {currentGems}");

            SyncToSaveSystem(saveImmediately);
            OnGemsChanged?.Invoke(currentGems, amount);
        }

        /// <summary>
        /// Yeterli elmas olup olmadığını kontrol eder.
        /// </summary>
        public bool HasEnoughGems(int amount)
        {
            return currentGems >= amount;
        }

        /// <summary>
        /// Kasadan elmas harcar. Yetersiz bakiye durumunda işlem yapmaz ve false döner.
        /// </summary>
        public bool SpendGems(int amount, bool saveImmediately = true)
        {
            if (amount <= 0) return true;

            if (!HasEnoughGems(amount))
            {
                Debug.LogWarning($"[{nameof(CurrencyManager)}] Yetersiz Elmas! İstenen: {amount}, Mevcut: {currentGems}");
                return false;
            }

            currentGems -= amount;
            Debug.Log($"[{nameof(CurrencyManager)}] -{amount} Elmas harcandı! Kalan Elmas: {currentGems}");

            SyncToSaveSystem(saveImmediately);
            OnGemsChanged?.Invoke(currentGems, -amount);
            return true;
        }
        #endregion

        public void NotifyCurrencies()
        {
            OnGoldChanged?.Invoke(currentGold, 0);
            OnGemsChanged?.Invoke(currentGems, 0);
        }
    }
}
