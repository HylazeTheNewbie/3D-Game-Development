namespace BloodyHell.Interface
{
    public enum CivilianRole
    {
        RedBloodCell,   // Transporter unit
        Platelet        // Scab & fibrin repair engineer
    }

    /// <summary>
    /// Contract for vulnerable friendly cellular units needing escort or defense.
    /// Inherits from ILivingEntity (Health, StatusEffects, Movement)
    /// and composes an Infection component for the faint purple mark narrative.
    /// </summary>
    public interface ICivilian : ILivingEntity
    {
        CivilianRole Role { get; }

        /// <summary>
        /// Pluggable infection component tracking viral corruption / purple mark.
        /// </summary>
        IInfectionComponent Infection { get; }
    }
}
