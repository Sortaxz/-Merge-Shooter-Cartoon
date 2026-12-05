using System;
using UnityEngine;

namespace Game.Data
{
    /// <summary>
    /// Düşmanlara (Enemy) ait kimlik, dayanıklılık, hareket, saldırı, şarjör ve ödül verilerini tutan veri modeli.
    /// BaseData sınıfından türer ve Clone metodu ile bağımsız çalışma zamanı kopyaları üretir.
    /// </summary>
    [Serializable]
    public class EnemyData : BaseData
    {
        [Header("Kimlik (Identity)")]
        [Tooltip("Düşmanın güç kademesi (1-10).")]
        [Min(1)]
        [SerializeField] private int tier = 1;

        [Tooltip("Bu düşman boss veya mini-boss düşmanı mı?")]
        [SerializeField] private bool isBoss = false;

        [Header("Dayanıklılık (Durability)")]
        [Tooltip("Gelen mermilerin gücünü kırarak düşmanın alacağı hasarı düşüren dayanıklılık miktarı.")]
        [SerializeField] private float armor;

        [Tooltip("Düşmanın gelen saldırılardan tamamen kaçınma veya hasarı savuşturma şansı (% bloklama/kaçınma).")]
        [Range(0f, 100f)]
        [SerializeField] private float blockChance;

        [Header("Hareket (Movement)")]
        [Tooltip("Düşmanın hatta veya kulelere doğru haritada ilerleme hızı.")]
        [SerializeField] private float moveSpeed = 2f;

        [Header("Saldırı Parametreleri (Combat Parameters)")]
        [Tooltip("Düşmanın kuleye veya savunma hattına ulaştığında vereceği temel vuruş hasarı.")]
        [SerializeField] private float damage = 5f;

        [Tooltip("Düşmanın yürümeyi bırakıp kuleye ateş açacağı durma mesafesi ve saldırı menzili.")]
        [SerializeField] private float attackRange = 2f;

        [Tooltip("Düşmanın kuleye ateş ederken iki mermi arasına koyacağı zaman aralığı / atış hızı.")]
        [SerializeField] private float fireRate = 1f;

        [Header("Şarjör Sistemi (Magazine & Reload)")]
        [Tooltip("Düşmanın yeniden dolum safhasına geçmeden önce ateşleyebileceği toplam mermi sayısı.")]
        [SerializeField] private int magazineCapacity = 5;

        [Tooltip("Düşmanın kurşunları bittiğinde silahını doldurması için bekleyeceği süre (Saniye).")]
        [SerializeField] private float reloadDuration = 2f;

        [Header("Ekonomi & Ödül (Economy & Rewards)")]
        [Tooltip("Düşman etkisiz hale getirildiğinde oyuncunun kasasına eklenecek altın miktarı.")]
        [SerializeField] private int goldReward = 10;

        [Tooltip("Düşman öldüğünde bölüme veya oyuncunun profiline yazılacak skor puanı.")]
        [SerializeField] private int scoreReward = 50;

        [Tooltip("Düşman öldüğünde elmas düşme şansı (%0 - %100). Örn: %2.5 şans.")]
        [Range(0f, 100f)]
        [SerializeField] private float gemDropChance = 2.5f;

        [Tooltip("Şans tuttuğunda oyuncuya verilecek elmas (gem) miktarı.")]
        [SerializeField] private int gemReward = 1;

        #region Properties
        /// <summary>
        /// Düşman yaratığın ekranda görünecek adını temsil eder (BaseData.EntityName ile senkronize).
        /// </summary>
        public string EnemyName
        {
            get => EntityName;
            set => EntityName = value;
        }

        public int Tier
        {
            get => Mathf.Max(1, tier);
            set => tier = Mathf.Max(1, value);
        }

        public bool IsBoss
        {
            get => isBoss;
            set => isBoss = value;
        }

        public float Armor
        {
            get => armor;
            set => armor = value;
        }

        public float BlockChance
        {
            get => blockChance;
            set => blockChance = value;
        }

        public float MoveSpeed
        {
            get => moveSpeed;
            set => moveSpeed = value;
        }

        public float Damage
        {
            get => damage;
            set => damage = value;
        }

        public float AttackRange
        {
            get => attackRange;
            set => attackRange = value;
        }

        public float FireRate
        {
            get => fireRate;
            set => fireRate = value;
        }

        public int MagazineCapacity
        {
            get => magazineCapacity;
            set => magazineCapacity = value;
        }

        public float ReloadDuration
        {
            get => reloadDuration;
            set => reloadDuration = value;
        }

        public int GoldReward
        {
            get => goldReward;
            set => goldReward = value;
        }

        public int ScoreReward
        {
            get => scoreReward;
            set => scoreReward = value;
        }

        public float GemDropChance
        {
            get => gemDropChance;
            set => gemDropChance = Mathf.Clamp(value, 0f, 100f);
        }

        public int GemReward
        {
            get => gemReward;
            set => gemReward = Mathf.Max(0, value);
        }
        #endregion

        public override BaseData Clone()
        {
            return (EnemyData)MemberwiseClone();
        }

        public EnemyData CloneData()
        {
            return (EnemyData)MemberwiseClone();
        }
    }
}
