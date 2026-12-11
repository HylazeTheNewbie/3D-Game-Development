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

    // Hits the ground, a wall, etc.
    private void OnCollisionEnter(Collision collision)
    {
        // Get the collision position
        Vector3 impactPoint = transform.position;

        if (collision.contactCount > 0)
        {
            impactPoint = collision.GetContact(0).point;
        }

        Explode(impactPoint);
    }

    // Enemy hitboxes are triggers, so the grenade flies through them instead of colliding.
    // This makes it explode as soon as it touches one.
    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<EnemyScript>() != null)
        {
            Explode(transform.position);
        }
    }

    private void Explode(Vector3 impactPoint)
    {
        if (hasExploded) return;

        hasExploded = true;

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
        // Passive skill 2 makes everything the player deals stronger
        float finalDamage = damage;
        if (SkillManagerScript.Instance != null) finalDamage *= SkillManagerScript.Instance.DamageMultiplier;

        // Collide = also see trigger colliders, because enemy hitboxes are set to Is Trigger
        Collider[] hits = Physics.OverlapSphere(center, explosionRadius, hitLayers, QueryTriggerInteraction.Collide);

        // An enemy has several colliders (head + body), so remember who was already hit
        HashSet<Component> alreadyHit = new HashSet<Component>();

        foreach (Collider hit in hits)
        {
            EnemyScript enemy = hit.GetComponentInParent<EnemyScript>();
            if (enemy != null)
            {
                if (alreadyHit.Add(enemy))
                {
                    enemy.TakeDamage(finalDamage);
                    Debug.Log("[Grenade] Hit " + enemy.name + ", health left: " + enemy.CurrentHealth);
                }
                continue;
            }

            // Bosses and other things that use HealthComponent (never the player)
            HealthComponent health = hit.GetComponentInParent<HealthComponent>();
            if (health != null && !health.transform.root.CompareTag("Player") && alreadyHit.Add(health))
            {
                health.TakeDamage(finalDamage);
                Debug.Log("[Grenade] Hit " + health.name + " (HealthComponent), health left: " + health.CurrentHealth);
            }
        }

        Debug.Log("[Grenade] Exploded at " + center + ": " + hits.Length + " colliders in range, " + alreadyHit.Count + " damaged.");
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, explosionRadius);
    }
}