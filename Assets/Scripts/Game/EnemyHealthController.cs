using System;
using UnityEngine;
using Game.Data;

namespace Game
{
    /// <summary>
    /// Düşmanın can (CurrentHealth, MaxHealth), zırh (Armor), bloklama (BlockChance)
    /// ve dayanıklılık kontrolünü yöneten bileşen.
    /// Kulelerden gelen mermi hasarını zırh ve savuşturma oranına göre hesaplar.
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemyHealthController : MonoBehaviour
    {
        [Header("Referanslar")]
        [SerializeField] private Enemy enemy;

        #region Events
        /// <summary>
        /// Can değeri değiştiğinde tetiklenir: (float currentHealth, float maxHealth).
        /// </summary>
        public event Action<float, float> OnHealthChanged;

        /// <summary>
        /// Düşman hasar aldığında tetiklenir: (float netDamage, float remainingHealth).
        /// </summary>
        public event Action<float, float> OnDamageTaken;

        /// <summary>
        /// Düşman saldırıyı blokladığında/savuşturduğunda tetiklenir.
        /// </summary>
        public event Action OnDamageBlocked;

        /// <summary>
        /// Düşman iyileştirildiğinde tetiklenir: (float healedAmount, float currentHealth).
        /// </summary>
        public event Action<float, float> OnHealed;

        /// <summary>
        /// Düşmanın canı tükendiğinde tetiklenir.
        /// </summary>
        public event Action OnDeath;
        #endregion

        #region Properties
        public Enemy Enemy => enemy;
        public float CurrentHealth => enemy != null && enemy.Data != null ? enemy.Data.CurrentHealth : 0f;
        public float MaxHealth => enemy != null && enemy.Data != null ? enemy.Data.MaxHealth : 0f;
        public float Armor => enemy != null && enemy.Data != null ? enemy.Data.Armor : 0f;
        public float BlockChance => enemy != null && enemy.Data != null ? enemy.Data.BlockChance : 0f;
        public bool IsDead => CurrentHealth <= 0f;
        public float HealthNormalized => MaxHealth > 0f ? Mathf.Clamp01(CurrentHealth / MaxHealth) : 0f;
        #endregion

        private void Awake()
        {
            if (enemy == null)
            {
                enemy = GetComponent<Enemy>();
            }
        }

        /// <summary>
        /// Düşman oluşturulduğunda veya verisi yenilendiğinde can durumunu başlatır.
        /// </summary>
        public void Initialize(Enemy parentEnemy)
        {
            enemy = parentEnemy;
            if (enemy != null && enemy.Data != null)
            {
                if (enemy.Data.MaxHealth <= 0f)
                {
                    enemy.Data.MaxHealth = 100f;
                }
                if (enemy.Data.CurrentHealth <= 0f && enemy.Data.MaxHealth > 0f)
                {
                    enemy.Data.CurrentHealth = enemy.Data.MaxHealth;
                }

                NotifyHealthChanged();
            }
        }

        /// <summary>
        /// Düşmana dışarıdan gelen hasarı uygular.
        /// Formül:
        /// 1. Bloklama kontrolü: Random(0, 100) < BlockChance ise hasar savuşturulur (%0 hasar).
        /// 2. Zırh indirgemesi: Net Hasar = Max(1, rawDamage - armor).
        /// </summary>
        /// <param name="rawDamage">Kuleden gelen ham mermi hasarı.</param>
        /// <returns>Uygulanan net hasar miktarı (Bloklandıysa 0).</returns>
        public float TakeDamage(float rawDamage)
        {
            if (IsDead || rawDamage <= 0f)
                return 0f;

            EnemyData data = enemy != null ? enemy.Data : null;
            if (data == null)
                return 0f;

            // 1. Bloklama / Kaçınma kontrolü
            if (data.BlockChance > 0f)
            {
                float roll = UnityEngine.Random.Range(0f, 100f);
                if (roll < data.BlockChance)
                {
                    Debug.Log($"[{nameof(EnemyHealthController)}] {gameObject.name} saldırıyı BLOKLADI! (%{data.BlockChance} şans)");
                    OnDamageBlocked?.Invoke();
                    return 0f;
                }
            }

            // 2. Zırh indirgemesi hesaplanır (en az 1 hasar geçer)
            float effectiveArmor = Mathf.Max(0f, data.Armor);
            float netDamage = Mathf.Max(1f, rawDamage - effectiveArmor);

            data.CurrentHealth = Mathf.Max(0f, data.CurrentHealth - netDamage);

            OnDamageTaken?.Invoke(netDamage, data.CurrentHealth);
            NotifyHealthChanged();

            Debug.Log($"[{nameof(EnemyHealthController)}] {gameObject.name} {netDamage} hasar aldı (Ham: {rawDamage}, Zırh: {effectiveArmor}). Kalan Can: {data.CurrentHealth}/{data.MaxHealth}");

            if (data.CurrentHealth <= 0f)
            {
                Die();
            }

            return netDamage;
        }

        /// <summary>
        /// Düşmanı belirtilen miktarda iyileştirir (Maksimum canı aşamaz).
        /// </summary>
        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f)
                return;

            EnemyData data = enemy != null ? enemy.Data : null;
            if (data == null)
                return;

            float previousHealth = data.CurrentHealth;
            data.CurrentHealth = Mathf.Min(data.MaxHealth, data.CurrentHealth + amount);
            float actualHeal = data.CurrentHealth - previousHealth;

            if (actualHeal > 0f)
            {
                OnHealed?.Invoke(actualHeal, data.CurrentHealth);
                NotifyHealthChanged();
            }
        }

        private void Die()
        {
            Debug.Log($"[{nameof(EnemyHealthController)}] {gameObject.name} etkisiz hale getirildi!");
            OnDeath?.Invoke();
        }

        public void NotifyHealthChanged()
        {
            if (enemy != null && enemy.Data != null)
            {
                OnHealthChanged?.Invoke(enemy.Data.CurrentHealth, enemy.Data.MaxHealth);
            }
        }
    }
}

