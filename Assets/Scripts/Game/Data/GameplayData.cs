using System.Collections.Generic;
using UnityEngine;

namespace Game.Data
{
    /// <summary>
    /// Gameplay esnasında sahnede oluşturulacak Kule (Tower) ve Düşman (Enemy)
    /// prefab'lerini, veri şablonlarını (Data SO) ve pozisyon değerlerini barındıran ScriptableObject.
    /// Tek Sorumluluk Prensibi (SRP) gereği sadece gameplay veri konfigürasyonunu yönetir.
    /// </summary>
    [CreateAssetMenu(fileName = "NewGameplayData", menuName = "Game/Data/Gameplay Data")]
    public class GameplayData : ScriptableObject, IGameplayData
    {
        [Header("General Gameplay Settings")]
        [Tooltip("Bölüm veya gameplay senaryosunun adı / kimliği.")]
        [SerializeField] private string gameplayId = "DefaultGameplay";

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

        // Properties
        public string GameplayId
        {
            get => gameplayId;
            set => gameplayId = value;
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
        /// İndeksteki TowerSpawnData öğesini döner.
        /// </summary>
        public TowerSpawnData GetTowerSpawnData(int index)
        {
            if (towers != null && index >= 0 && index < towers.Count)
                return towers[index];
            return null;
        }

        /// <summary>
        /// İndeksteki EnemySpawnData öğesini döner.
        /// </summary>
        public EnemySpawnData GetEnemySpawnData(int index)
        {
            if (enemies != null && index >= 0 && index < enemies.Count)
                return enemies[index];
            return null;
        }
    }
}
