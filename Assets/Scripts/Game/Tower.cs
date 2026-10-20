using UnityEngine;
using Game.Data;

namespace Game
{
    public class Tower : MonoBehaviour, IEntity
    {
        [SerializeField] private TowerData data;

        public TowerData Data => data;

        public void Initialize(TowerData towerData)
        {
            data = towerData;
            Debug.Log($"Tower '{data.EntityName}' oluşturuldu. Can: {data.CurrentHealth}/{data.MaxHealth}, Hasar: {data.Damage}");
        }

        private void Awake()
        {
            Debug.Log("Tower objesi oluşturuldu!");
        }
    }
}
