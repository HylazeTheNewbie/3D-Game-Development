using System;
using UnityEngine;

namespace BloodyHell.Interface
{
    /// <summary>
    /// Represents any entity, component, or weapon that can inflict damage.
    /// </summary>
    public interface IDamageSource
    {
        GameObject SourceObject { get; }
        string SourceName { get; }
    }

    /// <summary>
    /// Contract for any target that can receive damage.
    /// </summary>
    public interface IDamageable
    {
        float CurrentHealth { get; }
        float MaxHealth { get; }
        float HealthPercentage => MaxHealth > 0 ? CurrentHealth / MaxHealth : 0f;
        bool IsAlive { get; }

        event Action<DamageInfo> OnDamaged;
        event Action<DamageInfo> OnKilled;

        void TakeDamage(DamageInfo damageInfo);
        void TakeDamage(float amount);
    }

    /// <summary>
    /// Contract for any target that can be biologically healed or repaired.
    /// </summary>
    public interface IHealable
    {
        event Action<float> OnHealed;

        void Heal(float amount);
        void RestoreFullHealth();
    }
}
