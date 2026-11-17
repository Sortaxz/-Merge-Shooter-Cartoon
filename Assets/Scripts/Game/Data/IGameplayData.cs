using System.Collections.Generic;
using UnityEngine;

namespace Game.Data
{
    /// <summary>
    /// Gameplay konfigürasyon verilerine erişim sağlayan soyut arayüz (Dependency Inversion & Interface Segregation).
    /// Bu sayede sistemler doğrudan ScriptableObject yapısına sıkı sıkıya bağlı kalmaz.
    /// </summary>
    public interface IGameplayData
    {
        string GameplayId { get; }

        /// <summary>
        /// Seviyede üretilecek toplam kule adedi.
        /// </summary>
        int TowerCount { get; set; }

        /// <summary>
        /// Seviyede üretilecek toplam düşman adedi.
        /// </summary>
        int EnemyCount { get; set; }

        /// <summary>
        /// Seviyedeki toplam düşman dalgası sayısı (Wave Count).
        /// </summary>
        int WaveCount { get; set; }

        GameObject DefaultTowerPrefab { get; }
        TowerDataSO DefaultTowerDataSO { get; }

        GameObject DefaultEnemyPrefab { get; }
        EnemyDataSO DefaultEnemyDataSO { get; }

        IReadOnlyList<Vector3> TowerSpawnPositions { get; }
        IReadOnlyList<Vector3> EnemySpawnPositions { get; }

        IReadOnlyList<TowerSpawnData> Towers { get; }
        IReadOnlyList<EnemySpawnData> Enemies { get; }

        /// <summary>
        /// Seviye için tanımlanan TowerCount adedine göre seçilmiş aktif kule veri listesi.
        /// </summary>
        IReadOnlyList<TowerSpawnData> GetActiveTowers();

        /// <summary>
        /// Seviye için tanımlanan EnemyCount adedine göre seçilmiş aktif düşman veri listesi.
        /// </summary>
        IReadOnlyList<EnemySpawnData> GetActiveEnemies();

        TowerData GetDefaultTowerDataClone();
        EnemyData GetDefaultEnemyDataClone();

        TowerSpawnData GetTowerSpawnData(int index);
        EnemySpawnData GetEnemySpawnData(int index);
    }
}
