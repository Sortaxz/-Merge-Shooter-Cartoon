using System;
using UnityEngine;
using Game.Data;

namespace Game
{
    /// <summary>
    /// Kulenin can (CurrentHealth, MaxHealth), zırh (Armor) ve dayanıklılık kontrolünü yöneten bileşen.
    /// Hasar hesaplamalarını zırh indirgemesine göre gerçekleştirir ve can değişim/ölüm eventlerini tetikler.
    /// </summary>
    [DisallowMultipleComponent]
    public class TowerHealthController : MonoBehaviour
    {
        [Header("Referanslar")]
        [SerializeField] private Tower tower;

        #region Events
        /// <summary>
        /// Can değeri değiştiğinde tetiklenir: (float currentHealth, float maxHealth).
        /// </summary>
        public event Action<float, float> OnHealthChanged;

        /// <summary>
        /// Kule hasar aldığında tetiklenir: (float takenDamage, float remainingHealth).
        /// </summary>
        public event Action<float, float> OnDamageTaken;

        /// <summary>
        /// Kule iyileştirildiğinde tetiklenir: (float healedAmount, float currentHealth).
        /// </summary>
        public event Action<float, float> OnHealed;

        /// <summary>
        /// Kulenin canı tükendiğinde tetiklenir.
        /// </summary>
        public event Action OnDeath;
        #endregion

        #region Properties
        public Tower Tower => tower;
        public float CurrentHealth => tower != null && tower.Data != null ? tower.Data.CurrentHealth : 0f;
        public float MaxHealth => tower != null && tower.Data != null ? tower.Data.MaxHealth : 0f;
        public float Armor => tower != null && tower.Data != null ? tower.Data.Armor : 0f;
        public bool IsDead => CurrentHealth <= 0f;
        public float HealthNormalized => MaxHealth > 0f ? Mathf.Clamp01(CurrentHealth / MaxHealth) : 0f;
        #endregion

        private void Awake()
        {
            if (tower == null)
            {
                tower = GetComponent<Tower>();
            }
        }

        /// <summary>
        /// Kule oluşturulduğunda veya verisi yenilendiğinde can durumunu başlatır.
        /// </summary>
        public void Initialize(Tower parentTower)
        {
            tower = parentTower;
            if (tower != null && tower.Data != null)
            {
                // Can başlangıçta belirtilmemiş veya sıfırsa maksimuma eşitlenir
                if (tower.Data.CurrentHealth <= 0f && tower.Data.MaxHealth > 0f)
                {
                    tower.Data.CurrentHealth = tower.Data.MaxHealth;
                }

                NotifyHealthChanged();
            }
        }

        /// <summary>
        /// Kuleye dışarıdan gelen hasarı uygular.
        /// Zırh indirgemesi: Net Hasar = Max(1, rawDamage - armor).
        /// </summary>
        /// <param name="rawDamage">Düşmandan gelen ham hasar miktarı.</param>
        /// <returns>Uygulanan net hasar miktarı.</returns>
        public float TakeDamage(float rawDamage)
        {
            if (IsDead)
                return 0f;

            if (rawDamage <= 0f)
                return 0f;

            // Kural: Sadece aktif savaş slotunda (ActiveTowersBG / ActiveSlot) yer alan kuleler hasar alabilir.
            // MergeGrid veya yedek slotlardaki kuleler hasar almaz.
            if (tower != null && tower.CombatController != null)
            {
                if (!tower.CombatController.IsInActiveCombatSlot())
                {
                    return 0f;
                }
            }

            TowerData data = tower != null ? tower.Data : null;
            if (data == null)
                return 0f;

            // Zırh indirgemesi hesaplanır (en az 1 hasar geçer)
            float effectiveArmor = Mathf.Max(0f, data.Armor);
            float netDamage = Mathf.Max(1f, rawDamage - effectiveArmor);

            data.CurrentHealth = Mathf.Max(0f, data.CurrentHealth - netDamage);

            OnDamageTaken?.Invoke(netDamage, data.CurrentHealth);
            NotifyHealthChanged();

            Debug.Log($"[{nameof(TowerHealthController)}] {gameObject.name} {netDamage} net hasar aldı (Ham: {rawDamage}, Zırh: {effectiveArmor}). Kalan Can: {data.CurrentHealth}/{data.MaxHealth}");

            if (data.CurrentHealth <= 0f)
            {
                Die();
            }

            return netDamage;
        }

        /// <summary>
        /// Kuleyi belirtilen miktarda iyileştirir (Maksimum canı aşamaz).
        /// </summary>
        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f)
                return;

            TowerData data = tower != null ? tower.Data : null;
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

        /// <summary>
        /// Maksimum can değerini günceller ve isteğe bağlı olarak aradaki farkı mevcut cana ekler (Upgrade durumlarında).
        /// </summary>
        public void IncreaseMaxHealth(float bonusMaxHealth, bool healDifference = true)
        {
            if (bonusMaxHealth <= 0f)
                return;

            TowerData data = tower != null ? tower.Data : null;
            if (data == null)
                return;

            data.MaxHealth += bonusMaxHealth;
            if (healDifference)
            {
                data.CurrentHealth += bonusMaxHealth;
            }

            NotifyHealthChanged();
        }

        /// <summary>
        /// Zırh değerini günceller (Upgrade durumlarında).
        /// </summary>
        public void IncreaseArmor(float bonusArmor)
        {
            if (bonusArmor <= 0f)
                return;

            TowerData data = tower != null ? tower.Data : null;
            if (data == null)
                return;

            data.Armor += bonusArmor;
        }

        private void Die()
        {
            Debug.Log($"[{nameof(TowerHealthController)}] {gameObject.name} yok oldu!");
            OnDeath?.Invoke();
        }

        private void NotifyHealthChanged()
        {
            if (tower != null && tower.Data != null)
            {
                OnHealthChanged?.Invoke(tower.Data.CurrentHealth, tower.Data.MaxHealth);
            }
        }
    }
}

