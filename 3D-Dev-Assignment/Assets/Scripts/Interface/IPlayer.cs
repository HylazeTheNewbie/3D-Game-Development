namespace BloodyHell.Interface
{
    /// <summary>
    /// Contract for the WBC Player protagonist.
    /// Inherits from ILivingEntity (Health, StatusEffects, Movement)
    /// and composes Combat, ATP energy, and Interaction components.
    /// </summary>
    public interface IPlayer : ILivingEntity
    {
        /// <summary>
        /// Pluggable combat component managing aiming, firing, and equipped firearms.
        /// </summary>
        ICombatComponent Combat { get; }

        /// <summary>
        /// Pluggable ATP component managing cellular energy and fire rate overdrive.
        /// </summary>
        IATPComponent ATP { get; }

        /// <summary>
        /// Pluggable interaction component managing environment interactions.
        /// </summary>
        IInteractionComponent Interaction { get; }
    }
}
