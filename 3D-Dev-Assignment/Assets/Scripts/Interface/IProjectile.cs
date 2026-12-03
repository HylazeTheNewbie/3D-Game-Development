using UnityEngine;

namespace BloodyHell.Interface
{
    /// <summary>
    /// Contract for biological projectiles (e.g. antibody darts, enzyme globs, viral spikes).
    /// </summary>
    public interface IProjectile
    {
        GameObject GameObject { get; }
        DamageInfo DamagePayload { get; }
        float Speed { get; }

        void Launch(Vector3 direction, float speed, DamageInfo damageInfo, GameObject owner = null);
    }
}
