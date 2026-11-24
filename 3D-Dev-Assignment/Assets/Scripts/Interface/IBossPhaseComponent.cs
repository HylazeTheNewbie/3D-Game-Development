using System;

namespace BloodyHell.Interface
{
    /// <summary>
    /// Pluggable Boss Phase Component interface.
    /// Controls multi-phase boss transitions, health thresholds, and phase behaviors.
    /// </summary>
    public interface IBossPhaseComponent
    {
        string BossTitle { get; }
        int CurrentPhase { get; }
        int TotalPhases { get; }
        bool IsTransitioning { get; }

        event Action<int> OnPhaseChanged;
        event Action OnTransitionStarted;
        event Action OnTransitionCompleted;

        void AdvancePhase();
        void SetPhase(int phaseIndex);
    }
}
