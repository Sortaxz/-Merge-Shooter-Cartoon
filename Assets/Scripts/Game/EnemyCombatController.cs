using System;
using System.Collections;
using UnityEngine;
using Game.Data;

namespace Game
{
    /// <summary>
    /// Düşmanın kulelere veya savunma hattına yönelik saldırı mantığını yöneten bileşen.
    /// Menzil içi kule tespiti, FireRate atış zamanlaması, Magazine ve Reload döngüsünü koordine eder.
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemyCombatController : MonoBehaviour
    {
        [Header("Referanslar")]
        [SerializeField] private Enemy enemy;

        [Header("Hedefleme & Katman")]
        [SerializeField] private LayerMask towerLayer = ~0;

        #region Events
        /// <summary>
        /// Düşman bir kuleye saldırdığında tetiklenir: (Tower target, float damage).
        /// </summary>
        public event Action<Tower, float> OnAttack;

        /// <summary>
        /// Düşman savunma hattındaki boş aktif slotu imha ettiğinde tetiklenir: (int laneIndex, Transform slot).
        /// </summary>
        public event Action<int, Transform> OnActiveSlotDestroyed;

        /// <summary>
        /// Şarjör boşaldığında ve yeniden dolum başladığında tetiklenir.
        /// </summary>
        public event Action OnReloadStarted;

        /// <summary>
        /// Şarjör dolumu tamamlandığında tetiklenir.
        /// </summary>
        public event Action OnReloadCompleted;

        /// <summary>
        /// Hedef kule değiştiğinde tetiklenir.
        /// </summary>
        public event Action<Tower> OnTargetTowerChanged;
        #endregion

        #region Runtime State
        private Tower _currentTargetTower;
        private int _currentAmmo;
        private float _lastAttackTime;
        private bool _isReloading = false;
        private bool _isStunned = false;
        private Coroutine _reloadCoroutine;
        private Coroutine _stunCoroutine;
        private int _laneIndex = -1;
        #endregion

        #region Properties
        public Enemy Enemy => enemy;
        public Tower CurrentTargetTower => _currentTargetTower;
        public int CurrentAmmo => _currentAmmo;
        public bool IsReloading => _isReloading;
        public bool IsStunned => _isStunned;
        public int LaneIndex => _laneIndex;
        public float Damage => enemy != null && enemy.Data != null ? enemy.Data.Damage : 5f;
        public float AttackRange => enemy != null && enemy.Data != null ? Mathf.Max(50f, enemy.Data.AttackRange * 50f) : 100f;
        public float FireRate => enemy != null && enemy.Data != null ? Mathf.Max(0.1f, enemy.Data.FireRate) : 1f;
        public int MagazineCapacity => enemy != null && enemy.Data != null ? Mathf.Max(1, enemy.Data.MagazineCapacity) : 5;
        public float ReloadDuration => enemy != null && enemy.Data != null ? Mathf.Max(0.1f, enemy.Data.ReloadDuration) : 2f;
        #endregion

        private void Awake()
        {
            if (enemy == null)
            {
                enemy = GetComponent<Enemy>();
            }
        }

        private void Update()
        {
            if (enemy != null && enemy.HealthController != null && enemy.HealthController.IsDead)
                return;

            if (_isStunned)
                return;

            // Düşman EnemyRoads sonuna vardığında veya hedef menziline girdiğinde savunma hattına saldırır
            bool isAtEndOfRoad = enemy != null && enemy.MovementController != null && !enemy.MovementController.IsMoving;

            if (isAtEndOfRoad)
            {
                HandleLaneDefenseEngagement();
            }
            else
            {
                UpdateTargetTower();
                if (_currentTargetTower != null && !_isReloading)
                {
                    TryAttack();
                }
            }
        }

        /// <summary>
        /// Düşmanı belirtilen süre boyunca sersemletir.
        /// Sersemleme süresince düşman saldırı yapamaz.
        /// </summary>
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

        public void Initialize(Enemy parentEnemy)
        {
            Initialize(parentEnemy, -1);
        }

        public void Initialize(Enemy parentEnemy, int lane)
        {
            enemy = parentEnemy;
            _laneIndex = lane >= 0 ? lane : (enemy != null ? enemy.LaneIndex : -1);
            _currentAmmo = MagazineCapacity;
            _isReloading = false;
            _lastAttackTime = 0f;
            _currentTargetTower = null;

            if (_reloadCoroutine != null)
            {
                StopCoroutine(_reloadCoroutine);
                _reloadCoroutine = null;
            }
        }

        /// <summary>
        /// Yolun bitimine gelen düşmanın koridordaki kuleye veya boş aktif slota saldırısını koordine eder.
        /// Kule varsa kuleye hasar verir ve kule yok edildiğinde ActiveSlot'u kapatır.
        /// Kule yoksa ActiveSlot'u doğrudan pasif hale getirip kapatır.
        /// </summary>
        private void HandleLaneDefenseEngagement()
        {
            if (_isReloading)
                return;

            int lane = _laneIndex >= 0 ? _laneIndex : (enemy != null ? enemy.LaneIndex : -1);
            if (lane < 0) return;

            // 1. Koridorda canlı bir kule var mı kontrol et
            Tower towerInLane = GameManager.Instance != null ? GameManager.Instance.GetTowerAtActiveSlot(lane) : null;
            if (towerInLane != null && towerInLane.gameObject.activeInHierarchy && 
                (towerInLane.HealthController == null || !towerInLane.HealthController.IsDead))
            {
                SetTargetTower(towerInLane);
                TryAttackTower(towerInLane, lane);
                return;
            }

            // 2. Kule yoksa, o hizadaki ActiveSlot'u DİREKT pasif et (beklemeden hemen kapat)
            SetTargetTower(null);
            if (GameManager.Instance != null && !GameManager.Instance.IsActiveSlotDestroyed(lane))
            {
                Transform slot = GameManager.Instance.GetActiveSlot(lane);
                GameManager.Instance.DestroyActiveSlot(lane);
                OnActiveSlotDestroyed?.Invoke(lane, slot);
                Debug.Log($"[{nameof(EnemyCombatController)}] {gameObject.name} koridor {lane} sonuna ulaştı ve kule olmadığı için ActiveSlot doğrudan kapatıldı.");
            }
        }

        private void TryAttackTower(Tower targetTower, int lane)
        {
            float attackInterval = 1f / FireRate;
            if (Time.time - _lastAttackTime < attackInterval)
                return;

            if (_currentAmmo <= 0)
            {
                StartReload();
                return;
            }

            _lastAttackTime = Time.time;
            _currentAmmo--;

            float damageToDeal = Damage;
            if (targetTower.HealthController != null)
            {
                targetTower.HealthController.TakeDamage(damageToDeal);
            }

            OnAttack?.Invoke(targetTower, damageToDeal);
            Debug.Log($"[{nameof(EnemyCombatController)}] {gameObject.name} Lane {_laneIndex} kulesine saldırdı! Hasar: {damageToDeal}.");

            // Kule yok edildiğinde ActiveSlot'u hemen kapat
            if (targetTower.HealthController != null && targetTower.HealthController.IsDead)
            {
                Debug.Log($"[{nameof(EnemyCombatController)}] {targetTower.name} yok edildi! Koridor {lane} ActiveSlot kapatılıyor.");
                targetTower.gameObject.SetActive(false);
                if (GameManager.Instance != null && !GameManager.Instance.IsActiveSlotDestroyed(lane))
                {
                    Transform slot = GameManager.Instance.GetActiveSlot(lane);
                    GameManager.Instance.DestroyActiveSlot(lane);
                    OnActiveSlotDestroyed?.Invoke(lane, slot);
                }
                SetTargetTower(null);
                return;
            }

            if (_currentAmmo <= 0)
            {
                StartReload();
            }
        }

        private void UpdateTargetTower()
        {
            // Mevcut hedef öldüyse veya menzil dışına çıktıysa hedefi temizle
            if (_currentTargetTower != null)
            {
                if (!_currentTargetTower.gameObject.activeInHierarchy || 
                    (_currentTargetTower.HealthController != null && _currentTargetTower.HealthController.IsDead) ||
                    !IsTargetInRange(_currentTargetTower))
                {
                    SetTargetTower(null);
                }
            }

            if (_currentTargetTower == null)
            {
                Tower closest = FindClosestTower();
                if (closest != null)
                {
                    SetTargetTower(closest);
                }
            }
        }

        private void SetTargetTower(Tower newTarget)
        {
            if (_currentTargetTower != newTarget)
            {
                _currentTargetTower = newTarget;
                OnTargetTowerChanged?.Invoke(_currentTargetTower);
            }
        }

        private bool IsTargetInRange(Tower tower)
        {
            if (tower == null) return false;
            float dist = Vector2.Distance(transform.position, tower.transform.position);
            return dist <= AttackRange;
        }

        public Tower FindClosestTower()
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, AttackRange, towerLayer);
            Tower closest = null;
            float minDistance = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                Tower t = hits[i].GetComponentInParent<Tower>() ?? hits[i].GetComponent<Tower>();
                if (t != null && t.gameObject.activeInHierarchy)
                {
                    if (t.HealthController != null && t.HealthController.IsDead)
                        continue;

                    float dist = Vector2.Distance(transform.position, t.transform.position);
                    if (dist < minDistance)
                    {
                        minDistance = dist;
                        closest = t;
                    }
                }
            }

            return closest;
        }

        private void TryAttack()
        {
            float attackInterval = 1f / FireRate;
            if (Time.time - _lastAttackTime < attackInterval)
                return;

            if (_currentAmmo <= 0)
            {
                StartReload();
                return;
            }

            PerformAttack();
        }

        private void PerformAttack()
        {
            _lastAttackTime = Time.time;
            _currentAmmo--;

            float damageToDeal = Damage;
            if (_currentTargetTower != null && _currentTargetTower.HealthController != null)
            {
                _currentTargetTower.HealthController.TakeDamage(damageToDeal);
            }

            OnAttack?.Invoke(_currentTargetTower, damageToDeal);

            Debug.Log($"[{nameof(EnemyCombatController)}] {gameObject.name} kuleye saldırdı! Hasar: {damageToDeal}. Kalan mermi: {_currentAmmo}/{MagazineCapacity}");

            if (_currentAmmo <= 0)
            {
                StartReload();
            }
        }

        public void StartReload()
        {
            if (_isReloading) return;

            _isReloading = true;
            OnReloadStarted?.Invoke();

            if (_reloadCoroutine != null)
            {
                StopCoroutine(_reloadCoroutine);
            }

            if (gameObject.activeInHierarchy)
            {
                _reloadCoroutine = StartCoroutine(ReloadCoroutine());
            }
        }

        private IEnumerator ReloadCoroutine()
        {
            yield return new WaitForSeconds(ReloadDuration);

            _currentAmmo = MagazineCapacity;
            _isReloading = false;
            _reloadCoroutine = null;

            OnReloadCompleted?.Invoke();
        }
    }
}

