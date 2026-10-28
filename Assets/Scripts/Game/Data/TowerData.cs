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

        [Tooltip("Ateşlenen merminin hedef yönünde havada ilerleme sürati.")]
        [SerializeField] private float projectileSpeed = 10f;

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
