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

        private bool _isUpgrading = false;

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
        public int MaxUpgradeLevel => tower != null && tower.Data != null ? tower.Data.MaxUpgradeLevel : (UpgradeData != null ? UpgradeData.MaxUpgradeLevel : 5);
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
        /// EconomySettingsSO Tier denge tablosu, TowerUpgradeData konfigürasyonu ve dinamik formülü birlikte destekler.
        /// </summary>
        public int GetNextUpgradeCost()
        {
            if (IsMaxLevel) return 0;

            int nextLevel = GetNextUpgradeLevel();
            if (nextLevel <= 0) return 0;

            if (tower != null && tower.Data != null)
            {
                EconomySettingsSO settings = GameManager.Instance != null
                    ? GameManager.Instance.EconomySettings
                    : EconomySettingsSO.LoadDefault();

                if (settings != null)
                {
                    return settings.CalculateEffectiveUpgradeCost(tower.Data, currentUpgradeLevel);
                }

                return tower.Data.CalculateUpgradeCost(currentUpgradeLevel);
            }

            TowerUpgradeData uData = UpgradeData;
            return uData != null ? uData.GetUpgradeCost(nextLevel) : 0;
        }

        /// <summary>
        /// Seçili kulenin ekonomi ve oyun kurallarına göre satın alma ile upgrade edilip edilemeyeceğini kontrol eder.
        /// </summary>
        public bool CanPurchaseUpgrade(out int cost, out string failReason)
        {
            cost = 0;

            if (tower == null || tower.Data == null)
            {
                failReason = "Geçerli bir kule seçili değil.";
                return false;
            }

            if (tower.HealthController != null && tower.HealthController.IsDead)
            {
                failReason = "İmha olmuş kule yükseltilemez.";
                return false;
            }

            if ((GameManager.Instance != null && GameManager.Instance.IsGamePaused) || Time.timeScale <= 0f)
            {
                failReason = "Oyun duraklatılmış durumda.";
                return false;
            }

            if (IsMaxLevel || !CanUpgrade())
            {
                failReason = "Kule zaten maksimum seviyede!";
                return false;
            }

            cost = GetNextUpgradeCost();
            if (CurrencyManager.Instance == null)
            {
                failReason = "Ekonomi sistemi hazır değil; yükseltme yapılamadı.";
                return false;
            }

            if (!CurrencyManager.Instance.HasEnoughGold(cost))
            {
                failReason = $"Yetersiz Altın! (Gereken: {cost})";
                return false;
            }

            failReason = string.Empty;
            return true;
        }

        /// <summary>
        /// Tüm koşulları yeniden doğrulayarak altını düşer, kuleyi yükseltir ve çift tıklama koruması uygular.
        /// </summary>
        public bool TryPurchaseUpgrade(out string failReason)
        {
            if (_isUpgrading)
            {
                failReason = "Yükseltme işlemi sürüyor.";
                return false;
            }

            _isUpgrading = true;
            try
            {
                if (!CanPurchaseUpgrade(out int cost, out failReason))
                {
                    OnUpgradeFailed?.Invoke(failReason);
                    return false;
                }

                if (cost > 0 && !CurrencyManager.Instance.SpendGold(cost, true))
                {
                    failReason = $"Yetersiz Altın! (Gereken: {cost})";
                    OnUpgradeFailed?.Invoke(failReason);
                    return false;
                }

                if (!TryUpgrade())
                {
                    if (cost > 0)
                    {
                        CurrencyManager.Instance.AddGold(cost, true);
                    }
                    failReason = "Yükseltme uygulanamadı.";
                    return false;
                }

                failReason = string.Empty;
                return true;
            }
            finally
            {
                _isUpgrading = false;
            }
        }

        /// <summary>
        /// Kuleyi bir sonraki seviyeye yükseltir ve stat artışlarını uygular (para düşümü yapmaz).
        /// </summary>
        /// <returns>Upgrade başarılı olduysa true döner.</returns>
        public bool TryUpgrade()
        {
            if ((GameManager.Instance != null && GameManager.Instance.IsGamePaused) || Time.timeScale <= 0f)
                return false;

            if (tower != null && tower.HealthController != null && tower.HealthController.IsDead)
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
        /// Merge sonrası aktarım gibi durumlarda kuleyi belirtilen başlangıç upgrade seviyesine kadar statları uygulayarak çıkarır.
        /// </summary>
        public void ApplyUpgradeToLevel(int targetLevel)
        {
            int clampedTarget = Mathf.Clamp(targetLevel, 1, MaxUpgradeLevel);
            while (currentUpgradeLevel < clampedTarget && CanUpgrade())
            {
                int nextLevel = GetNextUpgradeLevel();
                if (nextLevel <= currentUpgradeLevel) break;
                TowerUpgradeLevelConfig config = UpgradeData != null ? UpgradeData.GetConfigForLevel(nextLevel) : null;
                ApplyUpgrade(nextLevel, config);
            }
        }

        /// <summary>
        /// Upgrade seviyesini doğrudan uygular ve kule verisini (Kalkan/Can + Saldırı + Menzil + Şarjör) güçlendirir.
        /// </summary>
        public void ApplyUpgrade(int targetLevel, TowerUpgradeLevelConfig config)
        {
            currentUpgradeLevel = Mathf.Clamp(targetLevel, 1, MaxUpgradeLevel);
            TowerData data = tower != null ? tower.Data : null;

            if (data != null && config != null)
            {
                // Can & Kalkan artışı (HealthController ile senkron)
                if (config.BonusMaxHealth > 0f)
                {
                    if (tower.HealthController != null && tower.HealthController.CanUpgradeShield)
                    {
                        tower.HealthController.UpgradeShield(config.BonusMaxHealth);
                    }
                    else if (tower.HealthController != null)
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
                data.FireRate = Mathf.Max(0.05f, data.FireRate + config.BonusFireRate);
                data.MissChance = Mathf.Clamp(data.MissChance - config.MissChanceReduction, 0f, 100f);
                data.MagazineCapacity += config.BonusMagazineCapacity;
                data.ReloadDuration = Mathf.Max(0.2f, data.ReloadDuration - config.ReloadDurationReduction);

                Debug.Log($"[{nameof(TowerUpgradeController)}] {gameObject.name} Lv.{currentUpgradeLevel} seviyesine yükseltildi! Bonus Hasar: +{config.BonusDamage}, Bonus Can: +{config.BonusMaxHealth}, Perk: '{config.PerkDescription}'");
            }
            else if (data != null)
            {
                // Dinamik çarpan tabanlı Kalkan/Can + Saldırı + Menzil yükseltmesi
                float hpBonus = Mathf.Max(data.ShieldHealthBonus, Mathf.Round(data.MaxHealth * (data.HealthMultiplier - 1f)));
                if (tower.HealthController != null && tower.HealthController.CanUpgradeShield)
                {
                    tower.HealthController.UpgradeShield(hpBonus);
                }
                else if (tower.HealthController != null)
                {
                    tower.HealthController.IncreaseMaxHealth(hpBonus, healDifference: true);
                }
                else
                {
                    data.MaxHealth += hpBonus;
                    data.CurrentHealth += hpBonus;
                }

                float armorBonus = Mathf.Max(1f, Mathf.Round(data.Armor * 0.15f));
                if (tower.HealthController != null)
                {
                    tower.HealthController.IncreaseArmor(armorBonus);
                }
                else
                {
                    data.Armor += armorBonus;
                }

                data.Damage = Mathf.Max(data.Damage + 2f, Mathf.Round(data.Damage * data.DamageMultiplier * 10f) / 10f);
                data.FireRate = Mathf.Max(0.05f, Mathf.Round(data.FireRate * data.AttackSpeedMultiplier * 100f) / 100f);
                data.AttackRange = Mathf.Max(0.1f, Mathf.Round(data.AttackRange * data.RangeMultiplier * 100f) / 100f);
                data.MissChance = Mathf.Clamp(data.MissChance - 1.5f, 0f, 100f);
                data.MagazineCapacity += 2;
                data.ReloadDuration = Mathf.Max(0.2f, data.ReloadDuration * 0.94f);

                Debug.Log($"[{nameof(TowerUpgradeController)}] {gameObject.name} Lv.{currentUpgradeLevel} (Dinamik Çarpan) yükseltildi! Hasar: {data.Damage}, Hız: {data.FireRate}, Menzil: {data.AttackRange}, Can: {data.CurrentHealth}/{data.MaxHealth}, Kalkan: {data.ShieldLevel}");
            }

            if (tower != null && tower.CombatController != null)
            {
                tower.CombatController.RefreshStatsAfterUpgrade();
            }

            if (tower != null && tower.VisualController != null)
            {
                tower.VisualController.RefreshAfterUpgrade(currentUpgradeLevel);
            }

            OnTowerUpgraded?.Invoke(currentUpgradeLevel, config);
            GameManager.Instance?.NotifyTowerUpgraded(tower);
        }
    }
}

