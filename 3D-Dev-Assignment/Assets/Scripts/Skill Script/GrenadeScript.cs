using System.Collections.Generic;
using UnityEngine;

public class GrenadeScript : MonoBehaviour
{
    public GameObject smokeParticlePrefab;

    [Header("Explosion Damage")]
    [Tooltip("A normal enemy has 100 health, so 120 one-shots it. Elite enemies and bosses must have MORE health than " +
             "this on their prefab, or the grenade will one-shot them too.")]
    public float damage = 120f;
    public float explosionRadius = 5f;
    public LayerMask hitLayers = ~0;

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

        DealDamage(impactPoint);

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

    // Everything with an EnemyScript or a HealthComponent inside the radius takes the same damage
    private void DealDamage(Vector3 center)
    {
        Collider[] hits = Physics.OverlapSphere(center, explosionRadius, hitLayers, QueryTriggerInteraction.Ignore);

        // An enemy has several colliders (head + body), so remember who was already hit
        HashSet<Component> alreadyHit = new HashSet<Component>();

        foreach (Collider hit in hits)
        {
            EnemyScript enemy = hit.GetComponentInParent<EnemyScript>();
            if (enemy != null)
            {
                //no TakeDamage script yet, so just log it for now. If you want to add a TakeDamage method to EnemyScript, uncomment the line below.
                //if (alreadyHit.Add(enemy)) enemy.TakeDamage(damage);
                Debug.Log($"Grenade hit {enemy.name} for {damage} damage.");
                continue;
            }

            // Bosses and other things that use HealthComponent (never the player)
            HealthComponent health = hit.GetComponentInParent<HealthComponent>();
            if (health != null && !health.transform.root.CompareTag("Player") && alreadyHit.Add(health))
            {
                health.TakeDamage(damage);
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, explosionRadius);
    }
}