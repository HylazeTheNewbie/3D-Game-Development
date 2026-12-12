using UnityEngine;
using UnityEngine.Audio;

public class MedipackScript : MonoBehaviour
{
    [Header("Heal Settings")]
    [Range(0.05f, 1f)]
    public float healPercent = 0.35f;

    [Header("Audio (2D)")]
    public AudioMixerGroup sfxGroup;
    public AudioClip pickupSound;
    [Range(0f, 1f)] public float pickupVolume = 0.8f;

    private bool _pickedUp;

    private void Awake()
    {
        Collider[] colliders = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
        {
            colliders[i].isTrigger = true;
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
        if (_pickedUp) return;

        PlayerStateScript playerState = FindPlayerState(other);
        if (playerState == null) return;

        if (playerState.currentHealth >= playerState.maxHealth) return;

        float healValue = playerState.maxHealth * healPercent;
        if (healValue <= 0f) return;

        _pickedUp = true;
        playerState.Heal(healValue);

        PlayPickupSound2D();
        Destroy(gameObject);
    }

    private PlayerStateScript FindPlayerState(Collider other)
    {
        PlayerStateScript state = other.GetComponentInParent<PlayerStateScript>();
        if (state != null) return state;

        if (other.CompareTag("Player") || other.transform.root.CompareTag("Player"))
        {
            return other.transform.root.GetComponentInChildren<PlayerStateScript>(true);
        }

        return null;
    }

    private void PlayPickupSound2D()
    {
        if (pickupSound == null) return;

        GameObject tempAudio = new GameObject("MedipackPickupSFX");
        AudioSource source = tempAudio.AddComponent<AudioSource>();
        source.clip = pickupSound;
        source.volume = pickupVolume;
        source.spatialBlend = 0f;
        source.outputAudioMixerGroup = sfxGroup;
        source.Play();

        Destroy(tempAudio, pickupSound.length + 0.1f);
    }
}