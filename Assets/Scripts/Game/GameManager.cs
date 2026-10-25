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
        public int TotalTowersCount => (gameplayData != null && gameplayData.Towers != null) ? gameplayData.Towers.Count : 0;
        public int TotalEnemiesCount => (gameplayData != null && gameplayData.Enemies != null) ? gameplayData.Enemies.Count : 0;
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

            if (_currentTowerIndex >= gameplayData.Towers.Count)
            {
                Debug.LogWarning($"[{nameof(GameManager)}] Tüm kuleler oluşturuldu ({_currentTowerIndex}/{gameplayData.Towers.Count}). Sıradaki kule yok!");
                return null;
            }

            Tower tower = CreateTowerAtIndex(_currentTowerIndex);
            if (tower != null)
            {
                _currentTowerIndex++;
                OnTowerSpawnProgress?.Invoke(_currentTowerIndex, gameplayData.Towers.Count);

                if (_currentTowerIndex >= gameplayData.Towers.Count)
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

            if (index < 0 || index >= gameplayData.Towers.Count)
            {
                Debug.LogWarning($"[{nameof(GameManager)}] Geçersiz kule indeksi: {index}. Toplam kule sayısı: {gameplayData.Towers.Count}");
                return null;
            }

            TowerSpawnData spawnData = gameplayData.Towers[index];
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
                Debug.Log($"[{nameof(GameManager)}] Sıralı kule oluşturuldu [{index + 1}/{gameplayData.Towers.Count}]: {(dataSO != null ? dataSO.name : "İsimsiz SO")} -> Slot: {targetSlot.name}");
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

            List<Tower> createdTowers = new List<Tower>(gameplayData.Towers.Count);
            for (int i = 0; i < gameplayData.Towers.Count; i++)
            {
                Tower tower = CreateTowerAtIndex(i);
                if (tower != null)
                {
                    createdTowers.Add(tower);
                }
            }

            _currentTowerIndex = gameplayData.Towers.Count;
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

            for (int i = 0; i < gameplayData.Towers.Count; i++)
            {
                CreateTowerAtIndex(i);
                _currentTowerIndex = i + 1;
                OnTowerSpawnProgress?.Invoke(_currentTowerIndex, gameplayData.Towers.Count);

                if (i < gameplayData.Towers.Count - 1 && interval > 0f)
                {
                    yield return new WaitForSeconds(interval);
                }
            }

            _currentTowerIndex = gameplayData.Towers.Count;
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

            if (_currentEnemyIndex >= gameplayData.Enemies.Count)
            {
                Debug.LogWarning($"[{nameof(GameManager)}] Tüm düşmanlar oluşturuldu ({_currentEnemyIndex}/{gameplayData.Enemies.Count}). Sıradaki düşman yok!");
                return null;
            }

            Enemy enemy = CreateEnemyAtIndex(_currentEnemyIndex);
            if (enemy != null)
            {
                _currentEnemyIndex++;
                OnEnemySpawnProgress?.Invoke(_currentEnemyIndex, gameplayData.Enemies.Count);

                if (_currentEnemyIndex >= gameplayData.Enemies.Count)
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

            if (index < 0 || index >= gameplayData.Enemies.Count)
            {
                Debug.LogWarning($"[{nameof(GameManager)}] Geçersiz düşman indeksi: {index}. Toplam düşman sayısı: {gameplayData.Enemies.Count}");
                return null;
            }

            EnemySpawnData spawnData = gameplayData.Enemies[index];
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
                Debug.Log($"[{nameof(GameManager)}] Sıralı düşman oluşturuldu [{index + 1}/{gameplayData.Enemies.Count}]: {(dataSO != null ? dataSO.name : "İsimsiz SO")} -> Pozisyon: {spawnPosition}");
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

            List<Enemy> createdEnemies = new List<Enemy>(gameplayData.Enemies.Count);
            for (int i = 0; i < gameplayData.Enemies.Count; i++)
            {
                Enemy enemy = CreateEnemyAtIndex(i);
                if (enemy != null)
                {
                    createdEnemies.Add(enemy);
                }
            }

            _currentEnemyIndex = gameplayData.Enemies.Count;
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

            float previousDelay = 0f;
            for (int i = 0; i < gameplayData.Enemies.Count; i++)
            {
                EnemySpawnData spawnData = gameplayData.Enemies[i];
                float waitTime = defaultInterval;

                if (useConfiguredDelays && spawnData != null)
                {
                    float targetDelay = spawnData.SpawnDelay;
                    waitTime = Mathf.Max(0f, targetDelay - previousDelay);
                    previousDelay = targetDelay;
                }

                if (waitTime > 0f)
                {
                    yield return new WaitForSeconds(waitTime);
                }

                CreateEnemyAtIndex(i);
                _currentEnemyIndex = i + 1;
                OnEnemySpawnProgress?.Invoke(_currentEnemyIndex, gameplayData.Enemies.Count);
            }

            _currentEnemyIndex = gameplayData.Enemies.Count;
            _enemySpawnCoroutine = null;
            OnAllEnemiesSpawned?.Invoke();
        }
        #endregion
    }
}
