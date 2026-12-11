using System;
using UnityEngine;

namespace Game.Data
{
    public enum DefeatReason
    {
        None = 0,
        AllLanesLost = 1,
        TimeOut = 2,
        EnemyTargetNotReached = 3
    }

    /// <summary>
    /// Seviye tamamlandığında oyuncunun koridor kaybı, süre verimliliği ve öldürülen düşman hedefine göre
    /// başarı yüzdesini, yıldız derecesini (1-3) ve ödül çarpanlarını hesaplayan veri modeli.
    /// </summary>
    [Serializable]
    public class LevelPerformanceResult
    {
        public int LevelNumber;
        public int TotalLanes;
        public int IntactLanes;
        public int LostLanes;
        public float TotalTime;
        public float RemainingTime;
        public int EnemiesKilled;
        public int TotalEnemies;

        public int Stars; // 1, 2, 3
        public float SuccessPercentage; // 0 - 100%
        public string RankTitle;
        public int BaseGold;
        public int LaneBonusGold;
        public int TimeBonusGold;
        public int TotalGoldReward;
        public int TotalGemReward;
        public int ConvertedRunGoldMetaBonus;

        public static LevelPerformanceResult Calculate(
            int levelNumber,
            int totalLanes,
            int lostLanes,
            float totalTime,
            float remainingTime,
            int enemiesKilled,
            int totalEnemies,
            EconomySettingsSO economySettings = null)
        {
            EconomySettingsSO settings = economySettings != null ? economySettings : EconomySettingsSO.LoadDefault();
            var res = new LevelPerformanceResult();
            res.LevelNumber = levelNumber;
            res.TotalLanes = Mathf.Max(1, totalLanes);
            res.LostLanes = Mathf.Clamp(lostLanes, 0, totalLanes);
            res.IntactLanes = res.TotalLanes - res.LostLanes;
            res.TotalTime = Mathf.Max(1f, totalTime);
            res.RemainingTime = Mathf.Max(0f, remainingTime);
            res.EnemiesKilled = enemiesKilled;
            res.TotalEnemies = Mathf.Max(1, totalEnemies);

            // 1. Ağırlıklı Puan Hesaplama
            // Koridor Sağlamlığı: %50 Ağırlık
            float laneRatio = (float)res.IntactLanes / res.TotalLanes;
            float laneScore = laneRatio * 50f;

            // Süre Verimliliği: %30 Ağırlık (Kalan sürenin toplam süreye oranı)
            float timeRatio = Mathf.Clamp01(res.RemainingTime / res.TotalTime);
            float timeScore = timeRatio * 30f;

            // Düşman Hedefi Tamamlama: %20 Ağırlık
            float enemyRatio = Mathf.Clamp01((float)enemiesKilled / res.TotalEnemies);
            float enemyScore = enemyRatio * 20f;

            res.SuccessPercentage = Mathf.Round(laneScore + timeScore + enemyScore);
            res.SuccessPercentage = Mathf.Clamp(res.SuccessPercentage, 20f, 100f);

            // 2. Yıldız Derecesi Belirleme
            // 3 Yıldız: Hiç koridor kaybetmemiş (6/6 intact) VE en az %80 başarı puanı
            if (res.LostLanes == 0 && res.SuccessPercentage >= 78f)
            {
                res.Stars = 3;
                res.RankTitle = "KUSURSUZ KOMUTAN!";
            }
            // 2 Yıldız: En az 4 koridor sağlam VE %55 başarı puanı
            else if (res.IntactLanes >= 4 && res.SuccessPercentage >= 55f)
            {
                res.Stars = 2;
                res.RankTitle = "ÇELİK SAVUNMA!";
            }
            // 1 Yıldız: En az 1 koridor sağlam (Kıl payı geçiş)
            else
            {
                res.Stars = 1;
                res.RankTitle = "KIL PAYI ZAFER!";
            }

            // 3. Ödül Dağılımı (EconomySettingsSO üzerinden merkezi denge)
            int baseGoldConst = settings != null ? settings.LevelClearBaseGold : 45;
            int goldPerLevel = settings != null ? settings.LevelClearGoldPerLevel : 12;
            int laneBase = settings != null ? settings.LaneBonusBaseGold : 8;
            int lanePerLevel = settings != null ? settings.LaneBonusGoldPerLevel : 2;
            float timeBonusMult = settings != null ? settings.TimeBonusPerRemainingSecond : 2.0f;

            res.BaseGold = baseGoldConst + (levelNumber * goldPerLevel);
            // Koridor bonusu: Her sağlam koridor için ekstra altın
            res.LaneBonusGold = res.IntactLanes * (laneBase + levelNumber * lanePerLevel);
            // Süre bonusu: Kalan her saniye için ekstra altın
            res.TimeBonusGold = Mathf.RoundToInt(res.RemainingTime * timeBonusMult);

            res.TotalGoldReward = res.BaseGold + res.LaneBonusGold + res.TimeBonusGold;

            // 3 Yıldız alanlara veya 5'in katı olan Boss seviyelerine elmas ödülü
            bool isBossLevel = (levelNumber % 5 == 0);
            if (isBossLevel)
            {
                res.TotalGemReward = 2;
            }
            else if (res.Stars == 3)
            {
                res.TotalGemReward = 1;
            }
            else
            {
                res.TotalGemReward = UnityEngine.Random.Range(0f, 100f) < 15f ? 1 : 0;
            }

            return res;
        }
    }
}
