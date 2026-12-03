using UnityEngine;

namespace BloodyHell.Interface
{
    /// <summary>
    /// Faction allegiance in the vascular battlefield.
    /// </summary>
    public enum FactionType
    {
        ImmuneSystem,  // White Blood Cells, antibodies, player
        Pathogen,      // Viruses, bacteria, infected rogue cells
        Civilian,      // Red Blood Cells, platelets
        Neutral        // Environmental or unaligned props/hazards
    }

    /// <summary>
    /// Base contract for any identifiable cellular unit or entity in the world.
    /// </summary>
    public interface IEntity
    {
        string EntityName { get; }
        Transform Transform { get; }
        GameObject GameObject { get; }
        FactionType Faction { get; }
        bool IsActive { get; }
    }
}
