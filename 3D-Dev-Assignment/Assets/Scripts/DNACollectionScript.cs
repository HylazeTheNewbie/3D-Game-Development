using UnityEngine;

public class DNACollectionScript : MonoBehaviour
{
    public static int dnaCount = 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticCount()
    {
        dnaCount = 0;
    }

    [Header("EXP & Lifetime")]
    public float expAmount = 20f;
    public float lifetime = 40f;
    public GameObject pickupEffect;

    [Header("Audio")]
    public AudioClip pickupSound;
    [Range(0f, 1f)]
    public float pickupVolume = 1f;

    private bool _collected;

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

    private void Start()
    {
        Destroy(gameObject, lifetime);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_collected) return;

        PlayerStateScript state = FindPlayerState(other);
        if (state == null) return;

        _collected = true;
        dnaCount++;

        state.AddExp(expAmount);

        if (pickupEffect != null)
        {
            Instantiate(pickupEffect, transform.position, Quaternion.identity);
        }

        if (pickupSound != null)
        {
            AudioSource.PlayClipAtPoint(pickupSound, transform.position, pickupVolume);
        }

        Destroy(gameObject);
    }

    private PlayerStateScript FindPlayerState(Collider other)
    {
        PlayerStateScript state = other.GetComponentInParent<PlayerStateScript>();
        if (state != null) return state;

        state = other.GetComponentInChildren<PlayerStateScript>();
        if (state != null) return state;

        if (other.CompareTag("Player") || other.transform.root.CompareTag("Player"))
        {
            return PlayerStateScript.Instance != null
                ? PlayerStateScript.Instance
                : FindFirstObjectByType<PlayerStateScript>();
        }

        return null;
    }
}