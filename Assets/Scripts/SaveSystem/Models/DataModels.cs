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
        public int Gems { get; set; }

        public SettingsData Settings { get; set; } = new SettingsData();
        public Dictionary<string, TowerData> Towers { get; set; } = new Dictionary<string, TowerData>();
        public List<PurchasedItemData> PurchasedItems { get; set; } = new List<PurchasedItemData>();
        public DateTime LastExitTime { get; set; } = DateTime.MinValue;

        public void Migrate()
        {
            if (Version < 2)
            {
                Gems = 100; // Migration örneği
                Version = 2;
                UnityEngine.Debug.Log("[SaveSystem] PlayerData V1 -> V2 göçü (migration) tamamlandı.");
            }

            if (LastModifiedUtc == DateTime.MinValue && LastExitTime != DateTime.MinValue)
            {
                LastModifiedUtc = LastExitTime.Kind == DateTimeKind.Utc
                    ? LastExitTime
                    : LastExitTime.ToUniversalTime();
            }
        }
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
