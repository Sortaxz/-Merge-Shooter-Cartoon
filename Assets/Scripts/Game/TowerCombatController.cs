using System;
using System.Collections;
using UnityEngine;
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
        [SerializeField] private bool onlyFireInActiveSlot = false;
        [Tooltip("Işının sadece menzilde hedef varken mi yoksa savaş slotundayken sürekli mi akacağını belirler.")]
        [SerializeField] private bool requireTargetInRange = false;

        [Header("Hedefleme Katmanı & Ayarları")]
        [Tooltip("Düşmanların tespit edileceği fiziksel katman (LayerMask).")]
        [SerializeField] private LayerMask enemyLayer = ~0;

        #region Runtime State
        private Enemy _currentTarget;
        private int _currentAmmo;
        private float _lastFireTime;
        private bool _isReloading;
        private Coroutine _reloadCoroutine;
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
        public float FireRate => tower != null && tower.Data != null ? Mathf.Max(0.01f, tower.Data.FireRate) : 1f;
        public int MagazineCapacity => tower != null && tower.Data != null ? Mathf.Max(1, tower.Data.MagazineCapacity) : 10;
        public float ReloadDuration => tower != null && tower.Data != null ? Mathf.Max(0.1f, tower.Data.ReloadDuration) : 1.5f;
        public float MissChance => tower != null && tower.Data != null ? tower.Data.MissChance : 0f;
        #endregion

        private void Awake()
        {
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

        private void Start()
        {
            InitializeAmmo();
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
            bool shouldShowBeam = (!requireTargetInRange || _currentTarget != null) && !_isReloading && _currentAmmo > 0;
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
            InitializeAmmo();
        }

        /// <summary>
        /// Şarjörü doldurur ve state'i sıfırlar.
        /// </summary>
        public void InitializeAmmo()
        {
            _currentAmmo = MagazineCapacity;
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
        /// Menzil içerisindeki en uygun düşmanı tespit eder.
        /// </summary>
        private void UpdateTarget()
        {
            // Mevcut hedef hala geçerli ve menzilde mi kontrolü
            if (_currentTarget != null)
            {
                if (!_currentTarget.gameObject.activeInHierarchy || !IsTargetInRange(_currentTarget))
                {
                    SetTarget(null);
                }
            }

            // Hedef yoksa yeni en yakın hedef ara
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

        private bool IsTargetInRange(Enemy enemy)
        {
            if (enemy == null) return false;
            float distance = Vector3.Distance(transform.position, enemy.transform.position);
            return distance <= AttackRange;
        }

        /// <summary>
        /// Saldırı menzilindeki en yakın düşmanı bulur.
        /// </summary>
        public Enemy FindClosestEnemy()
        {
            Collider[] hits = Physics.OverlapSphere(transform.position, AttackRange, enemyLayer);
            Enemy closest = null;
            float minDistance = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                Enemy enemy = hits[i].GetComponentInParent<Enemy>();
                if (enemy == null)
                {
                    enemy = hits[i].GetComponent<Enemy>();
                }

                if (enemy != null && enemy.gameObject.activeInHierarchy)
                {
                    float dist = Vector3.Distance(transform.position, enemy.transform.position);
                    if (dist < minDistance)
                    {
                        minDistance = dist;
                        closest = enemy;
                    }
                }
            }

            // 2D Physics fallback (2D Collider'lar kullanılıyorsa)
            if (closest == null)
            {
                Collider2D[] hits2D = Physics2D.OverlapCircleAll(new Vector2(transform.position.x, transform.position.y), AttackRange, enemyLayer);
                for (int i = 0; i < hits2D.Length; i++)
                {
                    Enemy enemy = hits2D[i].GetComponentInParent<Enemy>();
                    if (enemy == null)
                    {
                        enemy = hits2D[i].GetComponent<Enemy>();
                    }

                    if (enemy != null && enemy.gameObject.activeInHierarchy)
                    {
                        float dist = Vector2.Distance(new Vector2(transform.position.x, transform.position.y), (Vector2)enemy.transform.position);
                        if (dist < minDistance)
                        {
                            minDistance = dist;
                            closest = enemy;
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

            // Mermi objesi fırlatma veya doğrudan hasar verme
            if (data != null && data.ProjectilePrefab != null)
            {
                SpawnProjectile(data.ProjectilePrefab, data.ProjectileSpeed, _currentTarget, damage, isHit);
            }
            else
            {
                // Instant Hitscan hasar
                if (isHit && _currentTarget != null)
                {
                    ApplyDamageToEnemy(_currentTarget, damage);
                }
            }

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

        private void SpawnProjectile(GameObject prefab, float speed, Enemy target, float damage, bool isHit)
        {
            Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position;
            Quaternion spawnRot = Quaternion.identity;

            if (target != null)
            {
                Vector3 dir = (target.transform.position - spawnPos).normalized;
                if (dir != Vector3.zero)
                {
                    spawnRot = Quaternion.LookRotation(dir);
                }
            }

            GameObject projectileObj = Instantiate(prefab, spawnPos, spawnRot);
            if (projectileObj != null)
            {
                // Mermi üzerinde hareket bileşeni varsa ayarlanabilir, yoksa temel fizik atanır
                Rigidbody rb = projectileObj.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    Vector3 velocity = (target != null ? (target.transform.position - spawnPos).normalized : transform.forward) * speed;
                    rb.linearVelocity = velocity;
                }

                Rigidbody2D rb2D = projectileObj.GetComponent<Rigidbody2D>();
                if (rb2D != null && target != null)
                {
                    Vector2 dir2D = (target.transform.position - spawnPos).normalized;
                    rb2D.linearVelocity = dir2D * speed;
                }
            }
        }

        private void ApplyDamageToEnemy(Enemy enemy, float damage)
        {
            if (enemy == null) return;

            // Düşmanın canını düşürme (EnemyData üzerinden)
            if (enemy.Data != null)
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

