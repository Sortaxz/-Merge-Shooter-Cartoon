using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Game.Data;

namespace Game
{
    /// <summary>
    /// Kulenin hedef bulma, saldırı, atış sıklığı (FireRate), şarjör yönetimi (MagazineCapacity),
    /// yeniden dolum süreci (ReloadDuration), ıskalama payı (MissChance) ve mermi fırlatmasını yöneten bileşen.
    /// </summary>
    [DisallowMultipleComponent]
    public class TowerCombatController : MonoBehaviour
    {
        [Header("Referanslar")]
        [SerializeField] private Tower tower;
        [Tooltip("Merminin çıkış noktası. Boş bırakılırsa kulenin kendi transform pozisyonu kullanılır.")]
        [SerializeField] private Transform firePoint;
        [Tooltip("Kulenin LineRenderer tabanlı mermi ışını (Bullet Stream) görsel efekt bileşeni.")]
        [SerializeField] private TowerBeamEffect beamEffect;
        [Tooltip("Editor'de menzil çemberini göster (Debug).")]
        [SerializeField] private bool showRangeGizmo = false;

        [Header("Görsel Işın Ayarları")]
        [Tooltip("Işının sadece aktif savaş slotunda (ActiveTowersBG) mı yoksa her zaman mı görüneceğini belirler.")]
        [SerializeField] private bool onlyFireInActiveSlot = true;
        [Tooltip("Işının sadece menzilde hedef varken mi yoksa savaş slotundayken sürekli mi akacağını belirler.")]
        [SerializeField] private bool requireTargetInRange = false;
        [Tooltip("TowerData.AttackRange değerini UI piksel menziline çeviren ölçek çarpanı.")]
        [SerializeField] private float attackRangeToPixelScale = 330f;

        [Header("Hedefleme Katmanı & Ayarları")]
        [Tooltip("Düşmanların tespit edileceği fiziksel katman (LayerMask).")]
        [SerializeField] private LayerMask enemyLayer = ~0;

        [Header("Nişan Alma Çizgisi & Havuz Ayarları")]
        [Tooltip("Kule ateş ettiğinde Line Renderer'ın anlık devre dışı kalma süresi (saniye)")]
        [SerializeField] private float beamDisableDuration = 1.0f;
        [Tooltip("Önceden oluşturulacak mermi havuzu kapasitesi")]
        [SerializeField] private int initialPoolSize = 12;

        #region Runtime State
        private Enemy _currentTarget;
        private int _currentAmmo;
        private float _lastFireTime = -999f;
        private bool _isReloading;
        private Coroutine _reloadCoroutine;
        private bool _isBeamDisabledOnFire = false;
        private Coroutine _beamDisableCoroutine;
        private readonly Queue<Projectile> _bulletPool = new Queue<Projectile>();
        #endregion

        #region Events
        /// <summary>
        /// Kule her başarılı atış yaptığında tetiklenir: (Enemy target, float damage, bool isHit).
        /// </summary>
        public event Action<Enemy, float, bool> OnFired;

        /// <summary>
        /// Mermi ıskalandığında tetiklenir: (Enemy target).
        /// </summary>
        public event Action<Enemy> OnMissed;

        /// <summary>
        /// Şarjör dolumu başladığında tetiklenir: (float reloadDuration).
        /// </summary>
        public event Action<float> OnReloadStarted;

        /// <summary>
        /// Şarjör dolumu tamamlandığında tetiklenir: (int newAmmoCount).
        /// </summary>
        public event Action<int> OnReloadCompleted;

        /// <summary>
        /// Hedef değiştiğinde tetiklenir: (Enemy newTarget).
        /// </summary>
        public event Action<Enemy> OnTargetChanged;
        #endregion

        #region Properties
        public Tower Tower => tower;
        public TowerBeamEffect BeamEffect => beamEffect;
        public Enemy CurrentTarget => _currentTarget;
        public int CurrentAmmo => _currentAmmo;
        public bool IsReloading => _isReloading;
        public float AttackRange => tower != null && tower.Data != null ? tower.Data.AttackRange : 3f;
        public float EffectiveBeamRangePixels
        {
            get
            {
                float baseBeam = beamEffect != null ? beamEffect.DefaultBeamLength : 1100f;
                float rawRange = (tower == null || tower.Data == null || tower.Data.AttackRange <= 0f)
                    ? baseBeam
                    : Mathf.Clamp(tower.Data.AttackRange * attackRangeToPixelScale, 800f, 2200f);

                float roadScale = CombatCoordinateSpace.GetRoadHeightScaleForLane(GetTowerLaneIndex());
                return rawRange * roadScale;
            }
        }
        public float FireRate => tower != null && tower.Data != null ? Mathf.Max(0.01f, tower.Data.FireRate) : 1f;
        public int MagazineCapacity => tower != null && tower.Data != null ? Mathf.Max(1, tower.Data.MagazineCapacity) : 10;
        public float ReloadDuration => tower != null && tower.Data != null ? Mathf.Max(0.1f, tower.Data.ReloadDuration) : 1.5f;
        public float MissChance => tower != null && tower.Data != null ? tower.Data.MissChance : 0f;
        #endregion

        private void Awake()
        {
            onlyFireInActiveSlot = true;

            if (tower == null)
            {
                tower = GetComponent<Tower>();
            }

            if (firePoint == null)
            {
                Transform found = transform.Find("BeamEffect") ?? transform.Find("FirePoint");
                firePoint = found != null ? found : transform;
            }

            if (beamEffect == null)
            {
                beamEffect = GetComponentInChildren<TowerBeamEffect>(true);
            }
        }

        private void OnEnable()
        {
            if (tower == null) tower = GetComponent<Tower>();
            if (tower != null && tower.MovementController != null)
            {
                tower.MovementController.OnDragStarted += HandleDragStarted;
                tower.MovementController.OnPlacedOnSlot += HandlePlacedOnSlot;
            }
        }

        private void OnDisable()
        {
            if (tower != null && tower.MovementController != null)
            {
                tower.MovementController.OnDragStarted -= HandleDragStarted;
                tower.MovementController.OnPlacedOnSlot -= HandlePlacedOnSlot;
            }
        }

        private void HandleDragStarted(Tower t, Transform originSlot)
        {
            // K03 / İ03: Oyuncu kuleyi tuttuğunda kule yeni atış yapmayı ve hedeflemeyi derhal keser
            _currentTarget = null;
            if (beamEffect != null)
            {
                beamEffect.SetBeamVisible(false);
            }
        }

        private void HandlePlacedOnSlot(Tower t, Transform newSlot)
        {
            // Yeni bir slota yerleştiğinde hedef tazelenir
            _currentTarget = null;
        }

        private void Start()
        {
            InitializeAmmo();
            PrewarmBulletPool();
        }

        private void PrewarmBulletPool()
        {
            int count = Mathf.Max(MagazineCapacity, initialPoolSize);
            GameObject prefab = tower != null && tower.Data != null ? tower.Data.ProjectilePrefab : null;
            if (prefab == null)
            {
                prefab = Resources.Load<GameObject>("Prefabs/Bullets/Bullet_Prefab");
            }
            for (int i = 0; i < count; i++)
            {
                Projectile p = GetPooledBullet(prefab, transform);
                if (p != null)
                {
                    p.ReturnToPool();
                }
            }
            _currentAmmo = MagazineCapacity;
        }

        private void Update()
        {
            if (tower == null || tower.Data == null)
                return;

            // Kule ölü ise işlem yapma
            if (tower.HealthController != null && tower.HealthController.IsDead)
            {
                if (beamEffect != null) beamEffect.SetBeamVisible(false);
                return;
            }

            // K01 / İ01: Savaş evresinde değilse (örneğin Hazırlık Evresinde veya Yenilgide) kule ateş etmez ve ışın kapalı kalır
            if (GameManager.Instance != null && GameManager.Instance.CurrentPhase != GamePhase.Combat)
            {
                if (beamEffect != null) beamEffect.SetBeamVisible(false);
                return;
            }

            // Kule sürükleniyorken veya slota yerleşiyorken ateş etme ve ışını gizle
            if (tower.MovementController != null && (tower.MovementController.IsDragging || tower.MovementController.IsSnapping))
            {
                if (beamEffect != null) beamEffect.SetBeamVisible(false);
                return;
            }

            // Savaş slotu kontrolü (onlyFireInActiveSlot true ise sadece ActiveTowersBG üzerindeki kuleler savaşır)
            if (onlyFireInActiveSlot && !IsInActiveCombatSlot())
            {
                if (beamEffect != null) beamEffect.SetBeamVisible(false);
                return;
            }

            UpdateTarget();

            // Savaş modundayken mermi ışınını aktif tut ve hedefi güncelle
            // Kural 1: Hedef görünür olmasa bile Line Renderer düzgün çalışmalı;
            // ateş anında geçici olarak devre dışı bırakılmalı, süre bitince tekrar açılmalıdır.
            bool shouldShowBeam = !_isBeamDisabledOnFire && !_isReloading && _currentAmmo > 0;
            if (beamEffect != null)
            {
                beamEffect.SetBeamVisible(shouldShowBeam);
                beamEffect.UpdateTarget(_currentTarget);
            }

            if (!_isReloading && _currentTarget != null)
            {
                TryFire();
            }
        }

        /// <summary>
        /// Kulenin aktif savaş hattında (ActiveTowersBG) olup olmadığını kontrol eder.
        /// </summary>
        public bool IsInActiveCombatSlot()
        {
            Transform current = tower != null && tower.MovementController != null && tower.MovementController.CurrentSlot != null
                ? tower.MovementController.CurrentSlot
                : transform.parent;

            while (current != null)
            {
                if (current.name.IndexOf("ActiveTowers", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    current.name.IndexOf("ActiveSlot", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
                current = current.parent;
            }

            return false;
        }

        /// <summary>
        /// Controller başlatma metodu.
        /// </summary>
        public void Initialize(Tower parentTower)
        {
            tower = parentTower;
            SyncBeamRangeWithAttackRange();
            InitializeAmmo();
        }

        /// <summary>
        /// Kule upgrade edildikten sonra menzil ve şarjör değerlerini anında yeniler.
        /// </summary>
        public void RefreshStatsAfterUpgrade()
        {
            SyncBeamRangeWithAttackRange();
            InitializeAmmo();
        }

        private void SyncBeamRangeWithAttackRange()
        {
            if (beamEffect != null && tower != null && tower.Data != null && tower.Data.AttackRange > 0f)
            {
                beamEffect.SetBeamLength(EffectiveBeamRangePixels);
            }
        }

        /// <summary>
        /// Şarjörü doldurur ve state'i sıfırlar.
        /// </summary>
        public void InitializeAmmo()
        {
            _currentAmmo = MagazineCapacity;
            _lastFireTime = -999f;
            _isReloading = false;
            if (_reloadCoroutine != null)
            {
                StopCoroutine(_reloadCoroutine);
                _reloadCoroutine = null;
            }

            if (beamEffect != null)
            {
                bool shouldShow = (!onlyFireInActiveSlot || IsInActiveCombatSlot()) && (!requireTargetInRange || _currentTarget != null);
                beamEffect.SetBeamVisible(shouldShow);
            }
        }

        /// <summary>
        /// Kulenin oturduğu ActiveSlot üzerinden koridor indeksini (0-5) döner.
        /// </summary>
        public int GetTowerLaneIndex()
        {
            Transform slot = tower != null && tower.MovementController != null 
                ? tower.MovementController.CurrentSlot 
                : transform.parent;

            if (slot == null) return -1;
            return GameManager.Instance != null ? GameManager.Instance.GetLaneOfSlot(slot) : -1;
        }

        /// <summary>
        /// Menzil içerisindeki en uygun düşmanı tespit eder.
        /// </summary>
        private void UpdateTarget()
        {
            // Mevcut hedef hala geçerli ve nişan ışını doğrultusunda mı?
            if (_currentTarget != null)
            {
                if (!_currentTarget.gameObject.activeInHierarchy || !IsTargetInBeam(_currentTarget))
                {
                    SetTarget(null);
                }
            }

            // Hedef yoksa nişan ışını doğrultusundaki en yakın hedefi ara
            if (_currentTarget == null)
            {
                Enemy closestEnemy = FindClosestEnemy();
                if (closestEnemy != null)
                {
                    SetTarget(closestEnemy);
                }
            }
        }

        private void SetTarget(Enemy newTarget)
        {
            if (_currentTarget != newTarget)
            {
                _currentTarget = newTarget;
                OnTargetChanged?.Invoke(_currentTarget);
            }
        }

        /// <summary>
        /// Belirtilen düşmanın kulenin nişan ışını (BeamEffect) doğrultusunda olup olmadığını kontrol eder.
        /// Kuleler sadece kendi koridorlarındaki ve ışının çarptığı düşmanlara hasar verebilir.
        /// </summary>
        private bool IsTargetInBeam(Enemy enemy)
        {
            if (enemy == null || !enemy.gameObject.activeInHierarchy) return false;
            if (enemy.HealthController != null && enemy.HealthController.IsDead) return false;

            int laneIndex = GetTowerLaneIndex();
            float maxBeamRange = EffectiveBeamRangePixels;

            // 1. Koridor kontrolü: Kule aktif slottaysa sadece kendi koridorundaki düşmanları vurabilir
            if (laneIndex >= 0 && enemy.LaneIndex >= 0)
            {
                if (enemy.LaneIndex != laneIndex)
                    return false;
            }

            // 2. Kuleye göre ortak Canvas referans uzayında bağıl Y/X konumu (B06: ekran DPI/oran ve kule ölçeğinden bağımsız)
            Vector2 relPos = CombatCoordinateSpace.GetRelativePositionInCanvasUnits(transform, enemy.transform);
            if (relPos.y <= 5f || relPos.y > maxBeamRange)
                return false;

            // 3. Yatay hiza kontrolü (Işın genişliği sınırları)
            float beamTolerance = beamEffect != null ? Mathf.Max(beamEffect.BeamWidth * 2f, 80f) : 80f;
            if (Mathf.Abs(relPos.x) > beamTolerance)
                return false;

            return true;
        }

        /// <summary>
        /// Kulenin kendi koridorundaki veya nişan ışınıyla (BeamEffect) kesişen en yakın düşmanı bulur.
        /// Işın doğrultusunda düşman yoksa kesinlikle hedef seçilmez ve düşmanlara hasar verilmez.
        /// </summary>
        public Enemy FindClosestEnemy()
        {
            if (tower == null || tower.MovementController == null)
                return null;

            int laneIndex = GetTowerLaneIndex();

            // Kule aktif savaş slotunda değilse (MergeGrid içerisindeyse) hedef aramaz
            if (onlyFireInActiveSlot && laneIndex < 0)
                return null;

            Enemy closest = null;
            float minDistance = float.MaxValue;

            // 1. Kendi koridorundaki (LaneIndex) canlı düşmanları tara (Öncelikli yöntem)
            if (GameManager.Instance != null && laneIndex >= 0)
            {
                List<Enemy> enemiesInLane = GameManager.Instance.GetEnemiesInLane(laneIndex);
                for (int i = 0; i < enemiesInLane.Count; i++)
                {
                    Enemy e = enemiesInLane[i];
                    if (!IsTargetInBeam(e)) continue;

                    Vector2 relPos = CombatCoordinateSpace.GetRelativePositionInCanvasUnits(transform, e.transform);
                    if (relPos.y < minDistance)
                    {
                        minDistance = relPos.y;
                        closest = e;
                    }
                }
            }

            // 2. Geometrik Işın Kesişimi Kontrolü (Fallback / Serbest Düşman Doğrulaması)
            if (closest == null && GameManager.Instance != null)
            {
                IReadOnlyList<Enemy> allEnemies = GameManager.Instance.ActiveEnemies;
                if (allEnemies != null)
                {
                    for (int i = 0; i < allEnemies.Count; i++)
                    {
                        Enemy e = allEnemies[i];
                        if (!IsTargetInBeam(e)) continue;

                        Vector2 relPos = CombatCoordinateSpace.GetRelativePositionInCanvasUnits(transform, e.transform);
                        if (relPos.y < minDistance)
                        {
                            minDistance = relPos.y;
                            closest = e;
                        }
                    }
                }
            }

            return closest;
        }

        /// <summary>
        /// Atış süresi ve şarjör durumuna göre atış yapmayı dener.
        /// </summary>
        public bool TryFire()
        {
            if (_isReloading)
                return false;

            if (_currentAmmo <= 0)
            {
                StartReload();
                return false;
            }

            float fireCooldown = 1f / FireRate;
            if (Time.time - _lastFireTime < fireCooldown)
                return false;

            ExecuteFire();
            return true;
        }

        private void ExecuteFire()
        {
            _lastFireTime = Time.time;
            _currentAmmo--;

            TowerData data = tower.Data;
            float damage = data != null ? data.Damage : 10f;

            // Iskalama olasılığı hesabı
            bool isHit = true;
            if (MissChance > 0f)
            {
                float roll = UnityEngine.Random.Range(0f, 100f);
                if (roll < MissChance)
                {
                    isHit = false;
                }
            }

            // Mermi objesi fırlatma
            SpawnProjectile(data, _currentTarget, damage, isHit);

            // Kural 1: Kule ateş ettiğinde Line Renderer anlık olarak devre dışı (Disable) olmalı
            // ve belirlenen süre sonra tekrar etkinleştirilmeli (Enable).
            TriggerBeamDisableOnFire();

            if (!isHit)
            {
                OnMissed?.Invoke(_currentTarget);
                Debug.Log($"[{nameof(TowerCombatController)}] {gameObject.name} atış yaptı ancak hedefi ıskaladı (%{MissChance} şans)!");
            }

            OnFired?.Invoke(_currentTarget, damage, isHit);

            // Şarjör bittiyse otomatik doldurmayı başlat
            if (_currentAmmo <= 0)
            {
                StartReload();
            }
        }

        private void SpawnProjectile(TowerData data, Enemy target, float damage, bool isHit)
        {
            int laneIndex = GetTowerLaneIndex();
            Transform road = null;
            if (GameManager.Instance != null && laneIndex >= 0 && laneIndex < GameManager.Instance.EnemyRoads.Count)
            {
                road = GameManager.Instance.EnemyRoads[laneIndex];
            }

            Transform parent = road != null ? road : (target != null && target.RoadTransform != null ? target.RoadTransform : transform.parent);
            if (parent == null)
            {
                Canvas canvas = FindAnyObjectByType<Canvas>();
                if (canvas != null) parent = canvas.transform;
            }

            GameObject prefab = data != null ? data.ProjectilePrefab : null;
            if (prefab == null)
            {
                prefab = Resources.Load<GameObject>("Prefabs/Bullets/Bullet_Prefab");
            }

            int tier = data != null ? data.Tier : 1;
            float projSpeed = data != null && data.ProjectileSpeed > 100f ? data.ProjectileSpeed : GetTierDefaultProjectileSpeed(tier);
            float knockback = data != null && data.KnockbackDistance > 0f ? data.KnockbackDistance : GetTierDefaultKnockback(tier);
            float stun = data != null ? data.StunDuration : GetTierDefaultStun(tier);
            float slow = data != null ? data.SlowFactor : 1f;
            float slowDur = data != null ? data.SlowDuration : 0f;
            float area = data != null && data.AreaRadius > 0f ? data.AreaRadius : GetTierDefaultAreaRadius(tier);
            int pierce = data != null && data.PierceCount > 0 ? data.PierceCount : GetTierDefaultPierce(tier);
            Sprite sprite = data != null && data.BulletSprite != null ? data.BulletSprite : GetTierDefaultBulletSprite(tier);
            Color color = data != null && data.BulletColor.a > 0.1f && data.BulletColor != Color.white 
                ? data.BulletColor 
                : GetTierBulletColor(tier);
            Vector2 bulletSize = GetTierBulletSize(tier);

            // Çift namlu kontrolü (Tier 3, 4 vb. çift ışınlı kulelerde çift mermi fırlat)
            bool isDual = beamEffect != null && beamEffect.IsDualBeam;
            float dualSpacing = 28f;

            if (!isDual)
            {
                CreateSingleBullet(prefab, parent, Vector2.zero, target, damage, projSpeed, laneIndex, road,
                                   knockback, stun, slow, slowDur, area, pierce, sprite, color, bulletSize);
            }
            else
            {
                float halfD = dualSpacing * 0.5f;
                CreateSingleBullet(prefab, parent, new Vector2(-halfD, 0f), target, damage * 0.55f, projSpeed, laneIndex, road,
                                   knockback, stun, slow, slowDur, area, pierce, sprite, color, bulletSize * 0.9f);
                CreateSingleBullet(prefab, parent, new Vector2(halfD, 0f), target, damage * 0.55f, projSpeed, laneIndex, road,
                                   knockback, stun, slow, slowDur, area, pierce, sprite, color, bulletSize * 0.9f);
            }

            PlayMuzzleFlash(color, isDual, dualSpacing);
            PlayRecoil();
        }

        private void TriggerBeamDisableOnFire()
        {
            if (beamEffect == null) return;

            if (_beamDisableCoroutine != null)
            {
                StopCoroutine(_beamDisableCoroutine);
            }

            if (gameObject.activeInHierarchy)
            {
                _beamDisableCoroutine = StartCoroutine(BeamDisableRoutine());
            }
        }

        private IEnumerator BeamDisableRoutine()
        {
            _isBeamDisabledOnFire = true;
            if (beamEffect != null)
            {
                beamEffect.SetBeamVisible(false);
            }

            // Kural 1: Ateş edildiğinde LineRenderer devre dışı kalır ve belirlenen süre sonra tekrar etkinleşir
            float waitDuration = Mathf.Max(0.2f, beamDisableDuration);
            yield return new WaitForSeconds(waitDuration);

            _isBeamDisabledOnFire = false;
            if (beamEffect != null && !_isReloading && _currentAmmo > 0)
            {
                beamEffect.SetBeamVisible(true);
            }
            _beamDisableCoroutine = null;
        }

        private Projectile GetPooledBullet(GameObject prefab, Transform parent)
        {
            while (_bulletPool.Count > 0)
            {
                Projectile p = _bulletPool.Dequeue();
                if (p != null)
                {
                    p.transform.SetParent(parent, false);
                    return p;
                }
            }

            // Havuzda boşta mermi yoksa yenisini üret ve havuza bağla
            GameObject bulletObj;
            if (prefab != null)
            {
                bulletObj = Instantiate(prefab, parent);
            }
            else
            {
                bulletObj = new GameObject("Bullet", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(Projectile));
                bulletObj.transform.SetParent(parent, false);
            }

            Projectile projectile = bulletObj.GetComponent<Projectile>() ?? bulletObj.AddComponent<Projectile>();
            projectile.OnReturnToPool += HandleBulletReturnedToPool;
            return projectile;
        }

        private void HandleBulletReturnedToPool(Projectile proj)
        {
            if (proj != null && !_bulletPool.Contains(proj))
            {
                _bulletPool.Enqueue(proj);
            }

            // Kural: Mermi havuza ve şarjöre geri döndüğünde, şarjör kapasitesini yenile
            if (_currentAmmo < MagazineCapacity)
            {
                _currentAmmo++;
                if (_isReloading && _currentAmmo >= MagazineCapacity)
                {
                    _isReloading = false;
                    if (_reloadCoroutine != null)
                    {
                        StopCoroutine(_reloadCoroutine);
                        _reloadCoroutine = null;
                    }
                    OnReloadCompleted?.Invoke(_currentAmmo);
                }
            }
        }

        private void CreateSingleBullet(
            GameObject prefab,
            Transform parent,
            Vector2 offset,
            Enemy target,
            float damage,
            float speed,
            int lane,
            Transform road,
            float knockback,
            float stun,
            float slow,
            float slowDur,
            float area,
            int pierce,
            Sprite sprite,
            Color color,
            Vector2 size)
        {
            Projectile projectile = GetPooledBullet(prefab, parent);
            GameObject bulletObj = projectile.gameObject;

            bulletObj.transform.SetAsLastSibling();
            bulletObj.transform.localScale = Vector3.one;
            bulletObj.transform.localRotation = Quaternion.identity;

            RectTransform rt = projectile.RectTransform != null ? projectile.RectTransform : bulletObj.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = size;

                // Yolun ve namlu çıkış noktasının hizasında mermiyi başlat
                RectTransform roadRect = road != null ? road.GetComponent<RectTransform>() : null;
                Vector2 startPos = new Vector2(offset.x, -350f + offset.y);
                if (roadRect != null)
                {
                    Vector3 spawnWorldPos = firePoint != null ? firePoint.position : transform.position;
                    if (RectTransformUtility.ScreenPointToLocalPointInRectangle(roadRect, RectTransformUtility.WorldToScreenPoint(null, spawnWorldPos), null, out Vector2 localPoint))
                    {
                        startPos = new Vector2(offset.x + localPoint.x, localPoint.y + offset.y);
                    }
                    else
                    {
                        float startY = roadRect.rect.yMin + 30f;
                        startPos = new Vector2(offset.x, startY + offset.y);
                    }
                }
                rt.anchoredPosition = startPos;
            }

            bulletObj.SetActive(true);
            projectile.Initialize(target, damage, speed, lane, road, knockback, stun, slow, slowDur, area, pierce, sprite, color);
        }

        private float GetTierDefaultProjectileSpeed(int tier)
        {
            return 850f + (tier - 1) * 60f;
        }

        private float GetTierDefaultKnockback(int tier)
        {
            switch (tier)
            {
                case 1:  return 40f;
                case 2:  return 55f;
                case 3:  return 65f;
                case 4:  return 80f;
                case 5:  return 95f;
                case 6:  return 110f;
                case 7:  return 125f;
                case 8:  return 140f;
                case 9:  return 165f;
                case 10: return 200f;
                default: return 50f;
            }
        }

        private float GetTierDefaultStun(int tier)
        {
            switch (tier)
            {
                case 3:  return 0.35f;
                case 4:  return 0.50f;
                case 7:  return 0.65f;
                case 8:  return 1.00f;
                case 9:  return 1.25f;
                case 10: return 1.60f;
                default: return 0f;
            }
        }

        private Vector2 GetTierBulletSize(int tier)
        {
            switch (tier)
            {
                case 1:  return new Vector2(26f, 44f);
                case 2:  return new Vector2(28f, 48f);
                case 3:  return new Vector2(24f, 42f);
                case 4:  return new Vector2(30f, 52f);
                case 5:  return new Vector2(36f, 58f);
                case 6:  return new Vector2(40f, 62f);
                case 7:  return new Vector2(42f, 66f);
                case 8:  return new Vector2(44f, 70f);
                case 9:  return new Vector2(48f, 76f);
                case 10: return new Vector2(54f, 84f);
                default: return new Vector2(32f, 50f);
            }
        }

        private float GetTierDefaultAreaRadius(int tier)
        {
            switch (tier)
            {
                case 6:  return 70f;
                case 9:  return 90f;
                case 10: return 110f;
                default: return 0f;
            }
        }

        private int GetTierDefaultPierce(int tier)
        {
            switch (tier)
            {
                case 7:  return 1;
                case 10: return 2;
                default: return 0;
            }
        }

        private void PlayMuzzleFlash(Color bulletColor, bool isDual, float dualSpacing)
        {
            if (!gameObject.activeInHierarchy) return;

            if (!isDual)
            {
                SpawnSingleMuzzleFlash(Vector2.zero, bulletColor);
            }
            else
            {
                float halfD = dualSpacing * 0.5f;
                SpawnSingleMuzzleFlash(new Vector2(-halfD, 0f), bulletColor);
                SpawnSingleMuzzleFlash(new Vector2(halfD, 0f), bulletColor);
            }
        }

        private void SpawnSingleMuzzleFlash(Vector2 localOffset, Color color)
        {
            GameObject flashObj = new GameObject("MuzzleFlash", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            flashObj.transform.SetParent(transform, false);

            RectTransform rt = flashObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(55f, 55f);
            rt.anchoredPosition = new Vector2(localOffset.x, 60f + localOffset.y);

            Image img = flashObj.GetComponent<Image>();
            img.color = color;
            Sprite firstFrame = Resources.Load<Sprite>("Picture/Shoot fx/Shoot fx-animation_00");
            if (firstFrame != null)
            {
                img.sprite = firstFrame;
            }

            StartCoroutine(AnimateMuzzleFlash(flashObj, img));
        }

        private IEnumerator AnimateMuzzleFlash(GameObject flashObj, Image img)
        {
            float frameDuration = 0.02f;
            for (int i = 0; i <= 4; i++)
            {
                if (flashObj == null) yield break;

                Sprite s = Resources.Load<Sprite>($"Picture/Shoot fx/Shoot fx-animation_{i:D2}");
                if (s != null && img != null)
                {
                    img.sprite = s;
                }
                yield return new WaitForSeconds(frameDuration);
            }

            if (flashObj != null)
            {
                Destroy(flashObj);
            }
        }

        private void PlayRecoil()
        {
            if (!gameObject.activeInHierarchy) return;
            StartCoroutine(RecoilRoutine());
        }

        private IEnumerator RecoilRoutine()
        {
            Transform tr = transform;
            Vector3 originalLocalPos = tr.localPosition;
            Vector3 kickPos = originalLocalPos + new Vector3(0f, -5f, 0f);

            float kickTime = 0.03f;
            float recoverTime = 0.06f;
            float elapsed = 0f;

            while (elapsed < kickTime)
            {
                elapsed += Time.deltaTime;
                tr.localPosition = Vector3.Lerp(originalLocalPos, kickPos, elapsed / kickTime);
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < recoverTime)
            {
                elapsed += Time.deltaTime;
                tr.localPosition = Vector3.Lerp(kickPos, originalLocalPos, elapsed / recoverTime);
                yield return null;
            }

            tr.localPosition = originalLocalPos;
        }

        private Sprite GetTierDefaultBulletSprite(int tier)
        {
            string spriteName = tier >= 6 ? "Picture/Bullets/4" : (tier >= 4 ? "Picture/Bullets/3" : (tier >= 2 ? "Picture/Bullets/1" : "Picture/Bullets/2"));
            Sprite s = Resources.Load<Sprite>(spriteName);
            if (s == null) s = Resources.Load<Sprite>("Picture/Bullets/2");
            return s;
        }

        private Color GetTierBulletColor(int tier)
        {
            switch (tier)
            {
                case 1:  return new Color(0.20f, 1.00f, 0.35f, 1f); // Neon Lime
                case 2:  return new Color(0.10f, 1.00f, 0.60f, 1f); // Emerald
                case 3:  return new Color(0.00f, 0.95f, 1.00f, 1f); // Cyan
                case 4:  return new Color(0.15f, 0.75f, 1.00f, 1f); // Electric Blue
                case 5:  return new Color(1.00f, 0.85f, 0.15f, 1f); // Gold
                case 6:  return new Color(1.00f, 0.50f, 0.10f, 1f); // Fire Orange
                case 7:  return new Color(1.00f, 0.20f, 0.35f, 1f); // Crimson
                case 8:  return new Color(0.90f, 0.25f, 1.00f, 1f); // Magenta
                case 9:  return new Color(0.65f, 0.40f, 1.00f, 1f); // Plasma Purple
                case 10: return new Color(0.85f, 0.98f, 1.00f, 1f); // Hyper Arctic
                default: return Color.green;
            }
        }

        private void ApplyDamageToEnemy(Enemy enemy, float damage)
        {
            if (enemy == null) return;

            // Düşmanın canını düşürme (EnemyHealthController veya EnemyData üzerinden)
            if (enemy.HealthController != null)
            {
                enemy.HealthController.TakeDamage(damage);
            }
            else if (enemy.Data != null)
            {
                float enemyArmor = Mathf.Max(0f, enemy.Data.Armor);
                float netDamage = Mathf.Max(1f, damage - enemyArmor);
                enemy.Data.CurrentHealth = Mathf.Max(0f, enemy.Data.CurrentHealth - netDamage);

                Debug.Log($"[{nameof(TowerCombatController)}] Kule hedefe vurdu: {enemy.Data.EntityName} (-{netDamage} HP). Kalan: {enemy.Data.CurrentHealth}");

                if (enemy.Data.CurrentHealth <= 0f)
                {
                    enemy.gameObject.SetActive(false);
                }
            }
        }

        /// <summary>
        /// Şarjör doldurma sürecini başlatır.
        /// </summary>
        public void StartReload()
        {
            if (_isReloading)
                return;

            if (beamEffect != null)
            {
                beamEffect.SetBeamVisible(false);
            }

            if (_reloadCoroutine != null)
            {
                StopCoroutine(_reloadCoroutine);
            }

            _reloadCoroutine = StartCoroutine(ReloadRoutine());
        }

        private IEnumerator ReloadRoutine()
        {
            _isReloading = true;
            float duration = ReloadDuration;
            OnReloadStarted?.Invoke(duration);
            Debug.Log($"[{nameof(TowerCombatController)}] {gameObject.name} şarjör dolduruyor ({duration} sn)...");

            yield return new WaitForSeconds(duration);

            _currentAmmo = MagazineCapacity;
            _isReloading = false;
            _reloadCoroutine = null;

            OnReloadCompleted?.Invoke(_currentAmmo);
            Debug.Log($"[{nameof(TowerCombatController)}] {gameObject.name} şarjör dolumu tamamlandı! ({_currentAmmo} mermi hazır)");
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (!showRangeGizmo) return;
            Gizmos.color = new Color(1f, 1f, 0f, 0.25f);
            Gizmos.DrawWireSphere(transform.position, AttackRange);
        }
#endif
    }
}

