using System;
using UnityEngine;

namespace Game.Data
{
    [Serializable]
    public class EnemyData : BaseData
    {
        [SerializeField] private float moveSpeed;
        [SerializeField] private float damage;

        public float MoveSpeed { get => moveSpeed; set => moveSpeed = value; }
        public float Damage { get => damage; set => damage = value; }

        public override BaseData Clone()
        {
            // Yeni ve bağımsız bir EnemyData nesnesi üretir
            return (EnemyData)MemberwiseClone();
        }

        public EnemyData CloneData()
        {
            return (EnemyData)MemberwiseClone();
        }
    }
}
