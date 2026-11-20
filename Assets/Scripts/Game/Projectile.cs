using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Game
{
    /// <summary>
    /// Kulelerden fırlatılan mermi / roket / lazer nesnelerini yöneten bileşen.
    /// Rigidbody2D kullanarak hedefe doğru fiziksel olarak uçar, duraksamaz.
    /// Düşmana veya koridordaki canavara çarptığında hasar ve efektleri uygular,
    /// çarpışma sonrası kendisini devre dışı bırakıp (Disable) kulenin mühimmat havuzuna (Pool) iade eder.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(CircleCollider2D))]
    public class Projectile : MonoBehaviour
    {
        [Header("Görsel & Referanslar")]
        [SerializeField] private Image bulletImage;
        [SerializeField] private RectTransform rectTransform;
        [SerializeField] private Rigidbody2D rb2d;
        [SerializeField] private CircleCollider2D circleCollider;

        [Header("Hareket Parametreleri")]
        [Tooltip("Merminin fiziksel uçuş hızı (Birim / saniye).")]
        [SerializeField] private float speed = 850f;
        [Tooltip("Düşmana çarpma algılama mesafesi (piksel).")]
        [SerializeField] private float hitRadius = 36f;

        [Header("Temel Hasar")]
        [Tooltip("Merminin hedefe uygulayacağı temel hasar miktarı.")]
        [SerializeField] private float damage = 12f;

        [Header("Özel Mermi Özellikleri")]
        [Tooltip("Çarpma anında düşmanı koridor boyunca geriye itme mesafesi (piksel).")]
        [SerializeField] private float knockbackDistance = 50f;

        [Tooltip("Çarpma anında düşmanı dondurma / sersemletme süresi (Saniye). 0 ise sersemletmez.")]
        [SerializeField] private float stunDuration = 0f;

        [Tooltip("Çarpma anında düşmanın hareket hızını düşürme katsayısı (0.5f = %50 yavaşlama). 1 ise yavaşlatmaz.")]
        [Range(0.05f, 1f)]
        [SerializeField] private float slowFactor = 1f;

        [Tooltip("Yavaşlatma etkisinin süresi (Saniye).")]
        [SerializeField] private float slowDuration = 0f;

        [Tooltip("Çarpma anında çevredeki düşmanlara alan hasarı uygulama yarıçapı (0 ise tek hedef).")]
        [SerializeField] private float areaRadius = 0f;

        [Tooltip("Merminin delip geçebileceği düşman adedi (0 ise ilk düşmanda yok olur).")]
        [SerializeField] private int pierceCount = 0;

        [Header("Ömür & Havuz Ayarları")]
        [Tooltip("Merminin hedefe ulaşamadığında veya menzil dışına çıktığında yok olma ve havuza geri dönme süresi (saniye).")]
        [SerializeField] private float lifetime = 3.5f;

        #region Events & Pooling
        /// <summary>
        /// Mermi hedefe çarptığında veya menzil dışına çıktığında havuza iade edilmek üzere tetiklenir.
        /// </summary>
        public event Action<Projectile> OnReturnToPool;
        #endregion

        #region Runtime State
        private Enemy _target;
        private int _laneIndex = -1;
        private Transform _roadTransform;
        private RectTransform _roadRect;
        private Vector2 _moveDirection = Vector2.up;
        private float _spawnTime;
        private int _currentPiercesRemaining;
        private readonly HashSet<Enemy> _hitEnemies = new HashSet<Enemy>();
        private bool _isReturnedToPool = false;
        private bool _isActive = false;
        private Material _bulletMaterialInstance;
        #endregion

        #region Properties
        public float Damage { get => damage; set => damage = value; }
        public float Speed { get => speed; set => speed = value; }
        public float KnockbackDistance { get => knockbackDistance; set => knockbackDistance = value; }
        public float StunDuration { get => stunDuration; set => stunDuration = value; }
        public float SlowFactor { get => slowFactor; set => slowFactor = value; }
        public float SlowDuration { get => slowDuration; set => slowDuration = value; }
        public float AreaRadius { get => areaRadius; set => areaRadius = value; }
        public int PierceCount { get => pierceCount; set => pierceCount = value; }
        public float Lifetime { get => lifetime; set => lifetime = value; }
        public Enemy Target => _target;
        public int LaneIndex => _laneIndex;
        public Image BulletImage => bulletImage;
        public RectTransform RectTransform => rectTransform;
        public Rigidbody2D Rigidbody2D => rb2d;
        public bool IsActive => _isActive;
        #endregion

        private void Awake()
        {
            if (rectTransform == null)
            {
                rectTransform = GetComponent<RectTransform>();
            }
            if (bulletImage == null)
            {
                bulletImage = GetComponent<Image>();
            }
            if (rb2d == null)
            {
                rb2d = GetComponent<Rigidbody2D>() ?? gameObject.AddComponent<Rigidbody2D>();
            }
            if (circleCollider == null)
            {
                circleCollider = GetComponent<CircleCollider2D>() ?? gameObject.AddComponent<CircleCollider2D>();
            }

            ConfigurePhysics();
        }

        private void OnDisable()
        {
            _isActive = false;
            if (!_isReturnedToPool)
            {
                ReturnToPool();
            }
        }

        private void ConfigurePhysics()
        {
            if (rb2d != null)
            {
                rb2d.bodyType = RigidbodyType2D.Kinematic;
                rb2d.gravityScale = 0f;
                rb2d.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                rb2d.interpolation = RigidbodyInterpolation2D.Interpolate;
                rb2d.freezeRotation = true;
                rb2d.simulated = true;
            }

            if (circleCollider != null)
            {
                circleCollider.isTrigger = true;
                circleCollider.radius = 28f;
            }
        }

        /// <summary>
        /// Mermiyi hedef, hız, hasar, özel efekt parametreleri ve Shader Graph materyali ile başlatır.
        /// </summary>
        public void Initialize(
            Enemy target,
            float damageAmount,
            float projectileSpeed,
            int lane = -1,
            Transform road = null,
            float knockback = 50f,
            float stun = 0f,
            float slow = 1f,
            float slowDur = 0f,
            float area = 0f,
            int pierce = 0,
            Sprite sprite = null,
            Color? color = null)
        {
            _target = target;
            damage = damageAmount;
            speed = projectileSpeed > 100f ? projectileSpeed : 850f;
            _laneIndex = lane;
            _roadTransform = road;
            knockbackDistance = knockback;
            stunDuration = stun;
            slowFactor = slow;
            slowDuration = slowDur;
            areaRadius = area;
            pierceCount = pierce;
            _currentPiercesRemaining = pierce;
            _spawnTime = Time.time;
            _isReturnedToPool = false;
            _isActive = true;
            _hitEnemies.Clear();

            if (lifetime <= 0.1f)
            {
                lifetime = 3.5f;
            }

            if (rectTransform == null)
            {
                rectTransform = GetComponent<RectTransform>();
            }

            if (_roadTransform != null)
            {
                _roadRect = _roadTransform.GetComponent<RectTransform>();
            }

            ConfigurePhysics();

            if (bulletImage == null)
            {
                bulletImage = GetComponent<Image>();
            }

            Color bulletColor = color.HasValue ? color.Value : Color.white;

            if (bulletImage != null)
            {
                if (sprite != null)
                {
                    bulletImage.sprite = sprite;
                }
                else if (bulletImage.sprite == null)
                {
                    bulletImage.sprite = Resources.Load<Sprite>("Picture/Bullets/2");
                }

                bulletImage.color = bulletColor;
                ApplyEnergyShaderMaterial(bulletColor);
            }

            // Merminin yönünü yukarıya doğru ayarla
            _moveDirection = Vector2.up;
            transform.localRotation = Quaternion.identity;

            if (rb2d != null)
            {
                rb2d.simulated = true;
                rb2d.linearVelocity = _moveDirection * speed;
            }
        }

        private void ApplyEnergyShaderMaterial(Color bulletColor)
        {
            if (_bulletMaterialInstance == null)
            {
                Material sourceMat = Resources.Load<Material>("Materials/TowerBulletMaterial");
                if (sourceMat == null)
                {
                    Shader energyShader = Shader.Find("Custom/EnergyProjectile");
                    if (energyShader == null) energyShader = Shader.Find("UI/Default");
                    _bulletMaterialInstance = new Material(energyShader);
                }
                else
                {
                    _bulletMaterialInstance = new Material(sourceMat);
                }
            }

            if (_bulletMaterialInstance != null && bulletImage != null)
            {
                if (_bulletMaterialInstance.HasProperty("_Color"))
                {
                    _bulletMaterialInstance.SetColor("_Color", bulletColor);
                }
                bulletImage.material = _bulletMaterialInstance;
            }
        }

        private void Update()
        {
            if (!_isActive || _isReturnedToPool) return;

            // 1. Zaman aşımı kontrolü: Belirlenen ömür süresi dolduğunda devre dışı kalıp havuza iade
            if (Time.time - _spawnTime >= lifetime)
            {
                ReturnToPool();
                return;
            }

            // 2. Ekran dışı sınır kontrolü: Ekranın çok üstüne çıktıysa havuza iade
            Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(null, transform.position);
            if (screenPos.y > Screen.height + 150f)
            {
                ReturnToPool();
                return;
            }

            MoveStep(Time.deltaTime);
            CheckProximityCollision();
        }

        private void FixedUpdate()
        {
            if (!_isActive || _isReturnedToPool) return;

            if (rb2d != null)
            {
                float worldFactor = (transform.lossyScale.y > 0.00001f) ? transform.lossyScale.y : 0.006f;
                rb2d.linearVelocity = _moveDirection * (speed * worldFactor);
                rb2d.position = transform.position;
            }
        }

        private void MoveStep(float dt)
        {
            // Eğer canlı ve geçerli bir hedef varsa yönü hedefe doğru hizala
            if (_target != null && _target.gameObject.activeInHierarchy && _target.HealthController != null && !_target.HealthController.IsDead)
            {
                if (transform.parent == _target.transform.parent && rectTransform != null)
                {
                    RectTransform targetRt = _target.transform as RectTransform;
                    if (targetRt != null)
                    {
                        Vector2 targetPos = targetRt.anchoredPosition;
                        Vector2 currentPos = rectTransform.anchoredPosition;
                        Vector2 toTarget = targetPos - currentPos;
                        if (toTarget.sqrMagnitude > 1f)
                        {
                            _moveDirection = toTarget.normalized;
                        }
                    }
                }
                else
                {
                    Vector3 diff = _target.transform.position - transform.position;
                    if (diff.sqrMagnitude > 0.0001f)
                    {
                        _moveDirection = new Vector2(diff.x, diff.y).normalized;
                    }
                }
            }
            else
            {
                if (_moveDirection.sqrMagnitude < 0.01f || _moveDirection.y < 0f)
                {
                    _moveDirection = Vector2.up;
                }
            }

            // Canvas UI RectTransform koordinatlarını güncelle
            if (rectTransform != null)
            {
                rectTransform.anchoredPosition += _moveDirection * (speed * dt);

                if (_moveDirection.sqrMagnitude > 0.001f)
                {
                    float angle = Mathf.Atan2(_moveDirection.y, _moveDirection.x) * Mathf.Rad2Deg - 90f;
                    rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
                }

                // Yolun üst sınırını aşınca havuza iade
                float topLimit = _roadRect != null ? _roadRect.rect.yMax + 100f : 2000f;
                if (rectTransform.anchoredPosition.y > topLimit)
                {
                    ReturnToPool();
                }
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!_isActive || _isReturnedToPool) return;

            Enemy enemy = other.GetComponentInParent<Enemy>() ?? other.GetComponent<Enemy>();
            if (enemy != null && !_hitEnemies.Contains(enemy))
            {
                if (enemy.HealthController != null && enemy.HealthController.IsDead)
                    return;

                HitEnemy(enemy);
            }
        }

        private void CheckProximityCollision()
        {
            if (!_isActive || _isReturnedToPool) return;

            // 1. Doğrudan hedefe olan temas kontrolü
            if (_target != null && _target.gameObject.activeInHierarchy && _target.HealthController != null && !_target.HealthController.IsDead)
            {
                if (IsCloseEnoughToEnemy(_target))
                {
                    HitEnemy(_target);
                    return;
                }
            }

            // 2. Kendi koridorundaki diğer düşmanlarla temas kontrolü
            if (GameManager.Instance != null && _laneIndex >= 0)
            {
                List<Enemy> enemiesInLane = GameManager.Instance.GetEnemiesInLane(_laneIndex);
                if (enemiesInLane != null)
                {
                    for (int i = 0; i < enemiesInLane.Count; i++)
                    {
                        Enemy e = enemiesInLane[i];
                        if (e == null || !e.gameObject.activeInHierarchy || _hitEnemies.Contains(e))
                            continue;
                        if (e.HealthController != null && e.HealthController.IsDead)
                            continue;

                        if (IsCloseEnoughToEnemy(e))
                        {
                            HitEnemy(e);
                            return;
                        }
                    }
                }
            }
        }

        private bool IsCloseEnoughToEnemy(Enemy enemy)
        {
            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            if (enemy == null || rectTransform == null) return false;

            // 1. Aynı yol (EnemyRoad) içerisindeki koridor ve mesafe kontrolü (Canvas UI koordinatları)
            RectTransform enemyRect = enemy.GetComponent<RectTransform>();
            if (enemyRect != null && transform.parent == enemy.transform.parent)
            {
                Vector2 diff = enemyRect.anchoredPosition - rectTransform.anchoredPosition;
                // Mermi aynı koridorda olmalı
                bool horiz = Mathf.Abs(diff.x) <= hitRadius * 1.25f;
                // Mermi aşağıdan yukarıya doğru gittiği için düşmana ulaştığında (diff.y <= hitRadius)
                // ve arkasında kalmadığında (diff.y >= -hitRadius)
                bool vert = diff.y <= hitRadius && diff.y >= -hitRadius;
                if (horiz && vert) return true;
                return false;
            }

            // 2. Farklı hiyerarşilerde iseler ekran koordinatları (Screen Point) üzerinden piksel mesafesi kontrolü
            Vector2 screenBullet = RectTransformUtility.WorldToScreenPoint(null, transform.position);
            Vector2 screenEnemy = RectTransformUtility.WorldToScreenPoint(null, enemy.transform.position);
            if (Vector2.Distance(screenBullet, screenEnemy) <= hitRadius)
            {
                return true;
            }

            return false;
        }

        private void HitEnemy(Enemy primaryEnemy)
        {
            if (!_isActive || _isReturnedToPool || primaryEnemy == null) return;

            _hitEnemies.Add(primaryEnemy);

            // 1. Düşmana hasar ve fiziksel/debuff etkileri uygula
            ApplyEffectsToEnemy(primaryEnemy, damage);

            // 2. Alan hasarı (Area of Effect)
            if (areaRadius > 0f && GameManager.Instance != null)
            {
                IReadOnlyList<Enemy> allEnemies = GameManager.Instance.ActiveEnemies;
                if (allEnemies != null)
                {
                    for (int i = 0; i < allEnemies.Count; i++)
                    {
                        Enemy nearby = allEnemies[i];
                        if (nearby == null || nearby == primaryEnemy || _hitEnemies.Contains(nearby)) continue;
                        if (nearby.HealthController != null && nearby.HealthController.IsDead) continue;

                        float dist = Vector3.Distance(primaryEnemy.transform.position, nearby.transform.position);
                        if (dist <= areaRadius)
                        {
                            _hitEnemies.Add(nearby);
                            ApplyEffectsToEnemy(nearby, damage * 0.65f);
                        }
                    }
                }
            }

            // 3. Delme (Pierce) kontrolü
            if (_currentPiercesRemaining > 0)
            {
                _currentPiercesRemaining--;
                _target = null;
            }
            else
            {
                // Çarpışma ve hasar tamamlandı: Mermiyi devre dışı bırak ve derhal havuza iade et!
                ReturnToPool();
            }
        }

        private void ApplyEffectsToEnemy(Enemy enemy, float dmg)
        {
            if (enemy == null) return;

            // 1. Can azaltma & Hasar
            if (enemy.HealthController != null && !enemy.HealthController.IsDead)
            {
                enemy.HealthController.TakeDamage(dmg);
            }

            // 2. Geri İtme (Knockback)
            if (knockbackDistance > 0f && enemy.MovementController != null)
            {
                enemy.MovementController.ApplyKnockback(knockbackDistance);
            }

            // 3. Sersemletme (Stun)
            if (stunDuration > 0f)
            {
                if (enemy.MovementController != null)
                {
                    enemy.MovementController.ApplyStun(stunDuration);
                }
                if (enemy.CombatController != null)
                {
                    enemy.CombatController.ApplyStun(stunDuration);
                }
                if (enemy.VisualController != null)
                {
                    enemy.VisualController.ApplyStunVisual(stunDuration);
                }
            }

            // 4. Yavaşlatma (Slow)
            if (slowDuration > 0f && slowFactor < 1f && enemy.MovementController != null)
            {
                enemy.MovementController.ApplySlow(slowFactor, slowDuration);
            }
        }

        /// <summary>
        /// Mermiyi devre dışı bırakır (Disable) ve kulenin mühimmat havuzuna (Pool) geri döndürür.
        /// </summary>
        public void ReturnToPool()
        {
            if (_isReturnedToPool) return;
            _isReturnedToPool = true;
            _isActive = false;

            if (rb2d != null)
            {
                rb2d.linearVelocity = Vector2.zero;
                rb2d.simulated = false;
            }

            gameObject.SetActive(false);
            OnReturnToPool?.Invoke(this);
        }
    }
}
