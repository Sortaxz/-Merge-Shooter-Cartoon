using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Data
{
    /// <summary>
    /// Tek bir upgrade seviyesine ait bonus değerlerini, maliyeti ve yükseltme durumunu tutan konfigürasyon modeli.
    /// </summary>
    [Serializable]
    public class TowerUpgradeLevelConfig
    {
        [Tooltip("Upgrade seviyesi (Örn: 1, 2, 3...).")]
        [SerializeField] private int level = 1;

        [Tooltip("Bu seviyede upgrade yapılabilir mi? (false ise bu seviye atlanır veya yükseltme almaz).")]
        [SerializeField] private bool isUpgradeAvailable = true;

        [Tooltip("Bu seviyeye yükseltme yapmak için gereken altın / kaynak maliyeti.")]
        [SerializeField] private int upgradeCost = 50;

        [Header("Stat Artışları (Additive Buffs)")]
        [Tooltip("Bu seviyede kuleye eklenecek ilave maksimum can miktarı.")]
        [SerializeField] private float bonusMaxHealth = 20f;

        [Tooltip("Bu seviyede kuleye eklenecek ilave zırh / dayanıklılık.")]
        [SerializeField] private float bonusArmor = 1f;

        [Tooltip("Bu seviyede kuleye eklenecek ilave temel vuruş hasarı.")]
        [SerializeField] private float bonusDamage = 5f;

        [Tooltip("Bu seviyede kuleye eklenecek ilave saldırı menzili.")]
        [SerializeField] private float bonusAttackRange = 0.2f;

        [Tooltip("Bu seviyede kuleye eklenecek ilave atış hızı (saniyedeki vuruş sayısı).")]
        [SerializeField] private float bonusFireRate = 0.1f;

        [Tooltip("Hedef ıskalama şansındaki azalma (Örn: 2 ise %2 daha isabetli vurur).")]
        [SerializeField] private float missChanceReduction = 1f;

        [Tooltip("İlave şarjör kapasitesi (kurşun sayısı).")]
        [SerializeField] private int bonusMagazineCapacity = 2;

        [Tooltip("Şarjör doldurma süresindeki azalma (Saniye cinsinden daha hızlı dolar).")]
        [SerializeField] private float reloadDurationReduction = 0.1f;

        [Header("Görsel & Açıklama")]
        [Tooltip("Bu seviyeye ulaşıldığında kuleye verilecek özel açıklama veya yetenek ismi.")]
        [SerializeField] private string perkDescription = "Standart Performans Artışı";

        #region Properties
        public int Level => level;
        public bool IsUpgradeAvailable => isUpgradeAvailable;
        public int UpgradeCost => upgradeCost;
        public float BonusMaxHealth => bonusMaxHealth;
        public float BonusArmor => bonusArmor;
        public float BonusDamage => bonusDamage;
        public float BonusAttackRange => bonusAttackRange;
        public float BonusFireRate => bonusFireRate;
        public float MissChanceReduction => missChanceReduction;
        public int BonusMagazineCapacity => bonusMagazineCapacity;
        public float ReloadDurationReduction => reloadDurationReduction;
        public string PerkDescription => perkDescription;
        #endregion

        public TowerUpgradeLevelConfig() { }

        public TowerUpgradeLevelConfig(int level, bool isUpgradeAvailable, int upgradeCost, float bonusDamage, float bonusMaxHealth)
        {
            this.level = level;
            this.isUpgradeAvailable = isUpgradeAvailable;
            this.upgradeCost = upgradeCost;
            this.bonusDamage = bonusDamage;
            this.bonusMaxHealth = bonusMaxHealth;
        }
    }

    /// <summary>
    /// Bir kulenin kaç seviyeye kadar upgrade edilebileceğini (Max Level),
    /// hangi seviyelerin upgrade alıp almayacağını ve her seviyedeki stat artışlarını yöneten ScriptableObject.
    /// </summary>
    [CreateAssetMenu(fileName = "NewTowerUpgradeData", menuName = "Game/Data/Tower Upgrade Data")]
    public class TowerUpgradeData : ScriptableObject
    {
        [Header("Genel Upgrade Yapılandırması")]
        [Tooltip("Bu kule tipi için erişilebilir maksimum upgrade seviyesi.")]
        [SerializeField] private int maxUpgradeLevel = 5;

        [Tooltip("Her seviye için tanımlanan upgrade özellikleri ve koşulları.")]
        [SerializeField] private List<TowerUpgradeLevelConfig> levelConfigs = new List<TowerUpgradeLevelConfig>();

        #region Properties
        public int MaxUpgradeLevel
        {
            get => maxUpgradeLevel;
            set => maxUpgradeLevel = Mathf.Max(1, value);
        }

        public IReadOnlyList<TowerUpgradeLevelConfig> LevelConfigs => levelConfigs;
        #endregion

        /// <summary>
        /// Belirtilen hedef seviyeye ait konfigürasyon verisini döner.
        /// </summary>
        public TowerUpgradeLevelConfig GetConfigForLevel(int targetLevel)
        {
            if (levelConfigs == null || levelConfigs.Count == 0)
                return null;

            for (int i = 0; i < levelConfigs.Count; i++)
            {
                if (levelConfigs[i] != null && levelConfigs[i].Level == targetLevel)
                {
                    return levelConfigs[i];
                }
            }

            return null;
        }

        /// <summary>
        /// Belirtilen seviyenin upgrade alıp almadığını sorgular.
        /// </summary>
        public bool IsLevelUpgradable(int targetLevel)
        {
            if (targetLevel > maxUpgradeLevel)
                return false;

            TowerUpgradeLevelConfig config = GetConfigForLevel(targetLevel);
            if (config != null)
            {
                return config.IsUpgradeAvailable;
            }

            // Konfigürasyon tanımlanmamışsa varsayılan olarak üst limite kadar yükseltilebilir kabul edilir
            return targetLevel <= maxUpgradeLevel;
        }

        /// <summary>
        /// Bir sonraki geçerli yükseltilebilir seviyeyi bulur.
        /// Eğer arada atlanmış/upgrade almayan seviyeler varsa sıradaki aktif seviyeyi döner.
        /// </summary>
        public int GetNextAvailableUpgradeLevel(int currentLevel)
        {
            for (int next = currentLevel + 1; next <= maxUpgradeLevel; next++)
            {
                if (IsLevelUpgradable(next))
                {
                    return next;
                }
            }

            return -1; // Yükseltilebilir başka seviye kalmadı
        }

        /// <summary>
        /// Belirtilen seviyenin upgrade maliyetini döner.
        /// </summary>
        public int GetUpgradeCost(int targetLevel)
        {
            TowerUpgradeLevelConfig config = GetConfigForLevel(targetLevel);
            return config != null ? config.UpgradeCost : 0;
        }
    }
}

