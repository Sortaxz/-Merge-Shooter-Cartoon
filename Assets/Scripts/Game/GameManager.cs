using UnityEngine;
using Game.Data;

namespace Game
{
    public class GameManager : MonoBehaviour
    {
        [Header("Prefabs")]
        [SerializeField] private GameObject towerPrefab;
        [SerializeField] private GameObject enemyPrefab;

        [Header("Data Templates (Scriptable Objects)")]
        [SerializeField] private TowerDataSO towerDataSO;
        [SerializeField] private EnemyDataSO enemyDataSO;

        [Header("Grid")]
        [SerializeField] private Transform mergeGridTransform;

        public GameFactory GameFactory { get; private set; }

        private void Awake()
        {
            GameFactory = new GameFactory(mergeGridTransform);
        }

        private void Start()
        {
            // Örnek kullanım:
            if (towerPrefab != null && enemyPrefab != null)
            {
                // ScriptableObject'ten klonlanan bağımsız veri sınıfları ile objeleri oluşturuyoruz
                Tower myTower = GameFactory.CreateTower(towerPrefab, towerDataSO);
                Enemy myEnemy = GameFactory.CreateEnemy(enemyPrefab, enemyDataSO);

                // Veri değişse bile ScriptableObject asset'indeki orijinal veriler korunur:
                if (myTower != null && myTower.Data != null)
                {
                    myTower.Data.CurrentHealth -= 15f;
                    Debug.Log($"Kule canı azaltıldı. Yeni can: {myTower.Data.CurrentHealth}. SO'daki şablon veri değişmedi!");
                }
            }
            else
            {
                Debug.LogWarning("Prefab'lar GameManager üzerinde atanmamış!");
            }
        }
    }
}
