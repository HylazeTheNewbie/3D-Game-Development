using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using TMPro;

[DisallowMultipleComponent]
[DefaultExecutionOrder(10001)]
public sealed class PlayerShotDamageBridge : MonoBehaviour
{
    [Header("Targets")]
    [SerializeField] private HealthComponent bossHealth;
    [SerializeField] private HealthComponent spawnerHealth;
    [SerializeField] private Collider bossHeadCollider;

    [Header("Damage")]
    [SerializeField, Min(0f)] private float bodyDamage = 35f;
    [SerializeField, Min(0f)] private float bossHeadshotDamage = 105f;

    private static readonly FieldInfo CurrentAmmoField = typeof(WeaponShootScript).GetField("_currentAmmo", BindingFlags.Instance | BindingFlags.NonPublic);

    private WeaponShootScript[] weapons;
    private readonly Dictionary<WeaponShootScript, int> lastMagazineCounts = new Dictionary<WeaponShootScript, int>();

    private void Awake()
    {
        weapons = GetComponentsInChildren<WeaponShootScript>(true);
        foreach (WeaponShootScript weapon in weapons)
            if (weapon) lastMagazineCounts[weapon] = weapon.magazineSize;

        if (!bossHealth && GameObject.Find("BossMutant"))
            bossHealth = GameObject.Find("BossMutant").GetComponent<HealthComponent>();
        if (!spawnerHealth && GameObject.Find("CellularSpawner"))
            spawnerHealth = GameObject.Find("CellularSpawner").GetComponent<HealthComponent>();
        if (!bossHeadCollider && bossHealth)
            bossHeadCollider = bossHealth.GetComponent<SphereCollider>();
    }

    private void LateUpdate()
    {
        WeaponShootScript weapon = FindActiveWeapon();
        if (!TryReadMagazine(weapon, out int magazineCount))
            return;

        if (!lastMagazineCounts.TryGetValue(weapon, out int previousCount))
            previousCount = weapon.magazineSize;
        int shotsFired = previousCount - magazineCount;
        lastMagazineCounts[weapon] = magazineCount;

        for (int i = 0; i < shotsFired; i++)
            TryDamageFromShot(weapon);
    }

    private WeaponShootScript FindActiveWeapon()
    {
        if (weapons == null) return null;

        foreach (WeaponShootScript weapon in weapons)
            if (weapon && weapon.isActiveAndEnabled && weapon.gameObject.activeInHierarchy)
                return weapon;

        return null;
    }

    private static bool TryReadMagazine(WeaponShootScript weapon, out int count)
    {
        count = 0;
        if (!weapon) return false;

        // Read the weapon's actual magazine state first; the HUD can be missing, shared, or temporarily show Reloading.
        if (CurrentAmmoField != null)
        {
            count = (int)CurrentAmmoField.GetValue(weapon);
            return true;
        }

        if (!weapon.ammoText) return false;

        string display = weapon.ammoText.text;
        int i = 0;
        while (i < display.Length && char.IsWhiteSpace(display[i])) i++;

        int digits = 0;
        while (i < display.Length && display[i] >= '0' && display[i] <= '9')
        {
            int digit = display[i++] - '0';
            if (count > (int.MaxValue - digit) / 10) return false;
            count = count * 10 + digit;
            digits++;
        }

        return digits > 0;
    }

    private void TryDamageFromShot(WeaponShootScript weapon)
    {
        if (!weapon.playerCamera || weapon.maxRange <= 0f) return;

        Ray ray = new Ray(weapon.playerCamera.transform.position, weapon.playerCamera.transform.forward);
        RaycastHit[] hits = Physics.RaycastAll(
            ray, weapon.maxRange, weapon.hitLayers, QueryTriggerInteraction.Collide);
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (hit.transform.root == transform.root) continue;
            if (hit.collider.GetComponentInParent<EnemyScript>()) return;

            HealthComponent target = hit.collider.GetComponentInParent<HealthComponent>();
            if (hit.collider.isTrigger && !target) continue;

            if (target && (target == bossHealth || target == spawnerHealth))
            {
                float damage = CheatModeScript.IsActive
                    ? CheatModeScript.CheatDamage
                    : target == bossHealth && hit.collider == bossHeadCollider
                        ? bossHeadshotDamage
                        : bodyDamage;
                target.TakeDamage(damage);
            }

            return;
        }
    }
}
