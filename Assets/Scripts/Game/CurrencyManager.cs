using System;
using UnityEngine;
using Game.Data;
using SaveSystem;
using SaveSystem.Models;

namespace Game
{
    /// <summary>
    /// Oyuncunun çift katmanlı ekonomisini yöneten merkezi sınıf:
    /// 1) RunGold (Savaş Altını): Bölüm içi oturum parasıdır, diske yazılmaz, yenilgide sıfırlanır.
    /// 2) MetaGold & Gems (Kalıcı Meta Birimleri): SaveManager/PlayerData ile senkronize kalıcı varlıklardır.
    /// </summary>
    public class CurrencyManager : MonoBehaviour
    {
        public static CurrencyManager Instance { get; set; }

        [Header("Ekonomi Konfigürasyonu")]
        [Tooltip("Oyunun merkezi ekonomi ayarlarını barındıran EconomySettings ScriptableObject. Boş bırakılırsa Resources altından yüklenir.")]
        [SerializeField] private EconomySettingsSO economySettings;

        [Header("Başlangıç / Test Değerleri")]
        [Tooltip("Save dosyası yoksa veya editör testlerinde kullanılacak varsayılan kalıcı MetaGold miktarı.")]
        [SerializeField] private int initialGold = 100;
        [Tooltip("Bölüm başında kullanılacak varsayılan Savaş Altını (RunGold) miktarı.")]
        [SerializeField] private int initialRunGold = 100;
        [Tooltip("Save dosyası yoksa veya editör testlerinde kullanılacak varsayılan elmas miktarı.")]
        [SerializeField] private int initialGems = 10;

        [Header("Çalışma Zamanı Bakiyesi")]
        [Tooltip("Bölüm içi Savaş Altını (RunGold) — diske kaydedilmez, yenilgide sıfırlanır.")]
        [SerializeField] private int currentRunGold;
        [Tooltip("Kalıcı Meta Altını (MetaGold) — PlayerData.Currency ile senkronizedir.")]
        [SerializeField] private int currentMetaGold;
        [SerializeField] private int currentGems;

        #region Events
        /// <summary>
        /// Bölüm içi Savaş Altını (RunGold) değiştiğinde tetiklenir: (int yeniMiktar, int fark/delta).
        /// </summary>
        public static event Action<int, int> OnGoldChanged;

        /// <summary>
        /// Bölüm içi Savaş Altını (RunGold) değiştiğinde tetiklenir: (int yeniMiktar, int fark/delta).
        /// </summary>
        public static event Action<int, int> OnRunGoldChanged;

        /// <summary>
        /// Kalıcı Meta Altını (MetaGold) değiştiğinde tetiklenir: (int yeniMiktar, int fark/delta).
        /// </summary>
        public static event Action<int, int> OnMetaGoldChanged;

        /// <summary>
        /// Elmas miktarı değiştiğinde tetiklenir: (int yeniMiktar, int fark/delta).
        /// </summary>
        public static event Action<int, int> OnGemsChanged;
        #endregion

        /// <summary>
        /// Bölüm içi aktif Savaş Altını (RunGold). Oynanış içi harcamalar (Buy/Upgrade) bunu kullanır.
        /// </summary>
        public int CurrentGold => currentRunGold;
        public int CurrentRunGold => currentRunGold;

        /// <summary>
        /// Bölümler arası kalıcı Meta Altını (MetaGold).
        /// </summary>
        public int CurrentMetaGold => currentMetaGold;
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
        /// SaveManager yüklemesi tamamlandığında kalıcı MetaGold ve Gems bakiyesini PlayerData'dan geri kurar (İ06).
        /// RunGold oturum içi olduğu için buradan ezilmez.
        /// </summary>
        public void ApplyFromPlayerData(PlayerData data)
        {
            if (data == null) return;

            int prevMetaGold = currentMetaGold;
            int prevGems = currentGems;

            // Hiç kaydedilmemiş sıfır hesapta başlangıç bakiyesini EconomySettings'ten ata
            if (data.Revision == 0 && data.Currency == 0 && data.Gems == 0)
            {
                EconomySettingsSO settings = EconomySettings;
                data.Currency = settings != null ? settings.StartingGold : initialGold;
                data.Gems = settings != null ? settings.StartingGems : initialGems;
            }

            currentMetaGold = Mathf.Max(0, data.Currency);
            currentGems = Mathf.Max(0, data.Gems);

            PlayerPrefs.SetInt("Player_Gold", currentMetaGold);
            PlayerPrefs.SetInt("Player_Gems", currentGems);
            PlayerPrefs.Save();

            OnMetaGoldChanged?.Invoke(currentMetaGold, currentMetaGold - prevMetaGold);
            OnGemsChanged?.Invoke(currentGems, currentGems - prevGems);
        }

        /// <summary>
        /// SaveManager üzerinden veya yerel kayıttan kalıcı MetaGold/Gems birimlerini yükler
        /// ve oturum içi RunGold başlangıç değerini hazırlar.
        /// </summary>
        public void LoadCurrencies()
        {
            EconomySettingsSO settings = EconomySettings;
            if (SaveManager.Instance != null && SaveManager.Instance.IsLoaded && SaveManager.Instance.CurrentPlayerData != null)
            {
                ApplyFromPlayerData(SaveManager.Instance.CurrentPlayerData);
            }
            else
            {
                // Fallback / Yerel PlayerPrefs (EconomySettings varsa başlangıç değerini oradan al)
                int defaultGold = settings != null ? settings.StartingGold : initialGold;
                int defaultGems = settings != null ? settings.StartingGems : initialGems;
                currentMetaGold = Mathf.Max(0, PlayerPrefs.GetInt("Player_Gold", defaultGold));
                currentGems = Mathf.Max(0, PlayerPrefs.GetInt("Player_Gems", defaultGems));
            }

            currentRunGold = Mathf.Max(0, settings != null ? settings.StartingRunGold : initialRunGold);
        }

        /// <summary>
        /// Kalıcı MetaGold ve Gems bakiyesini SaveManager ve PlayerPrefs'e kaydeder.
        /// RunGold oturum içi olduğundan diske yazılmaz.
        /// </summary>
        public void SyncToSaveSystem(bool triggerAutoSave = false)
        {
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentPlayerData != null)
            {
                SaveManager.Instance.CurrentPlayerData.Currency = currentMetaGold;
                SaveManager.Instance.CurrentPlayerData.Gems = currentGems;

                if (triggerAutoSave)
                {
                    _ = SaveManager.Instance.SaveGameAsync();
                }
            }

            PlayerPrefs.SetInt("Player_Gold", currentMetaGold);
            PlayerPrefs.SetInt("Player_Gems", currentGems);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Hesap silme veya çıkış durumunda tüm para birimlerini ve ilgili PlayerPrefs anahtarlarını sıfırlar.
        /// </summary>
        public void ResetCurrencies(bool clearPrefs = true)
        {
            int prevRunGold = currentRunGold;
            int prevMetaGold = currentMetaGold;
            int prevGems = currentGems;

            currentRunGold = 0;
            currentMetaGold = 0;
            currentGems = 0;

            if (clearPrefs)
            {
                PlayerPrefs.DeleteKey("Player_Gold");
                PlayerPrefs.DeleteKey("Player_Gems");
                PlayerPrefs.Save();
            }

            EmitRunGoldChanged(-prevRunGold);
            OnMetaGoldChanged?.Invoke(currentMetaGold, -prevMetaGold);
            OnGemsChanged?.Invoke(currentGems, -prevGems);
        }

        #region Bölüm İçi Savaş Altını (RunGold) İşlemleri
        /// <summary>
        /// Bölüm başlangıcında Savaş Altınını (RunGold) sıfırlayıp başlangıç bütçesini atar.
        /// Kalıcı MetaGold'a dokunmaz.
        /// </summary>
        public void StartLevelRunGold(int? overrideStartingRunGold = null)
        {
            int prevRunGold = currentRunGold;
            int startAmount = overrideStartingRunGold.HasValue
                ? overrideStartingRunGold.Value
                : (EconomySettings != null ? EconomySettings.StartingRunGold : initialRunGold);

            currentRunGold = Mathf.Max(0, startAmount);
            EmitRunGoldChanged(currentRunGold - prevRunGold);
        }

        /// <summary>
        /// Yenilgi (Defeat) durumunda bölüm içi Savaş Altınını (RunGold) sıfırlar.
        /// Kalıcı MetaGold ve Gems korunur.
        /// </summary>
        public void ResetRunGold()
        {
            int prevRunGold = currentRunGold;
            if (prevRunGold == 0) return;

            currentRunGold = 0;
            Debug.Log($"[{nameof(CurrencyManager)}] Yenilgi: RunGold sıfırlandı (-{prevRunGold}). Kalıcı MetaGold korundu: {currentMetaGold}");
            EmitRunGoldChanged(-prevRunGold);
        }

        /// <summary>
        /// Zafer (Victory) anında artan RunGold'u EconomySettings.RunGoldToMetaConversionRate oranında kalıcı MetaGold'a dönüştürür.
        /// </summary>
        public int ConvertRunGoldToMetaOnVictory(bool saveImmediately = false)
        {
            int converted = EconomySettings != null
                ? EconomySettings.CalculateVictoryMetaConversion(currentRunGold)
                : Mathf.FloorToInt(Mathf.Max(0, currentRunGold) * 0.25f);

            if (converted > 0)
            {
                AddMetaGold(converted, saveImmediately);
                Debug.Log($"[{nameof(CurrencyManager)}] Zafer Dönüşümü: {currentRunGold} RunGold -> +{converted} MetaGold!");
            }

            return converted;
        }

        public void AddRunGold(int amount)
        {
            if (amount <= 0) return;

            currentRunGold += amount;
            Debug.Log($"[{nameof(CurrencyManager)}] +{amount} RunGold eklendi! Toplam RunGold: {currentRunGold}");
            EmitRunGoldChanged(amount);
        }

        public bool HasEnoughRunGold(int amount)
        {
            return amount <= 0 || currentRunGold >= amount;
        }

        public bool SpendRunGold(int amount)
        {
            if (amount <= 0) return true;

            if (!HasEnoughRunGold(amount))
            {
                Debug.LogWarning($"[{nameof(CurrencyManager)}] Yetersiz RunGold! İstenen: {amount}, Mevcut: {currentRunGold}");
                return false;
            }

            currentRunGold = Mathf.Max(0, currentRunGold - amount);
            Debug.Log($"[{nameof(CurrencyManager)}] -{amount} RunGold harcandı! Kalan RunGold: {currentRunGold}");
            EmitRunGoldChanged(-amount);
            return true;
        }

        private void EmitRunGoldChanged(int delta)
        {
            OnRunGoldChanged?.Invoke(currentRunGold, delta);
            OnGoldChanged?.Invoke(currentRunGold, delta);
        }
        #endregion

        #region Oynanış Uyumlu Altın (RunGold Yönlendirmeli) İşlemleri
        /// <summary>
        /// Bölüm içi Savaş Altını (RunGold) ekler. (saveImmediately parametresi geriye dönük uyumluluk için korunur, RunGold diske yazılmaz.)
        /// </summary>
        public void AddGold(int amount, bool saveImmediately = false)
        {
            AddRunGold(amount);
        }

        /// <summary>
        /// Yeterli bölüm içi Savaş Altını (RunGold) olup olmadığını kontrol eder.
        /// </summary>
        public bool HasEnoughGold(int amount)
        {
            return HasEnoughRunGold(amount);
        }

        /// <summary>
        /// Bölüm içi Savaş Altını (RunGold) harcar.
        /// </summary>
        public bool SpendGold(int amount, bool saveImmediately = true)
        {
            return SpendRunGold(amount);
        }
        #endregion

        #region Kalıcı Meta Altın (MetaGold) İşlemleri
        /// <summary>
        /// Kalıcı MetaGold kasasına altın ekler ve SaveSystem ile senkronize eder.
        /// </summary>
        public void AddMetaGold(int amount, bool saveImmediately = false)
        {
            if (amount <= 0) return;

            currentMetaGold += amount;
            Debug.Log($"[{nameof(CurrencyManager)}] +{amount} MetaGold eklendi! Toplam MetaGold: {currentMetaGold}");

            SyncToSaveSystem(saveImmediately);
            OnMetaGoldChanged?.Invoke(currentMetaGold, amount);
        }

        /// <summary>
        /// Yeterli kalıcı MetaGold olup olmadığını kontrol eder.
        /// </summary>
        public bool HasEnoughMetaGold(int amount)
        {
            return amount <= 0 || currentMetaGold >= amount;
        }

        /// <summary>
        /// Kalıcı MetaGold kasasından harcama yapar.
        /// </summary>
        public bool SpendMetaGold(int amount, bool saveImmediately = true)
        {
            if (amount <= 0) return true;

            if (!HasEnoughMetaGold(amount))
            {
                Debug.LogWarning($"[{nameof(CurrencyManager)}] Yetersiz MetaGold! İstenen: {amount}, Mevcut: {currentMetaGold}");
                return false;
            }

            currentMetaGold = Mathf.Max(0, currentMetaGold - amount);
            Debug.Log($"[{nameof(CurrencyManager)}] -{amount} MetaGold harcandı! Kalan MetaGold: {currentMetaGold}");

            SyncToSaveSystem(saveImmediately);
            OnMetaGoldChanged?.Invoke(currentMetaGold, -amount);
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
            EmitRunGoldChanged(0);
            OnMetaGoldChanged?.Invoke(currentMetaGold, 0);
            OnGemsChanged?.Invoke(currentGems, 0);
        }
    }
}
