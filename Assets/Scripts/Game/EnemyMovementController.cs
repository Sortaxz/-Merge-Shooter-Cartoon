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
        private float _currentSpeedBonus = 1f;
        private Coroutine _slowCoroutine;
        private RectTransform _rectTransform;
        private Transform _targetTransform;
        private Transform _roadTransform;
        private RectTransform _roadRect;
        private int _laneIndex = -1;
        #endregion

        #region Properties
        public Enemy Enemy => enemy;
        public bool IsMoving => _isMoving;
        public bool IsSlowed => _currentSpeedBonus < 1f;
        public Transform RoadTransform => _roadTransform;
        public int LaneIndex => _laneIndex;
        public Vector3 MoveDirection
        {
            get => moveDirection;
            set => moveDirection = value.normalized;
        }
        public float BaseSpeed => enemy != null && enemy.Data != null ? enemy.Data.MoveSpeed : 2f;
        public float CurrentSpeed => BaseSpeed * speedMultiplier * _currentSpeedBonus;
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
            if (!_isMoving)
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
                float bottomLimit = _roadRect.rect.yMin + stoppingDistance;
                if (_rectTransform.anchoredPosition.y <= bottomLimit)
                {
                    _rectTransform.anchoredPosition = new Vector2(_rectTransform.anchoredPosition.x, bottomLimit);
                    StopMoving();
                    OnReachedTarget?.Invoke();
                    return;
                }
            }

            // 2. Hedef kontrolü ve durma mesafesi (Harici hedef atanmışsa)
            if (_targetTransform != null)
            {
                float dist = Vector3.Distance(transform.position, _targetTransform.position);
                if (dist <= stoppingDistance)
                {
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

            // Düşmanı ait olduğu EnemyRoads_X yolunun en üst sınırına (spawn noktası) konumlandır
            if (_rectTransform != null && _roadRect != null)
            {
                float topY = _roadRect.rect.yMax;
                _rectTransform.anchoredPosition = new Vector2(0f, topY);
                _rectTransform.localScale = Vector3.one;
                _rectTransform.localRotation = Quaternion.identity;
            }

            _isMoving = true;
            _currentSpeedBonus = 1f;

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

