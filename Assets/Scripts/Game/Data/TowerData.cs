using System;
using UnityEngine;

namespace Game.Data
{
    [Serializable]
    public class TowerData : BaseData
    {
        [SerializeField] private float damage;
        [SerializeField] private float attackRange;
        [SerializeField] private float attackSpeed;

        public float Damage { get => damage; set => damage = value; }
        public float AttackRange { get => attackRange; set => attackRange = value; }
        public float AttackSpeed { get => attackSpeed; set => attackSpeed = value; }

        public override BaseData Clone()
        {
            // Yeni ve bağımsız bir TowerData nesnesi üretir
            return (TowerData)MemberwiseClone();
        }

        public TowerData CloneData()
        {
            return (TowerData)MemberwiseClone();
        }
    }
}
