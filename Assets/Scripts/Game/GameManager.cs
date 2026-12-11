using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Game.Data;
using Interfaces.Factories;
using UI;

namespace Game
{
    /// <summary>
    /// K01 / İ01: Oyunun evrelerini temsil eden enum.
    /// </summary>
    public enum GamePhase
    {
        None = 0,
        Preparation = 1,
        Combat = 2,
        Defeat = 3,
        Victory = 4
    }

    /// <summary>
    /// Oyunun ana akışını, grid yapısını, kule ve düşmanların sıralı üretimini yöneten merkezi yönetici sınıfı.
    /// Singleton deseniyle global erişim sağlar ve olay tabanlı (event-driven) mimari sunar.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; set; }

        [Header("Gameplay Data (Scriptable Object)")]
        [Tooltip("Gameplay kule, düşman, pozisyon ve prefab verilerini barındıran ScriptableObject.")]
        [SerializeField] private GameplayData gameplayData;

        [Header("Ekonomi Konfigürasyonu (Economy Settings)")]
        [Tooltip("Merkezi kule satın alma, upgrade, dalga ve bölüm sonu ödül dengesi ScriptableObject'i.")]
        [SerializeField] private EconomySettingsSO economySettings;

        [Header("Level Yönetimi (Level Manager & Database)")]
        [Tooltip("Seviye veritabanı ve seviye geçişlerini yöneten LevelManager bileşeni.")]
        [SerializeField] private LevelManager levelManager;
        [Tooltip("Oynanacak seviye numarası (1-100). loadLevelOnStart true ise bu numara LevelManager üzerinden yüklenir.")]
        [SerializeField] private int currentLevelNumber = 1;
        [Tooltip("İsteğe bağlı: Inspector'dan doğrudan seviye adı veya GameplayId ile yükleme yapmak için kullanılır.")]
        [SerializeField] private string targetLevelName;
        [Tooltip("True ise Start anında seviye verisini LevelManager üzerinden otomatik yükler.")]
        [SerializeField] private bool loadLevelOnStart = true;

        public LevelManager LevelManager
        {
            get => levelManager;
            set => levelManager = value;
        }

        public int CurrentLevelNumber
        {
            get => currentLevelNumber;
            set => currentLevelNumber = value;
        }

        public string TargetLevelName
        {
            get => targetLevelName;
            set => targetLevelName = value;
        }

        public bool LoadLevelOnStart
        {
            get => loadLevelOnStart;
            set => loadLevelOnStart = value;
        }

        [Header("Fallback / Standalone Prefabs")]
        [Tooltip("GameplayData içinde prefab tanımlanmadığında kullanılacak yedek kule prefabı.")]
        [SerializeField] private GameObject towerPrefab;
        [Tooltip("GameplayData içinde prefab tanımlanmadığında kullanılacak yedek düşman prefabı.")]
        [SerializeField] private GameObject enemyPrefab;

        [Header("Grid Setup")]
        [Tooltip("MergeGrid altındaki slotların dizisi. Boşsa MergeGrid altından otomatik toplanır.")]
        [SerializeField] private Transform[] gridSlots;
        [Tooltip("Opsiyonel MergeGrid kök objesi referansı.")]
        [SerializeField] private Transform mergeGridTransform;

        public Transform MergeGridTransform
        {
            get => mergeGridTransform;
            set => mergeGridTransform = value;
        }

        public void SetGridSlots(Transform[] slots)
        {
            gridSlots = slots;
            if (GameFactory != null)
            {
                GameFactory.GridSlots = slots;
            }
        }

        [Header("Düşman Yolları & Aktif Savaş Alanı")]
        [Tooltip("EnemyRoads objesi referansı. Boşsa sahnede otomatik aranır.")]
        [SerializeField] private Transform enemyRoadsParent;
        [Tooltip("EnemyRoads altındaki 6 koridor yolu (EnemyRoads_0 .. EnemyRoads_5).")]
        [SerializeField] private List<Transform> enemyRoads = new List<Transform>();
        [Tooltip("ActiveTowersBG kök objesi referansı. Boşsa sahnede otomatik aranır.")]
        [SerializeField] private Transform activeTowersBgTransform;
        [Tooltip("ActiveTowersBG altındaki 6 aktif savaş slotu (ActiveSlot_0 .. ActiveSlot_5).")]
        [SerializeField] private List<Transform> activeSlots = new List<Transform>();

        [Header("UI Popups (Defeat & Victory)")]
        [Tooltip("Kaybetme durumunda açılacak popup kontrolcüsü.")]
        [SerializeField] private DefeatPopupController defeatPopup;
        [Tooltip("Kazanma durumunda açılacak zafer popup kontrolcüsü.")]
        [SerializeField] private VictoryPopupController victoryPopup;

        [Header("Dalga Yönetimi (Wave System)")]
        [Tooltip("Dalgalar arasındaki maksimum bekleme süresi (saniye).")]
        [SerializeField] private float waveInterval = 8f;
        [Tooltip("Bir dalgadaki tüm düşmanlar erkenden öldürüldüğünde sonraki dalgaya geçmeden önceki taktiksel hazırlık süresi (saniye).")]
        [SerializeField] private float earlyClearGracePeriod = 2.5f;

        public int CurrentWaveNumber { get; private set; } = 1;
        public int TotalWavesCount { get; private set; } = 1;

        public Transform ActiveTowersBgTransform
        {
            get => activeTowersBgTransform;
            set => activeTowersBgTransform = value;
        }

        public Transform EnemyRoadsParent
        {
            get => enemyRoadsParent;
            set => enemyRoadsParent = value;
        }

        public DefeatPopupController DefeatPopupUI
        {
            get
            {
                if (defeatPopup == null) defeatPopup = DefeatPopupController.Instance;
                return defeatPopup;
            }
        }

        public VictoryPopupController VictoryPopupUI
        {
            get
            {
                if (victoryPopup == null) victoryPopup = VictoryPopupController.Instance;
                return victoryPopup;
            }
        }

        public void SetPopupReferences(DefeatPopupController dp, VictoryPopupController vp)
        {
            defeatPopup = dp;
            victoryPopup = vp;
        }

        [Header("Hazırlık Evresi & Akış Yönetimi")]
        [Tooltip("Savaş öncesi oyuncunun kulelerini düzenlemesi için verilen hazırlık süresi (saniye). 0 ise seviye başlar başlamaz savaş ve süre sayacı anında başlar.")]
        [SerializeField] private float preparationDuration = 0f;
        [Tooltip("True ise hazırlık süresi dolduğunda savaş otomatik olarak başlatılır.")]
        [SerializeField] private bool autoStartCombatAfterPreparation = true;

        public GamePhase CurrentPhase { get; private set; } = GamePhase.None;
        public float PreparationDuration
        {
            get => preparationDuration;
            set => preparationDuration = Mathf.Max(0f, value);
        }
        public float RemainingPreparationTime { get; private set; }
        public bool IsInPreparation => CurrentPhase == GamePhase.Preparation;
        public bool IsInCombat => CurrentPhase == GamePhase.Combat;
        public bool IsDefeated => _isDefeated;
        public int LostLaneCount => _destroyedActiveSlotIndices.Count;
        public int TotalLanesCount => (activeSlots != null && activeSlots.Count > 0) ? activeSlots.Count : 6;
        public bool IsAllLanesLost => LostLaneCount >= TotalLanesCount;

        private bool _isDefeated = false;
        private Coroutine _preparationCoroutine;

        private readonly HashSet<int> _destroyedActiveSlotIndices = new HashSet<int>();
        private int _nextSpawnLaneCycle = 0;

        #region Events (Observer Pattern)
        public static event Action<Tower> OnTowerSpawned;
        public static event Action<Enemy> OnEnemySpawned;
        public static event Action OnAllTowersSpawned;
        public static event Action OnAllEnemiesSpawned;
        public static event Action<int, int> OnTowerSpawnProgress; // (current, total)
        public static event Action<int, int> OnEnemySpawnProgress; // (current, total)
        public static event Action<int, Transform> OnActiveSlotDestroyed; // (laneIndex, destroyedSlot)
        public static event Action OnPreparationStarted;
        public static event Action<float> OnPreparationTimerTick; // (remainingSeconds)
        public static event Action OnCombatStarted;
        public static event Action<int> OnDefeat; // (lostLaneCount)
        public static event Action<DefeatReason, int> OnDefeatWithReason; // (reason, lostLaneCount)
        public static event Action<int> OnVictory; // (clearedLevelNumber)
        public static event Action<LevelPerformanceResult> OnLevelPerformanceCalculated;
        public static event Action<GamePhase> OnPhaseChanged;
        public static event Action<bool> OnGamePauseToggled; // (isPaused)
        public static event Action<int, int, bool> OnWaveChanged; // (currentWave, totalWaves, isBossWave)
        public static event Action<int, int, bool> OnWaveCleared; // (clearedWave, totalWaves, isBossWave)
        public static event Action<TowerDataSO, int> OnBuyOfferChanged; // (offerDataSO, effectivePrice)
        public static event Action OnBoardSlotsChanged;
        public static event Action<Tower> OnTowerUpgradedGlobal;
        public static event Action<Tower, Tower, Tower> OnTowersMerged; // (source, target, mergedTower)
        #endregion

        #region Game Flow Pause / Resume State
        public bool IsGamePaused { get; private set; } = false;

        /// <summary>
        /// Oyun akışını (Game Flow) durdurur. Zaman ölçeğini sıfırlar ve duraklatma eventini tetikler.
        /// </summary>
        public void PauseGame()
        {
            if (IsGamePaused) return;
            IsGamePaused = true;
            Time.timeScale = 0f;
            OnGamePauseToggled?.Invoke(true);
            Debug.Log($"[{nameof(GameManager)}] Oyun akışı durduruldu (Game Flow Paused).");
        }

        /// <summary>
        /// Durdurulmuş oyun akışını (Game Flow) kaldığı noktadan devam ettirir.
        /// </summary>
        public void ResumeGame()
        {
            if (!IsGamePaused) return;
            IsGamePaused = false;
            Time.timeScale = 1f;
            OnGamePauseToggled?.Invoke(false);
            Debug.Log($"[{nameof(GameManager)}] Oyun akışı kaldığı yerden devam ediyor (Game Flow Resumed).");
        }

        /// <summary>
        /// Oyun akışının duraklama durumunu tersine çevirir.
        /// </summary>
        public void TogglePause()
        {
            if (IsGamePaused) ResumeGame();
            else PauseGame();
        }
        #endregion

        #region Spawning & Combat State
        private int _currentTowerIndex = 0;
        private int _currentEnemyIndex = 0;
        private Coroutine _towerSpawnCoroutine;
        private Coroutine _enemySpawnCoroutine;
        private readonly List<Enemy> _livingEnemies = new List<Enemy>();

        private int _killedEnemiesCount = 0;
        private float _combatDuration = 60f;
        private float _remainingCombatTime = 60f;
        private Coroutine _combatTimerCoroutine;
        private bool _lowTimeOfferChecked = false;

        public int KilledEnemiesCount => _killedEnemiesCount;
        public float CombatDuration => _combatDuration;
        public float RemainingCombatTime => _remainingCombatTime;

        public int CurrentTowerIndex => _currentTowerIndex;
        public int CurrentEnemyIndex => _currentEnemyIndex;
        public int TotalTowersCount => gameplayData != null ? gameplayData.TowerCount : 0;
        public int TotalEnemiesCount => gameplayData != null ? gameplayData.EnemyCount : 0;
        public bool IsSpawningTowers => _towerSpawnCoroutine != null;
        public bool IsSpawningEnemies => _enemySpawnCoroutine != null;
        #endregion

        public IGameFactory GameFactory { get; private set; }
        public Transform[] GridSlots => gridSlots;
        public IReadOnlyList<Transform> EnemyRoads => enemyRoads;
        public IReadOnlyList<Transform> ActiveSlots => activeSlots;
        public IReadOnlyList<Enemy> ActiveEnemies
        {
            get
            {
                if (GameFactory != null && GameFactory.CreatedEnemies != null)
                {
                    return GameFactory.CreatedEnemies;
                }
                return Array.Empty<Enemy>();
            }
        }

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

        private TowerDataSO _currentBuyOffer;
        private int _purchasesInCurrentLevel = 0;
        private readonly Dictionary<int, int> _tierPurchaseCountsInLevel = new Dictionary<int, int>();
        private bool _isBuyPurchaseInProgress = false;
        private readonly List<TowerDataSO> _cachedTowerPool = new List<TowerDataSO>();

        public TowerDataSO CurrentBuyOffer => _currentBuyOffer;
        public int PurchasesInCurrentLevel => _purchasesInCurrentLevel;
        public int CurrentBuyOfferPrice
        {
            get
            {
                if (_currentBuyOffer == null || _currentBuyOffer.Data == null)
                    return 0;

                int tier = Mathf.Max(1, _currentBuyOffer.Data.Tier);
                _tierPurchaseCountsInLevel.TryGetValue(tier, out int tierCount);
                return EconomySettings.CalculateEffectiveBuyPrice(_currentBuyOffer, _purchasesInCurrentLevel, tierCount);
            }
        }

        public GameplayData GameplayData
        {
            get => gameplayData;
            set => gameplayData = value;
        }

        #region Unity Lifecycle
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning($"[{nameof(GameManager)}] Sahnede birden fazla {nameof(GameManager)} örneği tespit edildi! Fazlalık yok ediliyor.");
                Destroy(gameObject);
                return;
            }
            Instance = this;

            InitializeLevelManager();
            InitializeGridSlots();
            InitializeEnemyRoadsAndSlots();
            InitializeGameFactory();
            InitializeEconomyAndVFX();
        }

        /// <summary>
        /// Altın/Elmas ekonomisi ve ödül görsel efekt yöneticilerini sahneye otomatik bağlar.
        /// </summary>
        public void InitializeEconomyAndVFX()
        {
            if (CurrencyManager.Instance == null)
            {
                CurrencyManager cm = FindAnyObjectByType<CurrencyManager>(FindObjectsInactive.Include);
                if (cm == null)
                {
                    cm = gameObject.AddComponent<CurrencyManager>();
                    Debug.Log($"[{nameof(GameManager)}] Sahnede CurrencyManager bulunamadı; otomatik oluşturuldu.");
                }
                else
                {
                    CurrencyManager.Instance = cm;
                }
            }

            if (RewardVFXManager.Instance == null)
            {
                RewardVFXManager vfx = FindAnyObjectByType<RewardVFXManager>();
                if (vfx == null)
                {
                    Debug.LogWarning($"[{nameof(GameManager)}] Sahnede RewardVFXManager bulunamadı! Lütfen Editörde ekleyin.");
                }
            }

            if (AudioManager.Instance == null)
            {
                AudioManager am = FindAnyObjectByType<AudioManager>();
                if (am == null)
                {
                    gameObject.AddComponent<AudioManager>();
                }
            }
        }

        /// <summary>
        /// Kule ve düşman üretimi için GameFactory örneğini başlatır.
        /// </summary>
        public void InitializeGameFactory()
        {
            if (gridSlots == null || gridSlots.Length == 0)
            {
                InitializeGridSlots();
            }
            GameFactory = new GameFactory(gridSlots);
        }

        private void Start()
        {
            ResetActiveSlotsAndRoads();

            if (loadLevelOnStart || gameplayData == null)
            {
                if (!string.IsNullOrEmpty(targetLevelName))
                {
                    SetLevelByName(targetLevelName);
                }
                else
                {
                    SetLevelByNumber(currentLevelNumber);
                }
            }

            if (gameplayData != null)
            {
                if (loadLevelOnStart)
                {
                    ClearAllTowersInScene();
                }
                SpawnFromGameplayData();
                UI.MicroTutorialController.Instance?.EvaluateTutorialState();
                return;
            }

            // Geriye dönük uyumluluk: Doğrudan prefab atanmışsa tekli kule üretimi
            if (towerPrefab != null)
            {
                CreateTowerOnEmptySlot();
            }

            // Geriye dönük uyumluluk: Doğrudan prefab atanmışsa tekli düşman üretimi
            if (enemyPrefab != null)
            {
                CreateEnemy();
            }

            RollNextBuyOffer(allowSameAsCurrent: true);
        }

        /// <summary>
        /// LevelManager referansını doğrular; sahnede yoksa otomatik bağlar veya oluşturur.
        /// </summary>
        public void InitializeLevelManager()
        {
            if (levelManager == null)
            {
                levelManager = GetComponent<LevelManager>() ?? FindAnyObjectByType<LevelManager>();
                if (levelManager == null)
                {
                    levelManager = gameObject.AddComponent<LevelManager>();
                }
            }
        }

        /// <summary>
        /// LevelManager aracılığıyla 0-tabanlı seviye indeksine göre (0 = 1. Seviye) GameplayData'yı yükler ve atamasını yapar.
        /// </summary>
        public bool SetLevelByIndex(int levelIndex)
        {
            InitializeLevelManager();

            GameplayData loaded = levelManager != null ? levelManager.SelectLevelByIndex(levelIndex) : null;
            if (loaded == null)
            {
                loaded = Resources.Load<GameplayData>($"ScriptableObjects/Levels/GameplayData_Level{levelIndex + 1:D02}");
            }

            if (loaded != null)
            {
                gameplayData = loaded;
                currentLevelNumber = levelIndex + 1;
                targetLevelName = loaded.GameplayId;
                Debug.Log($"[{nameof(GameManager)}] LevelManager üzerinden Seviye İndeksi [{levelIndex}] GameplayData atandı: {gameplayData.GameplayId} (Kule: {gameplayData.TowerCount}, Düşman: {gameplayData.EnemyCount})");
                return true;
            }

            Debug.LogWarning($"[{nameof(GameManager)}] LevelManager üzerinden Seviye İndeksi [{levelIndex}] bulunamadı!");
            return false;
        }

        /// <summary>
        /// LevelManager aracılığıyla 1-tabanlı seviye numarasına göre (1 = 1. Seviye) GameplayData'yı yükler ve atamasını yapar.
        /// </summary>
        public bool SetLevelByNumber(int levelNumber)
        {
            return SetLevelByIndex(levelNumber - 1);
        }

        /// <summary>
        /// LevelManager aracılığıyla seviye adına veya GameplayId değerine göre (büyük/küçük harf duyarsız) GameplayData'yı yükler ve atamasını yapar.
        /// </summary>
        public bool SetLevelByName(string levelNameOrId)
        {
            if (string.IsNullOrEmpty(levelNameOrId))
            {
                Debug.LogWarning($"[{nameof(GameManager)}] SetLevelByName çağrıldı ancak seviye adı boş!");
                return false;
            }

            InitializeLevelManager();

            GameplayData loaded = levelManager != null ? levelManager.SelectLevelByName(levelNameOrId) : null;
            if (loaded != null)
            {
                gameplayData = loaded;
                currentLevelNumber = levelManager != null ? levelManager.CurrentLevelNumber : currentLevelNumber;
                targetLevelName = levelNameOrId;
                Debug.Log($"[{nameof(GameManager)}] LevelManager üzerinden Seviye Adı ['{levelNameOrId}'] GameplayData atandı: {gameplayData.GameplayId} (Kule: {gameplayData.TowerCount}, Düşman: {gameplayData.EnemyCount})");
                return true;
            }

            Debug.LogWarning($"[{nameof(GameManager)}] LevelManager üzerinden Seviye Adı ['{levelNameOrId}'] bulunamadı!");
            return false;
        }

        /// <summary>
        /// Geriye dönük uyumluluk: Seviye numarasına göre GameplayData yükler.
        /// </summary>
        public bool LoadLevel(int levelNumber)
        {
            return SetLevelByNumber(levelNumber);
        }

        private void OnEnable()
        {
            SaveSystem.SaveManager.OnAnyPlayerDataLoaded += HandlePlayerDataLoaded;
        }

        private void OnDisable()
        {
            SaveSystem.SaveManager.OnAnyPlayerDataLoaded -= HandlePlayerDataLoaded;
            StopPreparationCoroutine();
            StopAllSpawning();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }
        #endregion

        #region Grid Initialization & Queries
        /// <summary>
        /// Eğer gridSlots dizisi boş ise, MergeGrid objesini bulup altındaki slotları otomatik olarak diziye toplar.
        /// </summary>
        public void InitializeGridSlots()
        {
            if (gridSlots != null && gridSlots.Length > 0)
                return;

            Transform grid = mergeGridTransform;
            if (grid == null)
            {
                GameObject gridObj = GameObject.Find("MergeGrid");
                if (gridObj != null)
                {
                    grid = gridObj.transform;
                    mergeGridTransform = grid;
                }
            }

            if (grid != null)
            {
                List<Transform> foundSlots = new List<Transform>();
                Transform[] allChildren = grid.GetComponentsInChildren<Transform>(true);

                for (int i = 0; i < allChildren.Length; i++)
                {
                    Transform t = allChildren[i];
                    if (t != grid && t.name.IndexOf("Slot", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        foundSlots.Add(t);
                    }
                }

                gridSlots = foundSlots.ToArray();
            }
        }

        /// <summary>
        /// Sahnedeki EnemyRoads altındaki 6 koridoru ve ActiveTowersBG altındaki 6 slotu hiyerarşik sırayla listeler.
        /// </summary>
        public void InitializeEnemyRoadsAndSlots()
        {
            // 1. EnemyRoads koridorlarını topla
            if (enemyRoadsParent == null)
            {
                GameObject roadsObj = GameObject.Find("EnemyRoads");
                if (roadsObj != null)
                {
                    enemyRoadsParent = roadsObj.transform;
                }
            }

            if (enemyRoadsParent != null)
            {
                enemyRoads.Clear();
                for (int i = 0; i < enemyRoadsParent.childCount; i++)
                {
                    enemyRoads.Add(enemyRoadsParent.GetChild(i));
                }
            }

            // 2. ActiveTowersBG aktif slotlarını topla
            if (activeTowersBgTransform == null)
            {
                GameObject activeBg = GameObject.Find("ActiveTowersBG");
                if (activeBg != null)
                {
                    activeTowersBgTransform = activeBg.transform;
                }
            }

            if (activeTowersBgTransform != null)
            {
                activeTowersBgTransform.gameObject.SetActive(true);
                activeTowersBgTransform.SetAsFirstSibling();
                activeSlots.Clear();
                for (int i = 0; i < activeTowersBgTransform.childCount; i++)
                {
                    Transform slot = activeTowersBgTransform.GetChild(i);
                    activeSlots.Add(slot);

                    if (slot != null)
                    {
                        slot.gameObject.SetActive(true);
                        var img = slot.GetComponent<UnityEngine.UI.Image>();
                        if (img != null)
                        {
                            img.enabled = true;
                            if (!IsActiveSlotDestroyed(i))
                            {
                                img.color = Color.white;
                            }
                        }

                        var col = slot.GetComponent<Collider2D>();
                        if (col != null)
                        {
                            col.enabled = !IsActiveSlotDestroyed(i);
                        }
                    }
                }
            }

            // Canvas ve Layout hiyerarşisini ilk frame'de anında doğrula
            Canvas.ForceUpdateCanvases();
            if (enemyRoadsParent is RectTransform roadsRt)
            {
                UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(roadsRt);
            }
            if (activeTowersBgTransform is RectTransform bgRt)
            {
                UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(bgRt);
            }

            AlignActiveSlotsWithRoads();
        }

        private IEnumerator LockLanesLayoutCoroutine()
        {
            yield return null;
            LockLanesLayout();
        }

        /// <summary>
        /// Koridor ve slot referanslarını doğrular. Unity Editörde tanımlanmış olan
        /// RectTransform ve HorizontalLayoutGroup hiyerarşisi kesinlikle korunur;
        /// runtime'da koordinat ezilmez veya layout devre dışı bırakılmaz.
        /// </summary>
        public void LockLanesLayout()
        {
            if (activeSlots == null || activeSlots.Count == 0 || enemyRoads == null || enemyRoads.Count == 0)
            {
                InitializeEnemyRoadsAndSlots();
            }

            // Editörde tanımlanan HorizontalLayoutGroup bileşenlerinin aktif kalmasını garanti et
            if (activeTowersBgTransform != null)
            {
                var hlg = activeTowersBgTransform.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                if (hlg != null && !hlg.enabled)
                {
                    hlg.enabled = true;
                }
            }

            if (enemyRoadsParent != null)
            {
                var hlg = enemyRoadsParent.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                if (hlg != null && !hlg.enabled)
                {
                    hlg.enabled = true;
                }
            }

            AlignActiveSlotsWithRoads();
        }

        /// <summary>
        /// Her bir aktif savaş slotunun (ActiveSlot_i) X eksenindeki konumunu ve genişliğini,
        /// tam önündeki düşman koridoruyla (EnemyRoads_i) birebir hizalar ve kilitler.
        /// Bir slot yok edilse veya kule taşınsa dahi koridor ile slot hizası kesinlikle korunur.
        /// </summary>
        public void AlignActiveSlotsWithRoads()
        {
            if (activeSlots == null || activeSlots.Count == 0 || enemyRoads == null || enemyRoads.Count == 0)
            {
                return;
            }

            if (activeTowersBgTransform != null)
            {
                var hlg = activeTowersBgTransform.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                if (hlg != null)
                {
                    hlg.enabled = true;
                    hlg.childControlWidth = true;
                    hlg.childControlHeight = true;
                    hlg.childForceExpandWidth = true;
                    hlg.childForceExpandHeight = true;
                }
            }

            int count = Mathf.Min(activeSlots.Count, enemyRoads.Count);
            for (int i = 0; i < count; i++)
            {
                Transform slot = activeSlots[i];
                Transform road = enemyRoads[i];
                if (slot == null || road == null) continue;

                // Her slot üzerinde LayoutElement olmasını sağlayarak eşit dağılımı garanti et
                var le = slot.GetComponent<UnityEngine.UI.LayoutElement>();
                if (le == null)
                {
                    le = slot.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                }
                le.ignoreLayout = false;
                le.minWidth = 0f;
                le.preferredWidth = -1f;
                le.flexibleWidth = 1f;

                var img = slot.GetComponent<UnityEngine.UI.Image>();
                if (img != null)
                {
                    img.enabled = true; // Layout motorunun slotu hesaba katması için açık kalır
                    if (IsActiveSlotDestroyed(i))
                    {
                        img.color = new Color(0f, 0f, 0f, 0f);
                    }
                }

                // Dünya X koordinatını doğrudan koridorun merkezine kilitler
                float roadWorldX = road.position.x;
                if (Mathf.Abs(slot.position.x - roadWorldX) > 0.001f)
                {
                    Vector3 sp = slot.position;
                    sp.x = roadWorldX;
                    slot.position = sp;
                }
            }
        }

        private void LateUpdate()
        {
            // Savaş veya hazırlık sırasında slotların koridorlarla hizasını her frame kesin olarak kilitli tut
            if (activeSlots != null && enemyRoads != null && activeSlots.Count > 0 && enemyRoads.Count > 0)
            {
                int count = Mathf.Min(activeSlots.Count, enemyRoads.Count);
                for (int i = 0; i < count; i++)
                {
                    Transform road = enemyRoads[i];
                    Transform slot = activeSlots[i];
                    if (road != null && slot != null)
                    {
                        float roadWorldX = road.position.x;
                        if (Mathf.Abs(slot.position.x - roadWorldX) > 0.001f)
                        {
                            Vector3 p = slot.position;
                            p.x = roadWorldX;
                            slot.position = p;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Seviye yeniden başlatıldığında imha edilmiş aktif slotları ve enemy yollarını sıfırlayarak açar.
        /// </summary>
        public void ResetActiveSlotsAndRoads()
        {
            _destroyedActiveSlotIndices.Clear();
            _livingEnemies.Clear();
            _isDefeated = false;
            CurrentPhase = GamePhase.None;
            StopPreparationCoroutine();

            if (activeTowersBgTransform != null)
            {
                activeTowersBgTransform.gameObject.SetActive(true);
            }

            if (activeSlots != null)
            {
                for (int i = 0; i < activeSlots.Count; i++)
                {
                    if (activeSlots[i] != null)
                    {
                        activeSlots[i].gameObject.SetActive(true);
                        UnityEngine.UI.Image slotImage = activeSlots[i].GetComponent<UnityEngine.UI.Image>();
                        if (slotImage != null)
                        {
                            slotImage.enabled = true;
                            slotImage.color = Color.white;
                        }
                        Collider2D slotCollider = activeSlots[i].GetComponent<Collider2D>();
                        if (slotCollider != null)
                        {
                            slotCollider.enabled = true;
                        }
                    }
                }
            }

            if (enemyRoads != null)
            {
                for (int i = 0; i < enemyRoads.Count; i++)
                {
                    if (enemyRoads[i] != null)
                    {
                        enemyRoads[i].gameObject.SetActive(true);
                        UnityEngine.UI.Image roadImg = enemyRoads[i].GetComponent<UnityEngine.UI.Image>();
                        if (roadImg != null)
                        {
                            roadImg.enabled = true;
                        }
                    }
                }
            }

            AlignActiveSlotsWithRoads();
        }

        /// <summary>
        /// Verilen slotun ActiveTowersBG koridor indeksini döner (0-5). Aktif slot değilse -1 döner.
        /// </summary>
        public int GetLaneOfSlot(Transform slot)
        {
            if (slot == null) return -1;
            if (activeSlots == null || activeSlots.Count == 0)
            {
                InitializeEnemyRoadsAndSlots();
            }

            if (activeSlots != null)
            {
                for (int i = 0; i < activeSlots.Count; i++)
                {
                    if (activeSlots[i] == slot || activeSlots[i] == slot.parent)
                    {
                        return i;
                    }
                }
            }

            return -1;
        }

        /// <summary>
        /// Belirtilen koridordaki (0-5) EnemyRoads transform nesnesini döner.
        /// </summary>
        public Transform GetEnemyRoad(int laneIndex)
        {
            if (enemyRoads == null || enemyRoads.Count == 0)
            {
                InitializeEnemyRoadsAndSlots();
            }

            if (enemyRoads != null && enemyRoads.Count > 0)
            {
                int index = Mathf.Clamp(laneIndex, 0, enemyRoads.Count - 1);
                return enemyRoads[index];
            }

            return null;
        }

        /// <summary>
        /// Belirtilen koridordaki (0-5) ActiveSlot transform nesnesini döner.
        /// </summary>
        public Transform GetActiveSlot(int laneIndex)
        {
            if (activeSlots == null || activeSlots.Count == 0)
            {
                InitializeEnemyRoadsAndSlots();
            }

            if (activeSlots != null && activeSlots.Count > 0)
            {
                int index = Mathf.Clamp(laneIndex, 0, activeSlots.Count - 1);
                return activeSlots[index];
            }

            return null;
        }

        /// <summary>
        /// Belirtilen koridordaki ActiveSlot içerisinde canlı bir kule olup olmadığını kontrol eder ve döner.
        /// </summary>
        public Tower GetTowerAtActiveSlot(int laneIndex)
        {
            Transform slot = GetActiveSlot(laneIndex);
            if (slot == null || !slot.gameObject.activeInHierarchy || IsActiveSlotDestroyed(laneIndex))
            {
                return null;
            }

            Tower tower = slot.GetComponentInChildren<Tower>();
            if (tower != null && tower.gameObject.activeInHierarchy)
            {
                if (tower.HealthController == null || !tower.HealthController.IsDead)
                {
                    return tower;
                }
            }

            return null;
        }

        /// <summary>
        /// Belirtilen koridorda yürüyen veya bulunan tüm canlı düşmanları döner.
        /// </summary>
        public List<Enemy> GetEnemiesInLane(int laneIndex)
        {
            List<Enemy> list = new List<Enemy>();
            if (GameFactory == null || GameFactory.CreatedEnemies == null)
            {
                return list;
            }

            IReadOnlyList<Enemy> created = GameFactory.CreatedEnemies;
            for (int i = 0; i < created.Count; i++)
            {
                Enemy e = created[i];
                if (e != null && e.gameObject.activeInHierarchy)
                {
                    if (e.HealthController != null && e.HealthController.IsDead)
                        continue;

                    if (e.LaneIndex == laneIndex)
                    {
                        list.Add(e);
                    }
                }
            }

            return list;
        }

        /// <summary>
        /// Belirtilen koridordaki aktif kule slotunun yok edilip edilmediğini kontrol eder.
        /// </summary>
        public bool IsActiveSlotDestroyed(int laneIndex)
        {
            if (_destroyedActiveSlotIndices.Contains(laneIndex))
                return true;

            Transform slot = GetActiveSlot(laneIndex);
            if (slot != null && !slot.gameObject.activeInHierarchy)
                return true;

            return false;
        }

        /// <summary>
        /// Verilen slotun yok edilmiş aktif bir slot olup olmadığını kontrol eder.
        /// </summary>
        public bool IsSlotDestroyed(Transform slot)
        {
            if (slot == null) return false;
            if (!slot.gameObject.activeInHierarchy) return true;

            int lane = GetLaneOfSlot(slot);
            if (lane >= 0)
            {
                return IsActiveSlotDestroyed(lane);
            }

            return false;
        }

        /// <summary>
        /// Düşman yolunun sonuna geldiğinde kule yoksa, o koridordaki ActiveSlot objesini yok eder.
        /// Slot objesini veya EnemyRoad nesnesini Disable ETMEZ; sadece görsellerini gizler ve etkileşimi kapatır.
        /// Bu sayede HorizontalLayoutGroup diğer EnemyRoad'ların ve slotların boyutlarını ASLA büyütmez veya genişletmez.
        /// K02 / İ02: Koridor kayıplarını tekil sayar ve 6 koridorun tamamı kaybedildiğinde yenilgi tetikler.
        /// </summary>
        public void DestroyActiveSlot(int laneIndex)
        {
            if (activeSlots == null || activeSlots.Count == 0)
            {
                InitializeEnemyRoadsAndSlots();
            }

            int totalLanes = TotalLanesCount;
            if (laneIndex < 0 || laneIndex >= totalLanes)
                return;

            // K02 / İ02: Tekil sayım garantisi: Koridor zaten imha edilmişse tekrar işleme
            if (IsActiveSlotDestroyed(laneIndex))
                return;

            Transform slot = laneIndex < activeSlots.Count ? activeSlots[laneIndex] : null;
            _destroyedActiveSlotIndices.Add(laneIndex);

            if (slot != null)
            {
                // Slot içinde herhangi bir kule kalmışsa imha et
                Tower tower = slot.GetComponentInChildren<Tower>();
                if (tower != null)
                {
                    if (tower.HealthController != null)
                    {
                        tower.HealthController.TakeDamage(99999f);
                    }
                    else
                    {
                        SafeDestroy(tower.gameObject);
                    }
                }

                // Slot objesini kapatmak veya Image'ı disable etmek yerine şeffaf yap (Boyutlar ve Layout bozulmaz!)
                UnityEngine.UI.Image slotImage = slot.GetComponent<UnityEngine.UI.Image>();
                if (slotImage != null)
                {
                    slotImage.enabled = true;
                    slotImage.color = new Color(0f, 0f, 0f, 0f);
                }

                Collider2D slotCollider = slot.GetComponent<Collider2D>();
                if (slotCollider != null)
                {
                    slotCollider.enabled = false;
                }

                Debug.LogWarning($"[{nameof(GameManager)}] Koridor {laneIndex} aktif slotu ({slot.name}) düşman tarafından imha edildi! Kaybedilen koridor sayısı: {LostLaneCount}/{totalLanes}");
            }

            // Düşman yolu (EnemyRoad) asla yok edilmez ve gizlenmez; konumu, genişliği ve hizası kesinlikle korunur.
            if (enemyRoads != null && laneIndex >= 0 && laneIndex < enemyRoads.Count)
            {
                Transform road = enemyRoads[laneIndex];
                if (road != null)
                {
                    // Yol üzerindeki canlı düşmanları durdur / temizle ve canlı listeden çıkar
                    Enemy[] enemiesOnRoad = road.GetComponentsInChildren<Enemy>();
                    for (int i = 0; i < enemiesOnRoad.Length; i++)
                    {
                        if (enemiesOnRoad[i] != null)
                        {
                            enemiesOnRoad[i].gameObject.SetActive(false);
                            _livingEnemies.Remove(enemiesOnRoad[i]);
                        }
                    }

                    // Road görseli ve nesnesi kaybolmaz; konumu, genişliği ve hizası sabit kalır.
                    Debug.Log($"[{nameof(GameManager)}] Koridor {laneIndex} aktif slotu imha edildi. Düşman yolu ({road.name}) konumu, genişliği ve hizası sabit tutuldu.");
                }
            }

            AlignActiveSlotsWithRoads();
            OnActiveSlotDestroyed?.Invoke(laneIndex, slot);

            // K02 / İ02: En az bir koridor ayaktayken savaş sürer. Altı koridorun tamamı kaybedildiğinde yenilgi tetiklenir.
            if (_destroyedActiveSlotIndices.Count >= totalLanes)
            {
                TriggerDefeat(DefeatReason.AllLanesLost);
                return;
            }

            // Düşmanlar aktif slotu yok ettikten sonra disable olduğunda, dalgalar bitmişse ve kalan düşman yoksa yenilgi kontrolü yap
            CheckVictoryCondition();
        }

        /// <summary>
        /// K02 / İ02: Altı koridorun tamamı kaybedildiğinde veya süre dolduğunda bölüm yenilgi akışını tetikler.
        /// </summary>
        public void TriggerDefeat(DefeatReason reason = DefeatReason.AllLanesLost)
        {
            if (_isDefeated)
                return;

            _isDefeated = true;
            CurrentPhase = GamePhase.Defeat;
            StopPreparationCoroutine();
            StopCombatTimerCoroutine();
            StopAllSpawning();

            float elapsed = _combatDuration - _remainingCombatTime;
            Debug.LogWarning($"[{nameof(GameManager)}] BÖLÜM YENİLGİYLE BİTTİ! Sebep: {reason}. Koridorlar: {LostLaneCount}/{TotalLanesCount}, Öldürülen: {_killedEnemiesCount}/{TotalEnemiesCount}");

            // Çift Katmanlı Ekonomi: Yenilgide bölüm içi Savaş Altını (RunGold) sıfırlanır, kalıcı MetaGold/Gems korunur.
            if (CurrencyManager.Instance != null)
            {
                CurrencyManager.Instance.ResetRunGold();
            }

            DefeatPopupController dp = DefeatPopupUI;
            if (dp != null)
            {
                dp.gameObject.SetActive(true);
                dp.ShowDefeat(reason, LostLaneCount, TotalLanesCount, _killedEnemiesCount, TotalEnemiesCount, elapsed);
            }
            else
            {
                Debug.LogWarning($"[{nameof(GameManager)}] Sahnede DefeatPopupController bulunamadı!");
            }

            OnDefeat?.Invoke(LostLaneCount);
            OnDefeatWithReason?.Invoke(reason, LostLaneCount);
            OnPhaseChanged?.Invoke(CurrentPhase);
        }

        /// <summary>
        /// Sahnedeki canlı bir düşmanı takip listesine ekler ve ölüm eventine zafer kontrolü bağlar.
        /// </summary>
        public void RegisterLivingEnemy(Enemy enemy)
        {
            if (enemy == null) return;
            if (!_livingEnemies.Contains(enemy))
            {
                _livingEnemies.Add(enemy);
                if (enemy.HealthController != null)
                {
                    enemy.HealthController.OnDeath += () => HandleEnemyDeath(enemy);
                }
            }
        }

        private void HandleEnemyDeath(Enemy enemy)
        {
            if (enemy != null)
            {
                GameFactory?.RemoveEnemy(enemy);
            }

            if (enemy != null && _livingEnemies.Contains(enemy))
            {
                _livingEnemies.Remove(enemy);
                _killedEnemiesCount++;

                if (WaveProgressUIController.Instance != null)
                {
                    WaveProgressUIController.Instance.UpdateEnemyKilled(_killedEnemiesCount, TotalEnemiesCount);
                }
            }

            CheckVictoryCondition();
        }

        /// <summary>
        /// Tüm düşmanlar spawn edilmiş ve hayatta kalan düşman kalmamışsa zafer veya yenilgi durumunu tetikler.
        /// Kural 2: Düşmanlar aktif slotu yok ettikten sonra disable olduğundan, düşman dalgaları tamamen bittikten
        /// sonra hedef düşman sayısına erişilemediğinde seviye doğrudan failed olur.
        /// </summary>
        public void CheckVictoryCondition()
        {
            if (CurrentPhase != GamePhase.Combat || _isDefeated)
                return;

            // Sahnede inaktif olan, ölmüş veya null olan düşman referanslarını temizle
            _livingEnemies.RemoveAll(e => e == null || !e.gameObject.activeInHierarchy || (e.HealthController != null && e.HealthController.IsDead));

            int targetCount = TotalEnemiesCount;

            // Düşman dalgaları tamamen bitmiş ve sahnede canlı düşman kalmamışsa
            if (_currentEnemyIndex >= targetCount && _livingEnemies.Count == 0)
            {
                if (_killedEnemiesCount >= targetCount)
                {
                    TriggerVictory();
                }
                else
                {
                    Debug.LogWarning($"[{nameof(GameManager)}] Düşman dalgaları bitti ancak hedef düşman sayısına ulaşılamadı! (Öldürülen: {_killedEnemiesCount}/{targetCount}). Seviye failed ediliyor.");
                    TriggerDefeat(DefeatReason.EnemyTargetNotReached);
                }
            }
        }

        /// <summary>
        /// Bölüm başarıyla temizlendiğinde tetiklenir: Başarı oranını hesaplar, ödülleri verir ve zafer popup'ını açar.
        /// </summary>
        public void TriggerVictory()
        {
            if (CurrentPhase == GamePhase.Victory || CurrentPhase == GamePhase.Defeat)
                return;

            CurrentPhase = GamePhase.Victory;
            StopPreparationCoroutine();
            StopCombatTimerCoroutine();
            StopAllSpawning();

            Debug.Log($"[{nameof(GameManager)}] BÖLÜM ZAFERİ! Seviye {currentLevelNumber} temizlendi.");

            LevelPerformanceResult result = LevelPerformanceResult.Calculate(
                currentLevelNumber,
                TotalLanesCount,
                LostLaneCount,
                _combatDuration,
                _remainingCombatTime,
                _killedEnemiesCount,
                TotalEnemiesCount,
                EconomySettings
            );

            if (CurrencyManager.Instance != null)
            {
                int convertedBonus = CurrencyManager.Instance.ConvertRunGoldToMetaOnVictory(false);
                result.ConvertedRunGoldMetaBonus = convertedBonus;
                CurrencyManager.Instance.AddMetaGold(result.TotalGoldReward, false);
                if (result.TotalGemReward > 0)
                {
                    CurrencyManager.Instance.AddGems(result.TotalGemReward, false);
                }
            }

            // İ06: Bölüm zaferini (yıldız, HighestUnlockedLevel) ve güncel bakiyeyi PlayerData'ya kaydet
            if (SaveSystem.SaveManager.Instance != null)
            {
                SaveSystem.SaveManager.Instance.RecordLevelVictory(currentLevelNumber, result.Stars, autoSave: false);
                if (SaveSystem.SaveManager.Instance.CurrentPlayerData != null)
                {
                    CaptureBoardToPlayerData(SaveSystem.SaveManager.Instance.CurrentPlayerData);
                }
                if (SaveSystem.SaveManager.Instance.IsLoaded)
                {
                    _ = SaveSystem.SaveManager.Instance.SaveGameAsync();
                }
            }

            if (RewardVFXManager.Instance != null)
            {
                RewardVFXManager.Instance.ShowTopBarRewardPopup(result.TotalGoldReward + result.ConvertedRunGoldMetaBonus, result.TotalGemReward);
            }

            VictoryPopupController vp = VictoryPopupUI;
            if (vp != null)
            {
                vp.gameObject.SetActive(true);
                vp.ShowVictory(result);
            }
            else
            {
                Debug.LogError($"[{nameof(GameManager)}] Sahnede VictoryPopupController bulunamadı!");
            }

            OnVictory?.Invoke(currentLevelNumber);
            OnLevelPerformanceCalculated?.Invoke(result);
            OnPhaseChanged?.Invoke(CurrentPhase);
        }

        public void RestartCurrentLevel()
        {
            Debug.Log($"[{nameof(GameManager)}] Seviye {currentLevelNumber} yeniden başlatılıyor...");
            _isDefeated = false;
            _livingEnemies.Clear();
            _killedEnemiesCount = 0;
            _purchasesInCurrentLevel = 0;
            _tierPurchaseCountsInLevel.Clear();
            CurrentWaveNumber = 1;
            ResetActiveSlotsAndRoads();
            ResetSequentialSpawnIndices();
            StopCombatTimerCoroutine();
            ClearAllEnemiesInScene();
            ClearAllTowersInScene();

            if (defeatPopup != null) defeatPopup.HideDefeat();
            if (victoryPopup != null) victoryPopup.HideVictory();

            if (SetLevelByNumber(currentLevelNumber))
            {
                SpawnFromGameplayData();
            }
        }

        public void ProceedToNextLevelImmediate()
        {
            int nextLevel = currentLevelNumber + 1;
            Debug.Log($"[{nameof(GameManager)}] Sonraki seviyeye geçiliyor: Seviye {nextLevel}");

            _isDefeated = false;
            _livingEnemies.Clear();
            _killedEnemiesCount = 0;
            _purchasesInCurrentLevel = 0;
            _tierPurchaseCountsInLevel.Clear();
            CurrentWaveNumber = 1;
            ResetActiveSlotsAndRoads();
            ResetSequentialSpawnIndices();
            StopCombatTimerCoroutine();
            ClearAllEnemiesInScene();
            ClearAllTowersInScene();

            if (defeatPopup != null) defeatPopup.HideDefeat();
            if (victoryPopup != null) victoryPopup.HideVictory();

            if (SetLevelByNumber(nextLevel))
            {
                SpawnFromGameplayData();
            }
            else
            {
                Debug.Log($"[{nameof(GameManager)}] Seviye {nextLevel} veritabanında bulunamadı, Seviye 1 döngüsü başlatılıyor.");
                SetLevelByNumber(1);
                SpawnFromGameplayData();
            }
        }

        public void ClearAllEnemiesInScene()
        {
            Enemy[] enemies = FindObjectsByType<Enemy>(FindObjectsInactive.Include);
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i] != null)
                {
                    SafeDestroy(enemies[i].gameObject);
                }
            }
        }

        /// <summary>
        /// Seviye geçişinde veya yeniden başlatmada sahnedeki tüm kuleleri temizler (altın bakiyesi korunur).
        /// </summary>
        public void ClearAllTowersInScene()
        {
            Tower.DeselectAll();

            Tower[] towers = FindObjectsByType<Tower>(FindObjectsInactive.Include);
            for (int i = 0; i < towers.Length; i++)
            {
                if (towers[i] != null)
                {
                    towers[i].transform.SetParent(null);
                    SafeDestroy(towers[i].gameObject);
                }
            }

            if (GameFactory != null)
            {
                GameFactory.ClearTowers(destroyGameObjects: false);
            }

            NotifyBoardSlotsChanged();
        }

        public void NotifyBoardSlotsChanged()
        {
            OnBoardSlotsChanged?.Invoke();
        }

        public void NotifyTowerUpgraded(Tower tower)
        {
            if (tower != null)
            {
                OnTowerUpgradedGlobal?.Invoke(tower);
            }

            if ((TotalWavesCount > 0 && CurrentWaveNumber >= TotalWavesCount) || _remainingCombatTime <= 15f)
            {
                EnsureAffordableOfferIfNeeded();
            }
        }

        /// <summary>
        /// Sahnedeki tüm geçerli slotları (MergeGrid ve ActiveSlots dahil, yok edilenler hariç) döner.
        /// </summary>
        public List<Transform> GetAllAvailableSlots()
        {
            List<Transform> list = new List<Transform>();
            if (gridSlots != null)
            {
                for (int i = 0; i < gridSlots.Length; i++)
                {
                    if (gridSlots[i] != null && !list.Contains(gridSlots[i]))
                        list.Add(gridSlots[i]);
                }
            }

            if (activeSlots == null || activeSlots.Count == 0)
            {
                InitializeEnemyRoadsAndSlots();
            }

            if (activeSlots != null)
            {
                for (int i = 0; i < activeSlots.Count; i++)
                {
                    Transform t = activeSlots[i];
                    if (t != null && t.gameObject.activeInHierarchy && !IsActiveSlotDestroyed(i) && !list.Contains(t))
                    {
                        list.Add(t);
                    }
                }
            }

            return list;
        }

#if UNITY_EDITOR
        private void Reset()
        {
            InitializeGridSlots();
        }

        private void OnValidate()
        {
            if (gridSlots == null || gridSlots.Length == 0)
            {
                InitializeGridSlots();
            }
        }
#endif

        /// <summary>
        /// Grid slotlarını sırasıyla kontrol eder ve içinde kule olmayan ilk boş slot objesini döner.
        /// </summary>
        public Transform GetEmptyGridSlot()
        {
            if (gridSlots == null || gridSlots.Length == 0)
            {
                InitializeGridSlots();
            }

            if (gridSlots != null)
            {
                for (int i = 0; i < gridSlots.Length; i++)
                {
                    Transform slot = gridSlots[i];
                    if (slot != null && IsSlotEmpty(slot))
                    {
                        return slot;
                    }
                }
            }

            Debug.LogWarning($"[{nameof(GameManager)}] MergeGrid üzerinde boş slot bulunamadı!");
            return null;
        }

        /// <summary>
        /// Verilen slotun kule yerleşimi için boş olup olmadığını ortak kurala göre kontrol eder (B13).
        /// </summary>
        public bool IsSlotEmpty(Transform slot)
        {
            if (slot == null) return false;
            if (IsSlotDestroyed(slot)) return false;

            return global::Game.GameFactory.IsSlotEmptyShared(slot);
        }

        /// <summary>
        /// Boş olan ilk slotu bulur ve o slot içine yeni bir kule yerleştirir.
        /// </summary>
        public Tower CreateTowerOnEmptySlot(TowerDataSO towerDataSO = null)
        {
            Transform emptySlot = GetEmptyGridSlot();
            if (emptySlot == null)
            {
                Debug.LogWarning($"[{nameof(GameManager)}] Boş bir grid alanı bulunamadı! Kule üretilemiyor.");
                return null;
            }

            TowerDataSO dataSO = towerDataSO;
            if (dataSO == null && gameplayData != null)
            {
                dataSO = gameplayData.DefaultTowerDataSO;
            }
            if (dataSO == null)
            {
                dataSO = Resources.Load<TowerDataSO>("ScriptableObjects/Towers/TowerData_01");
            }

            GameObject prefab = ResolveTowerPrefabForSO(dataSO);
            if (prefab == null)
            {
                Debug.LogWarning($"[{nameof(GameManager)}] Kule prefabı bulunamadı!");
                return null;
            }

            Tower newTower = GameFactory.CreateTower(prefab, dataSO, emptySlot);
            if (newTower != null)
            {
                if (newTower.MovementController != null)
                {
                    newTower.MovementController.SetCurrentSlot(emptySlot, animate: false, snapImmediate: true);
                }
                OnTowerSpawned?.Invoke(newTower);
                NotifyBoardSlotsChanged();
            }
            return newTower;
        }

        /// <summary>
        /// Sahnede veya belirtilen pozisyonda yeni bir düşman oluşturur (Kuledeki CreateTowerOnEmptySlot mantığıyla).
        /// </summary>
        public Enemy CreateEnemy(EnemyDataSO enemyDataSO = null, Vector3 spawnPosition = default, Transform parent = null)
        {
            if (parent != null)
            {
                EnemyDataSO customDataSO = enemyDataSO != null ? enemyDataSO : (gameplayData != null ? gameplayData.DefaultEnemyDataSO : null);
                if (customDataSO == null) customDataSO = Resources.Load<EnemyDataSO>("ScriptableObjects/Enemies/EnemyData_01");
                GameObject customPrefab = GetEnemyPrefab();
                if (customPrefab == null) return null;
                Vector3 pos = spawnPosition != default ? spawnPosition : Vector3.zero;
                Enemy enemy = GameFactory.CreateEnemy(customPrefab, customDataSO, pos, Quaternion.identity, parent);
                if (enemy != null)
                {
                    RegisterLivingEnemy(enemy);
                    OnEnemySpawned?.Invoke(enemy);
                }
                return enemy;
            }

            if (enemyRoads == null || enemyRoads.Count == 0)
            {
                InitializeEnemyRoadsAndSlots();
            }

            int lane = _nextSpawnLaneCycle;
            if (enemyRoads != null && enemyRoads.Count > 0)
            {
                _nextSpawnLaneCycle = (_nextSpawnLaneCycle + 1) % enemyRoads.Count;
            }

            return CreateEnemyAtLane(lane, enemyDataSO);
        }

        /// <summary>
        /// Belirtilen yolda (veya koridorda) düşman oluşturur.
        /// </summary>
        public Enemy CreateEnemyAtRoad(Transform road, int laneIndex = 0, EnemyDataSO enemyDataSO = null)
        {
            if (road != null && enemyRoads != null && enemyRoads.Contains(road))
            {
                int roadLane = enemyRoads.IndexOf(road);
                return CreateEnemyAtLane(roadLane, enemyDataSO);
            }
            return CreateEnemyAtLane(laneIndex, enemyDataSO);
        }

        /// <summary>
        /// Belirtilen koridor yolunda (EnemyRoads_0 .. EnemyRoads_5) yukarıdan aşağıya doğru düşman oluşturur.
        /// Düşman direkt olarak o koridor yolunun bir alt objesi (child) olarak yerleştirilir.
        /// </summary>
        public Enemy CreateEnemyAtLane(int laneIndex = 0, EnemyDataSO enemyDataSO = null)
        {
            if (enemyRoads == null || enemyRoads.Count == 0)
            {
                InitializeEnemyRoadsAndSlots();
            }

            int validLane = 0;
            Transform roadParent = null;
            if (enemyRoads != null && enemyRoads.Count > 0)
            {
                validLane = Mathf.Abs(laneIndex) % enemyRoads.Count;

                // Eğer hedeflenen koridor imha edilmişse, aktif olan ilk koridoru seç
                if (IsActiveSlotDestroyed(validLane))
                {
                    bool foundActive = false;
                    for (int i = 0; i < enemyRoads.Count; i++)
                    {
                        int candidate = (validLane + i) % enemyRoads.Count;
                        if (!IsActiveSlotDestroyed(candidate))
                        {
                            validLane = candidate;
                            foundActive = true;
                            break;
                        }
                    }

                    if (!foundActive)
                    {
                        Debug.LogWarning($"[{nameof(GameManager)}] Tüm koridorlar ve aktif slotlar yok edildiği için düşman üretilemiyor.");
                        return null;
                    }
                }

                roadParent = enemyRoads[validLane];
            }
            else
            {
                roadParent = GetEnemyParent();
            }

            if (roadParent == null || !roadParent.gameObject.activeInHierarchy)
            {
                return null;
            }

            EnemyDataSO dataSO = enemyDataSO != null ? enemyDataSO : (gameplayData != null ? gameplayData.DefaultEnemyDataSO : null);
            if (dataSO == null)
            {
                dataSO = Resources.Load<EnemyDataSO>("ScriptableObjects/Enemies/EnemyData_01");
            }

            GameObject prefab = GetEnemyPrefab();
            if (prefab == null)
            {
                Debug.LogWarning($"[{nameof(GameManager)}] Düşman prefabı bulunamadı!");
                return null;
            }

            Vector3 spawnPos = Vector3.zero;
            if (roadParent is RectTransform roadRect && roadRect.rect.height > 50f)
            {
                spawnPos = new Vector3(0f, roadRect.rect.yMax, 0f);
            }
            else
            {
                spawnPos = new Vector3(0f, 450f, 0f);
            }

            Enemy newEnemy = GameFactory.CreateEnemy(prefab, dataSO, spawnPos, Quaternion.identity, roadParent);
            if (newEnemy != null)
            {
                newEnemy.LaneIndex = validLane;
                newEnemy.RoadTransform = roadParent;
                newEnemy.Initialize(dataSO != null ? dataSO.GetClonedData() : newEnemy.Data, validLane, roadParent);

                if (newEnemy.transform is RectTransform enemyRect)
                {
                    enemyRect.anchoredPosition = spawnPos;
                    enemyRect.localPosition = new Vector3(spawnPos.x, spawnPos.y, 0f);
                    enemyRect.localScale = Vector3.one;
                }

                RegisterLivingEnemy(newEnemy);
                OnEnemySpawned?.Invoke(newEnemy);
                Debug.Log($"[{nameof(GameManager)}] Düşman koridor {validLane} ({roadParent.name}) alt objesi olarak oluşturuldu: {newEnemy.name} -> Spawn: {spawnPos}");
            }
            return newEnemy;
        }

        /// <summary>
        /// Düşmanlar için varsayılan spawn pozisyonunu belirler.
        /// </summary>
        public Vector3 GetDefaultEnemySpawnPosition()
        {
            return GetLaneSpawnPosition(0);
        }

        /// <summary>
        /// Belirtilen lane (0-5) için koridor yolunun en üst sınırındaki spawn pozisyonunu döner.
        /// </summary>
        public Vector3 GetLaneSpawnPosition(int laneIndex)
        {
            Transform road = GetEnemyRoad(laneIndex);
            if (road is RectTransform roadRect)
            {
                return new Vector3(0f, roadRect.rect.yMax, 0f);
            }

            Transform slot = GetActiveSlot(laneIndex);
            if (slot is RectTransform slotRect)
            {
                return new Vector3(slotRect.anchoredPosition.x, 450f, 0f);
            }

            float[] laneX = new float[] { -375f, -225f, -75f, 75f, 225f, 375f };
            float x = laneX[Mathf.Clamp(laneIndex, 0, laneX.Length - 1)];
            return new Vector3(x, 450f, 0f);
        }

        /// <summary>
        /// Düşmanların ekleneceği Canvas ebeveyn konteynerini bulur.
        /// </summary>
        public Transform GetEnemyParent()
        {
            GameObject gameplayScreen = GameObject.Find("Gameplay");
            if (gameplayScreen != null)
            {
                Transform container = gameplayScreen.transform.Find("EnemyContainer");
                if (container == null)
                {
                    GameObject newContainer = new GameObject("EnemyContainer", typeof(RectTransform));
                    newContainer.transform.SetParent(gameplayScreen.transform, false);
                    RectTransform rect = newContainer.GetComponent<RectTransform>();
                    rect.anchorMin = Vector2.zero;
                    rect.anchorMax = Vector2.one;
                    rect.sizeDelta = Vector2.zero;
                    newContainer.transform.SetSiblingIndex(Mathf.Max(0, gameplayScreen.transform.childCount - 2));
                    container = newContainer.transform;
                }
                return container;
            }

            if (mergeGridTransform != null && mergeGridTransform.parent != null)
            {
                return mergeGridTransform.parent;
            }

            Canvas canvas = FindAnyObjectByType<Canvas>();
            return canvas != null ? canvas.transform : null;
        }
        #endregion

        #region Prefab Resolution Helpers
        /// <summary>
        /// Öncelik sırasına göre kule prefabını döner: SpawnData -> GameplayData Default -> GameManager Fallback
        /// </summary>
        public GameObject GetTowerPrefab(TowerSpawnData spawnData = null)
        {
            if (spawnData != null && spawnData.Prefab != null)
                return spawnData.Prefab;
            if (gameplayData != null && gameplayData.DefaultTowerPrefab != null)
                return gameplayData.DefaultTowerPrefab;
            return towerPrefab;
        }

        /// <summary>
        /// Öncelik sırasına göre düşman prefabını döner: SpawnData -> GameplayData Default -> GameManager Fallback -> Resources Fallback
        /// </summary>
        public GameObject GetEnemyPrefab(EnemySpawnData spawnData = null)
        {
            if (spawnData != null && spawnData.Prefab != null)
                return spawnData.Prefab;
            if (gameplayData != null && gameplayData.DefaultEnemyPrefab != null)
                return gameplayData.DefaultEnemyPrefab;
            if (enemyPrefab != null)
                return enemyPrefab;

            // SO ismine veya fallback'e göre Resources'tan Monster prefab'ı yükle
            string prefabName = "Monster01_Prefab";
            if (spawnData != null && spawnData.DataSO != null)
            {
                System.Text.RegularExpressions.Match match = System.Text.RegularExpressions.Regex.Match(spawnData.DataSO.name, @"EnemyData_(\d+)");
                if (match.Success)
                {
                    prefabName = $"Monster{match.Groups[1].Value}_Prefab";
                }
            }

            GameObject loaded = Resources.Load<GameObject>($"Prefabs/Monsters/{prefabName}");
            if (loaded == null)
            {
                loaded = Resources.Load<GameObject>("Prefabs/Monsters/Monster01_Prefab");
            }

            if (loaded != null && enemyPrefab == null)
            {
                enemyPrefab = loaded;
            }

            return loaded;
        }
        #endregion

        #region Sequential Spawning Controls & Reset
        /// <summary>
        /// Sıralı üretim indekslerini sıfırlar.
        /// </summary>
        public void ResetSequentialSpawnIndices()
        {
            _currentTowerIndex = 0;
            _currentEnemyIndex = 0;
        }

        /// <summary>
        /// Kulelerin sıralı coroutine üretimini durdurur.
        /// </summary>
        public void StopSequentialTowerSpawn()
        {
            if (_towerSpawnCoroutine != null)
            {
                StopCoroutine(_towerSpawnCoroutine);
                _towerSpawnCoroutine = null;
            }
        }

        /// <summary>
        /// Düşmanların sıralı coroutine üretimini durdurur.
        /// </summary>
        public void StopSequentialEnemySpawn()
        {
            if (_enemySpawnCoroutine != null)
            {
                StopCoroutine(_enemySpawnCoroutine);
                _enemySpawnCoroutine = null;
            }
        }

        /// <summary>
        /// Çalışan tüm üretim Coroutine'lerini durdurur.
        /// </summary>
        public void StopAllSpawning()
        {
            StopSequentialTowerSpawn();
            StopSequentialEnemySpawn();
            StopCombatTimerCoroutine();
        }
        #endregion

        #region GameplayData Auto-Spawn Entry Point & Phase Management
        /// <summary>
        /// K01 / İ01: GameplayData içerisindeki kuleleri hazırlık evresinde üretir ve ardından savaşı başlatır.
        /// </summary>
        public void SpawnFromGameplayData()
        {
            if (gameplayData == null)
            {
                Debug.LogWarning($"[{nameof(GameManager)}] SpawnFromGameplayData çağrıldı ancak gameplayData null!");
                return;
            }

            Debug.Log($"[{nameof(GameManager)}] Gameplay başlatılıyor: {gameplayData.GameplayId}");

            _purchasesInCurrentLevel = 0;
            _tierPurchaseCountsInLevel.Clear();
            CurrentWaveNumber = 1;
            TotalWavesCount = gameplayData.WaveCount > 0 ? gameplayData.WaveCount : Mathf.Clamp(Mathf.CeilToInt(TotalEnemiesCount / 4f), 2, 8);

            if (CurrencyManager.Instance != null)
            {
                int? levelRunGoldOverride = gameplayData.StartingRunGold > 0 ? gameplayData.StartingRunGold : (int?)null;
                CurrencyManager.Instance.StartLevelRunGold(levelRunGoldOverride);
            }

            // UI panellerini seviye verileriyle (süre ve düşman hedefi) anında eşitle
            _combatDuration = gameplayData.TimeLimit;
            _remainingCombatTime = _combatDuration;
            if (LevelTimerController.Instance != null)
            {
                LevelTimerController.Instance.InitializeTimer(_combatDuration);
            }
            if (WaveProgressUIController.Instance != null)
            {
                WaveProgressUIController.Instance.InitializeWave(currentLevelNumber, TotalEnemiesCount, currentLevelNumber % 5 == 0);
            }

            RollNextBuyOffer(allowSameAsCurrent: true);
            OnWaveChanged?.Invoke(CurrentWaveNumber, TotalWavesCount, currentLevelNumber % 5 == 0 && TotalWavesCount == 1);

            StartPreparationPhase();
        }

        /// <summary>
        /// K01 / İ01: Savaş öncesi hazırlık evresini başlatır.
        /// Kuleleri hazırlık ızgarasında oluşturur, düşman üretimini henüz başlatmaz.
        /// </summary>
        public void StartPreparationPhase()
        {
            StopPreparationCoroutine();
            StopAllSpawning();

            CurrentPhase = GamePhase.Preparation;
            RemainingPreparationTime = preparationDuration;

            Debug.Log($"[{nameof(GameManager)}] Hazırlık Evresi Başladı ({preparationDuration} saniye). Kuleler üretiliyor, düşmanlar bekletiliyor.");

            // 1. Kuleleri hazırlığın başında oluştur (TowerCount > 0 ise)
            if (gameplayData != null && gameplayData.TowerCount > 0)
            {
                CreateAllTowersSequentially();
            }
            else if (towerPrefab != null && (gridSlots != null && gridSlots.Length > 0))
            {
                CreateTowerOnEmptySlot();
            }
            else
            {
                Debug.Log($"[{nameof(GameManager)}] TowerCount 0 olduğu için kule oluşturulmadı.");
            }

            OnPreparationStarted?.Invoke();
            OnPhaseChanged?.Invoke(CurrentPhase);

            if (autoStartCombatAfterPreparation && preparationDuration > 0f)
            {
                _preparationCoroutine = StartCoroutine(PreparationCountdownCoroutine());
            }
            else if (preparationDuration <= 0f)
            {
                StartCombatPhase();
            }
        }

        private IEnumerator PreparationCountdownCoroutine()
        {
            while (RemainingPreparationTime > 0f)
            {
                OnPreparationTimerTick?.Invoke(RemainingPreparationTime);
                yield return new WaitForSeconds(0.1f);
                RemainingPreparationTime = Mathf.Max(0f, RemainingPreparationTime - 0.1f);
            }

            RemainingPreparationTime = 0f;
            OnPreparationTimerTick?.Invoke(0f);
            _preparationCoroutine = null;

            Debug.Log($"[{nameof(GameManager)}] Hazırlık evresi süresi doldu! Savaş evresine geçiliyor.");
            StartCombatPhase();
        }

        /// <summary>
        /// Devam eden hazırlık geri sayımını durdurur.
        /// </summary>
        public void StopPreparationCoroutine()
        {
            if (_preparationCoroutine != null)
            {
                StopCoroutine(_preparationCoroutine);
                _preparationCoroutine = null;
            }
        }

        /// <summary>
        /// K01: Hazırlık evresindeyken oyuncunun "Başlat / Hazır" düğmesiyle savaşı anında başlatmasını sağlar.
        /// </summary>
        public void BeginCombatNow()
        {
            if (CurrentPhase == GamePhase.Preparation)
            {
                RemainingPreparationTime = 0f;
                StartCombatPhase();
            }
        }

        /// <summary>
        /// K01 / İ01: Savaş evresini başlatır ve düşmanların sıralı üretimini tetikler.
        /// Savaş sırasında kule taşıma ve birleştirme tam olarak desteklenir.
        /// </summary>
        public void StartCombatPhase()
        {
            if (CurrentPhase == GamePhase.Combat)
                return;

            StopPreparationCoroutine();
            CurrentPhase = GamePhase.Combat;

            // Zaman Sayacı ve Düşman İlerleme Takibi Başlat
            _combatDuration = gameplayData != null ? gameplayData.TimeLimit : 60f;
            _remainingCombatTime = _combatDuration;
            _killedEnemiesCount = 0;
            _lowTimeOfferChecked = false;

            if (LevelTimerController.Instance != null)
            {
                LevelTimerController.Instance.InitializeTimer(_combatDuration);
            }

            if (WaveProgressUIController.Instance != null)
            {
                WaveProgressUIController.Instance.InitializeWave(currentLevelNumber, TotalEnemiesCount, currentLevelNumber % 5 == 0);
            }

            StopCombatTimerCoroutine();
            _combatTimerCoroutine = StartCoroutine(CombatTimerCoroutine());

            Debug.Log($"[{nameof(GameManager)}] Savaş Evresi Başladı! Süre: {_combatDuration}s, Düşman Hedefi: {TotalEnemiesCount}");

            OnCombatStarted?.Invoke();
            OnPhaseChanged?.Invoke(CurrentPhase);

            // 2. Düşmanları dalga gecikmeleriyle sıralı olarak başlat (EnemyCount > 0 ise)
            if (gameplayData != null && gameplayData.EnemyCount > 0)
            {
                StartSequentialEnemySpawn(useConfiguredDelays: true);
            }
            else if (enemyPrefab != null)
            {
                CreateEnemy();
            }
            else
            {
                Debug.Log($"[{nameof(GameManager)}] EnemyCount 0 olduğu için düşman oluşturulmadı.");
            }
        }

        private IEnumerator CombatTimerCoroutine()
        {
            while (CurrentPhase == GamePhase.Combat && _remainingCombatTime > 0f)
            {
                yield return null;
                if (CurrentPhase != GamePhase.Combat) break;

                // Mikro-öğretici aktifken savaş geri sayımını dondur (oyuncu rahatça adımları tamamlasın)
                if (UI.MicroTutorialController.IsTutorialBlockingCombat)
                {
                    continue;
                }

                _remainingCombatTime = Mathf.Max(0f, _remainingCombatTime - Time.deltaTime);

                if (LevelTimerController.Instance != null)
                {
                    LevelTimerController.Instance.UpdateRemainingTime(_remainingCombatTime);
                }

                if (!_lowTimeOfferChecked && _remainingCombatTime <= 15f)
                {
                    _lowTimeOfferChecked = true;
                    EnsureAffordableOfferIfNeeded();
                }

                if (_remainingCombatTime <= 0f)
                {
                    Debug.LogWarning($"[{nameof(GameManager)}] Savaş süresi doldu! (Zaman Aşımı Yenilgi)");
                    TriggerDefeat(DefeatReason.TimeOut);
                    yield break;
                }
            }
            _combatTimerCoroutine = null;
        }

        public void StopCombatTimerCoroutine()
        {
            if (_combatTimerCoroutine != null)
            {
                StopCoroutine(_combatTimerCoroutine);
                _combatTimerCoroutine = null;
            }
        }
        #endregion

        #region Tower Sequential Spawning Methods
        /// <summary>
        /// GameplayData içerisindeki sıradaki TowerDataSO'yu kullanarak sıradaki kuleyi üretir.
        /// Her çağrıldığında bir sonraki kuleye geçer.
        /// </summary>
        public Tower CreateNextTower()
        {
            if (gameplayData == null || gameplayData.Towers == null || gameplayData.Towers.Count == 0)
            {
                Debug.LogWarning($"[{nameof(GameManager)}] GameplayData veya kule listesi bulunamadı!");
                return null;
            }

            int targetCount = gameplayData.TowerCount;
            if (_currentTowerIndex >= targetCount)
            {
                Debug.LogWarning($"[{nameof(GameManager)}] Tüm kuleler oluşturuldu ({_currentTowerIndex}/{targetCount}). Sıradaki kule yok!");
                return null;
            }

            Tower tower = CreateTowerAtIndex(_currentTowerIndex);
            if (tower != null)
            {
                _currentTowerIndex++;
                OnTowerSpawnProgress?.Invoke(_currentTowerIndex, targetCount);

                if (_currentTowerIndex >= targetCount)
                {
                    OnAllTowersSpawned?.Invoke();
                }
            }
            return tower;
        }

        /// <summary>
        /// GameplayData içerisindeki belirtilen indeksteki TowerDataSO ve slot/pozisyon verilerini kullanarak kule üretir.
        /// </summary>
        public Tower CreateTowerAtIndex(int index)
        {
            if (gameplayData == null || gameplayData.Towers == null)
            {
                Debug.LogWarning($"[{nameof(GameManager)}] GameplayData veya Towers listesi null!");
                return null;
            }

            int targetCount = gameplayData.TowerCount;
            if (index < 0 || index >= targetCount)
            {
                Debug.LogWarning($"[{nameof(GameManager)}] Geçersiz kule indeksi: {index}. Seviye kule hedef sayısı: {targetCount}");
                return null;
            }

            TowerSpawnData spawnData = gameplayData.GetTowerSpawnData(index);
            if (spawnData == null)
            {
                Debug.LogWarning($"[{nameof(GameManager)}] İndeks {index} altındaki TowerSpawnData null!");
                return null;
            }

            TowerDataSO dataSO = spawnData.DataSO != null ? spawnData.DataSO : gameplayData.DefaultTowerDataSO;
            GameObject prefab = GetTowerPrefab(spawnData);

            if (prefab == null)
            {
                Debug.LogWarning($"[{nameof(GameManager)}] İndeks {index} kule üretimi için geçerli bir prefab bulunamadı!");
                return null;
            }

            Transform targetSlot = null;
            if (spawnData.GridSlotIndex >= 0 && gridSlots != null && spawnData.GridSlotIndex < gridSlots.Length)
            {
                Transform designatedSlot = gridSlots[spawnData.GridSlotIndex];
                if (IsSlotEmpty(designatedSlot))
                {
                    targetSlot = designatedSlot;
                }
            }

            if (targetSlot == null)
            {
                targetSlot = GetEmptyGridSlot();
            }

            if (targetSlot == null)
            {
                Debug.LogWarning($"[{nameof(GameManager)}] İndeks {index} kule üretimi için boş slot bulunamadı!");
                return null;
            }

            Tower tower = GameFactory.CreateTower(prefab, dataSO, targetSlot);
            if (tower != null)
            {
                OnTowerSpawned?.Invoke(tower);
                Debug.Log($"[{nameof(GameManager)}] Sıralı kule oluşturuldu [{index + 1}/{targetCount}]: {(dataSO != null ? dataSO.name : "İsimsiz SO")} -> Slot: {targetSlot.name}");
            }
            return tower;
        }

        /// <summary>
        /// GameplayData içerisindeki tüm kuleleri sırasıyla anında oluşturur.
        /// </summary>
        public List<Tower> CreateAllTowersSequentially()
        {
            if (gameplayData == null || gameplayData.Towers == null)
            {
                Debug.LogWarning($"[{nameof(GameManager)}] GameplayData veya Towers listesi null!");
                return new List<Tower>();
            }

            int targetCount = gameplayData.TowerCount;
            if (targetCount <= 0)
            {
                _currentTowerIndex = 0;
                return new List<Tower>();
            }

            List<Tower> createdTowers = new List<Tower>(targetCount);
            for (int i = 0; i < targetCount; i++)
            {
                Tower tower = CreateTowerAtIndex(i);
                if (tower != null)
                {
                    createdTowers.Add(tower);
                }
            }

            _currentTowerIndex = targetCount;
            OnAllTowersSpawned?.Invoke();
            return createdTowers;
        }

        /// <summary>
        /// Kuleleri aralarında belirtilen gecikmeyle (saniye) sıralı olarak oluşturacak Coroutine'i güvenli şekilde başlatır.
        /// </summary>
        public Coroutine StartSequentialTowerSpawn(float interval = 0.3f)
        {
            StopSequentialTowerSpawn();
            if (gameplayData != null && gameplayData.TowerCount <= 0)
            {
                return null;
            }
            _towerSpawnCoroutine = StartCoroutine(CreateTowersSequentiallyCoroutine(interval));
            return _towerSpawnCoroutine;
        }

        /// <summary>
        /// Kuleleri gecikmeli olarak sıralı oluşturan Coroutine.
        /// </summary>
        public IEnumerator CreateTowersSequentiallyCoroutine(float interval = 0.3f)
        {
            if (gameplayData == null || gameplayData.Towers == null || gameplayData.TowerCount <= 0)
            {
                _towerSpawnCoroutine = null;
                yield break;
            }

            int targetCount = gameplayData.TowerCount;
            for (int i = 0; i < targetCount; i++)
            {
                CreateTowerAtIndex(i);
                _currentTowerIndex = i + 1;
                OnTowerSpawnProgress?.Invoke(_currentTowerIndex, targetCount);

                if (i < targetCount - 1 && interval > 0f)
                {
                    yield return new WaitForSeconds(interval);
                }
            }

            _currentTowerIndex = targetCount;
            _towerSpawnCoroutine = null;
            OnAllTowersSpawned?.Invoke();
        }
        #endregion

        #region Enemy Sequential Spawning Methods
        /// <summary>
        /// GameplayData içerisindeki sıradaki EnemyDataSO'yu kullanarak sıradaki düşmanı üretir.
        /// Her çağrıldığında bir sonraki düşmana geçer.
        /// </summary>
        public Enemy CreateNextEnemy()
        {
            if (gameplayData == null || gameplayData.Enemies == null || gameplayData.Enemies.Count == 0)
            {
                Debug.LogWarning($"[{nameof(GameManager)}] GameplayData veya düşman listesi bulunamadı!");
                return null;
            }

            int targetCount = gameplayData.EnemyCount;
            if (_currentEnemyIndex >= targetCount)
            {
                Debug.LogWarning($"[{nameof(GameManager)}] Tüm düşmanlar oluşturuldu ({_currentEnemyIndex}/{targetCount}). Sıradaki düşman yok!");
                return null;
            }

            Enemy enemy = CreateEnemyAtIndex(_currentEnemyIndex);
            if (enemy != null)
            {
                _currentEnemyIndex++;
                OnEnemySpawnProgress?.Invoke(_currentEnemyIndex, targetCount);

                if (_currentEnemyIndex >= targetCount)
                {
                    OnAllEnemiesSpawned?.Invoke();
                }
            }
            return enemy;
        }

        /// <summary>
        /// GameplayData içerisindeki belirtilen indeksteki EnemyDataSO ve koridor yolunu kullanarak düşman üretir.
        /// </summary>
        public Enemy CreateEnemyAtIndex(int index)
        {
            if (gameplayData == null || gameplayData.Enemies == null)
            {
                Debug.LogWarning($"[{nameof(GameManager)}] GameplayData veya Enemies listesi null!");
                return null;
            }

            int targetCount = gameplayData.EnemyCount;
            if (index < 0 || index >= targetCount)
            {
                Debug.LogWarning($"[{nameof(GameManager)}] Geçersiz düşman indeksi: {index}. Seviye düşman hedef sayısı: {targetCount}");
                return null;
            }

            if (enemyRoads == null || enemyRoads.Count == 0)
            {
                InitializeEnemyRoadsAndSlots();
            }

            EnemySpawnData spawnData = gameplayData.GetEnemySpawnData(index);
            EnemyDataSO dataSO = spawnData != null && spawnData.DataSO != null ? spawnData.DataSO : (gameplayData.DefaultEnemyDataSO ?? Resources.Load<EnemyDataSO>("ScriptableObjects/Enemies/EnemyData_01"));

            int laneIndex = index;
            if (enemyRoads != null && enemyRoads.Count > 0)
            {
                laneIndex = index % enemyRoads.Count;
            }

            Enemy enemy = CreateEnemyAtLane(laneIndex, dataSO);
            if (enemy != null)
            {
                Debug.Log($"[{nameof(GameManager)}] Sıralı düşman oluşturuldu [{index + 1}/{targetCount}]: {(dataSO != null ? dataSO.name : "İsimsiz SO")} -> Koridor {laneIndex}");
            }
            return enemy;
        }

        /// <summary>
        /// GameplayData içerisindeki tüm düşmanları sırasıyla anında oluşturur.
        /// </summary>
        public List<Enemy> CreateAllEnemiesSequentially()
        {
            if (gameplayData == null || gameplayData.Enemies == null)
            {
                Debug.LogWarning($"[{nameof(GameManager)}] GameplayData veya Enemies listesi null!");
                return new List<Enemy>();
            }

            int targetCount = gameplayData.EnemyCount;
            if (targetCount <= 0)
            {
                _currentEnemyIndex = 0;
                return new List<Enemy>();
            }

            List<Enemy> createdEnemies = new List<Enemy>(targetCount);
            for (int i = 0; i < targetCount; i++)
            {
                Enemy enemy = CreateEnemyAtIndex(i);
                if (enemy != null)
                {
                    createdEnemies.Add(enemy);
                }
            }

            _currentEnemyIndex = targetCount;
            OnAllEnemiesSpawned?.Invoke();
            return createdEnemies;
        }

        /// <summary>
        /// Düşmanları sıralı olarak (EnemySpawnData içerisindeki SpawnDelay veya sabit aralık kullanarak) Coroutine ile güvenli üretir.
        /// </summary>
        public Coroutine StartSequentialEnemySpawn(bool useConfiguredDelays = true, float defaultInterval = 1f)
        {
            StopSequentialEnemySpawn();
            if (gameplayData != null && gameplayData.EnemyCount <= 0)
            {
                return null;
            }
            _enemySpawnCoroutine = StartCoroutine(CreateEnemiesSequentiallyCoroutine(useConfiguredDelays, defaultInterval));
            return _enemySpawnCoroutine;
        }

        /// <summary>
        /// Seviye süresi ve kaybetme koşulları yaşanmadığı sürece düşmanları periyodik dalgalar (Waves)
        /// halinde üreten ve savaş akışını canlı tutan Coroutine.
        /// </summary>
        public IEnumerator CreateEnemiesSequentiallyCoroutine(bool useConfiguredDelays = true, float defaultInterval = 1f)
        {
            if (gameplayData == null || gameplayData.EnemyCount <= 0)
            {
                _enemySpawnCoroutine = null;
                yield break;
            }

            // İlk frame'de Canvas ve UI Layout hesaplamalarının kesinleşmesini bekle
            yield return null;

            // Mikro-öğretici aktifken düşman üretimine başlama; oyuncu öğreticiyi bitirince veya Atla deyince başla
            while (UI.MicroTutorialController.IsTutorialBlockingCombat && CurrentPhase == GamePhase.Combat && !_isDefeated)
            {
                yield return null;
            }

            int targetTotalEnemies = gameplayData.EnemyCount;
            // Dalga sayısını ScriptableObject (GameplayData.WaveCount) üzerinden al
            TotalWavesCount = gameplayData.WaveCount > 0 ? gameplayData.WaveCount : Mathf.Clamp(Mathf.CeilToInt(targetTotalEnemies / 4f), 2, 8);
            CurrentWaveNumber = 1;
            int enemiesSpawnedSoFar = 0;

            while (enemiesSpawnedSoFar < targetTotalEnemies && CurrentPhase == GamePhase.Combat && _remainingCombatTime > 0f && !_isDefeated)
            {
                int activeWave = CurrentWaveNumber;
                int remainingToSpawn = targetTotalEnemies - enemiesSpawnedSoFar;
                int remainingWaves = Mathf.Max(1, TotalWavesCount - activeWave + 1);
                int waveSize = Mathf.Clamp(Mathf.CeilToInt((float)remainingToSpawn / remainingWaves), 2, 6);
                if (waveSize > remainingToSpawn) waveSize = remainingToSpawn;

                bool isFinalWave = (enemiesSpawnedSoFar + waveSize) >= targetTotalEnemies;
                bool isBossWave = isFinalWave && (currentLevelNumber % 5 == 0);

                if (WaveProgressUIController.Instance != null)
                {
                    WaveProgressUIController.Instance.SetWaveInfo(activeWave, TotalWavesCount, currentLevelNumber, isFinalWave);
                }

                OnWaveChanged?.Invoke(activeWave, TotalWavesCount, isBossWave);

                // Wave 1'de zaten SpawnFromGameplayData sırasında teklif seçildiyse tekrar değiştirme.
                // Sonraki dalgalarda yeni bir Tier açıldıysa veya son dalga/düşük bakiye nedeniyle mevcut teklif alınamıyorsa alınabilir bir kule sun.
                if (_currentBuyOffer == null)
                {
                    RollNextBuyOffer(allowSameAsCurrent: true);
                }
                else if (activeWave > 1)
                {
                    if (HasNewlyUnlockedTowerForWave(currentLevelNumber, activeWave))
                    {
                        RollNewlyUnlockedTowerForWave(currentLevelNumber, activeWave);
                    }
                    EnsureAffordableOfferIfNeeded();
                }

                Debug.Log($"[{nameof(GameManager)}] DALGA {activeWave}/{TotalWavesCount} BAŞLADI! (Düşman Adedi: {waveSize}, Kalan: {remainingToSpawn})");

                List<Enemy> currentWaveLivingEnemies = new List<Enemy>();

                for (int w = 0; w < waveSize && enemiesSpawnedSoFar < targetTotalEnemies; w++)
                {
                    if (CurrentPhase != GamePhase.Combat || _remainingCombatTime <= 0f || _isDefeated)
                    {
                        _enemySpawnCoroutine = null;
                        yield break;
                    }

                    Enemy spawnedEnemy = CreateEnemyAtIndex(enemiesSpawnedSoFar);
                    if (spawnedEnemy != null)
                    {
                        currentWaveLivingEnemies.Add(spawnedEnemy);
                    }

                    enemiesSpawnedSoFar++;
                    _currentEnemyIndex = enemiesSpawnedSoFar;
                    OnEnemySpawnProgress?.Invoke(_currentEnemyIndex, targetTotalEnemies);

                    float stagger = 0.85f;
                    yield return new WaitForSeconds(stagger);
                }

                if (enemiesSpawnedSoFar >= targetTotalEnemies)
                {
                    // Son dalgadaki düşmanların temizlenmesini bekle ve dalga ödülünü ver
                    while (CurrentPhase == GamePhase.Combat && _remainingCombatTime > 0f && !_isDefeated)
                    {
                        _livingEnemies.RemoveAll(e => e == null || !e.gameObject.activeInHierarchy || (e.HealthController != null && e.HealthController.IsDead));
                        if (_livingEnemies.Count == 0)
                        {
                            GrantWaveClearReward(activeWave, TotalWavesCount, isBossWave);
                            break;
                        }
                        yield return new WaitForSeconds(0.2f);
                    }
                    break;
                }

                // Dalgadan sonraki bekleme:
                // Dalgadaki tüm düşmanlar öldürülürse ödül verilir ve taktiksel nefes alma süresi (2.5s) sonrası yeni dalga başlar!
                // Öldürülmezse waveInterval (8s) dolduğunda yeni dalga baskı kurmak için gelir.
                float waitTimer = 0f;
                bool waveRewardGranted = false;
                while (waitTimer < waveInterval && CurrentPhase == GamePhase.Combat && _remainingCombatTime > 0f && !_isDefeated)
                {
                    bool anyAliveInWave = false;
                    for (int k = 0; k < currentWaveLivingEnemies.Count; k++)
                    {
                        var e = currentWaveLivingEnemies[k];
                        if (e != null && e.gameObject.activeInHierarchy && (e.HealthController == null || !e.HealthController.IsDead))
                        {
                            anyAliveInWave = true;
                            break;
                        }
                    }

                    if (!anyAliveInWave)
                    {
                        if (!waveRewardGranted)
                        {
                            waveRewardGranted = true;
                            GrantWaveClearReward(activeWave, TotalWavesCount, isBossWave);
                        }
                        yield return new WaitForSeconds(earlyClearGracePeriod);
                        break;
                    }

                    yield return new WaitForSeconds(0.2f);
                    waitTimer += 0.2f;
                }

                CurrentWaveNumber = Mathf.Min(TotalWavesCount, activeWave + 1);
            }

            _currentEnemyIndex = enemiesSpawnedSoFar;
            _enemySpawnCoroutine = null;
            OnAllEnemiesSpawned?.Invoke();

            // Tüm dalgalar üretildi. Sahnede kalan son canlı düşmanların tamamlanmasını bekle
            while (CurrentPhase == GamePhase.Combat && _remainingCombatTime > 0f && !_isDefeated)
            {
                _livingEnemies.RemoveAll(e => e == null || !e.gameObject.activeInHierarchy || (e.HealthController != null && e.HealthController.IsDead));
                if (_livingEnemies.Count == 0)
                {
                    break;
                }
                yield return new WaitForSeconds(0.2f);
            }

            CheckVictoryCondition();
        }
        #endregion

        #region Tower Merge System
        public const int MaxMergeTier = 10;

        public enum TowerMergeFailureReason
        {
            None,
            NullReference,
            SameTower,
            InactiveOrDead,
            MissingTowerData,
            TierMismatch,
            MaxTierReached,
            InvalidTargetSlot,
            DestroyedTargetSlot,
            MissingNextTierData,
            MissingNextTierPrefab,
            CreationFailed
        }

        /// <summary>
        /// Son merge denemesinin başarısızlık nedeni (Başarılıysa None).
        /// </summary>
        public TowerMergeFailureReason LastMergeFailureReason { get; private set; } = TowerMergeFailureReason.None;

        /// <summary>
        /// Testlerde eksik asset/prefab senaryolarını deterministik doğrulamak için isteğe bağlı çözümleyici.
        /// </summary>
        public Func<int, (TowerDataSO dataSO, GameObject prefab)> MergeAssetResolverOverride { get; set; }

        public struct MergePreviewInfo
        {
            public bool IsValid;
            public bool IsMaxTierBlocked;
            public TowerMergeFailureReason FailureReason;
            public int CurrentTier;
            public int NextTier;
            public int MergedUpgradeLevel;
            public float CurrentDamage;
            public float NextDamage;
            public float NextMaxHealth;
            public bool WillVacateActiveLane;
            public int VacatedLaneIndex;
            public Transform TargetSlot;
            public Transform SourceOriginSlot;
        }

        /// <summary>
        /// İki kulenin birleştirilebilir olup olmadığını merkezi kurallara göre doğrular (B05).
        /// Maksimum tier (Tier 10), tier eşitliği, canlılık, geçerli slot ve üst seviye asset varlığını kontrol eder.
        /// </summary>
        public bool CanMergeTowers(Tower source, Tower target, out TowerMergeFailureReason failureReason)
        {
            return TryValidateMerge(source, target, out _, out _, out _, out failureReason);
        }

        /// <summary>
        /// Sürükleme sırasında (NEW-FEATURE-003) Merge önizlemesini ve kaynak koridor boşalma riskini hesaplar.
        /// </summary>
        public bool TryGetMergePreview(Tower source, Tower target, Transform sourceOriginSlot, out MergePreviewInfo preview)
        {
            preview = default;
            if (source == null || target == null)
                return false;

            int srcTier = source.Data != null ? source.Data.Tier : 1;
            int originLane = GetLaneOfSlot(sourceOriginSlot);

            bool valid = TryValidateMerge(source, target, out Transform targetSlot, out TowerDataSO nextDataSO, out _, out TowerMergeFailureReason reason);
            preview.IsValid = valid;
            preview.FailureReason = reason;
            preview.IsMaxTierBlocked = reason == TowerMergeFailureReason.MaxTierReached;
            preview.CurrentTier = srcTier;
            preview.CurrentDamage = source.Data != null ? source.Data.Damage : 0f;
            preview.SourceOriginSlot = sourceOriginSlot;
            preview.TargetSlot = targetSlot;

            if (valid && nextDataSO != null && nextDataSO.Data != null)
            {
                int srcUpg = source.UpgradeController != null ? source.UpgradeController.CurrentUpgradeLevel : 1;
                int tgtUpg = target.UpgradeController != null ? target.UpgradeController.CurrentUpgradeLevel : 1;
                preview.NextTier = nextDataSO.Data.Tier;
                preview.MergedUpgradeLevel = EconomySettings != null
                    ? EconomySettings.CalculateMergedUpgradeLevel(srcUpg, tgtUpg)
                    : 1;
                preview.NextDamage = nextDataSO.Data.Damage;
                preview.NextMaxHealth = nextDataSO.Data.MaxHealth;
            }
            else
            {
                preview.NextTier = srcTier;
            }

            preview.VacatedLaneIndex = originLane;
            preview.WillVacateActiveLane = originLane >= 0 && sourceOriginSlot != targetSlot;
            return true;
        }

        /// <summary>
        /// Tahtada birleştirilebilir durumda olan ilk kule çiftini döner (Mikro-Öğretici Seviye 2 rehberi için).
        /// </summary>
        public bool TryFindMergeablePair(out Tower first, out Tower second)
        {
            first = null;
            second = null;
            if (GameFactory == null) return false;

            var allTowers = GameFactory.GetAllTowers(onlyActive: true);
            if (allTowers == null || allTowers.Count < 2) return false;

            for (int i = 0; i < allTowers.Count; i++)
            {
                Tower a = allTowers[i];
                if (a == null || !a.gameObject.activeInHierarchy) continue;

                for (int j = i + 1; j < allTowers.Count; j++)
                {
                    Tower b = allTowers[j];
                    if (b == null || !b.gameObject.activeInHierarchy) continue;

                    if (CanMergeTowers(a, b, out _))
                    {
                        first = a;
                        second = b;
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Hazırlık ızgarasındaki ilk kuleyi ve boş/görünür ilk aktif savaş slotunu döner (Mikro-Öğretici Seviye 1 için).
        /// </summary>
        public bool TryFindFirstGridTowerAndEmptyActiveSlot(out Tower gridTower, out Transform emptyActiveSlot)
        {
            gridTower = null;
            emptyActiveSlot = null;

            if (GameFactory != null)
            {
                var allTowers = GameFactory.GetAllTowers(onlyActive: true);
                for (int i = 0; i < allTowers.Count; i++)
                {
                    Tower t = allTowers[i];
                    if (t == null || !t.gameObject.activeInHierarchy) continue;

                    Transform slot = t.MovementController != null && t.MovementController.CurrentSlot != null
                        ? t.MovementController.CurrentSlot
                        : t.transform.parent;

                    if (slot != null && GetLaneOfSlot(slot) < 0)
                    {
                        gridTower = t;
                        break;
                    }
                }
            }

            var slots = ActiveSlots;
            if (slots != null)
            {
                for (int i = 0; i < slots.Count; i++)
                {
                    Transform s = slots[i];
                    if (s == null || !s.gameObject.activeInHierarchy || IsActiveSlotDestroyed(i)) continue;

                    var img = s.GetComponent<UnityEngine.UI.Image>();
                    if (img != null && (!img.enabled || img.color.a <= 0.05f)) continue;

                    if (IsSlotEmpty(s))
                    {
                        emptyActiveSlot = s;
                        break;
                    }
                }
            }

            return gridTower != null && emptyActiveSlot != null;
        }

        private bool TryValidateMerge(
            Tower source,
            Tower target,
            out Transform targetSlot,
            out TowerDataSO nextDataSO,
            out GameObject nextPrefab,
            out TowerMergeFailureReason failureReason)
        {
            targetSlot = null;
            nextDataSO = null;
            nextPrefab = null;
            failureReason = TowerMergeFailureReason.None;

            if (source == null || target == null)
            {
                failureReason = TowerMergeFailureReason.NullReference;
                return false;
            }

            if (source == target)
            {
                failureReason = TowerMergeFailureReason.SameTower;
                return false;
            }

            targetSlot = target.MovementController != null && target.MovementController.CurrentSlot != null
                ? target.MovementController.CurrentSlot
                : target.transform.parent;

            if (targetSlot == null)
            {
                failureReason = TowerMergeFailureReason.InvalidTargetSlot;
                return false;
            }

            if (IsSlotDestroyed(targetSlot))
            {
                failureReason = TowerMergeFailureReason.DestroyedTargetSlot;
                return false;
            }

            if (!source.gameObject.activeInHierarchy || !target.gameObject.activeInHierarchy ||
                (source.HealthController != null && source.HealthController.IsDead) ||
                (target.HealthController != null && target.HealthController.IsDead))
            {
                failureReason = TowerMergeFailureReason.InactiveOrDead;
                return false;
            }

            if (source.Data == null || target.Data == null)
            {
                failureReason = TowerMergeFailureReason.MissingTowerData;
                return false;
            }

            int sourceTier = source.Data.Tier;
            int targetTier = target.Data.Tier;

            if (sourceTier != targetTier)
            {
                failureReason = TowerMergeFailureReason.TierMismatch;
                return false;
            }

            if (sourceTier < 1 || sourceTier >= MaxMergeTier)
            {
                failureReason = TowerMergeFailureReason.MaxTierReached;
                return false;
            }

            int nextTier = sourceTier + 1;
            if (!TryResolveNextTierAssets(nextTier, out nextDataSO, out nextPrefab, out failureReason))
            {
                return false;
            }

            return true;
        }

        private bool TryResolveNextTierAssets(
            int nextTier,
            out TowerDataSO nextDataSO,
            out GameObject nextPrefab,
            out TowerMergeFailureReason failureReason)
        {
            nextDataSO = null;
            nextPrefab = null;
            failureReason = TowerMergeFailureReason.None;

            if (MergeAssetResolverOverride != null)
            {
                var resolved = MergeAssetResolverOverride(nextTier);
                nextDataSO = resolved.dataSO;
                nextPrefab = resolved.prefab;
            }
            else
            {
                if (gameplayData != null && gameplayData.Towers != null)
                {
                    for (int i = 0; i < gameplayData.Towers.Count; i++)
                    {
                        TowerSpawnData tsd = gameplayData.Towers[i];
                        if (tsd != null && tsd.DataSO != null && tsd.DataSO.Data != null && tsd.DataSO.Data.Tier == nextTier)
                        {
                            nextDataSO = tsd.DataSO;
                            nextPrefab = tsd.Prefab;
                            break;
                        }
                    }
                }

                if (nextDataSO == null)
                {
                    nextDataSO = Resources.Load<TowerDataSO>($"ScriptableObjects/Towers/TowerData_{nextTier:D2}");
                }

                if (nextPrefab == null && nextDataSO != null && nextDataSO.TowerPrefab != null)
                {
                    nextPrefab = nextDataSO.TowerPrefab;
                }

                if (nextPrefab == null)
                {
                    nextPrefab = Resources.Load<GameObject>($"Prefabs/Towers/Tower{nextTier}_Prefab");
                }
            }

            if (nextDataSO == null || nextDataSO.Data == null || nextDataSO.Data.Tier != nextTier)
            {
                failureReason = TowerMergeFailureReason.MissingNextTierData;
                return false;
            }

            if (nextPrefab == null || nextPrefab.GetComponent<Tower>() == null)
            {
                failureReason = TowerMergeFailureReason.MissingNextTierPrefab;
                return false;
            }

            return true;
        }

        /// <summary>
        /// İki kuleyi merkezi doğrulama ve rollback garantisiyle bir üst seviye (Tier + 1) kuleye dönüştürür (B05).
        /// Ürün kuralları:
        /// - Upgrade taşınması: EconomySettings.CalculateMergedUpgradeLevel(srcUpgradeLevel, tgtUpgradeLevel).
        /// - Kalan can kuralı: Birleşen yeni üst seviye kule tam canla (CurrentHealth = MaxHealth) doğar.
        /// - Rollback garantisi: Yeni kule başarıyla üretilip doğrulanmadan eski kuleler asla silinmez.
        /// </summary>
        public Tower MergeTowers(Tower source, Tower target)
        {
            LastMergeFailureReason = TowerMergeFailureReason.None;

            if (!TryValidateMerge(source, target, out Transform targetSlot, out TowerDataSO nextDataSO, out GameObject nextPrefab, out TowerMergeFailureReason failureReason))
            {
                LastMergeFailureReason = failureReason;
                Debug.LogWarning($"[{nameof(GameManager)}] Merge reddedildi ({failureReason}): source={(source != null ? source.name : "null")} (Tier {source?.Data?.Tier}), target={(target != null ? target.name : "null")} (Tier {target?.Data?.Tier})");
                return null;
            }

            int currentTier = source.Data.Tier;
            int nextTier = currentTier + 1;
            int srcUpgradeLevel = source.UpgradeController != null ? source.UpgradeController.CurrentUpgradeLevel : 1;
            int tgtUpgradeLevel = target.UpgradeController != null ? target.UpgradeController.CurrentUpgradeLevel : 1;
            int mergedUpgradeLevel = EconomySettings != null
                ? EconomySettings.CalculateMergedUpgradeLevel(srcUpgradeLevel, tgtUpgradeLevel)
                : 1;

            Debug.Log($"[{nameof(GameManager)}] Merge işlemi uygulanıyor: Tier {currentTier} (Lv.{srcUpgradeLevel}) + Tier {currentTier} (Lv.{tgtUpgradeLevel}) -> Tier {nextTier} (Lv.{mergedUpgradeLevel}) @ Slot: {targetSlot.name}");

            // 1. ÖNCE yeni üst seviye kuleyi güvenli şekilde oluştur (eski kulelere henüz dokunma -> rollback garantisi)
            Tower mergedTower = null;
            try
            {
                mergedTower = GameFactory.CreateTower(nextPrefab, nextDataSO, targetSlot);
                if (mergedTower == null || mergedTower.Data == null || mergedTower.Data.Tier != nextTier)
                {
                    throw new InvalidOperationException($"Oluşturulan kule beklenen Tier {nextTier} verisine sahip değil.");
                }

                if (mergedUpgradeLevel > 1 && mergedTower.UpgradeController != null)
                {
                    mergedTower.UpgradeController.ApplyUpgradeToLevel(mergedUpgradeLevel);
                }

                // Ürün kuralı: Birleşen kule tam canla başlar
                if (mergedTower.Data != null && mergedTower.Data.MaxHealth > 0f)
                {
                    mergedTower.Data.CurrentHealth = mergedTower.Data.MaxHealth;
                    mergedTower.HealthController?.Initialize(mergedTower);
                }
            }
            catch (Exception ex)
            {
                LastMergeFailureReason = TowerMergeFailureReason.CreationFailed;
                Debug.LogError($"[{nameof(GameManager)}] Merge kule üretimi başarısız, rollback uygulanıyor (mevcut kuleler korunuyor): {ex.Message}");

                if (mergedTower != null)
                {
                    GameFactory.RemoveTower(mergedTower);
                    mergedTower.transform.SetParent(null);
                    mergedTower.gameObject.SetActive(false);
                    SafeDestroy(mergedTower.gameObject);
                }

                return null;
            }

            // 2. Yeni kule doğrulandı -> şimdi eski kuleleri güvenli şekilde temizle
            if (Tower.SelectedTower == source || Tower.SelectedTower == target)
            {
                Tower.DeselectAll();
            }

            GameFactory.RemoveTower(source);
            GameFactory.RemoveTower(target);

            source.transform.SetParent(null);
            source.gameObject.SetActive(false);
            target.transform.SetParent(null);
            target.gameObject.SetActive(false);
            SafeDestroy(source.gameObject);
            SafeDestroy(target.gameObject);

            // 3. Yeni kuleyi hedef slota hizala ve olayları yayınla
            if (mergedTower.MovementController != null)
            {
                mergedTower.MovementController.SetCurrentSlot(targetSlot, animate: false, snapImmediate: true);
            }

            OnTowerSpawned?.Invoke(mergedTower);
            OnTowersMerged?.Invoke(source, target, mergedTower);
            NotifyBoardSlotsChanged();
            SaveBoardSnapshotToSaveManager(autoSave: false);
            Debug.Log($"[{nameof(GameManager)}] Merge başarıyla tamamlandı: {mergedTower.name} (Tier {nextTier}, Upgrade Lv.{mergedTower.UpgradeLevel}) oluşturuldu!");

            return mergedTower;
        }
        #endregion

        #region İ06 — PlayerData İlerleme ve Sahne Durumu Kaydetme / Geri Kurma
        public int HighestUnlockedLevel => SaveSystem.SaveManager.Instance != null && SaveSystem.SaveManager.Instance.CurrentPlayerData != null
            ? Mathf.Max(1, SaveSystem.SaveManager.Instance.CurrentPlayerData.HighestUnlockedLevel)
            : Mathf.Max(1, currentLevelNumber);

        private void HandlePlayerDataLoaded(SaveSystem.Models.PlayerData data)
        {
            if (data == null) return;

            if (loadLevelOnStart && data.CurrentLevelNumber >= 1 && data.CurrentLevelNumber != currentLevelNumber)
            {
                SetLevelByNumber(data.CurrentLevelNumber);
            }

            if (data.BoardTowers != null && data.BoardTowers.Count > 0 &&
                (CurrentPhase == GamePhase.None || CurrentPhase == GamePhase.Preparation))
            {
                RestoreBoardFromPlayerData(data);
            }
        }

        /// <summary>
        /// Mevcut sahne tahtasındaki (MergeGrid + ActiveSlots) tüm kuleleri, seviyelerini, upgrade/kalkan
        /// durumlarını ve mevcut bölüm numarasını PlayerData modeline anlık görüntü olarak yazar (İ06).
        /// </summary>
        public int CaptureBoardToPlayerData(SaveSystem.Models.PlayerData data)
        {
            if (data == null) return 0;

            if (data.BoardTowers == null)
                data.BoardTowers = new List<SaveSystem.Models.SavedBoardTowerData>();
            else
                data.BoardTowers.Clear();

            data.CurrentLevelNumber = Mathf.Max(1, currentLevelNumber);
            if (currentLevelNumber > data.HighestUnlockedLevel)
            {
                data.HighestUnlockedLevel = currentLevelNumber;
            }

            int captured = 0;

            if (gridSlots != null)
            {
                for (int i = 0; i < gridSlots.Length; i++)
                {
                    Tower t = global::Game.GameFactory.GetOccupyingTower(gridSlots[i]);
                    if (t != null && t.Data != null)
                    {
                        data.BoardTowers.Add(CreateSavedTowerEntry(t, isActiveSlot: false, slotIndex: i));
                        captured++;
                    }
                }
            }

            if (activeSlots != null)
            {
                for (int i = 0; i < activeSlots.Count; i++)
                {
                    if (IsActiveSlotDestroyed(i)) continue;
                    Tower t = global::Game.GameFactory.GetOccupyingTower(activeSlots[i]);
                    if (t != null && t.Data != null)
                    {
                        data.BoardTowers.Add(CreateSavedTowerEntry(t, isActiveSlot: true, slotIndex: i));
                        captured++;
                    }
                }
            }

            return captured;
        }

        /// <summary>
        /// PlayerData içindeki bölüm ilerlemesini ve kayıtlı tahta kulelerini (slot, tier, upgrade, kalkan, can) sahneye geri kurar (İ06).
        /// </summary>
        public int RestoreBoardFromPlayerData(SaveSystem.Models.PlayerData data)
        {
            if (data == null) return 0;

            if (data.CurrentLevelNumber >= 1)
            {
                currentLevelNumber = data.CurrentLevelNumber;
            }

            InitializeGridSlots();
            InitializeEnemyRoadsAndSlots();
            if (GameFactory == null)
            {
                InitializeGameFactory();
            }

            // Mevcut tahtadaki eski kuleleri güvenli temizle (hem GameFactory hem slot hiyerarşisinden)
            if (GameFactory != null)
            {
                var existing = GameFactory.GetAllTowers(onlyActive: false);
                for (int i = 0; i < existing.Count; i++)
                {
                    Tower old = existing[i];
                    if (old != null)
                    {
                        GameFactory.RemoveTower(old);
                        old.transform.SetParent(null);
                        old.gameObject.SetActive(false);
                        SafeDestroy(old.gameObject);
                    }
                }
            }

            if (data.BoardTowers == null || data.BoardTowers.Count == 0)
            {
                NotifyBoardSlotsChanged();
                return 0;
            }

            int restored = 0;
            for (int i = 0; i < data.BoardTowers.Count; i++)
            {
                var entry = data.BoardTowers[i];
                if (entry == null) continue;

                Transform targetSlot = null;
                if (entry.IsActiveSlot)
                {
                    if (activeSlots != null && entry.SlotIndex >= 0 && entry.SlotIndex < activeSlots.Count && !IsActiveSlotDestroyed(entry.SlotIndex))
                    {
                        targetSlot = activeSlots[entry.SlotIndex];
                    }
                }
                else
                {
                    if (gridSlots != null && entry.SlotIndex >= 0 && entry.SlotIndex < gridSlots.Length)
                    {
                        targetSlot = gridSlots[entry.SlotIndex];
                    }
                }

                if (targetSlot == null || !IsSlotEmpty(targetSlot))
                    continue;

                int clampedTier = Mathf.Clamp(entry.Tier, 1, MaxMergeTier);
                if (!TryResolveNextTierAssets(clampedTier, out TowerDataSO tierDataSO, out GameObject tierPrefab, out _))
                    continue;

                Tower tower = GameFactory.CreateTower(tierPrefab, tierDataSO, targetSlot);
                if (tower == null) continue;

                if (tower.MovementController != null)
                {
                    tower.MovementController.SetCurrentSlot(targetSlot, animate: false, snapImmediate: true);
                }

                if (entry.UpgradeLevel > 1 && tower.UpgradeController != null)
                {
                    tower.UpgradeController.ApplyUpgradeToLevel(entry.UpgradeLevel);
                }

                if (tower.Data != null)
                {
                    if (!string.IsNullOrEmpty(entry.TowerId))
                    {
                        tower.Data.Id = entry.TowerId;
                    }

                    if (entry.ShieldLevel > 0)
                    {
                        tower.Data.ShieldLevel = Mathf.Clamp(entry.ShieldLevel, 0, tower.Data.MaxShieldLevel);
                    }

                    if (entry.CurrentHealth > 0f)
                    {
                        tower.Data.CurrentHealth = Mathf.Clamp(entry.CurrentHealth, 1f, tower.Data.MaxHealth);
                        tower.HealthController?.Initialize(tower);
                    }
                }

                restored++;
            }

            NotifyBoardSlotsChanged();
            return restored;
        }

        public void SaveBoardSnapshotToSaveManager(bool autoSave = false)
        {
            if (SaveSystem.SaveManager.Instance == null || SaveSystem.SaveManager.Instance.CurrentPlayerData == null)
                return;

            CaptureBoardToPlayerData(SaveSystem.SaveManager.Instance.CurrentPlayerData);
            if (autoSave && SaveSystem.SaveManager.Instance.IsLoaded)
            {
                _ = SaveSystem.SaveManager.Instance.SaveGameAsync();
            }
        }

        private static SaveSystem.Models.SavedBoardTowerData CreateSavedTowerEntry(Tower tower, bool isActiveSlot, int slotIndex)
        {
            return new SaveSystem.Models.SavedBoardTowerData
            {
                TowerId = tower.Data.Id,
                IsActiveSlot = isActiveSlot,
                SlotIndex = slotIndex,
                Tier = tower.Data.Tier,
                UpgradeLevel = tower.UpgradeController != null ? tower.UpgradeController.CurrentUpgradeLevel : 1,
                ShieldLevel = tower.Data.ShieldLevel,
                CurrentHealth = tower.Data.CurrentHealth
            };
        }
        #endregion

        #region Centralized Tower Buy Pool & Wave Rewards
        /// <summary>
        /// Wave temizlendiğinde EconomySettingsSO üzerinden dengelenmiş ödül verir.
        /// </summary>
        private void GrantWaveClearReward(int waveNumber, int totalWaves, bool isBossWave)
        {
            int reward = EconomySettings != null
                ? EconomySettings.CalculateWaveClearReward(currentLevelNumber, waveNumber, totalWaves, isBossWave)
                : 25;

            if (reward > 0 && CurrencyManager.Instance != null)
            {
                CurrencyManager.Instance.AddGold(reward, false);
                if (RewardVFXManager.Instance != null)
                {
                    RewardVFXManager.Instance.ShowTopBarRewardPopup(reward, 0);
                }
                Debug.Log($"[{nameof(GameManager)}] Dalga {waveNumber}/{totalWaves} temizlendi! Ödül: +{reward} Altın {(isBossWave ? "(BOSS 2x)" : "")}");
            }

            OnWaveCleared?.Invoke(waveNumber, totalWaves, isBossWave);
        }

        /// <summary>
        /// Grid üzerindeki mevcut boş slot sayısını döner.
        /// </summary>
        public int GetEmptyGridSlotCount()
        {
            if (gridSlots == null || gridSlots.Length == 0)
            {
                InitializeGridSlots();
            }

            if (gridSlots == null) return 0;

            int count = 0;
            for (int i = 0; i < gridSlots.Length; i++)
            {
                if (gridSlots[i] != null && IsSlotEmpty(gridSlots[i]))
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>
        /// Satın alınacak TowerDataSO için geçerli prefabı çözümler.
        /// </summary>
        public GameObject ResolveTowerPrefabForSO(TowerDataSO dataSO)
        {
            if (dataSO != null && dataSO.TowerPrefab != null)
                return dataSO.TowerPrefab;

            if (dataSO != null && dataSO.Data != null)
            {
                GameObject byTier = Resources.Load<GameObject>($"Prefabs/Towers/Tower{dataSO.Data.Tier}_Prefab");
                if (byTier != null) return byTier;
            }

            GameObject fallback = GetTowerPrefab();
            if (fallback == null)
            {
                fallback = Resources.Load<GameObject>("Prefabs/Towers/Tower1_Prefab");
            }
            return fallback;
        }

        /// <summary>
        /// Mevcut level ve wave bilgisine göre açılmış tüm geçerli kule seçeneklerini döner.
        /// Havuz boş kalırsa güvenli fallback seçeneği sağlar.
        /// </summary>
        public List<TowerDataSO> GetAvailableBuyPool(int levelNumber, int waveNumber)
        {
            List<TowerDataSO> pool = new List<TowerDataSO>();
            IReadOnlyList<TowerDataSO> configured = EconomySettings != null ? EconomySettings.TowerBuyPool : null;

            _cachedTowerPool.Clear();
            if (configured != null && configured.Count > 0)
            {
                for (int i = 0; i < configured.Count; i++)
                {
                    if (configured[i] != null) _cachedTowerPool.Add(configured[i]);
                }
            }
            else
            {
                TowerDataSO[] loaded = Resources.LoadAll<TowerDataSO>("ScriptableObjects/Towers");
                if (loaded != null && loaded.Length > 0)
                {
                    Array.Sort(loaded, (a, b) => (a?.Tier ?? 99).CompareTo(b?.Tier ?? 99));
                    _cachedTowerPool.AddRange(loaded);
                }
            }

            for (int i = 0; i < _cachedTowerPool.Count; i++)
            {
                TowerDataSO so = _cachedTowerPool[i];
                if (so == null || so.Data == null) continue;
                if (so.BuyPoolWeight <= 0f) continue;
                if (!so.IsUnlockedFor(levelNumber, waveNumber)) continue;
                if (ResolveTowerPrefabForSO(so) == null) continue;

                pool.Add(so);
            }

            // Fallback: Açık kule yoksa en düşük Tier'lı geçerli kuleyi veya GameplayData varsayılanını ekle
            if (pool.Count == 0)
            {
                TowerDataSO fallbackSO = null;
                int lowestTier = int.MaxValue;
                for (int i = 0; i < _cachedTowerPool.Count; i++)
                {
                    TowerDataSO so = _cachedTowerPool[i];
                    if (so != null && so.Data != null && ResolveTowerPrefabForSO(so) != null && so.Tier < lowestTier)
                    {
                        lowestTier = so.Tier;
                        fallbackSO = so;
                    }
                }

                if (fallbackSO == null && gameplayData != null && gameplayData.DefaultTowerDataSO != null)
                {
                    fallbackSO = gameplayData.DefaultTowerDataSO;
                }

                if (fallbackSO == null)
                {
                    fallbackSO = Resources.Load<TowerDataSO>("ScriptableObjects/Towers/TowerData_01");
                }

                if (fallbackSO != null)
                {
                    pool.Add(fallbackSO);
                }
            }

            return pool;
        }

        /// <summary>
        /// Level, Wave, Anti-Repeat ve Anti-Deadlock kurallarına göre bir sonraki kule satın alma teklifini belirler.
        /// </summary>
        public TowerDataSO RollNextBuyOffer(bool allowSameAsCurrent = false)
        {
            List<TowerDataSO> pool = GetAvailableBuyPool(currentLevelNumber, Mathf.Max(1, CurrentWaveNumber));
            if (pool.Count == 0)
            {
                _currentBuyOffer = null;
                OnBuyOfferChanged?.Invoke(null, 0);
                return null;
            }

            bool preventRepeat = !allowSameAsCurrent && (EconomySettings == null || EconomySettings.PreventConsecutiveRepeat);
            int emptySlots = GetEmptyGridSlotCount();
            int deadlockThreshold = EconomySettings != null ? EconomySettings.AntiDeadlockEmptySlotThreshold : 2;
            float deadlockBoost = EconomySettings != null ? EconomySettings.AntiDeadlockMatchBoost : 3f;
            bool isAntiDeadlock = emptySlots <= deadlockThreshold;

            HashSet<int> boardTiers = isAntiDeadlock ? CollectBoardTowerTiers() : null;
            bool isBossOrFinalWave = (currentLevelNumber % 5 == 0) || (TotalWavesCount > 1 && CurrentWaveNumber >= TotalWavesCount);
            int currentGold = CurrencyManager.Instance != null ? CurrencyManager.Instance.CurrentGold : int.MaxValue;

            // En az bir adet oyuncunun şu an veya çok yakında alabileceği teklif var mı?
            bool hasAffordableOption = false;
            for (int i = 0; i < pool.Count; i++)
            {
                TowerDataSO so = pool[i];
                if (so == null || so.Data == null) continue;
                int tier = Mathf.Max(1, so.Data.Tier);
                _tierPurchaseCountsInLevel.TryGetValue(tier, out int tierCount);
                int price = EconomySettings.CalculateEffectiveBuyPrice(so, _purchasesInCurrentLevel, tierCount);
                if (price <= currentGold)
                {
                    hasAffordableOption = true;
                    break;
                }
            }

            float totalWeight = 0f;
            float[] weights = new float[pool.Count];

            for (int i = 0; i < pool.Count; i++)
            {
                TowerDataSO so = pool[i];
                float w = Mathf.Max(0.01f, so.BuyPoolWeight);

                if (preventRepeat && pool.Count > 1 && so == _currentBuyOffer)
                {
                    w = 0f;
                }
                else
                {
                    int tier = Mathf.Max(1, so.Data.Tier);
                    _tierPurchaseCountsInLevel.TryGetValue(tier, out int tierCount);
                    int price = EconomySettings.CalculateEffectiveBuyPrice(so, _purchasesInCurrentLevel, tierCount);

                    if (isBossOrFinalWave && so.Tier > 1)
                    {
                        w *= 1f + (0.15f * so.Tier);
                    }

                    if (isAntiDeadlock && boardTiers != null && boardTiers.Contains(so.Tier))
                    {
                        w *= deadlockBoost;
                    }

                    // Oyuncuyu alamayacağı pahalı kuleye kilitlememek için: alınabilir kule varsa ulaşılamaz Tier'a 0 ağırlık ver
                    if (CurrencyManager.Instance != null)
                    {
                        if (price <= currentGold)
                        {
                            w *= 2.2f;
                        }
                        else if (hasAffordableOption)
                        {
                            w = 0f;
                        }
                    }
                }

                weights[i] = w;
                totalWeight += w;
            }

            // Eğer tek alınabilir kule preventRepeat yüzünden sıfırlandıysa yine alınabilir olanı seç
            if (totalWeight <= 0f && hasAffordableOption && CurrencyManager.Instance != null)
            {
                for (int i = 0; i < pool.Count; i++)
                {
                    TowerDataSO so = pool[i];
                    if (so == null || so.Data == null) continue;
                    int tier = Mathf.Max(1, so.Data.Tier);
                    _tierPurchaseCountsInLevel.TryGetValue(tier, out int tierCount);
                    int price = EconomySettings.CalculateEffectiveBuyPrice(so, _purchasesInCurrentLevel, tierCount);
                    if (price <= currentGold)
                    {
                        weights[i] = Mathf.Max(0.01f, so.BuyPoolWeight);
                        totalWeight += weights[i];
                    }
                }
            }

            TowerDataSO selected = pool[0];
            if (totalWeight > 0f)
            {
                float roll = UnityEngine.Random.Range(0f, totalWeight);
                float cumulative = 0f;
                for (int i = 0; i < pool.Count; i++)
                {
                    cumulative += weights[i];
                    if (roll <= cumulative)
                    {
                        selected = pool[i];
                        break;
                    }
                }
            }

            _currentBuyOffer = selected;
            OnBuyOfferChanged?.Invoke(_currentBuyOffer, CurrentBuyOfferPrice);
            return _currentBuyOffer;
        }

        private bool HasNewlyUnlockedTowerForWave(int levelNumber, int waveNumber)
        {
            List<TowerDataSO> pool = GetAvailableBuyPool(levelNumber, waveNumber);
            for (int i = 0; i < pool.Count; i++)
            {
                TowerDataSO so = pool[i];
                if (so != null && so.UnlockLevel == levelNumber && so.UnlockWave == waveNumber)
                {
                    return true;
                }
            }
            return false;
        }

        private void RollNewlyUnlockedTowerForWave(int levelNumber, int waveNumber)
        {
            List<TowerDataSO> pool = GetAvailableBuyPool(levelNumber, waveNumber);
            int currentGold = CurrencyManager.Instance != null ? CurrencyManager.Instance.CurrentGold : int.MaxValue;

            for (int i = 0; i < pool.Count; i++)
            {
                TowerDataSO so = pool[i];
                if (so != null && so.UnlockLevel == levelNumber && so.UnlockWave == waveNumber)
                {
                    int tier = Mathf.Max(1, so.Data.Tier);
                    _tierPurchaseCountsInLevel.TryGetValue(tier, out int tierCount);
                    int price = EconomySettings.CalculateEffectiveBuyPrice(so, _purchasesInCurrentLevel, tierCount);

                    // Yalnızca oyuncu bu yeni açılan kuleyi alabilecek durumdaysa öne çıkar
                    if (price <= currentGold)
                    {
                        _currentBuyOffer = so;
                        OnBuyOfferChanged?.Invoke(_currentBuyOffer, CurrentBuyOfferPrice);
                    }
                    return;
                }
            }
        }

        /// <summary>
        /// Mevcut teklif oyuncunun altınının üzerindeyse ve havuzda şu an alabileceği daha uygun bir kule varsa
        /// oyuncuyu son dalgada veya zaman baskısında kilitlememek için alınabilir bir teklife geçirir.
        /// </summary>
        public void EnsureAffordableOfferIfNeeded()
        {
            if (CurrencyManager.Instance == null || _currentBuyOffer == null || _currentBuyOffer.Data == null)
                return;

            int currentGold = CurrencyManager.Instance.CurrentGold;
            if (CurrentBuyOfferPrice <= currentGold)
                return;

            List<TowerDataSO> pool = GetAvailableBuyPool(currentLevelNumber, Mathf.Max(1, CurrentWaveNumber));
            for (int i = 0; i < pool.Count; i++)
            {
                TowerDataSO so = pool[i];
                if (so == null || so.Data == null) continue;
                int tier = Mathf.Max(1, so.Data.Tier);
                _tierPurchaseCountsInLevel.TryGetValue(tier, out int tierCount);
                int price = EconomySettings.CalculateEffectiveBuyPrice(so, _purchasesInCurrentLevel, tierCount);
                if (price <= currentGold)
                {
                    RollNextBuyOffer(allowSameAsCurrent: true);
                    return;
                }
            }
        }

        private HashSet<int> CollectBoardTowerTiers()
        {
            HashSet<int> tiers = new HashSet<int>();
            if (gridSlots != null)
            {
                for (int i = 0; i < gridSlots.Length; i++)
                {
                    Transform slot = gridSlots[i];
                    if (slot == null) continue;
                    Tower t = slot.GetComponentInChildren<Tower>();
                    if (t != null && t.gameObject.activeInHierarchy && t.Data != null)
                    {
                        tiers.Add(t.Data.Tier);
                    }
                }
            }
            if (activeSlots != null)
            {
                for (int i = 0; i < activeSlots.Count; i++)
                {
                    Tower t = GetTowerAtActiveSlot(i);
                    if (t != null && t.Data != null)
                    {
                        tiers.Add(t.Data.Tier);
                    }
                }
            }
            return tiers;
        }

        /// <summary>
        /// Mevcut satın alma teklifinin satın alınıp alınamayacağını tüm koşullarıyla kontrol eder.
        /// </summary>
        public bool CanPurchaseCurrentOffer(out string failReason)
        {
            if (IsGamePaused || Time.timeScale <= 0f)
            {
                failReason = "Oyun duraklatılmış durumda.";
                return false;
            }

            if (CurrentPhase == GamePhase.Defeat || CurrentPhase == GamePhase.Victory)
            {
                failReason = "Oyun sonu ekranında kule satın alınamaz.";
                return false;
            }

            if (_currentBuyOffer == null || _currentBuyOffer.Data == null)
            {
                RollNextBuyOffer(allowSameAsCurrent: true);
                if (_currentBuyOffer == null || _currentBuyOffer.Data == null)
                {
                    failReason = "Geçerli kule verisi bulunamadı.";
                    return false;
                }
            }

            if (!_currentBuyOffer.IsUnlockedFor(currentLevelNumber, Mathf.Max(1, CurrentWaveNumber)))
            {
                RollNextBuyOffer(allowSameAsCurrent: true);
            }

            if (ResolveTowerPrefabForSO(_currentBuyOffer) == null)
            {
                failReason = "Satın alınacak kule prefabı eksik.";
                return false;
            }

            if (GetEmptyGridSlot() == null)
            {
                failReason = "Boş slot olmadığı için kule oluşturamazsınız.";
                return false;
            }

            int price = CurrentBuyOfferPrice;
            if (CurrencyManager.Instance != null && !CurrencyManager.Instance.HasEnoughGold(price))
            {
                failReason = $"Yetersiz Altın! (Gereken: {price})";
                return false;
            }

            failReason = string.Empty;
            return true;
        }

        /// <summary>
        /// Mevcut kule teklifini doğrular, altını düşer, boş slota yerleştirir, yeni teklifi çeker ve çift tıklama koruması uygular.
        /// </summary>
        public bool TryPurchaseCurrentOffer(out Tower purchasedTower, out string failReason)
        {
            purchasedTower = null;

            if (_isBuyPurchaseInProgress)
            {
                failReason = "Satın alma işlemi sürüyor.";
                return false;
            }

            _isBuyPurchaseInProgress = true;
            try
            {
                if (!CanPurchaseCurrentOffer(out failReason))
                {
                    return false;
                }

                Transform emptySlot = GetEmptyGridSlot();
                if (emptySlot == null)
                {
                    failReason = "Boş slot olmadığı için kule oluşturamazsınız.";
                    return false;
                }

                TowerDataSO offer = _currentBuyOffer;
                GameObject prefab = ResolveTowerPrefabForSO(offer);
                int price = CurrentBuyOfferPrice;

                if (offer == null || offer.Data == null || prefab == null)
                {
                    failReason = "Geçersiz kule verisi veya prefab.";
                    return false;
                }

                if (CurrencyManager.Instance != null && price > 0)
                {
                    if (!CurrencyManager.Instance.SpendGold(price, true))
                    {
                        failReason = $"Yetersiz Altın! (Gereken: {price})";
                        return false;
                    }
                }

                // Slotun hala boş olduğunu son kez garanti et
                if (!IsSlotEmpty(emptySlot))
                {
                    emptySlot = GetEmptyGridSlot();
                    if (emptySlot == null)
                    {
                        if (CurrencyManager.Instance != null && price > 0)
                        {
                            CurrencyManager.Instance.AddGold(price, true);
                        }
                        failReason = "Boş slot olmadığı için kule oluşturamazsınız.";
                        return false;
                    }
                }

                purchasedTower = GameFactory.CreateTower(prefab, offer, emptySlot);
                if (purchasedTower == null)
                {
                    if (CurrencyManager.Instance != null && price > 0)
                    {
                        CurrencyManager.Instance.AddGold(price, true);
                    }
                    failReason = "Kule oluşturulamadı.";
                    return false;
                }

                if (purchasedTower.MovementController != null)
                {
                    purchasedTower.MovementController.SetCurrentSlot(emptySlot, animate: false, snapImmediate: true);
                }

                _purchasesInCurrentLevel++;
                int purchasedTier = Mathf.Max(1, offer.Data.Tier);
                _tierPurchaseCountsInLevel.TryGetValue(purchasedTier, out int curTierCount);
                _tierPurchaseCountsInLevel[purchasedTier] = curTierCount + 1;

                OnTowerSpawned?.Invoke(purchasedTower);
                NotifyBoardSlotsChanged();
                RollNextBuyOffer(allowSameAsCurrent: false);

                failReason = string.Empty;
                return true;
            }
            finally
            {
                _isBuyPurchaseInProgress = false;
            }
        }

        /// <summary>
        /// Geri dönüştürülecek kulenin iade altın miktarını EconomySettings üzerinden hesaplar.
        /// </summary>
        public int GetTowerRecycleRefund(Tower tower)
        {
            if (tower == null) return 0;
            return EconomySettings != null ? EconomySettings.CalculateRecycleRefund(tower.Data) : 25;
        }
        #endregion

        #region Helpers
        public static void SafeDestroy(GameObject obj)
        {
            if (obj == null) return;
            if (Application.isPlaying)
            {
                Destroy(obj);
            }
            else
            {
                DestroyImmediate(obj);
            }
        }
        #endregion
    }
}
