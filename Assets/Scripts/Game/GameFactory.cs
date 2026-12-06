using System;
using System.Collections.Generic;
using UnityEngine;
using Game.Data;
using Interfaces.Factories;

namespace Game
{
    /// <summary>
    /// Kule (Tower) ve Düşman (Enemy) nesnelerinin üretimini, şablon verilerinin klonlanarak atanmasını
    /// ve üretilen nesnelerin türlerine göre takip edilmesini sağlayan ana fabrika sınıfı.
    /// </summary>
    public class GameFactory : IGameFactory
    {
        private readonly Factory<Tower> _towerFactory;
        private readonly Factory<Enemy> _enemyFactory;
        private Transform _mergeGridTransform;
        private Transform[] _gridSlots;

        #region Created Object Tracking Lists
        private readonly List<Tower> _createdTowers = new List<Tower>();
        private readonly List<Enemy> _createdEnemies = new List<Enemy>();

        public IReadOnlyList<Tower> CreatedTowers => _createdTowers;
        public IReadOnlyList<Enemy> CreatedEnemies => _createdEnemies;

        public int TowerCount => _createdTowers.Count;
        public int EnemyCount => _createdEnemies.Count;
        #endregion

        #region Events (Observer Pattern)
        public event Action<Tower> OnTowerCreated;
        public event Action<Enemy> OnEnemyCreated;
        public event Action<Tower> OnTowerRemoved;
        public event Action<Enemy> OnEnemyRemoved;
        #endregion

        #region Grid Configuration
        public Transform[] GridSlots
        {
            get => _gridSlots;
            set => _gridSlots = value;
        }

        public Transform MergeGridTransform
        {
            get
            {
                if (_mergeGridTransform == null)
                {
                    GameObject gridObj = GameObject.Find("MergeGrid");
                    if (gridObj != null)
                    {
                        _mergeGridTransform = gridObj.transform;
                    }
                }
                return _mergeGridTransform;
            }
            set => _mergeGridTransform = value;
        }
        #endregion

        #region Constructors
        public GameFactory(Transform mergeGrid = null)
        {
            _towerFactory = new Factory<Tower>();
            _enemyFactory = new Factory<Enemy>();
            _mergeGridTransform = mergeGrid;
            
        }

        public GameFactory(Transform[] gridSlots)
        {
            _towerFactory = new Factory<Tower>();
            _enemyFactory = new Factory<Enemy>();
            _gridSlots = gridSlots;
        }
        #endregion

        #region Grid Search & Validation Methods
        /// <summary>
        /// Grid üzerindeki tüm slotları sırayla tarar ve boş olan ilk slotu döner.
        /// </summary>
        public Transform GetEmptyGridSlot()
        {
            // 1. Doğrudan slot dizisi atanmışsa onu kontrol et
            if (_gridSlots != null && _gridSlots.Length > 0)
            {
                for (int i = 0; i < _gridSlots.Length; i++)
                {
                    Transform slot = _gridSlots[i];
                    if (slot != null && IsSlotEmpty(slot))
                    {
                        return slot;
                    }
                }
                return null;
            }

            // 2. MergeGrid kök objesi varsa hiyerarşiyi tara
            Transform grid = MergeGridTransform;
            if (grid == null)
            {
                Debug.LogWarning($"[{nameof(GameFactory)}] MergeGrid objesi sahnede bulunamadı!");
                return null;
            }

            Transform[] allChildren = grid.GetComponentsInChildren<Transform>(true);
            List<Transform> candidateSlots = new List<Transform>();

            // Öncelikli olarak isminde "Slot" geçen nesneleri topla
            for (int i = 0; i < allChildren.Length; i++)
            {
                Transform t = allChildren[i];
                if (t == grid) continue;
                if (t.name.IndexOf("Slot", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    candidateSlots.Add(t);
                }
            }

            // Eğer "Slot" isminde bulunamazsa, UI container olmayan leaf nesneleri topla
            if (candidateSlots.Count == 0)
            {
                for (int i = 0; i < allChildren.Length; i++)
                {
                    Transform t = allChildren[i];
                    if (t == grid) continue;
                    if (t.GetComponent<UnityEngine.UI.LayoutGroup>() == null &&
                        t.GetComponent<UnityEngine.UI.ScrollRect>() == null &&
                        !t.name.Equals("Viewport", StringComparison.OrdinalIgnoreCase) &&
                        !t.name.Equals("Content", StringComparison.OrdinalIgnoreCase))
                    {
                        candidateSlots.Add(t);
                    }
                }
            }

            for (int i = 0; i < candidateSlots.Count; i++)
            {
                Transform slot = candidateSlots[i];
                if (IsSlotEmpty(slot))
                {
                    return slot;
                }
            }

            return null;
        }

        /// <summary>
        /// Tüm sistem için tek ortak slot doluluk sorgusu (B13).
        /// Dekoratif alt objeler (seçim çerçevesi, efekt, ikon) slotu dolu saymaz; yalnızca canlı ve aktif bir Tower slotu işgal eder.
        /// </summary>
        public static Tower GetOccupyingTower(Transform slot)
        {
            if (slot == null) return null;

            Tower[] towers = slot.GetComponentsInChildren<Tower>(includeInactive: false);
            for (int i = 0; i < towers.Length; i++)
            {
                Tower t = towers[i];
                if (t != null && t.gameObject.activeInHierarchy &&
                    (t.HealthController == null || !t.HealthController.IsDead))
                {
                    return t;
                }
            }

            return null;
        }

        /// <summary>
        /// Tüm sistem için tek ortak slot boşluk kuralı (B13).
        /// </summary>
        public static bool IsSlotEmptyShared(Transform slot)
        {
            if (slot == null) return false;
            return GetOccupyingTower(slot) == null;
        }

        /// <summary>
        /// Verilen slotun kule yerleşimi için boş olup olmadığını kontrol eder.
        /// </summary>
        public bool IsSlotEmpty(Transform slot)
        {
            return IsSlotEmptyShared(slot);
        }
        #endregion

        #region Tower Creation Methods
        /// <summary>
        /// TowerSpawnData konfigürasyonunu kullanarak kule üretir.
        /// Slot indeksi belirtilmişse ilgili slota, yoksa boş slota veya dünya pozisyonuna yerleştirir.
        /// </summary>
        public Tower CreateTower(TowerSpawnData spawnData, Transform targetSlot = null)
        {
            if (spawnData == null)
            {
                Debug.LogWarning($"[{nameof(GameFactory)}] CreateTower çağrıldı ancak TowerSpawnData null!");
                return null;
            }

            if (spawnData.Prefab == null)
            {
                Debug.LogWarning($"[{nameof(GameFactory)}] CreateTower: TowerSpawnData içerisindeki Prefab null!");
                return null;
            }

            Transform slot = targetSlot;
            if (slot == null && spawnData.GridSlotIndex >= 0 && _gridSlots != null && spawnData.GridSlotIndex < _gridSlots.Length)
            {
                slot = _gridSlots[spawnData.GridSlotIndex];
            }

            // Slot bulunabildiyse slot içine yerleştir
            if (slot != null)
            {
                return CreateTower(spawnData.Prefab, spawnData.DataSO, slot);
            }

            // Slot yoksa dünya pozisyonunda kule oluştur
            if (spawnData.Position != Vector3.zero)
            {
                return CreateTower(spawnData.Prefab, spawnData.DataSO, spawnData.Position, Quaternion.identity);
            }

            // Son çare olarak boş slot bulmaya çalış
            return CreateTower(spawnData.Prefab, spawnData.DataSO, (Transform)null);
        }

        public Tower CreateTower(GameObject prefab, Transform targetSlot = null)
        {
            return CreateTower(prefab, null, targetSlot);
        }

        /// <summary>
        /// Belirtilen slot içine kule oluşturur ve verisini klonlayarak başlatır.
        /// </summary>
        public Tower CreateTower(GameObject prefab, TowerDataSO dataSO, Transform targetSlot = null)
        {
            if (prefab == null)
            {
                Debug.LogWarning($"[{nameof(GameFactory)}] CreateTower çağrıldı ancak prefab null!");
                return null;
            }

            Transform slot = targetSlot != null ? targetSlot : GetEmptyGridSlot();
            if (slot == null)
            {
                Debug.LogWarning($"[{nameof(GameFactory)}] MergeGrid üzerinde boş slot bulunamadı! Kule oluşturulamadı.");
                return null;
            }

            Tower tower = _towerFactory.Create(prefab, slot);
            if (tower != null)
            {
                AlignTowerToSlot(tower);

                if (dataSO != null)
                {
                    tower.Initialize(dataSO.GetClonedData());
                }

                RegisterTower(tower);
            }

            return tower;
        }

        /// <summary>
        /// Slot bağımsız olarak dünya uzayında (world position) kule oluşturur.
        /// </summary>
        public Tower CreateTower(GameObject prefab, TowerDataSO dataSO, Vector3 position, Quaternion rotation, Transform parent = null)
        {
            if (prefab == null)
            {
                Debug.LogWarning($"[{nameof(GameFactory)}] CreateTower çağrıldı ancak prefab null!");
                return null;
            }

            Tower tower = _towerFactory.Create(prefab, position, rotation, parent);
            if (tower != null)
            {
                if (dataSO != null)
                {
                    tower.Initialize(dataSO.GetClonedData());
                }

                RegisterTower(tower);
            }

            return tower;
        }

        private void AlignTowerToSlot(Tower tower)
        {
            if (tower.transform is RectTransform rect)
            {
                rect.anchoredPosition = Vector2.zero;
                rect.localPosition = Vector3.zero;
                rect.localRotation = Quaternion.identity;
                rect.localScale = Vector3.one;
            }
            else
            {
                tower.transform.localPosition = Vector3.zero;
                tower.transform.localRotation = Quaternion.identity;
                tower.transform.localScale = Vector3.one;
            }
        }

        private void RegisterTower(Tower tower)
        {
            if (tower == null) return;
            if (!_createdTowers.Contains(tower))
            {
                _createdTowers.Add(tower);
                OnTowerCreated?.Invoke(tower);
            }
        }
        #endregion

        #region Enemy Creation Methods
        public Enemy CreateEnemy(GameObject prefab)
        {
            return CreateEnemy(prefab, null, Vector3.zero, Quaternion.identity);
        }

        public Enemy CreateEnemy(GameObject prefab, EnemyDataSO dataSO)
        {
            return CreateEnemy(prefab, dataSO, Vector3.zero, Quaternion.identity);
        }

        /// <summary>
        /// Belirtilen pozisyon ve rotasyonda düşman oluşturur ve verisini klonlayarak başlatır.
        /// </summary>
        public Enemy CreateEnemy(GameObject prefab, EnemyDataSO dataSO, Vector3 position, Quaternion rotation)
        {
            return CreateEnemy(prefab, dataSO, position, rotation, null);
        }

        public Enemy CreateEnemy(GameObject prefab, EnemyDataSO dataSO, Vector3 position, Quaternion rotation, Transform parent = null)
        {
            if (prefab == null)
            {
                Debug.LogWarning($"[{nameof(GameFactory)}] CreateEnemy çağrıldı ancak prefab null!");
                return null;
            }

            // Canvas tespiti: parent verilmemişse Canvas veya MergeGrid'in ebeveyni altına yerleştir
            Transform targetParent = parent;
            if (targetParent == null)
            {
                if (_mergeGridTransform != null && _mergeGridTransform.parent != null)
                {
                    targetParent = _mergeGridTransform.parent;
                }
                else
                {
                    Canvas canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
                    if (canvas != null)
                    {
                        targetParent = canvas.transform;
                    }
                }
            }

            Enemy enemy = _enemyFactory.Create(prefab, position, rotation, targetParent);
            if (enemy != null)
            {
                if (enemy.transform is RectTransform rect)
                {
                    rect.anchoredPosition = position;
                    rect.localScale = Vector3.one;
                }

                if (dataSO != null)
                {
                    enemy.Initialize(dataSO.GetClonedData());
                }

                RegisterEnemy(enemy);
            }

            return enemy;
        }

        /// <summary>
        /// EnemySpawnData konfigürasyonunu kullanarak düşman üretir.
        /// </summary>
        public Enemy CreateEnemy(EnemySpawnData spawnData)
        {
            return CreateEnemy(spawnData, null);
        }

        public Enemy CreateEnemy(EnemySpawnData spawnData, Transform parent = null)
        {
            if (spawnData == null)
            {
                Debug.LogWarning($"[{nameof(GameFactory)}] CreateEnemy çağrıldı ancak EnemySpawnData null!");
                return null;
            }

            if (spawnData.Prefab == null)
            {
                Debug.LogWarning($"[{nameof(GameFactory)}] CreateEnemy: EnemySpawnData içerisindeki Prefab null!");
                return null;
            }

            return CreateEnemy(spawnData.Prefab, spawnData.DataSO, spawnData.SpawnPosition, spawnData.SpawnRotation, parent);
        }

        private void RegisterEnemy(Enemy enemy)
        {
            _createdEnemies.Add(enemy);
            OnEnemyCreated?.Invoke(enemy);
        }
        #endregion

        #region Tower Retrieval Methods
        public IReadOnlyList<Tower> GetCreatedTowers()
        {
            return _createdTowers;
        }

        public List<Tower> GetAllTowers(bool onlyActive = false)
        {
            List<Tower> result = new List<Tower>(_createdTowers.Count);
            for (int i = 0; i < _createdTowers.Count; i++)
            {
                Tower tower = _createdTowers[i];
                if (tower == null) continue;

                if (!onlyActive || tower.gameObject.activeInHierarchy)
                {
                    result.Add(tower);
                }
            }
            return result;
        }

        public Tower GetTowerByIndex(int index)
        {
            if (index >= 0 && index < _createdTowers.Count)
            {
                Tower tower = _createdTowers[index];
                if (tower != null) return tower;
            }
            return null;
        }

        public Tower GetTowerById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;

            for (int i = 0; i < _createdTowers.Count; i++)
            {
                Tower tower = _createdTowers[i];
                if (tower != null && tower.Data != null && tower.Data.Id == id)
                {
                    return tower;
                }
            }
            return null;
        }

        public bool TryGetTower(string id, out Tower tower)
        {
            tower = GetTowerById(id);
            return tower != null;
        }

        public List<Tower> GetTowersByName(string entityName)
        {
            List<Tower> result = new List<Tower>();
            if (string.IsNullOrEmpty(entityName)) return result;

            for (int i = 0; i < _createdTowers.Count; i++)
            {
                Tower tower = _createdTowers[i];
                if (tower != null && tower.Data != null && tower.Data.EntityName.Equals(entityName, StringComparison.OrdinalIgnoreCase))
                {
                    result.Add(tower);
                }
            }
            return result;
        }

        public Tower GetTowerAtSlot(Transform slot)
        {
            return GetOccupyingTower(slot);
        }

        public List<Tower> GetTowers(Predicate<Tower> predicate)
        {
            List<Tower> result = new List<Tower>();
            if (predicate == null) return result;

            for (int i = 0; i < _createdTowers.Count; i++)
            {
                Tower tower = _createdTowers[i];
                if (tower != null && predicate(tower))
                {
                    result.Add(tower);
                }
            }
            return result;
        }
        #endregion

        #region Enemy Retrieval Methods
        public IReadOnlyList<Enemy> GetCreatedEnemies()
        {
            return _createdEnemies;
        }

        public List<Enemy> GetAllEnemies(bool onlyActive = false)
        {
            List<Enemy> result = new List<Enemy>(_createdEnemies.Count);
            for (int i = 0; i < _createdEnemies.Count; i++)
            {
                Enemy enemy = _createdEnemies[i];
                if (enemy == null) continue;

                if (!onlyActive || enemy.gameObject.activeInHierarchy)
                {
                    result.Add(enemy);
                }
            }
            return result;
        }

        public Enemy GetEnemyByIndex(int index)
        {
            if (index >= 0 && index < _createdEnemies.Count)
            {
                Enemy enemy = _createdEnemies[index];
                if (enemy != null) return enemy;
            }
            return null;
        }

        public Enemy GetEnemyById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;

            for (int i = 0; i < _createdEnemies.Count; i++)
            {
                Enemy enemy = _createdEnemies[i];
                if (enemy != null && enemy.Data != null && enemy.Data.Id == id)
                {
                    return enemy;
                }
            }
            return null;
        }

        public bool TryGetEnemy(string id, out Enemy enemy)
        {
            enemy = GetEnemyById(id);
            return enemy != null;
        }

        public List<Enemy> GetEnemiesByName(string entityName)
        {
            List<Enemy> result = new List<Enemy>();
            if (string.IsNullOrEmpty(entityName)) return result;

            for (int i = 0; i < _createdEnemies.Count; i++)
            {
                Enemy enemy = _createdEnemies[i];
                if (enemy != null && enemy.Data != null && enemy.Data.EntityName.Equals(entityName, StringComparison.OrdinalIgnoreCase))
                {
                    result.Add(enemy);
                }
            }
            return result;
        }

        public List<Enemy> GetEnemies(Predicate<Enemy> predicate)
        {
            List<Enemy> result = new List<Enemy>();
            if (predicate == null) return result;

            for (int i = 0; i < _createdEnemies.Count; i++)
            {
                Enemy enemy = _createdEnemies[i];
                if (enemy != null && predicate(enemy))
                {
                    result.Add(enemy);
                }
            }
            return result;
        }
        #endregion

        #region Generic Type Retrieval
        public List<T> GetCreatedObjects<T>() where T : Component
        {
            if (typeof(T) == typeof(Tower))
            {
                return _createdTowers as List<T>;
            }
            if (typeof(T) == typeof(Enemy))
            {
                return _createdEnemies as List<T>;
            }

            Debug.LogWarning($"[{nameof(GameFactory)}] '{typeof(T).Name}' tipinde takip edilen bir liste bulunmuyor.");
            return new List<T>();
        }
        #endregion

        #region Cleanup & Removal Methods
        public bool RemoveTower(Tower tower)
        {
            if (tower == null) return false;
            bool removed = _createdTowers.Remove(tower);
            if (removed)
            {
                OnTowerRemoved?.Invoke(tower);
            }
            return removed;
        }

        public bool RemoveEnemy(Enemy enemy)
        {
            if (enemy == null) return false;
            bool removed = _createdEnemies.Remove(enemy);
            if (removed)
            {
                OnEnemyRemoved?.Invoke(enemy);
            }
            return removed;
        }

        public void CleanupDestroyedObjects()
        {
            _createdTowers.RemoveAll(t => t == null || !t.gameObject.activeSelf || (t.HealthController != null && t.HealthController.IsDead));
            _createdEnemies.RemoveAll(e => e == null || !e.gameObject.activeSelf || (e.HealthController != null && e.HealthController.IsDead));
        }

        public void ClearTowers(bool destroyGameObjects = false)
        {
            if (destroyGameObjects)
            {
                for (int i = 0; i < _createdTowers.Count; i++)
                {
                    Tower tower = _createdTowers[i];
                    if (tower != null)
                    {
                        UnityEngine.Object.Destroy(tower.gameObject);
                    }
                }
            }
            _createdTowers.Clear();
        }

        public void ClearEnemies(bool destroyGameObjects = false)
        {
            if (destroyGameObjects)
            {
                for (int i = 0; i < _createdEnemies.Count; i++)
                {
                    Enemy enemy = _createdEnemies[i];
                    if (enemy != null)
                    {
                        UnityEngine.Object.Destroy(enemy.gameObject);
                    }
                }
            }
            _createdEnemies.Clear();
        }

        public void ClearAll(bool destroyGameObjects = false)
        {
            ClearTowers(destroyGameObjects);
            ClearEnemies(destroyGameObjects);
        }
        #endregion
    }
}
