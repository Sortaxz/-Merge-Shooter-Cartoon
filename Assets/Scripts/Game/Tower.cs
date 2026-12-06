using UnityEngine;
using Game.Data;

namespace Game
{
    /// <summary>
    /// Kule (Tower) biriminin merkezi yönetim sınıfı (Facade).
    /// Health, Combat, Movement ve Upgrade controller bileşenlerini bünyesinde toplayarak
    /// kule yaşam döngüsünü, birleştirme (merge) ve seviye atlama davranışlarını koordine eder.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TowerHealthController))]
    [RequireComponent(typeof(TowerCombatController))]
    [RequireComponent(typeof(TowerMovementController))]
    [RequireComponent(typeof(TowerUpgradeController))]
    [RequireComponent(typeof(TowerVisualController))]
    public class Tower : MonoBehaviour, IEntity
    {
        [Header("Veri Referansı")]
        [SerializeField] private TowerData data;

        [Header("Alt Sistem Kontrolcüleri (Controllers)")]
        [SerializeField] private TowerHealthController healthController;
        [SerializeField] private TowerCombatController combatController;
        [SerializeField] private TowerMovementController movementController;
        [SerializeField] private TowerUpgradeController upgradeController;
        [SerializeField] private TowerVisualController visualController;

        #region Properties
        public TowerData Data => data;
        public TowerHealthController HealthController => healthController;
        public TowerCombatController CombatController => combatController;
        public TowerBeamEffect BeamEffect => combatController != null ? combatController.BeamEffect : null;
        public TowerMovementController MovementController => movementController;
        public TowerUpgradeController UpgradeController => upgradeController;
        public TowerVisualController VisualController => visualController;

        // Kalkan Seviyesi Özellikleri
        public int ShieldLevel => healthController != null ? healthController.ShieldLevel : (data != null ? data.ShieldLevel : 0);
        public int MaxShieldLevel => healthController != null ? healthController.MaxShieldLevel : (data != null ? data.MaxShieldLevel : 5);
        public bool IsMaxShieldLevel => ShieldLevel >= MaxShieldLevel;
        public bool CanUpgradeShield => healthController != null && healthController.CanUpgradeShield;

        // Upgrade Seviyesi Özellikleri
        public int UpgradeLevel => upgradeController != null ? upgradeController.CurrentUpgradeLevel : 1;
        public int MaxUpgradeLevel => upgradeController != null ? upgradeController.MaxUpgradeLevel : (data != null ? data.MaxUpgradeLevel : 5);
        public bool IsMaxUpgradeLevel => upgradeController != null ? upgradeController.IsMaxLevel : UpgradeLevel >= MaxUpgradeLevel;
        public bool CanUpgrade => upgradeController != null && upgradeController.CanUpgrade();
        public int NextUpgradeCost => upgradeController != null ? upgradeController.GetNextUpgradeCost() : 0;

        // Seçim (Selection) Durumu
        public static Tower SelectedTower { get; private set; }
        public static event System.Action<Tower> OnTowerSelected;
        public static event System.Action<Tower> OnTowerDeselected;
        public bool IsSelected => SelectedTower == this;
        #endregion

        /// <summary>
        /// Kuleyi seçili kule olarak ayarlar ve görsel seçim çerçevesini etkinleştirir.
        /// </summary>
        public void Select()
        {
            if (healthController != null && healthController.IsDead) return;
            if (SelectedTower == this) return;

            Tower prev = SelectedTower;
            SelectedTower = this;

            if (prev != null && prev != this && prev.VisualController != null)
            {
                prev.VisualController.SetSelected(false);
            }

            if (visualController != null)
            {
                visualController.SetSelected(true);
            }

            OnTowerSelected?.Invoke(this);
            Debug.Log($"[{nameof(Tower)}] Kule seçildi: {name} (Tier {Data?.Tier}, Kalkan: {ShieldLevel}/{MaxShieldLevel})");
        }

        /// <summary>
        /// Bu kulenin seçimini kaldırır.
        /// </summary>
        public void Deselect()
        {
            if (SelectedTower != this) return;

            SelectedTower = null;
            if (visualController != null)
            {
                visualController.SetSelected(false);
            }

            OnTowerDeselected?.Invoke(this);
            Debug.Log($"[{nameof(Tower)}] Kule seçimi kaldırıldı: {name}");
        }

        /// <summary>
        /// Mevcut seçili kulenin seçimini temizler.
        /// </summary>
        public static void DeselectAll()
        {
            Tower prev = SelectedTower;
            SelectedTower = null;
            if (prev != null)
            {
                if (prev.VisualController != null)
                {
                    prev.VisualController.SetSelected(false);
                }
                OnTowerDeselected?.Invoke(prev);
            }
        }

        /// <summary>
        /// Kulenin kalkan seviyesini tanımlanmış maksimum sınırı aşmayacak şekilde yükseltir.
        /// </summary>
        public bool UpgradeShield(float bonus = 40f)
        {
            if (healthController != null)
            {
                return healthController.UpgradeShield(bonus);
            }
            return false;
        }

        private void Awake()
        {
            EnsureControllers();
            if (data == null)
            {
                int tier = 1;
                System.Text.RegularExpressions.Match match = System.Text.RegularExpressions.Regex.Match(gameObject.name, @"Tower(\d+)");
                if (match.Success)
                {
                    int.TryParse(match.Groups[1].Value, out tier);
                }
                TowerDataSO so = Resources.Load<TowerDataSO>($"ScriptableObjects/Towers/TowerData_{tier:D2}");
                if (so != null)
                {
                    data = so.GetClonedData();
                }
                else
                {
                    data = new TowerData
                    {
                        EntityName = $"Tower {tier}",
                        MaxHealth = 100f,
                        CurrentHealth = 100f,
                        Damage = 10f,
                        AttackRange = 3f,
                        FireRate = 1f,
                        Tier = tier
                    };
                }
            }
            Debug.Log($"[{nameof(Tower)}] '{gameObject.name}' objesi oluşturuldu!");
        }

        private void OnEnable()
        {
            RegisterEvents();
        }

        private void OnDisable()
        {
            UnregisterEvents();
        }

        /// <summary>
        /// Alt kontrolcüleri veya UI objelerini oluşturmadan yalnızca veri referansını atar (Editör/Prefab senkronizasyonu için).
        /// </summary>
        public void SetDataTemplate(TowerData towerData)
        {
            data = towerData;
        }

        /// <summary>
        /// Kule oluşturulduğunda veri atamasını yapar ve tüm alt kontrolcüleri başlatır.
        /// </summary>
        public void Initialize(TowerData towerData)
        {
            data = towerData;
            EnsureControllers();
            RegisterEvents();

            if (healthController != null)
            {
                healthController.Initialize(this);
            }

            if (combatController != null)
            {
                combatController.Initialize(this);
            }

            if (upgradeController != null)
            {
                upgradeController.Initialize(this, startingUpgradeLevel: 1);
            }

            if (visualController != null)
            {
                visualController.Initialize(this);
            }

            if (movementController != null && movementController.CurrentSlot == null)
            {
                movementController.SetCurrentSlot(transform.parent, animate: false);
            }

            Debug.Log($"[{nameof(Tower)}] '{data?.EntityName}' başlatıldı. Can: {data?.CurrentHealth}/{data?.MaxHealth}, Hasar: {data?.Damage}, Seviye: {data?.Tier}");
        }

        /// <summary>
        /// Gerekli controller bileşenlerinin nesne üzerinde var olduğunu doğrular ve referanslarını bağlar.
        /// </summary>
        private void EnsureControllers()
        {
            if (healthController == null)
                healthController = GetComponent<TowerHealthController>() ?? gameObject.AddComponent<TowerHealthController>();

            if (combatController == null)
                combatController = GetComponent<TowerCombatController>() ?? gameObject.AddComponent<TowerCombatController>();

            if (movementController == null)
                movementController = GetComponent<TowerMovementController>() ?? gameObject.AddComponent<TowerMovementController>();

            if (upgradeController == null)
                upgradeController = GetComponent<TowerUpgradeController>() ?? gameObject.AddComponent<TowerUpgradeController>();

            if (visualController == null)
                visualController = GetComponent<TowerVisualController>() ?? gameObject.AddComponent<TowerVisualController>();

            // Slota yerleştirildiğinde slotun genişliğini veya layout'unu bozmamasını garantiye al
            UnityEngine.UI.LayoutElement le = GetComponent<UnityEngine.UI.LayoutElement>() ?? gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            le.ignoreLayout = true;
        }

        private void RegisterEvents()
        {
            UnregisterEvents();

            if (healthController != null)
            {
                healthController.OnDeath += HandleDeath;
            }

            if (movementController != null)
            {
                movementController.OnMergeTriggered += HandleMerge;
            }
        }

        private void UnregisterEvents()
        {
            if (healthController != null)
            {
                healthController.OnDeath -= HandleDeath;
            }

            if (movementController != null)
            {
                movementController.OnMergeTriggered -= HandleMerge;
            }
        }

        private void HandleDeath()
        {
            Debug.Log($"[{nameof(Tower)}] {data?.EntityName} canı tükendi ve imha ediliyor.");

            if (SelectedTower == this)
            {
                Deselect();
            }

            // Eğer kule aktif savaş slotundaysa (ActiveSlot), o slotu da kapat
            Transform slot = movementController != null && movementController.CurrentSlot != null 
                ? movementController.CurrentSlot 
                : transform.parent;

            if (GameManager.Instance != null && slot != null)
            {
                int lane = GameManager.Instance.GetLaneOfSlot(slot);
                if (lane >= 0 && !GameManager.Instance.IsActiveSlotDestroyed(lane))
                {
                    GameManager.Instance.DestroyActiveSlot(lane);
                }
            }

            // İlgili slotu boşaltıp kuleyi factory listesinden ve sahneden kaldır (B12)
            GameManager.Instance?.GameFactory?.RemoveTower(this);
            if (movementController != null && movementController.CurrentSlot != null)
            {
                transform.SetParent(null);
            }

            gameObject.SetActive(false);
            GameManager.Instance?.NotifyBoardSlotsChanged();
        }

        private void HandleMerge(Tower source, Tower target)
        {
            Debug.Log($"[{nameof(Tower)}] Merge işlemi koordine ediliyor: {source.name} (Tier {source.Data?.Tier}) -> {target.name} (Tier {target.Data?.Tier})");
            Tower merged = GameManager.Instance != null
                ? GameManager.Instance.MergeTowers(source, target)
                : null;

            if (merged == null && source != null && source.MovementController != null)
            {
                source.MovementController.SnapBackToOriginalSlot(animate: true);
            }
        }
    }
}
