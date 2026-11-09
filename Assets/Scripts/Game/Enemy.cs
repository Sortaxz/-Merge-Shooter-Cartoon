using System;
using UnityEngine;
using Game.Data;

namespace Game
{
    /// <summary>
    /// Düşman (Enemy) biriminin merkezi yönetim sınıfı (Facade).
    /// Health, Movement, Combat ve Visual kontrolcü bileşenlerini bünyesinde toplayarak
    /// düşmanın yaşam döngüsünü, hareketini, saldırısını, can barını ve ölüm efektini koordine eder.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyHealthController))]
    [RequireComponent(typeof(EnemyMovementController))]
    [RequireComponent(typeof(EnemyCombatController))]
    [RequireComponent(typeof(EnemyVisualController))]
    public class Enemy : MonoBehaviour, IEntity
    {
        [Header("Veri Referansı")]
        [SerializeField] private EnemyData data;

        [Header("Alt Sistem Kontrolcüleri (Controllers)")]
        [SerializeField] private EnemyHealthController healthController;
        [SerializeField] private EnemyMovementController movementController;
        [SerializeField] private EnemyCombatController combatController;
        [SerializeField] private EnemyVisualController visualController;

        [Header("Koridor & Yol Bilgisi")]
        [Tooltip("Düşmanın ait olduğu EnemyRoads koridor indeksi (0-5)")]
        [SerializeField] private int laneIndex = 0;
        [Tooltip("Düşmanın içerisinde yürüdüğü EnemyRoads_X transform nesnesi")]
        [SerializeField] private Transform roadTransform;

        #region Properties
        public EnemyData Data => data;
        public EnemyHealthController HealthController => healthController;
        public EnemyMovementController MovementController => movementController;
        public EnemyCombatController CombatController => combatController;
        public EnemyVisualController VisualController => visualController;
        public int LaneIndex
        {
            get => laneIndex;
            set => laneIndex = value;
        }
        public Transform RoadTransform
        {
            get => roadTransform;
            set => roadTransform = value;
        }
        #endregion

        private void Awake()
        {
            EnsureControllers();

            if (data == null || data.MaxHealth <= 0f)
            {
                int tier = 1;
                System.Text.RegularExpressions.Match match = System.Text.RegularExpressions.Regex.Match(gameObject.name, @"Monster(\d+)");
                if (match.Success)
                {
                    int.TryParse(match.Groups[1].Value, out tier);
                }

                EnemyDataSO so = Resources.Load<EnemyDataSO>($"ScriptableObjects/Enemies/EnemyData_{tier:D2}");
                if (so != null && so.Data != null && so.Data.MaxHealth > 0f)
                {
                    data = so.GetClonedData();
                }
                else
                {
                    float defaultHp = GetTierDefaultHealth(tier);
                    data = new EnemyData
                    {
                        EntityName = $"Monster {tier}",
                        MaxHealth = defaultHp,
                        CurrentHealth = defaultHp,
                        Damage = 5f * tier,
                        MoveSpeed = 1.8f,
                        AttackRange = 2f,
                        FireRate = 1f
                    };
                }
            }

            Debug.Log($"[{nameof(Enemy)}] '{gameObject.name}' objesi oluşturuldu!");
        }

        /// <summary>
        /// Düşman oluşturulduğunda veri atamasını yapar ve tüm alt kontrolcüleri başlatır.
        /// </summary>
        public void Initialize(EnemyData enemyData)
        {
            Initialize(enemyData, laneIndex, roadTransform);
        }

        /// <summary>
        /// Düşman oluşturulduğunda veri atamasını, ait olduğu EnemyRoads yolunu ve koridorunu belirterek başlatır.
        /// </summary>
        public void Initialize(EnemyData enemyData, int lane, Transform road)
        {
            if (enemyData != null && enemyData.MaxHealth > 0f)
            {
                data = enemyData;
            }

            if (data == null || data.MaxHealth <= 0f)
            {
                int tier = 1;
                System.Text.RegularExpressions.Match match = System.Text.RegularExpressions.Regex.Match(gameObject.name, @"Monster(\d+)");
                if (match.Success)
                {
                    int.TryParse(match.Groups[1].Value, out tier);
                }

                EnemyDataSO so = Resources.Load<EnemyDataSO>($"ScriptableObjects/Enemies/EnemyData_{tier:D2}");
                data = (so != null && so.Data != null && so.Data.MaxHealth > 0f) ? so.GetClonedData() : null;
                if (data == null || data.MaxHealth <= 0f)
                {
                    float fallback = GetTierDefaultHealth(tier);
                    data = new EnemyData
                    {
                        EntityName = $"Monster {tier}",
                        MaxHealth = fallback,
                        CurrentHealth = fallback,
                        Damage = 5f * tier,
                        MoveSpeed = 1.8f,
                        AttackRange = 2f,
                        FireRate = 1f
                    };
                }
            }

            if (data != null && data.CurrentHealth <= 0f && data.MaxHealth > 0f)
            {
                data.CurrentHealth = data.MaxHealth;
            }

            laneIndex = lane;
            roadTransform = road != null ? road : (transform.parent != null ? transform.parent : roadTransform);
            EnsureControllers();

            if (healthController != null)
            {
                healthController.Initialize(this);
            }

            if (movementController != null)
            {
                movementController.Initialize(this, roadTransform, laneIndex);
            }

            if (combatController != null)
            {
                combatController.Initialize(this, laneIndex);
            }

            if (visualController != null)
            {
                visualController.Initialize(this);
            }

            Debug.Log($"[{nameof(Enemy)}] Düşman başlatıldı: '{data?.EntityName}' [Lane: {laneIndex}]. Can: {data?.CurrentHealth}/{data?.MaxHealth}, Hasar: {data?.Damage}, Hız: {data?.MoveSpeed}");
        }

        /// <summary>
        /// Gerekli controller bileşenlerinin nesne üzerinde var olduğunu doğrular, eksikse otomatik bağlar.
        /// </summary>
        private float GetTierDefaultHealth(int tier)
        {
            switch (tier)
            {
                case 1:  return 60f;
                case 2:  return 95f;
                case 3:  return 150f;
                case 4:  return 230f;
                case 5:  return 360f;
                case 6:  return 310f;
                case 7:  return 600f;
                case 8:  return 900f;
                case 9:  return 1450f;
                case 10: return 2400f;
                default: return 60f + (tier - 1) * 75f;
            }
        }

        public void EnsureControllers()
        {
            if (healthController == null)
            {
                healthController = GetComponent<EnemyHealthController>() ?? gameObject.AddComponent<EnemyHealthController>();
            }

            if (movementController == null)
            {
                movementController = GetComponent<EnemyMovementController>() ?? gameObject.AddComponent<EnemyMovementController>();
            }

            if (combatController == null)
            {
                combatController = GetComponent<EnemyCombatController>() ?? gameObject.AddComponent<EnemyCombatController>();
            }

            if (visualController == null)
            {
                visualController = GetComponent<EnemyVisualController>() ?? gameObject.AddComponent<EnemyVisualController>();
            }
        }
    }
}
