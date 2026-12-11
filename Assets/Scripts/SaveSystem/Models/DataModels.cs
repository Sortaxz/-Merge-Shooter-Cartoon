using System;
using System.Collections.Generic;
using SaveSystem.Data;

namespace SaveSystem.Models
{
    public class PlayerData : IMigratable, ISaveMetadata
    {
        public int Version { get; set; } = 1;
        
        [Newtonsoft.Json.JsonIgnore]
        public int CurrentVersion => 2; 

        public string OwnerPlayerId { get; set; } = string.Empty;
        public long Revision { get; set; } = 0;
        public DateTime LastModifiedUtc { get; set; } = DateTime.MinValue;
        public DateTime LastSyncedUtc { get; set; } = DateTime.MinValue;
        public bool PendingCloudSync { get; set; } = false;

        public int Currency { get; set; }
        [Newtonsoft.Json.JsonIgnore]
        public int MetaGold { get => Currency; set => Currency = value; }
        public int Gems { get; set; }

        // İ06: Bölüm ilerlemesi, yıldızlar, kalıcı yükseltmeler ve tahta anlık görüntüsü
        public int HighestUnlockedLevel { get; set; } = 1;
        public int CurrentLevelNumber { get; set; } = 1;
        public Dictionary<int, int> LevelStars { get; set; } = new Dictionary<int, int>();
        public Dictionary<string, int> PermanentUpgrades { get; set; } = new Dictionary<string, int>();
        public List<SavedBoardTowerData> BoardTowers { get; set; } = new List<SavedBoardTowerData>();

        // Adım 10 (NEW-FEATURE-003): Mikro-öğretici ilerleme durumu
        public bool TutorialCompleted { get; set; } = false;
        public int TutorialStep { get; set; } = 0;

        public SettingsData Settings { get; set; } = new SettingsData();
        public Dictionary<string, TowerData> Towers { get; set; } = new Dictionary<string, TowerData>();
        public List<PurchasedItemData> PurchasedItems { get; set; } = new List<PurchasedItemData>();
        public DateTime LastExitTime { get; set; } = DateTime.MinValue;

        public void RecordLevelCompletion(int levelNumber, int stars, int maxLevels = 100)
        {
            if (levelNumber < 1) return;

            LevelStars = LevelStars ?? new Dictionary<int, int>();
            int clampedStars = Math.Max(1, Math.Min(3, stars));

            if (LevelStars.TryGetValue(levelNumber, out int existingStars))
            {
                if (clampedStars > existingStars)
                {
                    LevelStars[levelNumber] = clampedStars;
                }
            }
            else
            {
                LevelStars[levelNumber] = clampedStars;
            }

            int nextUnlocked = Math.Min(Math.Max(1, maxLevels), levelNumber + 1);
            if (nextUnlocked > HighestUnlockedLevel)
            {
                HighestUnlockedLevel = nextUnlocked;
            }

            if (HighestUnlockedLevel > CurrentLevelNumber)
            {
                CurrentLevelNumber = HighestUnlockedLevel;
            }
        }

        public int GetLevelStars(int levelNumber)
        {
            if (LevelStars != null && LevelStars.TryGetValue(levelNumber, out int stars))
            {
                return stars;
            }
            return 0;
        }

        public int GetTotalStars()
        {
            if (LevelStars == null) return 0;
            int total = 0;
            foreach (var kvp in LevelStars)
            {
                total += kvp.Value;
            }
            return total;
        }

        public void SetPermanentUpgradeLevel(string upgradeKey, int level)
        {
            if (string.IsNullOrWhiteSpace(upgradeKey)) return;
            PermanentUpgrades = PermanentUpgrades ?? new Dictionary<string, int>();
            PermanentUpgrades[upgradeKey] = Math.Max(0, level);
        }

        public int GetPermanentUpgradeLevel(string upgradeKey)
        {
            if (string.IsNullOrWhiteSpace(upgradeKey) || PermanentUpgrades == null) return 0;
            return PermanentUpgrades.TryGetValue(upgradeKey, out int level) ? level : 0;
        }

        public void Migrate()
        {
            if (Version < 2)
            {
                Gems = 100; // Migration örneği
                Version = 2;
                UnityEngine.Debug.Log("[SaveSystem] PlayerData V1 -> V2 göçü (migration) tamamlandı.");
            }

            if (HighestUnlockedLevel < 1) HighestUnlockedLevel = 1;
            if (CurrentLevelNumber < 1) CurrentLevelNumber = 1;
            if (LevelStars == null) LevelStars = new Dictionary<int, int>();
            if (PermanentUpgrades == null) PermanentUpgrades = new Dictionary<string, int>();
            if (BoardTowers == null) BoardTowers = new List<SavedBoardTowerData>();

            if (LastModifiedUtc == DateTime.MinValue && LastExitTime != DateTime.MinValue)
            {
                LastModifiedUtc = LastExitTime.Kind == DateTimeKind.Utc
                    ? LastExitTime
                    : LastExitTime.ToUniversalTime();
            }
        }
    }

    public class SavedBoardTowerData
    {
        public string TowerId { get; set; }
        public bool IsActiveSlot { get; set; }
        public int SlotIndex { get; set; }
        public int Tier { get; set; } = 1;
        public int UpgradeLevel { get; set; } = 1;
        public int ShieldLevel { get; set; } = 0;
        public float CurrentHealth { get; set; } = -1f;
    }

    public class SettingsData
    {
        public bool IsMusicEnabled { get; set; } = true;
        public bool IsSoundEnabled { get; set; } = true;
        public bool IsVibrationEnabled { get; set; } = true;
        
        public int GraphicsQualityLevel { get; set; } = 2;
        public bool NotificationsEnabled { get; set; } = true;
    }

    public class TowerData
    {
        public string TowerId { get; set; }
        public int Level { get; set; } = 1;
        public UpgradeData UpgradeData { get; set; } = new UpgradeData();
        
        public float TotalDamageDealt { get; set; }
    }

    public class UpgradeData
    {
        public int DamageUpgradeLevel { get; set; }
        public int RangeUpgradeLevel { get; set; }
        public int FireRateUpgradeLevel { get; set; }
    }

    public class PurchasedItemData
    {
        public string ItemId { get; set; }
        public DateTime PurchaseDate { get; set; }
        public float PricePaid { get; set; }
    }
}
