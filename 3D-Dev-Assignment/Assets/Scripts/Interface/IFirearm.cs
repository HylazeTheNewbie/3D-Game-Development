using System;
using UnityEngine;

namespace BloodyHell.Interface
{
    public enum WeaponType
    {
        Hitscan,         // Instant raycast (e.g. concentrated bio-laser)
        Projectile,      // Physical biological projectile (antibody dart, enzyme orb)
        EnzymaticSpray,  // Continuous cone / area spray
        BurstLauncher    // Explosive biological cluster
    }

    public enum FireMode
    {
        SemiAuto,
        Burst,
        FullAuto
    }

    /// <summary>
    /// Pluggable Ammo Component interface.
    /// Manages magazine capacity, reserve stock, and consumption independently.
    /// </summary>
    public interface IAmmoComponent
    {
        int CurrentAmmo { get; }
        int MagazineCapacity { get; }
        int ReserveAmmo { get; }
        bool HasAmmo => CurrentAmmo > 0 || ReserveAmmo > 0;
        bool IsMagazineEmpty => CurrentAmmo <= 0;

        event Action<int, int> OnAmmoChanged; // (currentAmmo, reserveAmmo)

        bool TryConsume(int amount = 1);
        void AddReserve(int amount);
        void RefillMagazine();
    }

    /// <summary>
    /// Contract for biological firearms and weapon systems.
    /// Composes the pluggable IAmmoComponent.
    /// </summary>
    public interface IFirearm : IDamageSource
    {
        string WeaponName { get; }
        WeaponType Type { get; }
        FireMode Mode { get; }

        /// <summary>
        /// Pluggable ammo component.
        /// </summary>
        IAmmoComponent Ammo { get; }

        // --- States & Parameters ---
        bool CanFire { get; }
        bool IsFiring { get; }
        bool IsReloading { get; }
        float FireRate { get; }      // Rounds per second
        float Range { get; }
        float BaseDamage { get; }

        // --- Events ---
        event Action OnFired;
        event Action OnReloadStarted;
        event Action OnReloadFinished;

        // --- Actions ---
        void StartFiring();
        void StopFiring();
        void AltFire();
        bool Reload();
    }

    /// <summary>
    /// Pluggable Weapon Inventory Component interface.
    /// Manages weapon slots, active weapon selection, and switching.
    /// </summary>
    public interface IWeaponInventory
    {
        IFirearm CurrentWeapon { get; }
        int WeaponCount { get; }

        event Action<IFirearm> OnWeaponEquipped;

        bool EquipWeapon(int slotIndex);
        void NextWeapon();
        void PreviousWeapon();
        bool AddWeapon(IFirearm weapon);
        bool RemoveWeapon(IFirearm weapon);
    }
}
