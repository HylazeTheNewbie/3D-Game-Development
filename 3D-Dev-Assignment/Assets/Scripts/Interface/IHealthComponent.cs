using System;

namespace BloodyHell.Interface
{
    /// <summary>
    /// Pluggable Health Component interface.
    /// Can be attached to any GameObject (Player, Enemy, Civilian, Destructible Membrane)
    /// to manage health, damage resistance, and life state independently.
    /// </summary>
    public interface IHealthComponent : IDamageable, IHealable
    {
        bool IsInvulnerable { get; set; }

        event Action<float, float> OnHealthChanged; // (currentHealth, maxHealth)

        void SetMaxHealth(float newMaxHealth, bool healToNewMax = false);
        void Kill(DamageInfo damageInfo = default);
    }
}
