namespace BloodyHell.Interface
{
    /// <summary>
    /// Contract for living cellular units.
    /// Inherits from IEntity and composes modular components (Health, Status Effects, Movement).
    /// </summary>
    public interface ILivingEntity : IEntity
    {
        /// <summary>
        /// Pluggable health component managing damage and restoration.
        /// </summary>
        IHealthComponent Health { get; }

        /// <summary>
        /// Pluggable status effect component managing temporary buffs/debuffs (e.g. fatigue).
        /// </summary>
        IStatusEffectComponent StatusEffects { get; }

        /// <summary>
        /// Pluggable locomotion component handling physical movement.
        /// </summary>
        IMovementComponent Movement { get; }
    }
}
