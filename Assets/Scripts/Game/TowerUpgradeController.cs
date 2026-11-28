using System;
using UnityEngine;
using Game.Data;

namespace Game
{
    /// <summary>
    /// Kulenin seviye atlama (Upgrade) sürecini, maksimum seviye sınırlarını,
    /// seviyenin upgrade alıp almadığını (IsLevelUpgradable) ve seviye başı stat artışlarının
    /// kuleye uygulanmasını yöneten bileşen.
    /// </summary>
    [DisallowMultipleComponent]
    public class TowerUpgradeController : MonoBehaviour
    {
        [Header("Referanslar")]
        [SerializeField] private Tower tower;

        [Header("Mevcut Upgrade Durumu")]
        [Tooltip("Kulenin mevcut upgrade seviyesi (Başlangıç: 1).")]
        [SerializeField] private int currentUpgradeLevel = 1;

        #region Events
        /// <summary>
        /// Kule başarıyla upgrade edildiğinde tetiklenir: (int newLevel, TowerUpgradeLevelConfig config).
        /// </summary>
        public event Action<int, TowerUpgradeLevelConfig> OnTowerUpgraded;

        /// <summary>
        /// Upgrade denemesi başarısız olduğunda (örn: max level, kaynak yetersiz veya upgrade kapalı): (string reason).
        /// </summary>
        public event Action<string> OnUpgradeFailed;
        #endregion

        #region Properties
        public Tower Tower => tower;
        public int CurrentUpgradeLevel => currentUpgradeLevel;
        public TowerUpgradeData UpgradeData => tower != null && tower.Data != null ? tower.Data.UpgradeData : null;
        public int MaxUpgradeLevel => UpgradeData != null ? UpgradeData.MaxUpgradeLevel : 5;
        public bool IsMaxLevel => currentUpgradeLevel >= MaxUpgradeLevel;
        #endregion

        private void Awake()
        {
            if (tower == null)
            {
                tower = GetComponent<Tower>();
            }
        }

        /// <summary>
        /// Kule oluşturulduğunda veya verisi set edildiğinde çağrılır.
        /// </summary>
        public void Initialize(Tower parentTower, int startingUpgradeLevel = 1)
        {
            tower = parentTower;
            currentUpgradeLevel = Mathf.Max(1, startingUpgradeLevel);
        }

        /// <summary>
        /// Kulenin bir sonraki seviyeye yükseltilip yükseltilemeyeceğini kontrol eder.
        /// </summary>
        public bool CanUpgrade()
        {
            if (IsMaxLevel)
                return false;

            TowerUpgradeData uData = UpgradeData;
            if (uData == null)
            {
                // UpgradeData tanımlı değilse varsayılan olarak üst limite kadar izin verilir
                return currentUpgradeLevel < MaxUpgradeLevel;
            }

            int nextLevel = uData.GetNextAvailableUpgradeLevel(currentUpgradeLevel);
            return nextLevel > currentUpgradeLevel;
        }

        /// <summary>
        /// Bir sonraki geçerli upgrade seviyesini sorgular (-1 ise yükseltilemez).
        /// </summary>
        public int GetNextUpgradeLevel()
        {
            TowerUpgradeData uData = UpgradeData;
            if (uData != null)
            {
                return uData.GetNextAvailableUpgradeLevel(currentUpgradeLevel);
            }

            return currentUpgradeLevel < MaxUpgradeLevel ? currentUpgradeLevel + 1 : -1;
        }

        /// <summary>
        /// Bir sonraki upgrade için gereken maliyeti döner.
        /// </summary>
        public int GetNextUpgradeCost()
        {
            int nextLevel = GetNextUpgradeLevel();
            if (nextLevel <= 0) return 0;

            TowerUpgradeData uData = UpgradeData;
            return uData != null ? uData.GetUpgradeCost(nextLevel) : 0;
        }

        /// <summary>
        /// Kuleyi bir sonraki seviyeye yükseltir ve stat artışlarını uygular.
        /// </summary>
        /// <returns>Upgrade başarılı olduysa true döner.</returns>
        public bool TryUpgrade()
        {
            if ((GameManager.Instance != null && GameManager.Instance.IsGamePaused) || Time.timeScale <= 0f)
                return false;

            if (!CanUpgrade())
            {
                string reason = IsMaxLevel ? "Kule zaten maksimum upgrade seviyesinde!" : "Bu seviyede yükseltme mevcut değil!";
                OnUpgradeFailed?.Invoke(reason);
                Debug.LogWarning($"[{nameof(TowerUpgradeController)}] Upgrade başarısız: {reason}");
                return false;
            }

            int nextLevel = GetNextUpgradeLevel();
            TowerUpgradeData uData = UpgradeData;
            TowerUpgradeLevelConfig config = uData != null ? uData.GetConfigForLevel(nextLevel) : null;

            ApplyUpgrade(nextLevel, config);
            return true;
        }

        /// <summary>
        /// Upgrade seviyesini doğrudan uygular ve kule verisini güçlendirir.
        /// </summary>
        public void ApplyUpgrade(int targetLevel, TowerUpgradeLevelConfig config)
        {
            currentUpgradeLevel = targetLevel;
            TowerData data = tower != null ? tower.Data : null;

            if (data != null && config != null)
            {
                // Can artışı (HealthController ile senkron)
                if (config.BonusMaxHealth > 0f)
                {
                    if (tower.HealthController != null)
                    {
                        tower.HealthController.IncreaseMaxHealth(config.BonusMaxHealth, healDifference: true);
                    }
                    else
                    {
                        data.MaxHealth += config.BonusMaxHealth;
                        data.CurrentHealth += config.BonusMaxHealth;
                    }
                }

                // Zırh artışı
                if (config.BonusArmor > 0f)
                {
                    if (tower.HealthController != null)
                    {
                        tower.HealthController.IncreaseArmor(config.BonusArmor);
                    }
                    else
                    {
                        data.Armor += config.BonusArmor;
                    }
                }

                // Saldırı statları
                data.Damage += config.BonusDamage;
                data.AttackRange += config.BonusAttackRange;
                data.FireRate = Mathf.Max(0.01f, data.FireRate + config.BonusFireRate);
                data.MissChance = Mathf.Clamp(data.MissChance - config.MissChanceReduction, 0f, 100f);
                data.MagazineCapacity += config.BonusMagazineCapacity;
                data.ReloadDuration = Mathf.Max(0.1f, data.ReloadDuration - config.ReloadDurationReduction);

                // CombatController şarjörünü yeni kapasiteye göre yenile
                if (tower.CombatController != null)
                {
                    tower.CombatController.InitializeAmmo();
                }

                Debug.Log($"[{nameof(TowerUpgradeController)}] {gameObject.name} Lv.{currentUpgradeLevel} seviyesine yükseltildi! Bonus Hasar: +{config.BonusDamage}, Bonus Can: +{config.BonusMaxHealth}, Perk: '{config.PerkDescription}'");
            }
            else
            {
                Debug.Log($"[{nameof(TowerUpgradeController)}] {gameObject.name} Lv.{currentUpgradeLevel} seviyesine yükseltildi (Standart Artış).");
            }

            OnTowerUpgraded?.Invoke(currentUpgradeLevel, config);
        }
    }
}

