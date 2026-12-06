
using UnityEngine;

public class GrenadeScript : MonoBehaviour
{
    public GameObject smokeParticlePrefab;

    private bool hasExploded = false;

    private void OnCollisionEnter(Collision collision)
    {
        if (hasExploded) return;

        hasExploded = true;

        // Get the collision position
        Vector3 impactPoint = transform.position;

        if (collision.contactCount > 0)
        {
            impactPoint = collision.GetContact(0).point;
        }

        // Spawn smoke particle
        if (smokeParticlePrefab != null)
        {
            GameObject smoke = Instantiate(
                smokeParticlePrefab,
                impactPoint,
                Quaternion.identity
            );

            // Destroy particle object after its animation finishes
            ParticleSystem ps = smoke.GetComponent<ParticleSystem>();

            if (ps != null)
            {
                var main = ps.main;
                float duration = main.duration +
                                 main.startLifetime.constantMax;

                Destroy(smoke, duration);
            }
        }

        // Destroy grenade
        Destroy(gameObject);
    }
}
