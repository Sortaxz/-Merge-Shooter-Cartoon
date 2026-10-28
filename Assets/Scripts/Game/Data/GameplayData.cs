using System.Collections.Generic;
using UnityEngine;

namespace Game.Data
{
    /// <summary>
    /// Gameplay esnasında sahnede oluşturulacak Kule (Tower) ve Düşman (Enemy)
    /// prefab'lerini, veri şablonlarını (Data SO), seviye üretim miktarlarını ve pozisyon değerlerini barındıran ScriptableObject.
    /// Tek Sorumluluk Prensibi (SRP) gereği sadece gameplay veri konfigürasyonunu yönetir.
    /// </summary>
    [CreateAssetMenu(fileName = "NewGameplayData", menuName = "Game/Data/Gameplay Data")]
    public class GameplayData : ScriptableObject, IGameplayData
    {
        [Header("General Gameplay Settings")]
        [Tooltip("Bölüm veya gameplay senaryosunun adı / kimliği.")]
        [SerializeField] private string gameplayId = "DefaultGameplay";

        [Header("Level Spawn Quantities")]
        [Tooltip("Bu seviye/bölüm içerisinde oluşturulacak toplam kule sayısı. towers listesinden bu adette kule verisi kullanılır.")]
        [Min(0)]
        [SerializeField] private int towerCount = 10;

        [Tooltip("Bu seviye/bölüm içerisinde oluşturulacak toplam düşman sayısı. enemies listesinden bu adette düşman verisi kullanılır.")]
        [Min(0)]
        [SerializeField] private int enemyCount = 10;

        [Header("Default Tower Settings")]
        [Tooltip("Varsayılan kule prefabı.")]
        [SerializeField] private GameObject defaultTowerPrefab;
        [Tooltip("Varsayılan kule veri şablonu (SO).")]
        [SerializeField] private TowerDataSO defaultTowerDataSO;

        [Header("Default Enemy Settings")]
        [Tooltip("Varsayılan düşman prefabı.")]
        [SerializeField] private GameObject defaultEnemyPrefab;
        [Tooltip("Varsayılan düşman veri şablonu (SO).")]
        [SerializeField] private EnemyDataSO defaultEnemyDataSO;

        [Header("Predefined Position Values")]
        [Tooltip("Kulelerin konumlandırılabileceği varsayılan pozisyon değerleri.")]
        [SerializeField] private Vector3[] towerSpawnPositions;

        [Tooltip("Düşmanların doğabileceği varsayılan spawn pozisyon değerleri.")]
        [SerializeField] private Vector3[] enemySpawnPositions;

        [Header("Tower Spawn Configurations")]
        [Tooltip("Gameplay başladığında veya akış sırasında oluşturulacak kulelerin prefab, veri ve pozisyon listesi.")]
        [SerializeField] private List<TowerSpawnData> towers = new List<TowerSpawnData>();

        [Header("Enemy Spawn Configurations")]
        [Tooltip("Gameplay esnasında doğacak düşmanların prefab, veri, pozisyon ve gecikme listesi.")]
        [SerializeField] private List<EnemySpawnData> enemies = new List<EnemySpawnData>();

        #region Properties
        public string GameplayId
        {
            get => gameplayId;
            set => gameplayId = value;
        }

        /// <summary>
        /// Bu seviyede oluşturulacak toplam kule sayısı.
        /// Eğer towerCount 0 veya daha küçükse güvenli olarak towers listesinin eleman sayısı döner.
        /// </summary>
        public int TowerCount
        {
            get => towerCount > 0 ? towerCount : (towers != null ? towers.Count : 0);
            set => towerCount = Mathf.Max(0, value);
        }

        /// <summary>
        /// Bu seviyede oluşturulacak toplam düşman sayısı.
        /// Eğer enemyCount 0 veya daha küçükse güvenli olarak enemies listesinin eleman sayısı döner.
        /// </summary>
        public int EnemyCount
        {
            get => enemyCount > 0 ? enemyCount : (enemies != null ? enemies.Count : 0);
            set => enemyCount = Mathf.Max(0, value);
        }

        public GameObject DefaultTowerPrefab
        {
            get => defaultTowerPrefab;
            set => defaultTowerPrefab = value;
        }

        public TowerDataSO DefaultTowerDataSO
        {
            get => defaultTowerDataSO;
            set => defaultTowerDataSO = value;
        }

        public GameObject DefaultEnemyPrefab
        {
            get => defaultEnemyPrefab;
            set => defaultEnemyPrefab = value;
        }

        public EnemyDataSO DefaultEnemyDataSO
        {
            get => defaultEnemyDataSO;
            set => defaultEnemyDataSO = value;
        }

        public Vector3[] TowerSpawnPositions
        {
            get => towerSpawnPositions;
            set => towerSpawnPositions = value;
        }

        public Vector3[] EnemySpawnPositions
        {
            get => enemySpawnPositions;
            set => enemySpawnPositions = value;
        }

        IReadOnlyList<Vector3> IGameplayData.TowerSpawnPositions => towerSpawnPositions;
        IReadOnlyList<Vector3> IGameplayData.EnemySpawnPositions => enemySpawnPositions;

        public List<TowerSpawnData> Towers => towers;
        IReadOnlyList<TowerSpawnData> IGameplayData.Towers => towers;

        public List<EnemySpawnData> Enemies => enemies;
        IReadOnlyList<EnemySpawnData> IGameplayData.Enemies => enemies;
        #endregion

        #region Public Methods
        /// <summary>
        /// Varsayılan kule verisinin bağımsız bir kopyasını döner.
        /// </summary>
        public TowerData GetDefaultTowerDataClone()
        {
            return defaultTowerDataSO != null ? defaultTowerDataSO.GetClonedData() : null;
        }

        /// <summary>
        /// Varsayılan düşman verisinin bağımsız bir kopyasını döner.
        /// </summary>
        public EnemyData GetDefaultEnemyDataClone()
        {
            return defaultEnemyDataSO != null ? defaultEnemyDataSO.GetClonedData() : null;
        }

        /// <summary>
        /// Seviye için tanımlanan kule adedi (TowerCount) sınırları içerisinde, belirtilen indekse karşılık gelen TowerSpawnData öğesini döner.
        /// Eğer indeks towers şablon listesinin boyutunu aşarsa döngüsel (modulo) olarak veri sağlar.
        /// </summary>
        public TowerSpawnData GetTowerSpawnData(int index)
        {
            if (towers == null || towers.Count == 0)
                return null;

            if (index < 0 || index >= TowerCount)
                return null;

            return towers[index % towers.Count];
        }

        /// <summary>
        /// Seviye için tanımlanan düşman adedi (EnemyCount) sınırları içerisinde, belirtilen indekse karşılık gelen EnemySpawnData öğesini döner.
        /// Eğer indeks enemies şablon listesinin boyutunu aşarsa döngüsel (modulo) olarak veri sağlar.
        /// </summary>
        public EnemySpawnData GetEnemySpawnData(int index)
        {
            if (enemies == null || enemies.Count == 0)
                return null;

            if (index < 0 || index >= EnemyCount)
                return null;

            return enemies[index % enemies.Count];
        }

        /// <summary>
        /// Seviye için tanımlanan TowerCount adedine göre seçilmiş aktif kule veri listesini döner.
        /// </summary>
        public List<TowerSpawnData> GetActiveTowers()
        {
            int count = TowerCount;
            List<TowerSpawnData> result = new List<TowerSpawnData>(count);
            if (towers == null || towers.Count == 0)
                return result;

            for (int i = 0; i < count; i++)
            {
                result.Add(towers[i % towers.Count]);
            }
            return result;
        }

        /// <summary>
        /// Seviye için tanımlanan EnemyCount adedine göre seçilmiş aktif düşman veri listesini döner.
        /// </summary>
        public List<EnemySpawnData> GetActiveEnemies()
        {
            int count = EnemyCount;
            List<EnemySpawnData> result = new List<EnemySpawnData>(count);
            if (enemies == null || enemies.Count == 0)
                return result;

            for (int i = 0; i < count; i++)
            {
                result.Add(enemies[i % enemies.Count]);
            }
            return result;
        }

        IReadOnlyList<TowerSpawnData> IGameplayData.GetActiveTowers() => GetActiveTowers();
        IReadOnlyList<EnemySpawnData> IGameplayData.GetActiveEnemies() => GetActiveEnemies();
        #endregion
    }
}
