using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Game.Data;
using Interfaces.Factories;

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
        public static GameManager Instance { get; private set; }

        [Header("Gameplay Data (Scriptable Object)")]
        [Tooltip("Gameplay kule, düşman, pozisyon ve prefab verilerini barındıran ScriptableObject.")]
        [SerializeField] private GameplayData gameplayData;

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

        [Header("Düşman Yolları & Aktif Savaş Alanı")]
        [Tooltip("EnemyRoads objesi referansı. Boşsa sahnede otomatik aranır.")]
        [SerializeField] private Transform enemyRoadsParent;
        [Tooltip("EnemyRoads altındaki 6 koridor yolu (EnemyRoads_0 .. EnemyRoads_5).")]
        [SerializeField] private List<Transform> enemyRoads = new List<Transform>();
        [Tooltip("ActiveTowersBG kök objesi referansı. Boşsa sahnede otomatik aranır.")]
        [SerializeField] private Transform activeTowersBgTransform;
        [Tooltip("ActiveTowersBG altındaki 6 aktif savaş slotu (ActiveSlot_0 .. ActiveSlot_5).")]
        [SerializeField] private List<Transform> activeSlots = new List<Transform>();

        [Header("Hazırlık Evresi & Akış Yönetimi")]
        [Tooltip("Savaş öncesi oyuncunun kulelerini düzenlemesi için verilen hazırlık süresi (saniye).")]
        [SerializeField] private float preparationDuration = 5f;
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
        public static event Action<GamePhase> OnPhaseChanged;
        #endregion

        #region Spawning State & Coroutine Handles
        private int _currentTowerIndex = 0;
        private int _currentEnemyIndex = 0;
        private Coroutine _towerSpawnCoroutine;
        private Coroutine _enemySpawnCoroutine;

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
            StartCoroutine(LockLanesLayoutCoroutine());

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
                SpawnFromGameplayData();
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

        private void OnDisable()
        {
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
                // ActiveTowersBG'yi BottomArea içinde ilk sibling (en arka katman) yaparak MergeGrid ve üzerindeki
                // kulelerin/can barlarının ActiveTowersBG ve ActiveSlot görselleri altında kalmasını kesinlikle engelle
                activeTowersBgTransform.SetAsFirstSibling();
                if (mergeGridTransform != null)
                {
                    mergeGridTransform.SetSiblingIndex(1);
                }

                activeSlots.Clear();
                for (int i = 0; i < activeTowersBgTransform.childCount; i++)
                {
                    Transform slot = activeTowersBgTransform.GetChild(i);
                    activeSlots.Add(slot);

                    // Slot görselinin açık olduğunu garanti et
                    var img = slot.GetComponent<UnityEngine.UI.Image>();
                    if (img != null)
                    {
                        img.enabled = true;
                    }
                }
            }
        }

        private IEnumerator LockLanesLayoutCoroutine()
        {
            yield return new WaitForEndOfFrame();
            LockLanesLayout();
        }

        /// <summary>
        /// Koridor ve slot referanslarını doğrular. Layout Group'ları dondurarak
        /// slot ve yol boyutlarının runtime sırasında genişlemesini/bozulmasını kesin olarak engeller.
        /// Doğrudan Unity Editor / Scene üzerinden belirlenen boyutlar korunur.
        /// </summary>
        public void LockLanesLayout()
        {
            if (activeSlots == null || activeSlots.Count == 0 || enemyRoads == null || enemyRoads.Count == 0)
            {
                InitializeEnemyRoadsAndSlots();
            }

            Canvas.ForceUpdateCanvases();

            // 1. EnemyRoads düzenini kesinleştir
            if (enemyRoadsParent != null && enemyRoadsParent is RectTransform roadsRt)
            {
                UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(roadsRt);
            }

            // 2. ActiveTowersBG düzenini kesinleştir
            if (activeTowersBgTransform != null && activeTowersBgTransform is RectTransform bgRt)
            {
                UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(bgRt);
            }

            // 3. Her bir slot ve road için hesaplanan anchoredPosition ve sizeDelta değerlerini sabitle
            if (activeSlots != null)
            {
                for (int i = 0; i < activeSlots.Count; i++)
                {
                    if (activeSlots[i] is RectTransform slotRt)
                    {
                        Vector2 size = slotRt.rect.size;
                        Vector2 pos = slotRt.anchoredPosition;
                        if (size.x > 10f && size.y > 10f)
                        {
                            slotRt.sizeDelta = size;
                        }
                        slotRt.anchoredPosition = pos;
                    }
                }
            }

            if (enemyRoads != null)
            {
                for (int i = 0; i < enemyRoads.Count; i++)
                {
                    if (enemyRoads[i] is RectTransform roadRt)
                    {
                        Vector2 size = roadRt.rect.size;
                        Vector2 pos = roadRt.anchoredPosition;
                        if (size.x > 10f && size.y > 10f)
                        {
                            roadRt.sizeDelta = size;
                        }
                        roadRt.anchoredPosition = pos;
                    }
                }
            }

            // 4. LayoutGroup'ları devre dışı bırak (Böylece slot imha edildiğinde veya kule yok olduğunda diğer slotlar ASLA kaymaz/büyümez)
            if (activeTowersBgTransform != null)
            {
                UnityEngine.UI.HorizontalLayoutGroup hlg = activeTowersBgTransform.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                if (hlg != null) hlg.enabled = false;
            }

            if (enemyRoadsParent != null)
            {
                UnityEngine.UI.HorizontalLayoutGroup hlg = enemyRoadsParent.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                if (hlg != null) hlg.enabled = false;
            }

            Debug.Log($"[{nameof(GameManager)}] Koridor ve slot konumları başarıyla sabitlendi ve HorizontalLayoutGroup donduruldu.");
        }

        /// <summary>
        /// Seviye yeniden başlatıldığında imha edilmiş aktif slotları ve enemy yollarını sıfırlayarak açar.
        /// </summary>
        public void ResetActiveSlotsAndRoads()
        {
            _destroyedActiveSlotIndices.Clear();
            _isDefeated = false;
            CurrentPhase = GamePhase.None;
            StopPreparationCoroutine();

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

                // Slot objesini kapatmak yerine sadece slotun kendi görselini gizle ve etkileşimini kapat (Boyutlar bozulmaz!)
                UnityEngine.UI.Image slotImage = slot.GetComponent<UnityEngine.UI.Image>();
                if (slotImage != null)
                {
                    slotImage.enabled = false;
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
                    // Yol üzerindeki canlı düşmanları durdur / temizle
                    Enemy[] enemiesOnRoad = road.GetComponentsInChildren<Enemy>();
                    for (int i = 0; i < enemiesOnRoad.Length; i++)
                    {
                        if (enemiesOnRoad[i] != null)
                        {
                            enemiesOnRoad[i].gameObject.SetActive(false);
                        }
                    }

                    // Road görseli ve nesnesi kaybolmaz; konumu, genişliği ve hizası sabit kalır.
                    Debug.Log($"[{nameof(GameManager)}] Koridor {laneIndex} aktif slotu imha edildi. Düşman yolu ({road.name}) konumu, genişliği ve hizası sabit tutuldu.");
                }
            }

            OnActiveSlotDestroyed?.Invoke(laneIndex, slot);

            // K02 / İ02: En az bir koridor ayaktayken savaş sürer. Altı koridorun tamamı kaybedildiğinde yenilgi tetiklenir.
            if (_destroyedActiveSlotIndices.Count >= totalLanes)
            {
                TriggerDefeat();
            }
        }

        /// <summary>
        /// K02 / İ02: Altı koridorun tamamı kaybedildiğinde bölüm yenilgi akışını tek bir kez tetikler.
        /// </summary>
        public void TriggerDefeat()
        {
            if (_isDefeated)
                return;

            _isDefeated = true;
            CurrentPhase = GamePhase.Defeat;
            StopPreparationCoroutine();
            StopAllSpawning();

            Debug.LogWarning($"[{nameof(GameManager)}] BÖLÜM YENİLGİYLE BİTTİ! Tüm koridorlar ({LostLaneCount}/{TotalLanesCount}) imha edildi.");

            OnDefeat?.Invoke(LostLaneCount);
            OnPhaseChanged?.Invoke(CurrentPhase);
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
        /// Verilen slotun kule yerleşimi için boş olup olmadığını kontrol eder.
        /// </summary>
        public bool IsSlotEmpty(Transform slot)
        {
            if (slot == null) return false;

            if (slot.GetComponentInChildren<Tower>() != null)
                return false;

            return slot.childCount == 0;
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

            GameObject prefab = GetTowerPrefab();
            if (prefab == null)
            {
                Debug.LogWarning($"[{nameof(GameManager)}] Kule prefabı bulunamadı!");
                return null;
            }

            Tower newTower = GameFactory.CreateTower(prefab, dataSO, emptySlot);
            if (newTower != null)
            {
                OnTowerSpawned?.Invoke(newTower);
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
                return GameFactory.CreateEnemy(customPrefab, customDataSO, pos, Quaternion.identity, parent);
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
            if (roadParent is RectTransform roadRect)
            {
                spawnPos = new Vector3(0f, roadRect.rect.yMax, 0f);
            }
            else
            {
                spawnPos = new Vector3(0f, 500f, 0f);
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
        /// K01 / İ01: Savaş evresini başlatır ve düşmanların sıralı üretimini tetikler.
        /// Savaş sırasında kule taşıma ve birleştirme tam olarak desteklenir.
        /// </summary>
        public void StartCombatPhase()
        {
            if (CurrentPhase == GamePhase.Combat)
                return;

            StopPreparationCoroutine();
            CurrentPhase = GamePhase.Combat;

            Debug.Log($"[{nameof(GameManager)}] Savaş Evresi Başladı! Düşman üretimi tetikleniyor.");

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
        /// Düşmanları gecikmeli olarak sıralı oluşturan Coroutine.
        /// </summary>
        public IEnumerator CreateEnemiesSequentiallyCoroutine(bool useConfiguredDelays = true, float defaultInterval = 1f)
        {
            if (gameplayData == null || gameplayData.Enemies == null || gameplayData.EnemyCount <= 0)
            {
                _enemySpawnCoroutine = null;
                yield break;
            }

            int targetCount = gameplayData.EnemyCount;
            int templateCount = gameplayData.Enemies.Count > 0 ? gameplayData.Enemies.Count : 1;
            float lastTemplateDelay = gameplayData.Enemies.Count > 0 ? gameplayData.Enemies[gameplayData.Enemies.Count - 1].SpawnDelay : 0f;
            float previousDelay = 0f;

            for (int i = 0; i < targetCount; i++)
            {
                EnemySpawnData spawnData = gameplayData.GetEnemySpawnData(i);
                float waitTime = defaultInterval;

                if (useConfiguredDelays && spawnData != null)
                {
                    int cycle = templateCount > 0 ? (i / templateCount) : 0;
                    float cycleBaseTime = cycle * (lastTemplateDelay + defaultInterval);
                    float targetDelay = spawnData.SpawnDelay + cycleBaseTime;

                    waitTime = Mathf.Max(0f, targetDelay - previousDelay);
                    previousDelay = targetDelay;
                }

                if (waitTime > 0f)
                {
                    yield return new WaitForSeconds(waitTime);
                }

                CreateEnemyAtIndex(i);
                _currentEnemyIndex = i + 1;
                OnEnemySpawnProgress?.Invoke(_currentEnemyIndex, targetCount);
            }

            _currentEnemyIndex = targetCount;
            _enemySpawnCoroutine = null;
            OnAllEnemiesSpawned?.Invoke();
        }
        #endregion

        #region Tower Merge System
        /// <summary>
        /// İki kuleyi birleştirerek bir üst seviye (Tier + 1) kuleye dönüştürür.
        /// Kaynak kule yok edilir, hedef slotta yeni üst seviye kule oluşturulur.
        /// </summary>
        public Tower MergeTowers(Tower source, Tower target)
        {
            if (source == null || target == null)
            {
                Debug.LogWarning($"[{nameof(GameManager)}] Merge başarısız: Kule referansları null.");
                return null;
            }

            if (source == target)
            {
                return null;
            }

            int currentTier = source.Data != null ? source.Data.Tier : 1;
            int nextTier = currentTier + 1;

            Transform targetSlot = target.MovementController != null ? target.MovementController.CurrentSlot : target.transform.parent;

            Debug.Log($"[{nameof(GameManager)}] Merge işlemi uygulanıyor: Tier {currentTier} + Tier {currentTier} -> Tier {nextTier} @ Slot: {(targetSlot != null ? targetSlot.name : "Yok")}");

            // Üst seviye için TowerDataSO ve Prefab bulma
            TowerDataSO nextDataSO = null;
            GameObject nextPrefab = null;

            if (gameplayData != null && gameplayData.Towers != null)
            {
                // Towers listesinde bir sonraki tier verisini bul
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

            // Fallback: Resources altından doğrudan yükleme dene
            if (nextDataSO == null)
            {
                nextDataSO = Resources.Load<TowerDataSO>($"ScriptableObjects/Towers/TowerData_{nextTier:D2}");
            }

            if (nextPrefab == null)
            {
                nextPrefab = Resources.Load<GameObject>($"Prefabs/Towers/Tower{nextTier}_Prefab");
            }

            if (nextPrefab == null)
            {
                nextPrefab = GetTowerPrefab();
            }

            // Eski kuleleri sahneden ve factory listesinden temizle
            SafeDestroy(source.gameObject);
            SafeDestroy(target.gameObject);

            // Yeni üst seviye kuleyi hedef slot üzerinde oluştur
            Tower mergedTower = GameFactory.CreateTower(nextPrefab, nextDataSO, targetSlot);
            if (mergedTower != null)
            {
                if (mergedTower.MovementController != null && targetSlot != null)
                {
                    mergedTower.MovementController.SetCurrentSlot(targetSlot, animate: false, snapImmediate: true);
                }

                OnTowerSpawned?.Invoke(mergedTower);
                Debug.Log($"[{nameof(GameManager)}] Merge başarıyla tamamlandı: {mergedTower.name} (Tier {nextTier}) oluşturuldu!");
            }

            return mergedTower;
        }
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
