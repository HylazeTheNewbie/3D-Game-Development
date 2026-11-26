using UnityEngine;

namespace BloodyHell.Interface
{
    /// <summary>
    /// Pluggable Movement Component interface.
    /// Decouples physical locomotion, inputs, and character motor logic.
    /// </summary>
    public interface IMovementComponent
    {
        Vector3 Velocity { get; }
        float CurrentSpeed { get; }
        float BaseSpeed { get; }
        bool IsGrounded { get; }
        bool IsMoving { get; }
        bool IsSprinting { get; }

        void Move(Vector2 inputDirection);
        void SetSprinting(bool sprinting);
        void Jump();
        void ApplyKnockback(Vector3 force);
        void SetSpeedMultiplier(float multiplier);
        void ResetSpeedMultiplier();
    }
}
