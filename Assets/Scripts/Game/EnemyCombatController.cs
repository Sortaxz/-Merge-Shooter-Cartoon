using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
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

        [Header("Saldırı Menzili Ayarları")]
        [Tooltip("EnemyData.attackRange değerini Canvas/Ekran piksel ölçeğine dönüştüren çarpan.")]
        [SerializeField] private float rangeScaleMultiplier = 250f;
        [Tooltip("Minimum saldırı menzili (Piksel cinsinden).")]
        [SerializeField] private float minAttackRange = 350f;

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
        private readonly Queue<EnemyProjectile> _enemyBulletPool = new Queue<EnemyProjectile>();
        #endregion

        #region Properties
        public Enemy Enemy => enemy;
        public Tower CurrentTargetTower => _currentTargetTower;
        public int CurrentAmmo => _currentAmmo;
        public bool IsReloading => _isReloading;
        public bool IsStunned => _isStunned;
        public int LaneIndex => _laneIndex;
        public float Damage => enemy != null && enemy.Data != null ? enemy.Data.Damage : 5f;
        public float RangeScaleMultiplier { get => rangeScaleMultiplier; set => rangeScaleMultiplier = value; }
        public float MinAttackRange { get => minAttackRange; set => minAttackRange = value; }
        public float AttackRange
        {
            get
            {
                float min = minAttackRange > 10f ? minAttackRange : 350f;
                float mult = rangeScaleMultiplier > 1f ? rangeScaleMultiplier : 250f;
                if (enemy != null && enemy.Data != null)
                {
                    return Mathf.Max(min, enemy.Data.AttackRange * mult);
                }
                return min;
            }
        }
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

        private void OnEnable()
        {
            if (enemy == null)
            {
                enemy = GetComponent<Enemy>();
            }
            if (enemy != null && enemy.HealthController != null)
            {
                enemy.HealthController.OnDeath += HandleEnemyDeath;
            }
            if (enemy != null && enemy.MovementController != null)
            {
                enemy.MovementController.OnReachedTarget += HandleLaneDefenseEngagement;
            }
        }

        private void OnDisable()
        {
            if (enemy != null && enemy.HealthController != null)
            {
                enemy.HealthController.OnDeath -= HandleEnemyDeath;
            }
            if (enemy != null && enemy.MovementController != null)
            {
                enemy.MovementController.OnReachedTarget -= HandleLaneDefenseEngagement;
            }
            StopAllCoroutines();
            _isReloading = false;
            _isStunned = false;
            _reloadCoroutine = null;
            _stunCoroutine = null;
        }

        private void HandleEnemyDeath()
        {
            StopAllCoroutines();
            _isReloading = false;
            _isStunned = false;
            _reloadCoroutine = null;
            _stunCoroutine = null;
            SetTargetTower(null);
        }

        private void Update()
        {
            if (enemy != null && enemy.HealthController != null && enemy.HealthController.IsDead)
                return;

            if (_isStunned)
                return;

            // Düşman EnemyRoads sonuna gerçekten vardığında savunma hattına saldırır
            bool isAtEndOfRoad = enemy != null && enemy.MovementController != null && enemy.MovementController.HasReachedEndOfRoad;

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

            if (enemy != null && enemy.MovementController != null)
            {
                enemy.MovementController.OnReachedTarget -= HandleLaneDefenseEngagement;
                enemy.MovementController.OnReachedTarget += HandleLaneDefenseEngagement;
            }

            if (enemy != null && enemy.HealthController != null)
            {
                enemy.HealthController.OnDeath -= HandleEnemyDeath;
                enemy.HealthController.OnDeath += HandleEnemyDeath;
            }

            if (_reloadCoroutine != null)
            {
                StopCoroutine(_reloadCoroutine);
                _reloadCoroutine = null;
            }

            PrewarmEnemyBulletPool();
        }

        private void PrewarmEnemyBulletPool()
        {
            int count = Mathf.Max(3, MagazineCapacity);
            for (int i = 0; i < count; i++)
            {
                EnemyProjectile p = GetPooledEnemyProjectile(transform);
                if (p != null)
                {
                    p.ReturnToPool();
                }
            }
            _currentAmmo = MagazineCapacity;
        }

        /// <summary>
        /// Yolun bitimine gelen düşmanın koridordaki kuleye veya boş aktif slota saldırısını koordine eder.
        /// Kule varsa kuleye sürekli mermi fırlatır ve kule yok edildiğinde ActiveSlot'u kapatır.
        /// Kule yoksa ActiveSlot'u doğrudan pasif hale getirip kapatır.
        /// </summary>
        private void HandleLaneDefenseEngagement()
        {
            if (enemy == null) enemy = GetComponent<Enemy>();
            if (enemy != null && enemy.HealthController != null && enemy.HealthController.IsDead)
                return;

            if (enemy == null || enemy.MovementController == null || !enemy.MovementController.HasReachedEndOfRoad)
                return;

            int lane = _laneIndex >= 0 ? _laneIndex : (enemy != null ? enemy.LaneIndex : -1);
            if (lane < 0) return;

            // 1. Koridorda canlı bir kule var mı kontrol et
            Tower towerInLane = GameManager.Instance != null ? GameManager.Instance.GetTowerAtActiveSlot(lane) : null;
            if (towerInLane != null && towerInLane.gameObject.activeInHierarchy && 
                (towerInLane.HealthController == null || !towerInLane.HealthController.IsDead))
            {
                SetTargetTower(towerInLane);
                if (!_isReloading)
                {
                    TryAttack();
                }
                return;
            }

            // 2. Kule yoksa veya kule öldüyse, o hizadaki ActiveSlot'u kapat
            // GÜVENLİK: Düşman gerçekten yolun sonuna ulaşmış olmalı (Yolun tepesindeyken slot asla kapatılamaz)
            SetTargetTower(null);
            if (GameManager.Instance != null && !GameManager.Instance.IsActiveSlotDestroyed(lane))
            {
                // Düşmanın konumu yolun alt sınırında mı doğrula
                if (enemy.transform is RectTransform enemyRt && enemy.MovementController.RoadTransform is RectTransform roadRt)
                {
                    if (roadRt.rect.height > 100f && enemyRt.anchoredPosition.y > (roadRt.rect.yMin + 150f))
                    {
                        // Düşman henüz yolun dibine inmemiş, ActiveSlot'u kapatma!
                        return;
                    }
                }

                Transform slot = GameManager.Instance.GetActiveSlot(lane);
                GameManager.Instance.DestroyActiveSlot(lane);
                OnActiveSlotDestroyed?.Invoke(lane, slot);
                Debug.Log($"[{nameof(EnemyCombatController)}] {gameObject.name} koridor {lane} sonuna ulaştı ve kule olmadığı için ActiveSlot doğrudan kapatıldı.");
            }
        }

        private void TryAttackTower(Tower targetTower, int lane)
        {
            if (enemy != null && enemy.HealthController != null && enemy.HealthController.IsDead)
                return;

            if (targetTower == null || !targetTower.gameObject.activeInHierarchy || 
                (targetTower.HealthController != null && targetTower.HealthController.IsDead))
            {
                SetTargetTower(null);
                return;
            }

            SetTargetTower(targetTower);
            if (!_isReloading)
            {
                TryAttack();
            }
        }

        private void UpdateTargetTower()
        {
            int lane = _laneIndex >= 0 ? _laneIndex : (enemy != null ? enemy.LaneIndex : -1);
            if (lane < 0)
            {
                SetTargetTower(null);
                return;
            }

            // Kural: Active slot içerisinde canlı kule bulunmuyorsa düşman hedef alamaz ve ateş ederek ilerleyemez
            Tower towerInActiveSlot = GameManager.Instance != null ? GameManager.Instance.GetTowerAtActiveSlot(lane) : null;
            if (towerInActiveSlot == null || !towerInActiveSlot.gameObject.activeInHierarchy || 
                (towerInActiveSlot.HealthController != null && towerInActiveSlot.HealthController.IsDead))
            {
                SetTargetTower(null);
                return;
            }

            // Active slottaki kule menzil içindeyse hedef olarak ata
            if (IsTargetInRange(towerInActiveSlot))
            {
                SetTargetTower(towerInActiveSlot);
            }
            else
            {
                SetTargetTower(null);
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

        public float GetDistanceToTower(Tower tower)
        {
            if (tower == null) return float.MaxValue;

            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                Camera cam = canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
                Vector2 screenEnemy = RectTransformUtility.WorldToScreenPoint(cam, transform.position);
                Vector2 screenTower = RectTransformUtility.WorldToScreenPoint(cam, tower.transform.position);
                return Vector2.Distance(screenEnemy, screenTower);
            }

            return Vector2.Distance(transform.position, tower.transform.position);
        }

        private bool IsTargetInRange(Tower tower)
        {
            if (tower == null) return false;

            // Kule aktif savaş slotunda değilse hedef alınamaz
            if (tower.CombatController != null && !tower.CombatController.IsInActiveCombatSlot())
                return false;

            float dist = GetDistanceToTower(tower);
            return dist <= AttackRange;
        }

        public Tower FindClosestTower()
        {
            int lane = _laneIndex >= 0 ? _laneIndex : (enemy != null ? enemy.LaneIndex : -1);
            if (lane < 0) return null;

            Tower towerInActiveSlot = GameManager.Instance != null ? GameManager.Instance.GetTowerAtActiveSlot(lane) : null;
            if (towerInActiveSlot != null && towerInActiveSlot.gameObject.activeInHierarchy &&
                (towerInActiveSlot.HealthController == null || !towerInActiveSlot.HealthController.IsDead) &&
                IsTargetInRange(towerInActiveSlot))
            {
                return towerInActiveSlot;
            }

            return null;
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
            if (enemy != null && enemy.HealthController != null && enemy.HealthController.IsDead)
                return;

            _lastAttackTime = Time.time;
            _currentAmmo--;

            float damageToDeal = Damage;
            if (_currentTargetTower != null)
            {
                int lane = _laneIndex >= 0 ? _laneIndex : (enemy != null ? enemy.LaneIndex : -1);
                SpawnEnemyProjectile(_currentTargetTower, lane, damageToDeal);
            }

            OnAttack?.Invoke(_currentTargetTower, damageToDeal);

            Debug.Log($"[{nameof(EnemyCombatController)}] {gameObject.name} kuleye mermi fırlattı! Hasar: {damageToDeal}. Kalan mermi: {_currentAmmo}/{MagazineCapacity}");

            if (_currentAmmo <= 0)
            {
                StartReload();
            }
        }

        private EnemyProjectile GetPooledEnemyProjectile(Transform parent)
        {
            while (_enemyBulletPool.Count > 0)
            {
                EnemyProjectile p = _enemyBulletPool.Dequeue();
                if (p != null)
                {
                    p.transform.SetParent(parent, false);
                    return p;
                }
            }

            // Havuzda boşta mermi yoksa yenisini üret ve havuza bağla
            GameObject projObj = new GameObject("EnemyProjectile", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(EnemyProjectile));
            projObj.transform.SetParent(parent, false);

            EnemyProjectile projectile = projObj.GetComponent<EnemyProjectile>() ?? projObj.AddComponent<EnemyProjectile>();
            projectile.OnReturnToPool += HandleEnemyBulletReturnedToPool;
            return projectile;
        }

        private void HandleEnemyBulletReturnedToPool(EnemyProjectile proj)
        {
            if (proj != null && !_enemyBulletPool.Contains(proj))
            {
                _enemyBulletPool.Enqueue(proj);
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
                    OnReloadCompleted?.Invoke();
                }
            }
        }

        public struct EnemyBulletConfig
        {
            public Sprite Sprite;
            public Color Color;
            public Vector2 Size;
            public float Speed;
        }

        public int GetEnemyTier()
        {
            if (enemy != null)
            {
                if (enemy.Data != null && !string.IsNullOrEmpty(enemy.Data.Id))
                {
                    var matchId = System.Text.RegularExpressions.Regex.Match(enemy.Data.Id, @"(\d+)");
                    if (matchId.Success && int.TryParse(matchId.Groups[1].Value, out int idVal))
                    {
                        return Mathf.Clamp(idVal, 1, 10);
                    }
                }
                var matchName = System.Text.RegularExpressions.Regex.Match(enemy.gameObject.name, @"Monster(\d+)");
                if (matchName.Success && int.TryParse(matchName.Groups[1].Value, out int nameVal))
                {
                    return Mathf.Clamp(nameVal, 1, 10);
                }
            }
            return 1;
        }

        public EnemyBulletConfig GetEnemyBulletConfig(int tier)
        {
            EnemyBulletConfig cfg = new EnemyBulletConfig();
            switch (tier)
            {
                case 1: // Goblin Scout: Zehirli iğne mermisi (Toxic Green Dart)
                    cfg.Sprite = Resources.Load<Sprite>("Picture/Bullets/1");
                    cfg.Color = new Color(0.20f, 1.00f, 0.25f, 1f);
                    cfg.Size = new Vector2(22f, 38f);
                    cfg.Speed = 1250f;
                    break;
                case 2: // Goblin Runner: Elektrikli sarı iğne (Electric Stinger)
                    cfg.Sprite = Resources.Load<Sprite>("Picture/Bullets/1");
                    cfg.Color = new Color(1.00f, 0.90f, 0.15f, 1f);
                    cfg.Size = new Vector2(20f, 36f);
                    cfg.Speed = 1350f;
                    break;
                case 3: // Orc Warrior: Alevli kırmızı kurşun (Flame Slug)
                    cfg.Sprite = Resources.Load<Sprite>("Picture/Bullets/2");
                    cfg.Color = new Color(1.00f, 0.45f, 0.10f, 1f);
                    cfg.Size = new Vector2(28f, 44f);
                    cfg.Speed = 1150f;
                    break;
                case 4: // Orc Guard: Erimiş bronz zırh delici mermi (Molten Bronze Bolt)
                    cfg.Sprite = Resources.Load<Sprite>("Picture/Bullets/2");
                    cfg.Color = new Color(0.95f, 0.58f, 0.20f, 1f);
                    cfg.Size = new Vector2(30f, 48f);
                    cfg.Speed = 1100f;
                    break;
                case 5: // Troll Brute: Zümrüt bataklık asidi güllesi (Slime Acid Orb)
                    cfg.Sprite = Resources.Load<Sprite>("Picture/Bullets/4");
                    cfg.Color = new Color(0.10f, 0.90f, 0.45f, 1f);
                    cfg.Size = new Vector2(34f, 34f);
                    cfg.Speed = 1000f;
                    break;
                case 6: // Shadow Stalker: Hayalet gölge kristali (Phantom Void Needle)
                    cfg.Sprite = Resources.Load<Sprite>("Picture/Bullets/3");
                    cfg.Color = new Color(0.75f, 0.22f, 1.00f, 1f);
                    cfg.Size = new Vector2(24f, 46f);
                    cfg.Speed = 1300f;
                    break;
                case 7: // Stone Golem: Toprak/Kaya mermisi (Earth Boulder Shot)
                    cfg.Sprite = Resources.Load<Sprite>("Picture/Bullets/4");
                    cfg.Color = new Color(0.88f, 0.62f, 0.22f, 1f);
                    cfg.Size = new Vector2(36f, 36f);
                    cfg.Speed = 950f;
                    break;
                case 8: // Berserker Chieftain: Kan kırmızısı öfke dikeni (Blood Rage Spike)
                    cfg.Sprite = Resources.Load<Sprite>("Picture/Bullets/3");
                    cfg.Color = new Color(0.98f, 0.08f, 0.18f, 1f);
                    cfg.Size = new Vector2(28f, 48f);
                    cfg.Speed = 1250f;
                    break;
                case 9: // Ogre Tyrant: Karanlık plazma kapsülü (Dread Plasma Capsule)
                    cfg.Sprite = Resources.Load<Sprite>("Picture/Bullets/2");
                    cfg.Color = new Color(0.50f, 0.15f, 0.95f, 1f);
                    cfg.Size = new Vector2(32f, 52f);
                    cfg.Speed = 1050f;
                    break;
                case 10: // Dragon Overlord: Cehennem ateşi küresi (Hellfire Core Blast)
                    cfg.Sprite = Resources.Load<Sprite>("Picture/Bullets/4");
                    cfg.Color = new Color(1.00f, 0.22f, 0.05f, 1f);
                    cfg.Size = new Vector2(40f, 40f);
                    cfg.Speed = 1200f;
                    break;
                default:
                    cfg.Sprite = Resources.Load<Sprite>("Picture/Bullets/2");
                    cfg.Color = new Color(1.00f, 0.22f, 0.32f, 1f);
                    cfg.Size = new Vector2(28f, 46f);
                    cfg.Speed = 1100f;
                    break;
            }

            if (cfg.Sprite == null)
            {
                cfg.Sprite = Resources.Load<Sprite>("Picture/Bullets/2");
            }

            return cfg;
        }

        /// <summary>
        /// Savunma kulesine doğru uçan görünür düşman saldırı mermisi (EnemyProjectile) üretir veya havuzdan çeker.
        /// Her Enemy türüne özel mermi sprite'ı, rengi ve fiziksel parametreleri uygular.
        /// </summary>
        private void SpawnEnemyProjectile(Tower targetTower, int lane, float damageAmount)
        {
            if (targetTower == null) return;

            Transform road = null;
            if (GameManager.Instance != null && lane >= 0 && lane < GameManager.Instance.EnemyRoads.Count)
            {
                road = GameManager.Instance.EnemyRoads[lane];
            }

            Transform parent = road != null ? road : (enemy != null && enemy.RoadTransform != null ? enemy.RoadTransform : transform.parent);
            if (parent == null)
            {
                Canvas canvas = FindAnyObjectByType<Canvas>();
                if (canvas != null) parent = canvas.transform;
            }

            EnemyProjectile proj = GetPooledEnemyProjectile(parent);
            GameObject projObj = proj.gameObject;
            projObj.transform.SetAsLastSibling();
            projObj.transform.localScale = Vector3.one;

            int enemyTier = GetEnemyTier();
            EnemyBulletConfig bulletCfg = GetEnemyBulletConfig(enemyTier);

            RectTransform rt = projObj.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = bulletCfg.Size;

                // Düşmanın namlu/gövde alt hizasından fırlat
                RectTransform enemyRect = GetComponent<RectTransform>();
                if (parent == transform.parent && enemyRect != null)
                {
                    rt.anchoredPosition = enemyRect.anchoredPosition + new Vector2(0f, -30f);
                }
                else
                {
                    rt.position = transform.position + new Vector3(0f, -0.3f, 0f);
                }
            }

            projObj.SetActive(true);
            proj.Initialize(targetTower, damageAmount, bulletCfg.Speed, lane, road, bulletCfg.Sprite, bulletCfg.Color);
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

