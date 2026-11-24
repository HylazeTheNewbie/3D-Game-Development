using System;
using System.Collections.Generic;

namespace BloodyHell.Interface
{
    public enum StatusEffectType
    {
        CellularFatigue,  // Low HP debuff reducing movement and attack rate
        AtpOverdrive,     // Speed & fire rate boost from collected ATP
        AcidBurn,         // Enzymatic damage over time
        ViralContagion,   // Pathogen infection spread / corruption
        Slowed            // Sluggish movement in viscous plasma
    }

    [System.Serializable]
    public struct StatusEffect
    {
        public StatusEffectType Type;
        public float Duration;
        public float Intensity;

        public StatusEffect(StatusEffectType type, float duration, float intensity = 1f)
        {
            Type = type;
            Duration = duration;
            Intensity = intensity;
        }
    }

    /// <summary>
    /// Pluggable Status Effect Component interface.
    /// Handles active buffs, debuffs, durations, and tick effects.
    /// </summary>
    public interface IStatusEffectComponent
    {
        IReadOnlyList<StatusEffect> ActiveEffects { get; }

        event Action<StatusEffect> OnEffectApplied;
        event Action<StatusEffectType> OnEffectRemoved;
        event Action<StatusEffectType> OnEffectExpired;

        void ApplyEffect(StatusEffect effect);
        void RemoveEffect(StatusEffectType type);
        void ClearAllEffects();
        bool HasEffect(StatusEffectType type);
        bool TryGetEffect(StatusEffectType type, out StatusEffect effect);
    }
}
