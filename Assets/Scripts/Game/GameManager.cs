using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Game.Data;
using Interfaces.Factories;

namespace Game
{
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

        #region Events (Observer Pattern)
        public static event Action<Tower> OnTowerSpawned;
        public static event Action<Enemy> OnEnemySpawned;
        public static event Action OnAllTowersSpawned;
        public static event Action OnAllEnemiesSpawned;
        public static event Action<int, int> OnTowerSpawnProgress; // (current, total)
        public static event Action<int, int> OnEnemySpawnProgress; // (current, total)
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

            InitializeGridSlots();
            GameFactory = new GameFactory(gridSlots);
        }

        private void Start()
        {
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
        }

        private void OnDisable()
        {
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
        /// Sahnedeki tüm geçerli slotları (MergeGrid ve ActiveSlots dahil) döner.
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

            GameObject activeBg = GameObject.Find("ActiveTowersBG");
            if (activeBg != null)
            {
                Transform[] activeChildren = activeBg.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < activeChildren.Length; i++)
                {
                    Transform t = activeChildren[i];
                    if (t != activeBg.transform && t.name.IndexOf("Slot", StringComparison.OrdinalIgnoreCase) >= 0 && !list.Contains(t))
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
        /// Öncelik sırasına göre düşman prefabını döner: SpawnData -> GameplayData Default -> GameManager Fallback
        /// </summary>
        public GameObject GetEnemyPrefab(EnemySpawnData spawnData = null)
        {
            if (spawnData != null && spawnData.Prefab != null)
                return spawnData.Prefab;
            if (gameplayData != null && gameplayData.DefaultEnemyPrefab != null)
                return gameplayData.DefaultEnemyPrefab;
            return enemyPrefab;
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

        #region GameplayData Auto-Spawn Entry Point
        /// <summary>
        /// GameplayData içerisindeki kule ve düşman listelerini sıralı olarak sahnede üretir.
        /// </summary>
        public void SpawnFromGameplayData()
        {
            if (gameplayData == null)
            {
                Debug.LogWarning($"[{nameof(GameManager)}] SpawnFromGameplayData çağrıldı ancak gameplayData null!");
                return;
            }

            Debug.Log($"[{nameof(GameManager)}] Gameplay başlatılıyor: {gameplayData.GameplayId}");

            // 1. Kuleleri anında ve sıralı olarak oluştur
            CreateAllTowersSequentially();

            // 2. Düşmanları dalga gecikmeleriyle sıralı olarak başlat
            StartSequentialEnemySpawn(useConfiguredDelays: true);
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
            _towerSpawnCoroutine = StartCoroutine(CreateTowersSequentiallyCoroutine(interval));
            return _towerSpawnCoroutine;
        }

        /// <summary>
        /// Kuleleri gecikmeli olarak sıralı oluşturan Coroutine.
        /// </summary>
        public IEnumerator CreateTowersSequentiallyCoroutine(float interval = 0.3f)
        {
            if (gameplayData == null || gameplayData.Towers == null)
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
        /// GameplayData içerisindeki belirtilen indeksteki EnemyDataSO, pozisyon ve rotasyon verilerini kullanarak düşman üretir.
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

            EnemySpawnData spawnData = gameplayData.GetEnemySpawnData(index);
            if (spawnData == null)
            {
                Debug.LogWarning($"[{nameof(GameManager)}] İndeks {index} altındaki EnemySpawnData null!");
                return null;
            }

            EnemyDataSO dataSO = spawnData.DataSO != null ? spawnData.DataSO : gameplayData.DefaultEnemyDataSO;
            GameObject prefab = GetEnemyPrefab(spawnData);

            if (prefab == null)
            {
                Debug.LogWarning($"[{nameof(GameManager)}] İndeks {index} düşman üretimi için geçerli bir prefab bulunamadı!");
                return null;
            }

            Vector3 spawnPosition = spawnData.SpawnPosition;
            if (spawnPosition == Vector3.zero && gameplayData.EnemySpawnPositions != null && gameplayData.EnemySpawnPositions.Length > 0)
            {
                spawnPosition = gameplayData.EnemySpawnPositions[index % gameplayData.EnemySpawnPositions.Length];
            }

            Quaternion spawnRotation = spawnData.SpawnRotation;

            Enemy enemy = GameFactory.CreateEnemy(prefab, dataSO, spawnPosition, spawnRotation);
            if (enemy != null)
            {
                OnEnemySpawned?.Invoke(enemy);
                Debug.Log($"[{nameof(GameManager)}] Sıralı düşman oluşturuldu [{index + 1}/{targetCount}]: {(dataSO != null ? dataSO.name : "İsimsiz SO")} -> Pozisyon: {spawnPosition}");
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
            _enemySpawnCoroutine = StartCoroutine(CreateEnemiesSequentiallyCoroutine(useConfiguredDelays, defaultInterval));
            return _enemySpawnCoroutine;
        }

        /// <summary>
        /// Düşmanları gecikmeli olarak sıralı oluşturan Coroutine.
        /// </summary>
        public IEnumerator CreateEnemiesSequentiallyCoroutine(bool useConfiguredDelays = true, float defaultInterval = 1f)
        {
            if (gameplayData == null || gameplayData.Enemies == null)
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
            Destroy(source.gameObject);
            Destroy(target.gameObject);

            // Yeni üst seviye kuleyi hedef slot üzerinde oluştur
            Tower mergedTower = GameFactory.CreateTower(nextPrefab, nextDataSO, targetSlot);
            if (mergedTower != null)
            {
                OnTowerSpawned?.Invoke(mergedTower);
                Debug.Log($"[{nameof(GameManager)}] Merge başarıyla tamamlandı: {mergedTower.name} (Tier {nextTier}) oluşturuldu!");
            }

            return mergedTower;
        }
        #endregion
    }
}
