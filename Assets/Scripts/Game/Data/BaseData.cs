using System;
using UnityEngine;

namespace Game.Data
{
    [Serializable]
    public abstract class BaseData
    {
        [SerializeField] private string id;
        [SerializeField] private string entityName;
        [SerializeField] private float maxHealth;
        [SerializeField] private float currentHealth;

        public string Id { get => id; set => id = value; }
        public string EntityName { get => entityName; set => entityName = value; }
        public float MaxHealth { get => maxHealth; set => maxHealth = value; }
        public float CurrentHealth { get => currentHealth; set => currentHealth = value; }

        /// <summary>
        /// Verilerin kopyasını yeni bir nesne olarak döndürür.
        /// Böylece ScriptableObject veya kaynak veri nesnesindeki orijinal değerler korunur.
        /// </summary>
        public abstract BaseData Clone();
    }
}
