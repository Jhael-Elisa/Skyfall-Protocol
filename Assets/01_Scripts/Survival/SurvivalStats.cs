using System;
using UnityEngine;

namespace Skyfall.Survival
{
    /// <summary>
    /// Salud, hambre y sed del jugador. El hambre y la sed bajan con el tiempo; al llegar a cero
    /// empieza a perderse salud. No usa singletons para poder sincronizarse en cooperativo en el
    /// futuro.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SurvivalStats : MonoBehaviour
    {
        [Header("Salud")]
        [SerializeField, Min(1f)] private float maxHealth = 100f;
        [SerializeField, Min(0f)] private float health = 100f;

        [Header("Hambre")]
        [SerializeField, Min(1f)] private float maxHunger = 100f;
        [SerializeField, Min(0f)] private float hunger = 100f;
        [Tooltip("Puntos de hambre que se pierden por minuto.")]
        [SerializeField, Min(0f)] private float hungerDrainPerMinute = 3.2f;

        [Header("Sed")]
        [SerializeField, Min(1f)] private float maxThirst = 100f;
        [SerializeField, Min(0f)] private float thirst = 100f;
        [Tooltip("Puntos de sed que se pierden por minuto.")]
        [SerializeField, Min(0f)] private float thirstDrainPerMinute = 4.4f;

        [Header("Agotamiento")]
        [Tooltip("Salud por segundo que se pierde con el hambre o la sed a cero.")]
        [SerializeField, Min(0f)] private float exposureDamagePerSecond = 1.6f;

        public float MaxHealth => maxHealth;
        public void ConfigureHealth(float maximum) { maxHealth = Mathf.Max(1f, maximum); health = maxHealth; }
        public float Health => health;
        public float Shield { get; private set; }
        public float MaxShield => 50f;
        public float MaxHunger => maxHunger;
        public float Hunger => hunger;
        public float MaxThirst => maxThirst;
        public float Thirst => thirst;
        public bool IsDead { get; private set; }

        public float Health01 => maxHealth > 0f ? Mathf.Clamp01(health / maxHealth) : 0f;
        public float Hunger01 => maxHunger > 0f ? Mathf.Clamp01(hunger / maxHunger) : 0f;
        public float Thirst01 => maxThirst > 0f ? Mathf.Clamp01(thirst / maxThirst) : 0f;

        /// <summary>Se dispara una sola vez al llegar la salud a cero.</summary>
        public event Action Died;

        /// <summary>Se dispara en cada golpe recibido con la cantidad de daño entrante (antes de que el escudo lo absorba).</summary>
        public event Action<float> Damaged;

        private void Awake()
        {
            health = Mathf.Clamp(health <= 0f ? maxHealth : health, 0f, maxHealth);
            hunger = Mathf.Clamp(hunger <= 0f ? maxHunger : hunger, 0f, maxHunger);
            thirst = Mathf.Clamp(thirst <= 0f ? maxThirst : thirst, 0f, maxThirst);
        }

        private void Update()
        {
            if (IsDead) return;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            hunger = Mathf.Max(0f, hunger - hungerDrainPerMinute / 60f * dt);
            thirst = Mathf.Max(0f, thirst - thirstDrainPerMinute / 60f * dt);

            if (hunger <= 0f || thirst <= 0f)
                Damage(exposureDamagePerSecond * dt);
        }

        /// <summary>Aplica los efectos de un objeto consumible.</summary>
        public void ApplyConsumable(ItemDefinition item)
        {
            if (item == null) return;

            hunger = Mathf.Clamp(hunger + item.HungerRestore, 0f, maxHunger);
            thirst = Mathf.Clamp(thirst + item.ThirstRestore, 0f, maxThirst);
            Heal(item.HealthRestore);
        }

        public void AddShield(float amount)
        {
            if (IsDead || amount <= 0f) return;
            Shield = Mathf.Clamp(Shield + amount, 0f, MaxShield);
        }

        public void Damage(float amount)
        {
            if (IsDead || amount <= 0f) return;

            Damaged?.Invoke(amount);

            if (Shield > 0f)
            {
                float absorbed = Mathf.Min(Shield, amount);
                Shield -= absorbed;
                amount -= absorbed;
                if (amount <= 0f) return;
            }

            health = Mathf.Max(0f, health - amount);
            if (health > 0f) return;

            IsDead = true;
            Died?.Invoke();
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;
            health = Mathf.Min(maxHealth, health + amount);
        }

        /// <summary>Restaura valores concretos (carga de partida).</summary>
        public void Restore(float newHealth, float newHunger, float newThirst)
        {
            health = Mathf.Clamp(newHealth, 0f, maxHealth);
            hunger = Mathf.Clamp(newHunger, 0f, maxHunger);
            thirst = Mathf.Clamp(newThirst, 0f, maxThirst);
            IsDead = health <= 0f;

            if (IsDead)
            {
                health = maxHealth * 0.6f;
                hunger = Mathf.Max(hunger, 45f);
                thirst = Mathf.Max(thirst, 45f);
                IsDead = false;
            }
        }

        /// <summary>Vuelve a la vida tras caer, con parte de las reservas recuperadas.</summary>
        public void RecoverAfterDeath(float fraction = 0.6f)
        {
            health = Mathf.Clamp(maxHealth * fraction, 1f, maxHealth);
            hunger = Mathf.Max(hunger, maxHunger * 0.45f);
            thirst = Mathf.Max(thirst, maxThirst * 0.45f);
            IsDead = false;
        }

        public void ResetToFull()
        {
            health = maxHealth;
            hunger = maxHunger;
            thirst = maxThirst;
            IsDead = false;
        }

        /// <summary>Elimina el escudo acumulado (reinicio de partida).</summary>
        public void ClearShield() => Shield = 0f;
    }
}
