namespace BloodyHell.Interface
{
    public enum EnemyCategory
    {
        Bacteria,       // Act 1 standard invader
        Virus,          // Swift viral swarmers
        MutantHybrid,   // Mutated rogue biological entity
        Boss            // Act 3 Boss (Mutated RBC / Viral Cancer hybrid)
    }

    /// <summary>
    /// Contract for hostile pathogen units.
    /// Inherits from ILivingEntity (Health, StatusEffects, Movement)
    /// and composes Targeting component and drop data.
    /// </summary>
    public interface IEnemy : ILivingEntity
    {
        EnemyCategory Category { get; }

        /// <summary>
        /// Pluggable perception/targeting component.
        /// </summary>
        ITargetingComponent Targeting { get; }

        int DnaDropAmount { get; }
    }

    /// <summary>
    /// Specialized contract for Boss entities (e.g. Act 3 Boss).
    /// Composes the BossPhaseComponent for multi-phase encounters.
    /// </summary>
    public interface IBossEnemy : IEnemy
    {
        /// <summary>
        /// Pluggable boss phase manager component.
        /// </summary>
        IBossPhaseComponent BossPhases { get; }
    }
}
