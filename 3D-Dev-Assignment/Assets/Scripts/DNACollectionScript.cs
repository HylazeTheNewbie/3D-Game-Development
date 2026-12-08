using UnityEngine;

public class DNACollectionScript : MonoBehaviour
{
    public static int dnaCount = 0;

    public float expAmount = 20f;      // EXP given to the player
    public float lifetime = 40f;       // disappears if nobody picks it up
    public GameObject pickupEffect;    // optional particle

    [Header("Audio")]
    public AudioClip pickupSound;      // DNA collect sound effect
    [Range(0f, 1f)]
    public float pickupVolume = 1f;

    void Start()
    {
        Destroy(gameObject, lifetime);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        dnaCount++;
        Debug.Log("DNA collected: " + dnaCount);

        // Give EXP to the yellow bar
        PlayerStateScript state = other.GetComponentInChildren<PlayerStateScript>();
        if (state == null) state = other.GetComponentInParent<PlayerStateScript>();
        if (state != null) state.AddExp(expAmount);

        if (pickupEffect != null)
            Instantiate(pickupEffect, transform.position, Quaternion.identity);

        // Play the collect sound in world space so it doesn't cut off when destroyed
        if (pickupSound != null)
            AudioSource.PlayClipAtPoint(pickupSound, transform.position, pickupVolume);

        Destroy(gameObject);
    }
}