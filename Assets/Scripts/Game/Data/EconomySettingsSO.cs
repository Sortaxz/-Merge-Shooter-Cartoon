using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Data
{
    /// <summary>
    /// Belirli bir kule Tier'ı (1-10) için özel satın alma dengesi ve taban maliyet yapılandırması.
    /// </summary>
    [Serializable]
    public class TierBuyBalanceConfig
    {
        [Min(1)] public int tier = 1;
        [Min(1)] public int baseBuyPrice = 50;
        [Min(0.1f)] public float tierPriceMultiplier = 1.0f;
        [Min(0)] public int tierInflationStep = 0;
        [Min(1)] public int baseUpgradePrice = 35;
    }

    /// <summary>
    /// Oyunun tüm kule satın alma, upgrade, geri dönüşüm, dalga (wave) ve bölüm sonu ödül dengelerini
    /// tek bir merkezden yönetmeyi sağlayan ScriptableObject.
    /// İleride tüm ekonomi dengeleri yalnızca bu asset üzerinden kod değiştirmeden ayarlanabilir.
    /// </summary>
    [CreateAssetMenu(fileName = "EconomySettings", menuName = "Game/Data/Economy Settings")]
    public class EconomySettingsSO : ScriptableObject
    {
        private const string DefaultResourcePath = "ScriptableObjects/EconomySettings";
        private static EconomySettingsSO _runtimeFallback;

        [Header("Başlangıç Bakiyesi (Starting Currency)")]
        [Tooltip("Yeni oyuncu veya sıfır kayıt durumunda başlangıç kalıcı MetaGold miktarı.")]
        [Min(0)]
        [SerializeField] private int startingGold = 100;

        [Tooltip("Yeni oyuncu veya sıfır kayıt durumunda başlangıç elmas miktarı.")]
        [Min(0)]
        [SerializeField] private int startingGems = 10;

        [Header("Çift Katmanlı Ekonomi (RunGold / MetaGold)")]
        [Tooltip("Bölüm başında verilen varsayılan Savaş Altını (RunGold). GameplayData.StartingRunGold > 0 ise onu kullanır.")]
        [Min(0)]
        [SerializeField] private int startingRunGold = 100;

        [Tooltip("Bölüm zaferle tamamlandığında artan RunGold'un kalıcı MetaGold'a dönüşüm oranı (0.25 = %25).")]
        [Range(0f, 1f)]
        [SerializeField] private float runGoldToMetaConversionRate = 0.25f;

        [Header("Kule Satın Alma Havuzu & Enflasyon (Buy Pool & Pricing)")]
        [Tooltip("Satın alma havuzuna dahil edilecek kule ScriptableObject listesi. Boş ise Resources/ScriptableObjects/Towers altından otomatik yüklenir.")]
        [SerializeField] private List<TowerDataSO> towerBuyPool = new List<TowerDataSO>();

        [Tooltip("Bölüm içinde her kule satın alımında fiyat artış oranı (0.10 = %10 artış, 0 = sabit fiyat).")]
        [Range(0f, 0.5f)]
        [SerializeField] private float buyPriceInflationPerPurchase = 0.10f;

        [Tooltip("Satın alma enflasyonunun ulaşabileceği maksimum çarpan sınırı.")]
        [Min(1f)]
        [SerializeField] private float maxBuyInflationMultiplier = 2.0f;

        [Tooltip("Aynı kulenin üst üste arka arkaya gelmesini önler (havuzda 2+ seçenek varsa).")]
        [SerializeField] private bool preventConsecutiveRepeat = true;

        [Tooltip("Kalan boş grid slot sayısı bu değerin altına veya eşitine indiğinde, tahtada eşi olan kulelerin gelme şansı artırılır.")]
        [Min(1)]
        [SerializeField] private int antiDeadlockEmptySlotThreshold = 2;

        [Tooltip("Anti-Deadlock aktif olduğunda tahtada mevcut olan kule tiplerinin ağırlık çarpanı.")]
        [Min(1f)]
        [SerializeField] private float antiDeadlockMatchBoost = 3.0f;

        [Header("Tier Bazlı Satın Alma Dengesi (Tier Pricing Balance)")]
        [Tooltip("True ise kule Tier'ına özel taban fiyat, tier çarpanı ve tier enflasyonu uygulanır; her Tier belirgin farklı fiyata sahip olur.")]
        [SerializeField] private bool useTierBalancedPricing = true;

        [Tooltip("TowerData üzerinde buyCurrency girilmemişse veya tier formülü kullanılıyorsa Tier-1 taban fiyatı.")]
        [Min(1)]
        [SerializeField] private int tierOneBaseBuyPrice = 50;

        [Tooltip("Her Tier artışında taban fiyat büyüme çarpanı (Örn: 1.90 -> Tier 1:50, Tier 2:115, Tier 3:240...).")]
        [Min(1.1f)]
        [SerializeField] private float tierBuyGrowthMultiplier = 1.90f;

        [Tooltip("Tier 1-10 için özelleştirilebilir satın alma ve upgrade denge tablosu.")]
        [SerializeField] private List<TierBuyBalanceConfig> tierBalanceConfigs = new List<TierBuyBalanceConfig>
        {
            new TierBuyBalanceConfig { tier = 1, baseBuyPrice = 50, tierPriceMultiplier = 1.0f, tierInflationStep = 5, baseUpgradePrice = 35 },
            new TierBuyBalanceConfig { tier = 2, baseBuyPrice = 115, tierPriceMultiplier = 1.0f, tierInflationStep = 10, baseUpgradePrice = 65 },
            new TierBuyBalanceConfig { tier = 3, baseBuyPrice = 240, tierPriceMultiplier = 1.0f, tierInflationStep = 20, baseUpgradePrice = 120 },
            new TierBuyBalanceConfig { tier = 4, baseBuyPrice = 480, tierPriceMultiplier = 1.0f, tierInflationStep = 35, baseUpgradePrice = 210 },
            new TierBuyBalanceConfig { tier = 5, baseBuyPrice = 900, tierPriceMultiplier = 1.0f, tierInflationStep = 60, baseUpgradePrice = 360 },
            new TierBuyBalanceConfig { tier = 6, baseBuyPrice = 1650, tierPriceMultiplier = 1.0f, tierInflationStep = 100, baseUpgradePrice = 600 },
            new TierBuyBalanceConfig { tier = 7, baseBuyPrice = 2900, tierPriceMultiplier = 1.0f, tierInflationStep = 160, baseUpgradePrice = 980 },
            new TierBuyBalanceConfig { tier = 8, baseBuyPrice = 5000, tierPriceMultiplier = 1.0f, tierInflationStep = 250, baseUpgradePrice = 1550 },
            new TierBuyBalanceConfig { tier = 9, baseBuyPrice = 8500, tierPriceMultiplier = 1.0f, tierInflationStep = 400, baseUpgradePrice = 2400 },
            new TierBuyBalanceConfig { tier = 10, baseBuyPrice = 14000, tierPriceMultiplier = 1.0f, tierInflationStep = 650, baseUpgradePrice = 3800 }
        };

        [Header("Upgrade & Merge Ekonomi Dengesi")]
        [Tooltip("TowerData üzerinde özel değer girilmemişse kullanılacak varsayılan upgrade taban maliyeti.")]
        [Min(1)]
        [SerializeField] private int defaultBaseUpgradeCurrency = 40;

        [Tooltip("TowerData üzerinde özel değer girilmemişse kullanılacak varsayılan upgrade maliyet çarpanı.")]
        [Min(1f)]
        [SerializeField] private float defaultUpgradeCostMultiplier = 1.5f;

        [Tooltip("İki kule merge edildiğinde ortalama upgrade seviyesinden düşülecek denge payı (ucuz Tier-1 exploitini önler).")]
        [Min(0)]
        [SerializeField] private int mergeUpgradeCarryoverOffset = 1;

        [Header("Geri Dönüşüm / Çöp Kutusu (Recycle)")]
        [Tooltip("Bir kule silindiğinde satın alma değerinin yüzde kaçının iade edileceği (0.50 = %50).")]
        [Range(0.1f, 0.9f)]
        [SerializeField] private float recycleRefundRatio = 0.50f;

        [Tooltip("Geri dönüşümde verilecek minimum altın miktarı.")]
        [Min(1)]
        [SerializeField] private int minimumRecycleRefund = 15;

        [Tooltip("Tier-1 taban fiyatı bulunamazsa kullanılacak yedek kule değeri.")]
        [Min(1)]
        [SerializeField] private int fallbackBaseTowerBuyPrice = 50;

        [Header("Düşman & Dalga Ödülleri (Kill & Wave Rewards)")]
        [Tooltip("Tüm düşman kill altın ödüllerine uygulanacak global denge çarpanı.")]
        [Min(0.1f)]
        [SerializeField] private float enemyKillGoldMultiplier = 1.0f;

        [Tooltip("Normal bir dalga (wave) tamamlandığında verilen taban altın ödülü (20-40 arası önerilir).")]
        [Min(0)]
        [SerializeField] private int baseWaveClearGold = 25;

        [Tooltip("Bölüm numarası arttıkça dalga ödülüne eklenen seviye başı altın.")]
        [Min(0)]
        [SerializeField] private int waveClearGoldPerLevel = 4;

        [Tooltip("Aynı bölüm içinde ilerleyen her dalga için ekstra altın artışı.")]
        [Min(0)]
        [SerializeField] private int waveClearGoldPerWaveIndex = 5;

        [Tooltip("Boss veya zorlayıcı final dalgalarında uygulanacak ödül çarpanı (2.0 = 2x).")]
        [Min(1f)]
        [SerializeField] private float bossWaveRewardMultiplier = 2.0f;

        [Header("Bölüm Sonu Ödülleri (Level Clear Rewards)")]
        [Tooltip("Bölüm geçildiğinde verilen temel altın ödülü.")]
        [Min(0)]
        [SerializeField] private int levelClearBaseGold = 45;

        [Tooltip("Seviye başına temel bölüm sonu ödül artışı.")]
        [Min(0)]
        [SerializeField] private int levelClearGoldPerLevel = 12;

        [Tooltip("Sağlam kalan her koridor (lane) için taban bonus altın.")]
        [Min(0)]
        [SerializeField] private int laneBonusBaseGold = 8;

        [Tooltip("Seviye başına sağlam koridor bonusu artışı.")]
        [Min(0)]
        [SerializeField] private int laneBonusGoldPerLevel = 2;

        [Tooltip("Bölüm bitiminde artan her saniye için verilen zaman bonusu.")]
        [Min(0f)]
        [SerializeField] private float timeBonusPerRemainingSecond = 2.0f;

        #region Properties
        public int StartingGold => startingGold;
        public int StartingGems => startingGems;
        public int StartingRunGold => startingRunGold;
        public float RunGoldToMetaConversionRate => runGoldToMetaConversionRate;
        public IReadOnlyList<TowerDataSO> TowerBuyPool => towerBuyPool;
        public float BuyPriceInflationPerPurchase => buyPriceInflationPerPurchase;
        public float MaxBuyInflationMultiplier => maxBuyInflationMultiplier;
        public bool PreventConsecutiveRepeat => preventConsecutiveRepeat;
        public int AntiDeadlockEmptySlotThreshold => antiDeadlockEmptySlotThreshold;
        public float AntiDeadlockMatchBoost => antiDeadlockMatchBoost;
        public int DefaultBaseUpgradeCurrency => defaultBaseUpgradeCurrency;
        public float DefaultUpgradeCostMultiplier => defaultUpgradeCostMultiplier;
        public int MergeUpgradeCarryoverOffset => mergeUpgradeCarryoverOffset;
        public float RecycleRefundRatio => recycleRefundRatio;
        public int MinimumRecycleRefund => minimumRecycleRefund;
        public int FallbackBaseTowerBuyPrice => fallbackBaseTowerBuyPrice;
        public float EnemyKillGoldMultiplier => enemyKillGoldMultiplier;
        public int BaseWaveClearGold => baseWaveClearGold;
        public int WaveClearGoldPerLevel => waveClearGoldPerLevel;
        public int WaveClearGoldPerWaveIndex => waveClearGoldPerWaveIndex;
        public float BossWaveRewardMultiplier => bossWaveRewardMultiplier;
        public int LevelClearBaseGold => levelClearBaseGold;
        public int LevelClearGoldPerLevel => levelClearGoldPerLevel;
        public int LaneBonusBaseGold => laneBonusBaseGold;
        public int LaneBonusGoldPerLevel => laneBonusGoldPerLevel;
        public float TimeBonusPerRemainingSecond => timeBonusPerRemainingSecond;
        #endregion

        /// <summary>
        /// Resources/ScriptableObjects/EconomySettings varlığını yükler; yoksa güvenli varsayılan değerlerle geçici örnek döner.
        /// </summary>
        public static EconomySettingsSO LoadDefault()
        {
            EconomySettingsSO asset = Resources.Load<EconomySettingsSO>(DefaultResourcePath);
            if (asset != null)
                return asset;

            if (_runtimeFallback == null)
            {
                _runtimeFallback = CreateInstance<EconomySettingsSO>();
                _runtimeFallback.hideFlags = HideFlags.HideAndDontSave;
            }
            return _runtimeFallback;
        }

        /// <summary>
        /// Satın alma havuzu listesini günceller (Editör veya test kurulumları için).
        /// </summary>
        public void SetTowerBuyPool(IEnumerable<TowerDataSO> towers)
        {
            towerBuyPool.Clear();
            if (towers != null)
            {
                towerBuyPool.AddRange(towers);
            }
        }

        /// <summary>
        /// Belirtilen kule Tier'ı için tanımlı veya formül tabanlı dengeli satın alma bedelini döner.
        /// </summary>
        public TierBuyBalanceConfig GetTierBalanceConfig(int tier)
        {
            if (tierBalanceConfigs != null)
            {
                for (int i = 0; i < tierBalanceConfigs.Count; i++)
                {
                    if (tierBalanceConfigs[i] != null && tierBalanceConfigs[i].tier == tier)
                        return tierBalanceConfigs[i];
                }
            }
            return null;
        }

        /// <summary>
        /// Kule verisi ve Tier bilgisine göre taban satın alma fiyatını çözer.
        /// TowerData.BuyCurrency sıfırsa veya tüm tierlarda aynıysa Tier dengesinden otomatik ölçeklenir.
        /// </summary>
        public int GetBalancedBaseBuyPrice(TowerData towerData)
        {
            if (towerData == null)
                return fallbackBaseTowerBuyPrice;

            int tier = Mathf.Max(1, towerData.Tier);
            TierBuyBalanceConfig cfg = GetTierBalanceConfig(tier);

            int configured = towerData.BuyCurrency;
            if (useTierBalancedPricing)
            {
                if (cfg != null)
                {
                    int baseVal = configured > 0 ? configured : cfg.baseBuyPrice;
                    // Eğer yüksek tier olmasına rağmen Tier-1 ile aynı düşük fiyat kalmışsa Tier tablosunu uygula
                    if (tier > 1 && configured > 0 && configured <= tierOneBaseBuyPrice)
                    {
                        baseVal = cfg.baseBuyPrice;
                    }
                    return Mathf.Max(1, Mathf.RoundToInt(baseVal * Mathf.Max(0.1f, cfg.tierPriceMultiplier)));
                }

                if (configured <= 0 || (tier > 1 && configured <= tierOneBaseBuyPrice))
                {
                    return Mathf.Max(1, Mathf.RoundToInt(tierOneBaseBuyPrice * Mathf.Pow(tierBuyGrowthMultiplier, tier - 1)));
                }
            }

            return configured > 0 ? configured : Mathf.Max(1, Mathf.RoundToInt(tierOneBaseBuyPrice * Mathf.Pow(tierBuyGrowthMultiplier, tier - 1)));
        }

        /// <summary>
        /// Kule Tier'ına özel dengelenmiş efektif satın alma fiyatını (enflasyon + tier adımı dahil) hesaplar.
        /// </summary>
        public int CalculateEffectiveBuyPrice(TowerDataSO towerSO, int purchasesInCurrentLevel, int tierPurchaseCount = 0)
        {
            if (towerSO == null || towerSO.Data == null)
                return fallbackBaseTowerBuyPrice;

            int basePrice = GetBalancedBaseBuyPrice(towerSO.Data);
            int tier = Mathf.Max(1, towerSO.Data.Tier);
            TierBuyBalanceConfig cfg = GetTierBalanceConfig(tier);

            float effective = basePrice;
            if (buyPriceInflationPerPurchase > 0f && purchasesInCurrentLevel > 0)
            {
                float multiplier = 1f + (purchasesInCurrentLevel * buyPriceInflationPerPurchase);
                multiplier = Mathf.Min(multiplier, maxBuyInflationMultiplier);
                effective *= multiplier;
            }

            if (cfg != null && cfg.tierInflationStep > 0 && tierPurchaseCount > 0)
            {
                effective += cfg.tierInflationStep * tierPurchaseCount;
            }

            // 5'in katlarına yuvarlayarak temiz UI fiyatı üret (örn: 55, 125, 265)
            int rounded = Mathf.RoundToInt(effective);
            if (rounded >= 25)
            {
                rounded = Mathf.RoundToInt(rounded / 5f) * 5;
            }
            return Mathf.Max(1, rounded);
        }

        /// <summary>
        /// Bölüm içi satın alma enflasyonu dahil efektif satın alma maliyetini hesaplar.
        /// </summary>
        public int CalculateEffectiveBuyPrice(int baseBuyPrice, int purchasesInCurrentLevel)
        {
            if (baseBuyPrice <= 0)
                return 0;

            if (buyPriceInflationPerPurchase <= 0f || purchasesInCurrentLevel <= 0)
                return baseBuyPrice;

            float multiplier = 1f + (purchasesInCurrentLevel * buyPriceInflationPerPurchase);
            multiplier = Mathf.Min(multiplier, maxBuyInflationMultiplier);
            return Mathf.Max(1, Mathf.RoundToInt(baseBuyPrice * multiplier));
        }

        /// <summary>
        /// Kule Tier'ına ve mevcut upgrade seviyesine göre dengelenmiş bir sonraki upgrade maliyetini hesaplar.
        /// TowerUpgradeData üzerinde özel seviye maliyeti varsa öncelikli olarak onu kullanır.
        /// </summary>
        public int CalculateEffectiveUpgradeCost(TowerData towerData, int currentUpgradeLevel)
        {
            if (towerData == null)
                return defaultBaseUpgradeCurrency;

            int nextLevel = currentUpgradeLevel + 1;
            if (nextLevel > towerData.MaxUpgradeLevel)
                return 0;

            if (towerData.UpgradeData != null)
            {
                int configuredCost = towerData.UpgradeData.GetUpgradeCost(nextLevel);
                if (configuredCost > 0)
                    return configuredCost;
            }

            int tier = Mathf.Max(1, towerData.Tier);
            TierBuyBalanceConfig cfg = GetTierBalanceConfig(tier);

            int baseCost = towerData.BaseUpgradeCurrency;
            if (useTierBalancedPricing)
            {
                if (cfg != null)
                {
                    if (baseCost <= 0 || (tier > 1 && baseCost <= 40))
                    {
                        baseCost = cfg.baseUpgradePrice;
                    }
                }
                else if (baseCost <= 0 || (tier > 1 && baseCost <= 40))
                {
                    baseCost = Mathf.RoundToInt(defaultBaseUpgradeCurrency * Mathf.Pow(1.75f, tier - 1));
                }
            }
            else if (baseCost <= 0)
            {
                baseCost = cfg != null ? cfg.baseUpgradePrice : Mathf.RoundToInt(defaultBaseUpgradeCurrency * Mathf.Pow(1.75f, tier - 1));
            }

            float mult = towerData.UpgradeCostMultiplier > 1f ? towerData.UpgradeCostMultiplier : defaultUpgradeCostMultiplier;
            int exponent = Mathf.Max(0, currentUpgradeLevel - 1);
            float rawCost = baseCost * Mathf.Pow(mult, exponent);

            int rounded = Mathf.RoundToInt(rawCost);
            if (rounded >= 25)
            {
                rounded = Mathf.RoundToInt(rounded / 5f) * 5;
            }
            return Mathf.Max(1, rounded);
        }

        /// <summary>
        /// İki kule birleştirildiğinde yeni kulenin başlangıç upgrade seviyesini dengeli hesaplar.
        /// </summary>
        public int CalculateMergedUpgradeLevel(int sourceUpgradeLevel, int targetUpgradeLevel)
        {
            int avg = Mathf.FloorToInt((Mathf.Max(1, sourceUpgradeLevel) + Mathf.Max(1, targetUpgradeLevel)) * 0.5f);
            return Mathf.Max(1, avg - mergeUpgradeCarryoverOffset);
        }

        /// <summary>
        /// Geri dönüştürülen (silinen) kule için iade edilecek altın miktarını hesaplar.
        /// BuyCurrency * RecycleRefundRatio formülünü kullanır; sonsuz para açığını önler.
        /// </summary>
        public int CalculateRecycleRefund(TowerData towerData)
        {
            if (towerData == null)
                return minimumRecycleRefund;

            int baseValue = GetBalancedBaseBuyPrice(towerData);
            int refund = Mathf.RoundToInt(baseValue * recycleRefundRatio);
            return Mathf.Max(minimumRecycleRefund, refund);
        }

        /// <summary>
        /// Düşman öldürme ödülünü global çarpanla ölçekler.
        /// </summary>
        public int CalculateEnemyKillGold(int baseGoldReward)
        {
            if (baseGoldReward <= 0)
                return 0;

            return Mathf.Max(1, Mathf.RoundToInt(baseGoldReward * enemyKillGoldMultiplier));
        }

        /// <summary>
        /// Bir dalga (Wave) temizlendiğinde oyuncuya verilecek ek altın ödülünü hesaplar.
        /// </summary>
        public int CalculateWaveClearReward(int levelNumber, int waveNumber, int totalWaves, bool isBossWave)
        {
            int levelFactor = Mathf.Max(0, levelNumber - 1) * waveClearGoldPerLevel;
            int waveFactor = Mathf.Max(0, waveNumber - 1) * waveClearGoldPerWaveIndex;
            float rawReward = baseWaveClearGold + levelFactor + waveFactor;

            if (isBossWave || (totalWaves > 1 && waveNumber >= totalWaves && levelNumber % 5 == 0))
            {
                rawReward *= bossWaveRewardMultiplier;
            }

            return Mathf.Max(1, Mathf.RoundToInt(rawReward));
        }

        /// <summary>
        /// Bölüm zaferle tamamlandığında artan savaş altınının (RunGold) kalıcı MetaGold'a dönüşüm miktarını hesaplar.
        /// </summary>
        public int CalculateVictoryMetaConversion(int remainingRunGold)
        {
            if (remainingRunGold <= 0 || runGoldToMetaConversionRate <= 0f)
                return 0;

            return Mathf.FloorToInt(remainingRunGold * runGoldToMetaConversionRate);
        }
    }
}
