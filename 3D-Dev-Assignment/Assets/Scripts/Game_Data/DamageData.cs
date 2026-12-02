using System;
using UnityEngine;

namespace BloodyHell.Interface
{
    /// <summary>
    /// Classification of damage types fitting the biological FPS theme.
    /// </summary>
    public enum DamageType
    {
        Kinetic,       // Physical strikes, blunt cellular impact
        Chemical,      // Acidic digestive enzymes
        Enzymatic,     // Lysozyme / perforin immune destruction
        Viral,         // Viral infection / corruption
        Toxic,         // Bacterial toxins
        Necrotic,      // Cell death / apoptosis induction
        Pure           // Direct true damage bypassing resistances
    }

    /// <summary>
    /// Data structure carrying all context when damage is inflicted in combat.
    /// </summary>
    [System.Serializable]
    public struct DamageInfo
    {
        public float Amount;
        public DamageType Type;
        public Vector3 HitPoint;
        public Vector3 HitNormal;
        public GameObject Instigator;      // The GameObject that caused the damage (e.g. projectile or attacker)
        public IDamageSource Source;        // The entity or weapon source responsible
        public bool IsCritical;            // Nucleus strike / weak-point hit

        public DamageInfo(
            float amount,
            DamageType type = DamageType.Kinetic,
            Vector3 hitPoint = default,
            Vector3 hitNormal = default,
            GameObject instigator = null,
            IDamageSource source = null,
            bool isCritical = false)
        {
            Amount = amount;
            Type = type;
            HitPoint = hitPoint;
            HitNormal = hitNormal;
            Instigator = instigator;
            Source = source;
            IsCritical = isCritical;
        }
    }
}
