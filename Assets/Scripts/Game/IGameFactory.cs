using System;
using System.Collections.Generic;
using UnityEngine;
using Game.Data;
using Game;

namespace Interfaces.Factories
{
    /// <summary>
    /// Kule ve düşman üretimini, takibini ve sorgulanmasını sağlayan fabrika arayüzü (Dependency Inversion Principle).
    /// </summary>
    public interface IGameFactory
    {
        #region Properties
        IReadOnlyList<Tower> CreatedTowers { get; }
        IReadOnlyList<Enemy> CreatedEnemies { get; }
        int TowerCount { get; }
        int EnemyCount { get; }
        Transform[] GridSlots { get; set; }
        Transform MergeGridTransform { get; set; }
        #endregion

        #region Events
        event Action<Tower> OnTowerCreated;
        event Action<Enemy> OnEnemyCreated;
        event Action<Tower> OnTowerRemoved;
        event Action<Enemy> OnEnemyRemoved;
        #endregion

        #region Tower Creation
        Tower CreateTower(TowerSpawnData spawnData, Transform targetSlot = null);
        Tower CreateTower(GameObject prefab, Transform targetSlot = null);
        Tower CreateTower(GameObject prefab, TowerDataSO dataSO, Transform targetSlot = null);
        Tower CreateTower(GameObject prefab, TowerDataSO dataSO, Vector3 position, Quaternion rotation, Transform parent = null);
        #endregion

        #region Enemy Creation
        Enemy CreateEnemy(GameObject prefab);
        Enemy CreateEnemy(GameObject prefab, EnemyDataSO dataSO);
        Enemy CreateEnemy(GameObject prefab, EnemyDataSO dataSO, Vector3 position, Quaternion rotation, Transform parent = null);
        Enemy CreateEnemy(EnemySpawnData spawnData, Transform parent = null);
        #endregion

        #region Grid Queries
        Transform GetEmptyGridSlot();
        bool IsSlotEmpty(Transform slot);
        #endregion

        #region Retrieval Methods
        IReadOnlyList<Tower> GetCreatedTowers();
        List<Tower> GetAllTowers(bool onlyActive = false);
        Tower GetTowerByIndex(int index);
        Tower GetTowerById(string id);
        List<Tower> GetTowersByName(string entityName);
        Tower GetTowerAtSlot(Transform slot);
        List<Tower> GetTowers(Predicate<Tower> predicate);
        bool TryGetTower(string id, out Tower tower);

        IReadOnlyList<Enemy> GetCreatedEnemies();
        List<Enemy> GetAllEnemies(bool onlyActive = false);
        Enemy GetEnemyByIndex(int index);
        Enemy GetEnemyById(string id);
        List<Enemy> GetEnemiesByName(string entityName);
        List<Enemy> GetEnemies(Predicate<Enemy> predicate);
        bool TryGetEnemy(string id, out Enemy enemy);

        List<T> GetCreatedObjects<T>() where T : Component;
        #endregion

        #region Management & Cleanup
        bool RemoveTower(Tower tower);
        bool RemoveEnemy(Enemy enemy);
        void CleanupDestroyedObjects();
        void ClearTowers(bool destroyGameObjects = false);
        void ClearEnemies(bool destroyGameObjects = false);
        void ClearAll(bool destroyGameObjects = false);
        #endregion
    }
}

