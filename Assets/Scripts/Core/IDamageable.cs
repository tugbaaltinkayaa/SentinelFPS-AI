using UnityEngine;

namespace Sentinel.Core
{
    /// <summary>Anything that can be hurt by a bullet (player, enemies).</summary>
    public interface IDamageable
    {
        bool IsDead { get; }
        void TakeDamage(float amount, GameObject source);
    }
}
