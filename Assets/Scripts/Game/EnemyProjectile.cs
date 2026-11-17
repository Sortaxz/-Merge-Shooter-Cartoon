using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Game
{
    /// <summary>
    /// Düşmanlar tarafından savunma hattındaki kulelere veya aktif slotlara fırlatılan görünür saldırı mermisi (Projectile).
    /// Rigidbody2D kullanarak kuleye doğru fiziksel olarak uçar, duraksamaz.
    /// Kuleye çarptığında hasar ve çarpma efekti verir, ardından devre dışı bırakılarak (Disable)
    /// tekrar kullanılmak üzere düşmanın mühimmat havuzuna (Pool) geri döner.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class EnemyProjectile : MonoBehaviour
    {
        [Header("Görsel & Referanslar")]
        [SerializeField] private Image bulletImage;
        [SerializeField] private RectTransform rectTransform;
        [SerializeField] private Rigidbody2D rb2d;
        [SerializeField] private BoxCollider2D boxCollider;

        [Header("Fiziksel Uçuş Parametreleri")]
        [SerializeField] private float speed = 1100f;
        [SerializeField] private float hitRadius = 45f;
        [SerializeField] private float damage = 5f;

        [Header("Ömür & Havuz Ayarları")]
        [Tooltip("Düşman mermisinin kuleye ulaşamadığında veya menzil dışına çıktığında yok olma ve havuza geri dönme süresi (saniye).")]
        [SerializeField] private float lifetime = 3.5f;

        #region Events & Pooling
        /// <summary>
        /// Mermi kuleye çarptığında veya menzil dışına çıktığında havuza iade edilmek üzere tetiklenir.
        /// </summary>
        public event Action<EnemyProjectile> OnReturnToPool;
        #endregion

        #region Runtime State
        private Tower _targetTower;
        private int _laneIndex = -1;
        private Transform _roadTransform;
        private RectTransform _roadRect;
        private Vector2 _moveDirection = Vector2.down;
        private float _spawnTime;
        private bool _isReturnedToPool = false;
        private bool _isActive = false;
        private Material _materialInstance;
        #endregion

        #region Properties
        public float Damage { get => damage; set => damage = value; }
        public float Speed { get => speed; set => speed = value; }
        public float Lifetime { get => lifetime; set => lifetime = value; }
        public Tower TargetTower => _targetTower;
        public int LaneIndex => _laneIndex;
        public Rigidbody2D Rigidbody2D => rb2d;
        public bool IsActive => _isActive;
        public Vector2 MoveDirection => _moveDirection;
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
            if (boxCollider == null)
            {
                boxCollider = GetComponent<BoxCollider2D>() ?? gameObject.AddComponent<BoxCollider2D>();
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

            if (boxCollider != null)
            {
                boxCollider.isTrigger = true;
                boxCollider.size = new Vector2(30f, 48f);
            }
        }

        /// <summary>
        /// Düşman mermisini başlatır, fiziksel hız uygular ve Shader Graph materyaliyle hedefe yönlendirir.
        /// </summary>
        public void Initialize(
            Tower target,
            float damageAmount,
            float projectileSpeed = 1100f,
            int lane = -1,
            Transform road = null,
            Sprite sprite = null,
            Color? color = null)
        {
            _targetTower = target;
            damage = damageAmount;
            speed = projectileSpeed > 100f ? projectileSpeed : 1100f;
            _laneIndex = lane;
            _roadTransform = road;
            _spawnTime = Time.time;
            _isReturnedToPool = false;
            _isActive = true;

            if (lifetime <= 0.1f)
            {
                lifetime = 3.5f;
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

            Color bulletColor = color ?? new Color(1f, 0.22f, 0.32f, 1f); // Menacing Crimson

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

            UpdateMoveDirection();
        }

        /// <summary>
        /// Merminin hedef kuleye doğru hareket yönünü ve dönüş açısını hesaplayıp günceller.
        /// </summary>
        public void UpdateMoveDirection()
        {
            if (_targetTower != null && _targetTower.gameObject.activeInHierarchy &&
                (_targetTower.HealthController == null || !_targetTower.HealthController.IsDead))
            {
                Canvas canvas = GetComponentInParent<Canvas>();
                if (canvas != null)
                {
                    Camera cam = canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
                    Vector2 screenBullet = RectTransformUtility.WorldToScreenPoint(cam, transform.position);
                    Vector2 screenTower = RectTransformUtility.WorldToScreenPoint(cam, _targetTower.transform.position);
                    Vector2 diff = screenTower - screenBullet;
                    if (diff.sqrMagnitude > 4f)
                    {
                        _moveDirection = diff.normalized;
                    }
                }
                else
                {
                    Vector2 diff = (Vector2)_targetTower.transform.position - (Vector2)transform.position;
                    if (diff.sqrMagnitude > 0.01f)
                    {
                        _moveDirection = diff.normalized;
                    }
                }
            }
            else
            {
                // Hedef yoksa veya öldüyse mevcut yönünde devam et, yön tanımsızsa aşağı doğru git
                if (_moveDirection.sqrMagnitude < 0.01f)
                {
                    _moveDirection = Vector2.down;
                }
            }

            if (_moveDirection.sqrMagnitude > 0.001f && rectTransform != null)
            {
                float angle = Mathf.Atan2(_moveDirection.y, _moveDirection.x) * Mathf.Rad2Deg - 90f;
                rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
            }

            if (rb2d != null)
            {
                rb2d.simulated = true;
                float worldFactor = (transform.lossyScale.y > 0.00001f) ? transform.lossyScale.y : 0.006f;
                rb2d.linearVelocity = _moveDirection * (speed * worldFactor);
            }
        }

        private void ApplyEnergyShaderMaterial(Color bulletColor)
        {
            if (_materialInstance == null)
            {
                Material sourceMat = Resources.Load<Material>("Materials/EnemyBulletMaterial");
                if (sourceMat == null)
                {
                    Shader energyShader = Shader.Find("Custom/EnergyProjectile");
                    if (energyShader == null) energyShader = Shader.Find("UI/Default");
                    _materialInstance = new Material(energyShader);
                }
                else
                {
                    _materialInstance = new Material(sourceMat);
                }
            }

            if (_materialInstance != null && bulletImage != null)
            {
                if (_materialInstance.HasProperty("_Color"))
                {
                    _materialInstance.SetColor("_Color", bulletColor);
                }
                if (_materialInstance.HasProperty("_CoreColor"))
                {
                    _materialInstance.SetColor("_CoreColor", Color.Lerp(bulletColor, Color.white, 0.65f));
                }
                bulletImage.material = _materialInstance;
            }
        }

        private void Update()
        {
            if (!_isActive || _isReturnedToPool) return;

            // 1. Zaman aşımı kontrolü
            if (Time.time - _spawnTime >= lifetime)
            {
                ReturnToPool();
                return;
            }

            // 2. Ekran alt sınırı kontrolü
            if (transform.position.y < -120f)
            {
                ReturnToPool();
                return;
            }

            UpdateMoveDirection();
            MoveStep(Time.deltaTime);
            CheckHit();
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
            if (rectTransform != null)
            {
                rectTransform.anchoredPosition += _moveDirection * (speed * dt);

                float bottomLimit = _roadRect != null ? _roadRect.rect.yMin - 100f : -700f;
                if (rectTransform.anchoredPosition.y < bottomLimit)
                {
                    ReturnToPool();
                }
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!_isActive || _isReturnedToPool) return;

            Tower tower = other.GetComponentInParent<Tower>() ?? other.GetComponent<Tower>();
            if (tower != null && (tower.HealthController == null || !tower.HealthController.IsDead))
            {
                HitTargetTower(tower);
            }
        }

        private void CheckHit()
        {
            if (!_isActive || _isReturnedToPool) return;

            // 1. Hedef kule hala aktif ve canlı ise çarpma kontrolü
            if (_targetTower != null && _targetTower.gameObject.activeInHierarchy &&
                (_targetTower.HealthController == null || !_targetTower.HealthController.IsDead))
            {
                if (IsCloseToTower(_targetTower))
                {
                    HitTargetTower(_targetTower);
                    return;
                }
            }
            else
            {
                // Hedef kule yoksa koridordaki kuleye çarp
                if (GameManager.Instance != null && _laneIndex >= 0)
                {
                    Tower towerInLane = GameManager.Instance.GetTowerAtActiveSlot(_laneIndex);
                    if (towerInLane != null && towerInLane.gameObject.activeInHierarchy &&
                        (towerInLane.HealthController == null || !towerInLane.HealthController.IsDead))
                    {
                        if (IsCloseToTower(towerInLane))
                        {
                            HitTargetTower(towerInLane);
                            return;
                        }
                    }
                }
            }
        }

        private bool IsCloseToTower(Tower tower)
        {
            if (tower == null || rectTransform == null) return false;

            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                Camera cam = canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
                Vector2 screenBullet = RectTransformUtility.WorldToScreenPoint(cam, transform.position);
                Vector2 screenTower = RectTransformUtility.WorldToScreenPoint(cam, tower.transform.position);

                float screenDist = Vector2.Distance(screenBullet, screenTower);
                if (screenDist <= hitRadius * 1.5f)
                {
                    return true;
                }

                // Kule dikey hizasına inmiş veya hafif geçmiş olması (Ekran piksel koordinatları)
                if (screenBullet.y <= screenTower.y + 40f &&
                    screenBullet.y >= screenTower.y - (hitRadius * 1.5f) &&
                    Mathf.Abs(screenBullet.x - screenTower.x) <= hitRadius * 1.5f)
                {
                    return true;
                }

                return false;
            }

            // Canvas bulunmayan durumlar (örn. Unit testler) için yerel/dünya mesafesi kontrolü
            float dist = Vector2.Distance(transform.position, tower.transform.position);
            return dist <= hitRadius * 1.5f;
        }

        private void HitTargetTower(Tower tower)
        {
            if (!_isActive || _isReturnedToPool || tower == null) return;

            // Kuleye hasar uygula
            if (tower.HealthController != null && !tower.HealthController.IsDead)
            {
                tower.HealthController.TakeDamage(damage);
            }

            // Çarpışma ve hasar tamamlandı: Mermiyi derhal devre dışı bırak ve havuza iade et!
            ReturnToPool();
        }

        /// <summary>
        /// Saldırı mermisini devre dışı bırakır ve düşmanın mühimmat havuzuna (Pool) geri gönderir.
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
