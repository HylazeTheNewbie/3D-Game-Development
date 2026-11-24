using System;
using UnityEngine;

namespace BloodyHell.Interface
{
    /// <summary>
    /// Pluggable Targeting / Perception Component interface for AI units.
    /// </summary>
    public interface ITargetingComponent
    {
        Transform CurrentTarget { get; }
        bool HasTarget => CurrentTarget != null;
        float DetectionRadius { get; }
        bool IsAlerted { get; }

        event Action<Transform> OnTargetAcquired;
        event Action OnTargetLost;
        event Action<Vector3> OnAlerted;

        void SetTarget(Transform target);
        void ClearTarget();
        void Alert(Vector3 stimulusOrigin);
    }
}
