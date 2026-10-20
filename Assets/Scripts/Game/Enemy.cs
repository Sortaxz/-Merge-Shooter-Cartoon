using UnityEngine;
using Game.Data;

namespace Game
{
    public class Enemy : MonoBehaviour, IEntity
    {
        [SerializeField] private EnemyData data;

        public EnemyData Data => data;

        public void Initialize(EnemyData enemyData)
        {
            data = enemyData;
            Debug.Log($"Enemy '{data.EntityName}' oluşturuldu. Can: {data.CurrentHealth}/{data.MaxHealth}, Hasar: {data.Damage}, Hız: {data.MoveSpeed}");
        }

        private void Awake()
        {
            Debug.Log("Enemy objesi oluşturuldu!");
        }
    }
}
