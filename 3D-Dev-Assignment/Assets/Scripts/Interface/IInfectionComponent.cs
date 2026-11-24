using System;

namespace BloodyHell.Interface
{
    /// <summary>
    /// Pluggable Infection Component interface.
    /// Supports the narrative arc (RBC harboring the faint purple mark before mutating).
    /// </summary>
    public interface IInfectionComponent
    {
        bool HasPurpleMark { get; }
        bool IsInfected { get; }
        float InfectionProgress { get; } // 0f to 1f

        event Action OnInfectionRevealed;
        event Action<float> OnInfectionProgressChanged;

        void SetPurpleMark(bool active);
        void AdvanceInfection(float delta);
        void RevealInfection();
    }
}
