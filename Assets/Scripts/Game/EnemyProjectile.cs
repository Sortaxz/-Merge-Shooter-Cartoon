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
        private float _spawnTime;
        private bool _isReturnedToPool = false;
        private bool _isActive = false;
        private Coroutine _trailCoroutine;
        private Material _materialInstance;
        private static Sprite[] _cachedFxFrames;
        #endregion

        #region Properties
        public float Damage { get => damage; set => damage = value; }
        public float Speed { get => speed; set => speed = value; }
        public Tower TargetTower => _targetTower;
        public int LaneIndex => _laneIndex;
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
                rb2d = GetComponent<Rigidbody2D>();
            }
            if (boxCollider == null)
            {
                boxCollider = GetComponent<BoxCollider2D>();
            }

            ConfigurePhysics();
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

                // Shader Graph / Energy Projectile materyali uygulama
                ApplyEnergyShaderMaterial(bulletColor);
            }

            // Düşman mermisi aşağıya (savunma kulelerine) doğru bakar
            transform.localRotation = Quaternion.Euler(0f, 0f, 180f);

            // Rigidbody2D fiziksel hızı doğrudan aşağıya yönlendirilir
            if (rb2d != null)
            {
                rb2d.simulated = true;
                rb2d.linearVelocity = Vector2.down * speed;
            }

            EnsureCachedFxFrames();

            if (gameObject.activeInHierarchy)
            {
                if (_trailCoroutine != null) StopCoroutine(_trailCoroutine);
                _trailCoroutine = StartCoroutine(TrailCoroutine());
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

            // Zaman aşımı (3.5 saniyeden sonra otomatik havuza dönüş)
            if (Time.time - _spawnTime > 3.5f)
            {
                ReturnToPool();
                return;
            }

            MoveStep(Time.deltaTime);
            CheckHit();
        }

        private void FixedUpdate()
        {
            if (!_isActive || _isReturnedToPool) return;

            if (rb2d != null)
            {
                float worldFactor = (transform.lossyScale.y > 0.00001f) ? transform.lossyScale.y : 0.006f;
                rb2d.linearVelocity = Vector2.down * (speed * worldFactor);
                rb2d.position = transform.position;
            }
        }

        /// <summary>
        /// Düşman mermisinin her karede pürüzsüz ve fiziksel olarak kuleye doğru hareketi.
        /// Havada asla duraksamaz, hedefe veya alt sınıra kadar kesintisiz ilerler.
        /// </summary>
        private void MoveStep(float dt)
        {
            if (rectTransform != null)
            {
                rectTransform.anchoredPosition += Vector2.down * (speed * dt);

                // Yolun altına ulaşıp kuleye çarpmadıysa temizle
                float bottomLimit = _roadRect != null ? _roadRect.rect.yMin - 120f : -700f;
                if (rectTransform.anchoredPosition.y < bottomLimit)
                {
                    ReturnToPool();
                }
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!_isActive || _isReturnedToPool) return;
            if (Time.time - _spawnTime < 0.04f) return;

            Tower tower = other.GetComponentInParent<Tower>() ?? other.GetComponent<Tower>();
            if (tower != null && (tower.HealthController == null || !tower.HealthController.IsDead))
            {
                HitTargetTower(tower);
            }
        }

        private void CheckHit()
        {
            if (!_isActive || _isReturnedToPool) return;

            // Minimum uçuş süresi: Merminin spawn olduğu karede kuleye anında çarpıp kaybolmasını kesinlikle engeller
            if (Time.time - _spawnTime < 0.04f) return;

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
                // Hedef kule yoksa veya öldüyse, koridorda yeni bir kule varsa ona çarpabilir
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
            Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            Vector2 screenBullet = RectTransformUtility.WorldToScreenPoint(cam, transform.position);
            Vector2 screenTower = RectTransformUtility.WorldToScreenPoint(cam, tower.transform.position);

            float screenDist = Vector2.Distance(screenBullet, screenTower);
            if (screenDist <= hitRadius)
            {
                return true;
            }

            // Mermi aşağı doğru uçtuğu için: kulenin hizasına inmiş veya hafif geçmiş olması
            if (screenBullet.y <= screenTower.y + 25f && screenBullet.y >= screenTower.y - hitRadius && Mathf.Abs(screenBullet.x - screenTower.x) <= hitRadius)
            {
                return true;
            }

            return false;
        }

        private void HitTargetTower(Tower tower)
        {
            if (!_isActive || _isReturnedToPool || tower == null) return;

            // Çarpma patlama efekti oluştur
            Color burstColor = bulletImage != null ? bulletImage.color : new Color(1f, 0.3f, 0.3f, 1f);
            SpawnImpactBurst(transform.position, burstColor);

            // Kuleye hasar uygula
            if (tower.HealthController != null && !tower.HealthController.IsDead)
            {
                tower.HealthController.TakeDamage(damage);
            }

            // Kural 6: Çarpışma gerçekleştiğinde saldırı nesnesi devre dışı bırakılır (Disable)
            // ve tekrar kullanılmak üzere mühimmat havuzuna (Pool) iade edilir.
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

            if (_trailCoroutine != null)
            {
                StopCoroutine(_trailCoroutine);
                _trailCoroutine = null;
            }

            gameObject.SetActive(false);
            OnReturnToPool?.Invoke(this);
        }

        private void EnsureCachedFxFrames()
        {
            if (_cachedFxFrames != null && _cachedFxFrames.Length > 0)
                return;

            List<Sprite> frames = new List<Sprite>();
            for (int i = 0; i < 15; i++)
            {
                string framePath = $"Picture/Shoot fx/Shoot fx-animation_{i:D2}";
                Sprite s = Resources.Load<Sprite>(framePath);
                if (s != null)
                {
                    frames.Add(s);
                }
            }

            if (frames.Count == 0)
            {
                Sprite[] loaded = Resources.LoadAll<Sprite>("Picture/Shoot fx");
                if (loaded != null && loaded.Length > 0)
                {
                    frames.AddRange(loaded);
                }
            }

            _cachedFxFrames = frames.ToArray();
        }

        private IEnumerator TrailCoroutine()
        {
            WaitForSeconds waitInterval = new WaitForSeconds(0.04f);
            while (_isActive && !_isReturnedToPool && gameObject.activeInHierarchy)
            {
                SpawnTrailGhost();
                yield return waitInterval;
            }
        }

        private void SpawnTrailGhost()
        {
            if (!_isActive || _isReturnedToPool || transform.parent == null || bulletImage == null || bulletImage.sprite == null)
                return;

            GameObject ghost = new GameObject("EnemyTrailGhost", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            ghost.transform.SetParent(transform.parent, false);
            ghost.transform.SetSiblingIndex(Mathf.Max(0, transform.GetSiblingIndex() - 1));

            RectTransform ghostRect = ghost.GetComponent<RectTransform>();
            ghostRect.anchorMin = rectTransform.anchorMin;
            ghostRect.anchorMax = rectTransform.anchorMax;
            ghostRect.pivot = rectTransform.pivot;
            ghostRect.anchoredPosition = rectTransform.anchoredPosition;
            ghostRect.sizeDelta = rectTransform.sizeDelta * 0.85f;
            ghostRect.localRotation = rectTransform.localRotation;

            Image ghostImg = ghost.GetComponent<Image>();
            ghostImg.sprite = bulletImage.sprite;
            Color baseColor = bulletImage.color;
            ghostImg.color = new Color(baseColor.r, baseColor.g, baseColor.b, 0.45f);

            StartCoroutine(AnimateTrailGhost(ghost, ghostImg, ghostRect));
        }

        private IEnumerator AnimateTrailGhost(GameObject ghostObj, Image img, RectTransform tr)
        {
            float duration = 0.12f;
            float elapsed = 0f;
            Vector2 initialSize = tr.sizeDelta;
            Color c = img.color;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                if (ghostObj == null) yield break;

                img.color = new Color(c.r, c.g, c.b, Mathf.Lerp(0.45f, 0f, t));
                tr.sizeDelta = Vector2.Lerp(initialSize, initialSize * 0.3f, t);
                yield return null;
            }

            if (ghostObj != null)
            {
                Destroy(ghostObj);
            }
        }

        private void SpawnImpactBurst(Vector3 worldPos, Color burstColor)
        {
            Transform parentTransform = transform.parent != null ? transform.parent : transform;
            GameObject burstObj = new GameObject("EnemyImpactBurst", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            burstObj.transform.SetParent(parentTransform, false);
            burstObj.transform.position = worldPos;

            RectTransform rt = burstObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(85f, 85f);

            Image burstImg = burstObj.GetComponent<Image>();
            burstImg.color = burstColor;

            if (_cachedFxFrames != null && _cachedFxFrames.Length > 0)
            {
                burstImg.sprite = _cachedFxFrames[0];
            }

            StartCoroutine(AnimateImpactBurst(burstObj, burstImg, rt));
        }

        private IEnumerator AnimateImpactBurst(GameObject burstObj, Image img, RectTransform rt)
        {
            float frameDuration = 0.02f;
            int maxFrames = _cachedFxFrames != null ? Mathf.Min(8, _cachedFxFrames.Length) : 0;

            for (int i = 0; i < maxFrames; i++)
            {
                if (burstObj == null) yield break;

                if (_cachedFxFrames != null && i < _cachedFxFrames.Length)
                {
                    img.sprite = _cachedFxFrames[i];
                }

                float scale = 0.8f + (i * 0.08f);
                rt.localScale = new Vector3(scale, scale, 1f);

                yield return new WaitForSeconds(frameDuration);
            }

            if (burstObj != null)
            {
                Destroy(burstObj);
            }
        }
    }
}
