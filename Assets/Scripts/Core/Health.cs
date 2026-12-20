using UnityEngine;

namespace Sentinel.Core
{
    /// <summary>Simple health component shared by the player and the enemies.</summary>
    public class Health : MonoBehaviour, IDamageable
    {
        [SerializeField] private float maxHealth = 100f;

        public float Max => maxHealth;
        public float Current { get; private set; }
        public float Normalized => maxHealth <= 0f ? 0f : Current / maxHealth;
        public bool IsDead { get; private set; }

        /// <summary>Raised with (damage amount, damage source).</summary>
        public event System.Action<float, GameObject> Damaged;

        /// <summary>Raised once, with the object that dealt the killing blow.</summary>
        public event System.Action<GameObject> Died;

        private void Awake()
        {
            Current = maxHealth;
        }

        public void TakeDamage(float amount, GameObject source)
        {
            if (IsDead || amount <= 0f) return;

            Current = Mathf.Max(0f, Current - amount);
            Damaged?.Invoke(amount, source);

            if (Current <= 0f)
            {
                IsDead = true;
                Died?.Invoke(source);
            }
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;
            Current = Mathf.Min(maxHealth, Current + amount);
        }
    }
}
