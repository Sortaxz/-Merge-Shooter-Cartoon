using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Game
{
    /// <summary>
    /// Kulelerden fırlatılan mermi / roket / lazer nesnelerini yöneten bileşen.
    /// Hedefe doğru uçar, hedefe veya koridordaki düşmana çarptığında hasar verir ve
    /// merminin özelliklerine göre (Geri İtme / Knockback, Sersemletme / Stun, Yavaşlatma / Slow, Alan Hasarı / Area)
    /// düşman üzerinde etkilerini uygular.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class Projectile : MonoBehaviour
    {
        [Header("Görsel & Referanslar")]
        [SerializeField] private Image bulletImage;
        [SerializeField] private RectTransform rectTransform;

        [Header("Hareket Parametreleri")]
        [Tooltip("Merminin uçuş hızı (UI birimi / saniye).")]
        [SerializeField] private float speed = 1500f;
        [Tooltip("Düşmana çarpma algılama mesafesi (piksel).")]
        [SerializeField] private float hitRadius = 50f;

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

        #region Runtime State
        private Enemy _target;
        private int _laneIndex = -1;
        private Transform _roadTransform;
        private RectTransform _roadRect;
        private Vector2 _moveDirection = Vector2.up;
        private float _spawnTime;
        private int _currentPiercesRemaining;
        private readonly HashSet<Enemy> _hitEnemies = new HashSet<Enemy>();
        private bool _isDestroyed = false;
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
        public Enemy Target => _target;
        public int LaneIndex => _laneIndex;
        public Image BulletImage => bulletImage;
        public RectTransform RectTransform => rectTransform;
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
        }

        /// <summary>
        /// Mermiyi hedef, hız, hasar ve özel efekt parametreleriyle başlatır.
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
            speed = projectileSpeed > 100f ? projectileSpeed : 1500f;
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
            _isDestroyed = false;
            _hitEnemies.Clear();

            if (_roadTransform != null)
            {
                _roadRect = _roadTransform.GetComponent<RectTransform>();
            }

            if (bulletImage == null)
            {
                bulletImage = GetComponent<Image>();
            }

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

                if (color.HasValue)
                {
                    bulletImage.color = color.Value;
                }
                else
                {
                    bulletImage.color = Color.white;
                }
            }

            // Merminin yönünü yukarı doğru ayarla
            _moveDirection = Vector2.up;
            transform.localRotation = Quaternion.identity;
        }

        private void Update()
        {
            if (_isDestroyed) return;

            // Zaman aşımı kontrolü (3 saniyeden uzun yaşayan mermiler otomatik imha edilir)
            if (Time.time - _spawnTime > 3.5f)
            {
                DestroySelf();
                return;
            }

            Move();
            CheckCollisions();
        }

        private void Move()
        {
            float step = speed * Time.deltaTime;

            if (rectTransform != null)
            {
                // Eğer hedef hala canlı ve geçerliyse hedefe doğru hafif güdümlü yönel
                if (_target != null && _target.gameObject.activeInHierarchy && _target.HealthController != null && !_target.HealthController.IsDead)
                {
                    Vector2 targetLocalPos;
                    if (transform.parent == _target.transform.parent)
                    {
                        targetLocalPos = (_target.transform as RectTransform).anchoredPosition;
                    }
                    else
                    {
                        Vector3 worldTarget = _target.transform.position;
                        Vector3 localInParent = transform.parent != null ? transform.parent.InverseTransformPoint(worldTarget) : worldTarget;
                        targetLocalPos = new Vector2(localInParent.x, localInParent.y);
                    }

                    Vector2 currentPos = rectTransform.anchoredPosition;
                    Vector2 toTarget = targetLocalPos - currentPos;

                    // Mermi asla geriye dönmez, daima yukarıya doğru ilerler
                    if (toTarget.y > 0f)
                    {
                        _moveDirection = toTarget.normalized;
                    }
                    else
                    {
                        _moveDirection = Vector2.up;
                    }
                }
                else
                {
                    _moveDirection = Vector2.up;
                }

                rectTransform.anchoredPosition += _moveDirection * step;

                // Yön rotasyonu
                if (_moveDirection.sqrMagnitude > 0.001f)
                {
                    float angle = Mathf.Atan2(_moveDirection.y, _moveDirection.x) * Mathf.Rad2Deg - 90f;
                    rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
                }

                // Ekran üstü sınır kontrolü
                float topLimit = _roadRect != null ? _roadRect.rect.yMax + 100f : 2000f;
                if (rectTransform.anchoredPosition.y > topLimit)
                {
                    DestroySelf();
                }
            }
            else
            {
                transform.position += (Vector3)(_moveDirection * step);
            }
        }

        private void CheckCollisions()
        {
            if (_isDestroyed) return;

            // 1. Doğrudan hedefe olan mesafe kontrolü
            if (_target != null && _target.gameObject.activeInHierarchy && _target.HealthController != null && !_target.HealthController.IsDead)
            {
                float dist = Vector3.Distance(transform.position, _target.transform.position);
                // Canvas piksellerine dönüştürerek mesafe kontrolü
                if (dist <= hitRadius || IsCloseEnoughInLocalSpace(_target))
                {
                    HitEnemy(_target);
                    return;
                }
            }

            // 2. Kendi koridorundaki diğer düşmanlarla temas kontrolü (Hedef yoksa veya hedef arkadaysa)
            if (GameManager.Instance != null && _laneIndex >= 0)
            {
                List<Enemy> enemiesInLane = GameManager.Instance.GetEnemiesInLane(_laneIndex);
                for (int i = 0; i < enemiesInLane.Count; i++)
                {
                    Enemy e = enemiesInLane[i];
                    if (e == null || !e.gameObject.activeInHierarchy || _hitEnemies.Contains(e))
                        continue;
                    if (e.HealthController != null && e.HealthController.IsDead)
                        continue;

                    if (IsCloseEnoughInLocalSpace(e))
                    {
                        HitEnemy(e);
                        return;
                    }
                }
            }
        }

        private bool IsCloseEnoughInLocalSpace(Enemy enemy)
        {
            if (enemy == null || rectTransform == null) return false;

            RectTransform enemyRect = enemy.GetComponent<RectTransform>();
            if (enemyRect == null) return false;

            if (transform.parent == enemy.transform.parent)
            {
                Vector2 diff = enemyRect.anchoredPosition - rectTransform.anchoredPosition;
                return Mathf.Abs(diff.x) <= hitRadius && Mathf.Abs(diff.y) <= hitRadius;
            }
            else
            {
                Vector3 worldDiff = enemy.transform.position - transform.position;
                float worldDist = worldDiff.magnitude;
                return worldDist < 0.6f || worldDist < (hitRadius * 0.01f);
            }
        }

        private void HitEnemy(Enemy primaryEnemy)
        {
            if (_isDestroyed || primaryEnemy == null) return;

            _hitEnemies.Add(primaryEnemy);

            // 1. Temel hasar ve efektleri doğrudan hedefe uygula
            ApplyEffectsToEnemy(primaryEnemy, damage);

            // 2. Alan hasarı (Area of Effect) kontrolü
            if (areaRadius > 0f && GameManager.Instance != null)
            {
                IReadOnlyList<Enemy> allEnemies = GameManager.Instance.ActiveEnemies;
                for (int i = 0; i < allEnemies.Count; i++)
                {
                    Enemy nearby = allEnemies[i];
                    if (nearby == null || nearby == primaryEnemy || _hitEnemies.Contains(nearby)) continue;
                    if (nearby.HealthController != null && nearby.HealthController.IsDead) continue;

                    float dist = Vector3.Distance(primaryEnemy.transform.position, nearby.transform.position);
                    if (dist <= areaRadius || (primaryEnemy.transform.parent == nearby.transform.parent &&
                        Vector2.Distance((primaryEnemy.transform as RectTransform).anchoredPosition,
                                         (nearby.transform as RectTransform).anchoredPosition) <= areaRadius))
                    {
                        _hitEnemies.Add(nearby);
                        ApplyEffectsToEnemy(nearby, damage * 0.65f); // Alan hasarı %65
                    }
                }
            }

            // 3. Delme (Pierce) kontrolü
            if (_currentPiercesRemaining > 0)
            {
                _currentPiercesRemaining--;
                // Hedefi temizleyerek merminin uçuşuna devam etmesini sağla
                _target = null;
            }
            else
            {
                DestroySelf();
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

        private void DestroySelf()
        {
            if (_isDestroyed) return;
            _isDestroyed = true;
            Destroy(gameObject);
        }
    }
}
