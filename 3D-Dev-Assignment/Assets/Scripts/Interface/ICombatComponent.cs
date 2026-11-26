using System;

namespace BloodyHell.Interface
{
    /// <summary>
    /// Pluggable Combat Component interface.
    /// Manages aiming, attack execution, and interaction with weapons.
    /// </summary>
    public interface ICombatComponent
    {
        IFirearm CurrentWeapon { get; }
        IWeaponInventory Inventory { get; }
        bool IsAiming { get; }
        bool IsAttacking { get; }

        event Action<bool> OnAimStateChanged;

        void PrimaryAttack();
        void StopPrimaryAttack();
        void SecondaryAttack();
        void Reload();
        void SetAiming(bool aiming);
    }
}
