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

        GameObject DefaultTowerPrefab { get; }
        TowerDataSO DefaultTowerDataSO { get; }

        GameObject DefaultEnemyPrefab { get; }
        EnemyDataSO DefaultEnemyDataSO { get; }

        IReadOnlyList<Vector3> TowerSpawnPositions { get; }
        IReadOnlyList<Vector3> EnemySpawnPositions { get; }

        IReadOnlyList<TowerSpawnData> Towers { get; }
        IReadOnlyList<EnemySpawnData> Enemies { get; }

        TowerData GetDefaultTowerDataClone();
        EnemyData GetDefaultEnemyDataClone();

        TowerSpawnData GetTowerSpawnData(int index);
        EnemySpawnData GetEnemySpawnData(int index);
    }
}

