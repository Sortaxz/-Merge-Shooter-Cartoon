using System;
using System.Collections;
using UnityEngine;
using Game.Data;

namespace Game
{
    /// <summary>
    /// Düşmanın kule hattına ve hedefe doğru hareketini (yürüme, durma, yavaşlama) yöneten bileşen.
    /// Düşman savunma hattına veya kule menziline ulaştığında durur ve saldırı moduna geçişi koordine eder.
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemyMovementController : MonoBehaviour
    {
        [Header("Referanslar")]
        [SerializeField] private Enemy enemy;

        [Header("Hareket Ayarları")]
        [Tooltip("Düşmanın hareket yönü (Varsayılan: Aşağıya doğru kule hattına doğru).")]
        [SerializeField] private Vector3 moveDirection = Vector3.down;

        [Tooltip("Hız çarpanı (Canvas/Dünya birimini dengelemek için).")]
        [SerializeField] private float speedMultiplier = 100f;

        [Header("Hedef & Durma Mesafesi")]
        [Tooltip("EnemyRoads yolunun sonuna veya hedefe olan mesafe bu değerin altına indiğinde düşman durur.")]
        [SerializeField] private float stoppingDistance = 60f;

        #region Events
        /// <summary>
        /// Düşman hareket etmeye başladığında tetiklenir.
        /// </summary>
        public event Action OnMovementStarted;

        /// <summary>
        /// Düşman durduğunda tetiklenir.
        /// </summary>
        public event Action OnMovementStopped;

        /// <summary>
        /// Düşman kule menziline veya son durağa ulaştığında tetiklenir.
        /// </summary>
        public event Action OnReachedTarget;
        #endregion

        #region Runtime State
        private bool _isMoving = true;
        private bool _isStunned = false;
        private float _currentSpeedBonus = 1f;
        private Coroutine _slowCoroutine;
        private Coroutine _stunCoroutine;
        private Coroutine _knockbackCoroutine;
        private RectTransform _rectTransform;
        private Transform _targetTransform;
        private Transform _roadTransform;
        private RectTransform _roadRect;
        private int _laneIndex = -1;
        #endregion

        #region Properties
        public Enemy Enemy => enemy;
        public bool IsMoving => _isMoving;
        public bool HasReachedEndOfRoad { get; private set; } = false;
        public bool IsStunned => _isStunned;
        public bool IsSlowed => _currentSpeedBonus < 1f;
        public Transform RoadTransform => _roadTransform;
        public int LaneIndex => _laneIndex;
        public Vector3 MoveDirection
        {
            get => moveDirection;
            set => moveDirection = value.normalized;
        }
        public float BaseSpeed => enemy != null && enemy.Data != null ? enemy.Data.MoveSpeed : 2f;
        public float RoadHeightScale => CombatCoordinateSpace.GetRoadHeightScale(_roadRect);
        public float EffectiveStoppingDistance => stoppingDistance * RoadHeightScale;
        public float CurrentSpeed => BaseSpeed * speedMultiplier * _currentSpeedBonus * RoadHeightScale;
        public Transform TargetTransform
        {
            get => _targetTransform;
            set => _targetTransform = value;
        }
        #endregion

        private void Awake()
        {
            if (enemy == null)
            {
                enemy = GetComponent<Enemy>();
            }
            _rectTransform = GetComponent<RectTransform>();
        }

        private void Update()
        {
            if (!_isMoving || _isStunned)
                return;

            if (enemy != null && enemy.HealthController != null && enemy.HealthController.IsDead)
            {
                StopMoving();
                return;
            }

            // 1. EnemyRoads yolu sınır kontrolü (Yolun bitimine ulaşıldığında dur)
            if (_roadRect == null && transform.parent != null)
            {
                _roadTransform = transform.parent;
                _roadRect = _roadTransform.GetComponent<RectTransform>();
            }

            if (_roadRect != null && _rectTransform != null)
            {
                float roadHeight = _roadRect.rect.height;
                if (roadHeight > 50f)
                {
                    float bottomLimit = _roadRect.rect.yMin + EffectiveStoppingDistance;
                    if (_rectTransform.anchoredPosition.y <= bottomLimit)
                    {
                        _rectTransform.anchoredPosition = new Vector2(_rectTransform.anchoredPosition.x, bottomLimit);
                        HasReachedEndOfRoad = true;
                        StopMoving();
                        OnReachedTarget?.Invoke();
                        return;
                    }
                }
            }

            // 2. Hedef kontrolü ve durma mesafesi (Harici hedef atanmışsa — ortak Canvas referans uzayında)
            if (_targetTransform != null)
            {
                float dist = CombatCoordinateSpace.GetDistanceInCanvasUnits(transform, _targetTransform);
                if (dist <= EffectiveStoppingDistance)
                {
                    HasReachedEndOfRoad = true;
                    StopMoving();
                    OnReachedTarget?.Invoke();
                    return;
                }
            }

            Move();
        }

        /// <summary>
        /// Kontrolcüyü başlatır.
        /// </summary>
        public void Initialize(Enemy parentEnemy)
        {
            Initialize(parentEnemy, null, -1);
        }

        /// <summary>
        /// Kontrolcüyü ait olduğu yol (EnemyRoads_X) ve koridor bilgisi ile başlatır.
        /// </summary>
        public void Initialize(Enemy parentEnemy, Transform road, int lane = -1)
        {
            enemy = parentEnemy;
            _laneIndex = lane >= 0 ? lane : (enemy != null ? enemy.LaneIndex : -1);
            _roadTransform = road != null ? road : (enemy != null && enemy.RoadTransform != null ? enemy.RoadTransform : transform.parent);

            if (_roadTransform != null)
            {
                _roadRect = _roadTransform.GetComponent<RectTransform>();
            }

            if (_rectTransform == null)
            {
                _rectTransform = GetComponent<RectTransform>();
            }

            HasReachedEndOfRoad = false;
            _isMoving = true;
            _currentSpeedBonus = 1f;

            // Düşmanı ait olduğu EnemyRoads_X yolunun en üst sınırına (spawn noktası) güvenle konumlandır
            if (_rectTransform != null)
            {
                float topY = 450f;
                if (_roadRect != null && _roadRect.rect.height > 50f)
                {
                    topY = _roadRect.rect.yMax;
                }
                else if (_roadTransform != null && _roadTransform.parent is RectTransform parentRt && parentRt.rect.height > 50f)
                {
                    topY = parentRt.rect.height * 0.5f;
                }
                _rectTransform.anchoredPosition = new Vector2(0f, topY);
                _rectTransform.localScale = Vector3.one;
                _rectTransform.localRotation = Quaternion.identity;
            }

            if (enemy != null && enemy.Data != null && enemy.Data.AttackRange > 0f)
            {
                stoppingDistance = Mathf.Clamp(enemy.Data.AttackRange * 30f, 40f, 100f);
            }
        }

        private void Move()
        {
            float step = CurrentSpeed * Time.deltaTime;

            if (_rectTransform != null)
            {
                _rectTransform.anchoredPosition += (Vector2)(moveDirection * step);
            }
            else
            {
                transform.position += moveDirection * step;
            }
        }

        /// <summary>
        /// Düşmanı hareket ettirmeye başlatır.
        /// </summary>
        public void StartMoving()
        {
            if (!_isMoving)
            {
                HasReachedEndOfRoad = false;
                _isMoving = true;
                OnMovementStarted?.Invoke();
            }
        }

        /// <summary>
        /// Düşmanın hareketini durdurur.
        /// </summary>
        public void StopMoving()
        {
            if (_isMoving)
            {
                _isMoving = false;
                OnMovementStopped?.Invoke();
            }
        }

        /// <summary>
        /// Düşmanın yolun sonuna ulaştığını manuel olarak tetikler (test veya senaryolar için).
        /// </summary>
        public void TriggerReachedTarget()
        {
            HasReachedEndOfRoad = true;
            if (_rectTransform != null && _roadTransform is RectTransform roadRt)
            {
                float bottomLimit = roadRt.rect.yMin + stoppingDistance;
                _rectTransform.anchoredPosition = new Vector2(_rectTransform.anchoredPosition.x, bottomLimit);
            }
            StopMoving();
            OnReachedTarget?.Invoke();
        }

        /// <summary>
        /// Düşmana mermi çarpması sonucu geri itme (Knockback) uygular.
        /// Koridor boyunca yukarıya (spawn noktasına doğru) güvenle öteler.
        /// </summary>
        /// <param name="distance">İtilecek mesafe (piksel cinsinden, örn: 40-100).</param>
        /// <param name="duration">İtme animasyonu süresi (saniye).</param>
        public void ApplyKnockback(float distance, float duration = 0.12f)
        {
            if (distance <= 0f) return;

            if (_knockbackCoroutine != null)
            {
                StopCoroutine(_knockbackCoroutine);
            }

            if (gameObject.activeInHierarchy)
            {
                _knockbackCoroutine = StartCoroutine(KnockbackCoroutine(distance, duration));
            }
        }

        private IEnumerator KnockbackCoroutine(float distance, float duration)
        {
            if (_rectTransform == null)
            {
                _rectTransform = GetComponent<RectTransform>();
            }

            if (_roadRect == null && transform.parent != null)
            {
                _roadRect = transform.parent.GetComponent<RectTransform>();
            }

            float topY = _roadRect != null ? _roadRect.rect.yMax : 800f;
            Vector2 startPos = _rectTransform.anchoredPosition;
            float targetY = Mathf.Min(topY, startPos.y + distance);
            Vector2 targetPos = new Vector2(startPos.x, targetY);

            float elapsed = 0f;
            duration = Mathf.Max(0.04f, duration);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                // Ease-Out eğrisi ile akıcı geri tepme
                float easeOut = 1f - Mathf.Pow(1f - t, 3);
                _rectTransform.anchoredPosition = Vector2.Lerp(startPos, targetPos, easeOut);
                yield return null;
            }

            _rectTransform.anchoredPosition = targetPos;
            _knockbackCoroutine = null;

            // Geri itme bittiğinde düşman canlıysa ve yolun sonundan geriye düşmüşse yürüyüşe devam et
            if (enemy != null && enemy.HealthController != null && !enemy.HealthController.IsDead)
            {
                float bottomLimit = _roadRect != null ? _roadRect.rect.yMin + stoppingDistance : -350f;
                if (_rectTransform.anchoredPosition.y > bottomLimit + 5f)
                {
                    StartMoving();
                }
            }
        }

        /// <summary>
        /// Düşmana mermi çarpması sonucu sersemletme (Stun) uygular.
        /// Süre boyunca düşman hem yürümeyi hem de saldırmayı tamamen durdurur.
        /// </summary>
        /// <param name="duration">Sersemletme süresi (saniye).</param>
        public void ApplyStun(float duration)
        {
            if (duration <= 0f) return;

            if (_stunCoroutine != null)
            {
                StopCoroutine(_stunCoroutine);
            }

            if (gameObject.activeInHierarchy)
            {
                _stunCoroutine = StartCoroutine(StunCoroutine(duration));
            }
        }

        private IEnumerator StunCoroutine(float duration)
        {
            _isStunned = true;
            yield return new WaitForSeconds(duration);
            _isStunned = false;
            _stunCoroutine = null;
        }

        /// <summary>
        /// Düşmana geçici yavaşlatma (Slow) debuff'ı uygular.
        /// </summary>
        /// <param name="slowMultiplier">Hız çarpanı (örn: 0.5f = %50 yavaşlama).</param>
        /// <param name="duration">Etki süresi (saniye).</param>
        public void ApplySlow(float slowMultiplier, float duration)
        {
            if (_slowCoroutine != null)
            {
                StopCoroutine(_slowCoroutine);
            }

            if (gameObject.activeInHierarchy)
            {
                _slowCoroutine = StartCoroutine(SlowCoroutine(slowMultiplier, duration));
            }
        }

        private IEnumerator SlowCoroutine(float slowMultiplier, float duration)
        {
            _currentSpeedBonus = Mathf.Clamp(slowMultiplier, 0.05f, 1f);
            yield return new WaitForSeconds(duration);
            _currentSpeedBonus = 1f;
            _slowCoroutine = null;
        }
    }
}

