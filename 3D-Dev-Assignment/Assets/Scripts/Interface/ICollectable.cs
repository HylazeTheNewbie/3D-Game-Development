using System;
using UnityEngine;

namespace BloodyHell.Interface
{
    public enum CollectableType
    {
        DnaResource,   // Genetic material for skill upgrades
        AtpOrb,        // Cellular energy boosting fire rate
        HealthVial,    // Biological repair substance
        AmmoAntigen    // Bio-weapon ammunition synthesis
    }

    /// <summary>
    /// Contract for drops in the world (such as DNA helixes, ATP Orbs).
    /// </summary>
    public interface ICollectable
    {
        CollectableType Type { get; }
        int Value { get; }
        GameObject GameObject { get; }

        event Action<IEntity> OnCollected;

        bool CanCollect(IEntity collector);
        void Collect(IEntity collector);
    }
}
