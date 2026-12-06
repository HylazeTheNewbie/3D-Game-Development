using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class GrenadeThrowScript : MonoBehaviour
{
    public AudioClip throwSound;
    public GameObject grenadeObject;
    public float throwForce;

    // Call this from your skill activation logic.
    public void ThrowGrenade()
    {
        if (grenadeObject == null)
        {
            Debug.LogWarning("Grenade prefab is not assigned!");
            return;
        }

        AudioSource audio = GetComponent<AudioSource>();
        audio.clip = throwSound;
        audio.Play();

        GameObject temp = Instantiate(
            grenadeObject,
            transform.position,
            transform.rotation
        );

        temp.name = "Grenade";

        Rigidbody rb = temp.GetComponent<Rigidbody>();
        if (rb == null)
        {
            Debug.Log("Component Rigidbody Missing!");
            rb = temp.AddComponent<Rigidbody>();
        }

        Collider playerCollider = transform.root.GetComponent<Collider>();
        Collider grenadeCollider = temp.GetComponent<Collider>();

        if (playerCollider != null && grenadeCollider != null)
        {
            Physics.IgnoreCollision(playerCollider, grenadeCollider, true);
        }

        rb.linearVelocity = transform.TransformDirection(
            new Vector3(0f, 0f, throwForce)
        );
    }
}
