using UnityEngine;

public class AmmoPickupScript : MonoBehaviour
{
    [Header("Ammo Restore Settings")]
    [Range(0.05f, 1f)]
    public float restorePercent = 0.3f;

    [Header("Audio")]
    public AudioClip pickupSound;
    [Range(0f, 1f)] public float pickupVolume = 0.8f;

    private void Awake()
    {
        Collider col = GetComponentInChildren<Collider>();
        if (col != null)
        {
            col.isTrigger = true;
        }

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
        }
        rb.isKinematic = true;
        rb.useGravity = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        Transform playerRoot = null;

        ProceduralFPSWeaponScript weaponManager = other.GetComponentInParent<ProceduralFPSWeaponScript>();
        if (weaponManager != null)
        {
            // The manager may live on the held weapon rather than on the player root.
            // Resolve from the root so the pickup can find every weapon slot.
            playerRoot = weaponManager.transform.root;
        }
        else
        {
            CharacterController cc = other.GetComponentInParent<CharacterController>();
            if (cc != null)
            {
                playerRoot = cc.transform.root;
            }
            else if (other.CompareTag("Player") || other.transform.root.CompareTag("Player"))
            {
                playerRoot = other.transform.root;
            }
        }

        if (playerRoot == null) return;

        WeaponShootScript[] weapons = playerRoot.GetComponentsInChildren<WeaponShootScript>(true);
        if (weapons == null || weapons.Length == 0) return;

        bool anyWeaponRefilled = false;
        for (int i = 0; i < weapons.Length; i++)
        {
            if (weapons[i] != null && weapons[i].AddReserveAmmoPercent(restorePercent))
            {
                anyWeaponRefilled = true;
            }
        }

        if (!anyWeaponRefilled) return;

        if (pickupSound != null)
        {
            AudioSource.PlayClipAtPoint(pickupSound, transform.position, pickupVolume);
        }

        Destroy(gameObject);
    }
}
