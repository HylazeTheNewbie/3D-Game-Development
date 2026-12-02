using System;

namespace BloodyHell.Interface
{
    /// <summary>
    /// Pluggable ATP (Adenosine Triphosphate) Component interface.
    /// Manages cellular energy, burst mode, and fire rate boosting.
    /// </summary>
    public interface IATPComponent
    {
        int CurrentATP { get; }
        int MaxATP { get; }
        bool IsBoostActive { get; }
        float BoostMultiplier { get; }
        float RemainingBoostTime { get; }

        event Action<int, int> OnATPChanged; // (currentATP, maxATP)
        event Action<bool> OnBoostStateChanged;

        void AddATP(int amount);
        bool TryConsumeATP(int amount);
        void ActivateBoost(float duration, float multiplier = 1.5f);
        void ResetBoost();
    }
}
