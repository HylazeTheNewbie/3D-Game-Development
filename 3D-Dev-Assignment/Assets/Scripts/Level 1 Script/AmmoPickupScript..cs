using UnityEngine;

public class AmmoPickupScript : MonoBehaviour
{
    [Header("Ammo Restore Settings")]
    [Range(0.05f, 1f)]
    public float restorePercent = 0.3f;
    public bool triggerOnEnter = true;
    public bool destroyOnPickup = true;

    [Header("Audio")]
    public AudioClip pickupSound;
    [Range(0f, 1f)] public float pickupVolume = 0.8f;

    private void Awake()
    {
        if (triggerOnEnter)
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
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!triggerOnEnter) return;

        Transform playerRoot = FindPlayerRoot(other);
        if (playerRoot != null)
        {
            RefillWeaponsOnPlayer(playerRoot);
        }
    }

    // 可选：如果用 Interactable 按 [F] 补弹，可直接在事件里绑定此方法
    public void RefillNearestPlayer()
    {
        PlayerStateScript playerState = FindAnyObjectByType<PlayerStateScript>();
        if (playerState != null)
        {
            RefillWeaponsOnPlayer(playerState.transform.root);
        }
    }

    private Transform FindPlayerRoot(Collider other)
    {
        PlayerStateScript playerState = other.GetComponentInParent<PlayerStateScript>();
        if (playerState != null) return playerState.transform.root;

        ProceduralFPSWeaponScript weaponManager = other.GetComponentInParent<ProceduralFPSWeaponScript>();
        if (weaponManager != null) return weaponManager.transform.root;

        CharacterController cc = other.GetComponentInParent<CharacterController>();
        if (cc != null) return cc.transform.root;

        if (other.CompareTag("Player") || other.transform.root.CompareTag("Player"))
        {
            return other.transform.root;
        }

        return null;
    }

    private void RefillWeaponsOnPlayer(Transform playerRoot)
    {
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

        if (destroyOnPickup)
        {
            Destroy(gameObject);
        }
    }
}