using System;
using UnityEngine;

namespace Game.Data
{
    /// <summary>
    /// Kulelere (Tower) ait kimlik, dayanıklılık, saldırı, şarjör ve mermi verilerini tutan veri modeli.
    /// BaseData sınıfından türer ve Clone metodu ile bağımsız çalışma zamanı kopyaları üretir.
    /// </summary>
    [Serializable]
    public class TowerData : BaseData
    {
        [Header("Kimlik (Identity)")]
        [Tooltip("Kulenin birleştirme (merge) hiyerarşisindeki mevcut seviyesi (1-10).")]
        [SerializeField] private int tier = 1;

        [Tooltip("Kulenin arayüzde ve grid alanında görünecek 2D görseli.")]
        [SerializeField] private Sprite icon;

        [Header("Dayanıklılık (Durability)")]
        [Tooltip("Kulenin aldığı darbelerden düşülecek hasar azaltma veya dayanıklılık değeri.")]
        [SerializeField] private float armor;

        [Header("Kalkan Sistemi (Shield System)")]
        [Tooltip("Kulenin mevcut kalkan seviyesi.")]
        [SerializeField] private int shieldLevel = 0;

        [Tooltip("Kulenin tanımlanmış maksimum kalkan seviyesi.")]
        [SerializeField] private int maxShieldLevel = 5;

        [Tooltip("Kalkan seviyesi başına verilen maksimum can / kalkan bonusu.")]
        [SerializeField] private float shieldHealthBonus = 40f;

        [Header("Saldırı Parametreleri (Combat Parameters)")]
        [Tooltip("Kulenin her bir başarılı atışta hedefe vereceği temel saldırı gücü.")]
        [SerializeField] private float damage;

        [Tooltip("Kulenin etrafındaki düşmanları algılayıp ateş etmeye başlayacağı menzil yarıçapı.")]
        [SerializeField] private float attackRange;

        [Tooltip("Kulenin art arda yapacağı iki atış arasındaki bekleme süresi veya atış hızı.")]
        [SerializeField] private float fireRate = 1f;

        [Tooltip("Kulenin hedefini vuramayıp ıskalama olasılığı (%0 - %100 arası).")]
        [Range(0f, 100f)]
        [SerializeField] private float missChance;

        [Header("Şarjör Sistemi (Magazine & Reload)")]
        [Tooltip("Kulenin yeniden doldurma yapmadan önce tek seferde atabileceği maksimum kurşun adedi.")]
        [SerializeField] private int magazineCapacity = 10;

        [Tooltip("Şarjördeki mermiler tükendiğinde kulenin tekrar atışa hazır hale gelmesi için geçen dolum süresi (Saniye).")]
        [SerializeField] private float reloadDuration = 1.5f;

        [Header("Mermi & Efekt (Projectile & Visuals)")]
        [Tooltip("Ateş edildiğinde kule namlusundan çıkacak mermi veya roket objesi.")]
        [SerializeField] private GameObject projectilePrefab;

        [Tooltip("Ateşlenen merminin hedef yönünde havada ilerleme sürati (UI birimi/sn, örn: 1400-2000).")]
        [SerializeField] private float projectileSpeed = 1500f;

        [Tooltip("Merminin düşmana çarptığında geri iteceği piksel mesafesi (Knockback).")]
        [SerializeField] private float knockbackDistance = 50f;

        [Tooltip("Merminin düşmana uygulayacağı sersemletme (Stun) süresi (Saniye).")]
        [SerializeField] private float stunDuration = 0f;

        [Tooltip("Merminin düşmana uygulayacağı yavaşlatma katsayısı (0.5 = %50 yavaşlama). 1 ise yavaşlatmaz.")]
        [Range(0.05f, 1f)]
        [SerializeField] private float slowFactor = 1f;

        [Tooltip("Yavaşlatma etkisinin süresi (Saniye).")]
        [SerializeField] private float slowDuration = 0f;

        [Tooltip("Çarpma noktasında çevredeki düşmanlara alan hasarı uygulama yarıçapı (0 ise tekil hedef).")]
        [SerializeField] private float areaRadius = 0f;

        [Tooltip("Merminin delip geçebileceği düşman sayısı (0 ise ilk temasta patlar).")]
        [SerializeField] private int pierceCount = 0;

        [Tooltip("Merminin özel görseli.")]
        [SerializeField] private Sprite bulletSprite;

        [Tooltip("Merminin renklendirmesi.")]
        [SerializeField] private Color bulletColor = Color.white;

        [Header("Görsel & Seçim Efekti (Visuals & Selection Outline)")]
        [Tooltip("Kule seçildiğinde veya sürüklendiğinde kule silüetini saran dış çizgi (outline) rengi. Her kule ScriptableObject'inde bağımsız ayarlanır.")]
        [SerializeField] private Color selectionOutlineColor = new Color(0.22f, 0.95f, 0.75f, 1f);

        [Tooltip("Kule silüet çizgisinin opaklık (opacity) değeri (0 = görünmez, 1 = tam opak).")]
        [Range(0f, 1f)]
        [SerializeField] private float outlineOpacity = 0.9f;

        [Tooltip("Outline çizgi kalınlığı (0.01 - 0.08 arası).")]
        [Range(0.01f, 0.08f)]
        [SerializeField] private float outlineWidth = 0.035f;

        [Header("Geliştirme & Seviye Atlama (Upgrade Configuration)")]
        [Tooltip("Kulenin seviye atlama sınırlarını, hangi seviyelerin upgrade alacağını ve seviye başı bonus statları tutan veri şablonu.")]
        [SerializeField] private TowerUpgradeData upgradeData;

        #region Properties
        /// <summary>
        /// Kulenin arayüzde oyuncuya görünecek adını temsil eder (BaseData.EntityName ile senkronize).
        /// </summary>
        public string TowerName
        {
            get => EntityName;
            set => EntityName = value;
        }

        public int Tier
        {
            get => tier;
            set => tier = value;
        }

        public Sprite Icon
        {
            get => icon;
            set => icon = value;
        }

        public float Armor
        {
            get => armor;
            set => armor = value;
        }

        public int ShieldLevel
        {
            get => shieldLevel;
            set => shieldLevel = Mathf.Clamp(value, 0, maxShieldLevel);
        }

        public int MaxShieldLevel
        {
            get => maxShieldLevel;
            set => maxShieldLevel = Mathf.Max(1, value);
        }

        public float ShieldHealthBonus
        {
            get => shieldHealthBonus;
            set => shieldHealthBonus = value;
        }

        public bool IsMaxShieldLevel => shieldLevel >= maxShieldLevel;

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

        /// <summary>
        /// Geriye dönük uyumluluk için FireRate değerini döndürür.
        /// </summary>
        public float AttackSpeed
        {
            get => fireRate;
            set => fireRate = value;
        }

        public float MissChance
        {
            get => missChance;
            set => missChance = value;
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

        public GameObject ProjectilePrefab
        {
            get => projectilePrefab;
            set => projectilePrefab = value;
        }

        public float ProjectileSpeed
        {
            get => projectileSpeed;
            set => projectileSpeed = value;
        }

        public float KnockbackDistance
        {
            get => knockbackDistance;
            set => knockbackDistance = value;
        }

        public float StunDuration
        {
            get => stunDuration;
            set => stunDuration = value;
        }

        public float SlowFactor
        {
            get => slowFactor;
            set => slowFactor = value;
        }

        public float SlowDuration
        {
            get => slowDuration;
            set => slowDuration = value;
        }

        public float AreaRadius
        {
            get => areaRadius;
            set => areaRadius = value;
        }

        public int PierceCount
        {
            get => pierceCount;
            set => pierceCount = value;
        }

        public Sprite BulletSprite
        {
            get => bulletSprite;
            set => bulletSprite = value;
        }

        public Color BulletColor
        {
            get => bulletColor;
            set => bulletColor = value;
        }

        public Color SelectionOutlineColor
        {
            get => selectionOutlineColor;
            set => selectionOutlineColor = value;
        }

        public float OutlineOpacity
        {
            get => outlineOpacity;
            set => outlineOpacity = Mathf.Clamp01(value);
        }

        public float OutlineWidth
        {
            get => outlineWidth;
            set => outlineWidth = value;
        }

        public TowerUpgradeData UpgradeData
        {
            get => upgradeData;
            set => upgradeData = value;
        }
        #endregion

        public override BaseData Clone()
        {
            return (TowerData)MemberwiseClone();
        }

        public TowerData CloneData()
        {
            return (TowerData)MemberwiseClone();
        }
    }
}
