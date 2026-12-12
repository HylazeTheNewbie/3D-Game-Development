using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fever (active skill 2). Put this on the Player.
/// For a few seconds: the player moves faster, and every enemy within the radius (at the moment of use) moves slower.
/// Drop your own particle prefabs into the two effect slots: they are spawned as CHILDREN of the player / each slowed
/// enemy (so they follow it) and destroyed when Fever ends.
/// </summary>
public class FeverSkillScript : MonoBehaviour
{
    [Header("Duration")]
    public float duration = 10f;

    [Header("Player buff")]
    [Tooltip("Leave empty to find the PlayerController automatically.")]
    public PlayerController playerController;
    public float playerSpeedMultiplier = 1.5f;
    [Tooltip("YOUR particle prefab for the 'stat up' effect on the player.")]
    public GameObject playerBuffEffect;
    [Tooltip("Optional. Where the effect is attached. Leave empty to use the player itself.")]
    public Transform playerEffectPoint;
    [Tooltip("Offset from the attach point, in world units (e.g. (0, 1, 0) = 1 unit up). The position saved inside the prefab is ignored.")]
    public Vector3 playerEffectOffset;

    [Header("Enemy debuff")]
    public float enemyRadius = 15f;
    public float enemySpeedMultiplier = 0.5f;
    [Tooltip("YOUR particle prefab for the 'stat down' effect. One copy is spawned on every slowed enemy.")]
    public GameObject enemyDebuffEffect;
    [Tooltip("Offset from the enemy's pivot, in world units. The position saved inside the prefab is ignored.")]
    public Vector3 enemyEffectOffset;

    class Slowed
    {
        public EnemyScript enemy;
        public float originalSpeed;
        public GameObject effect;
    }

    readonly List<Slowed> slowedEnemies = new List<Slowed>();
    bool running;
    float originalWalkSpeed;
    float originalSprintSpeed;
    GameObject playerEffect;

    // Everything is measured from the PLAYER, even if this script sits on some other object (like a canvas)
    Transform PlayerTransform => playerController != null ? playerController.transform : transform;

    void Awake()
    {
        if (playerController == null) playerController = GetComponentInParent<PlayerController>();
        if (playerController == null) playerController = FindAnyObjectByType<PlayerController>();
    }

    public void Activate()
    {
        StopAllCoroutines();
        End();                          // if it is still running, restart cleanly
        StartCoroutine(FeverRoutine());
    }

    IEnumerator FeverRoutine()
    {
        Begin();
        yield return new WaitForSeconds(duration);   // scaled time: it pauses with the game
        End();
    }

    void Begin()
    {
        running = true;

        // Player: faster
        if (playerController != null)
        {
            originalWalkSpeed = playerController.walkSpeed;
            originalSprintSpeed = playerController.sprintSpeed;
            playerController.walkSpeed = originalWalkSpeed * playerSpeedMultiplier;
            playerController.sprintSpeed = originalSprintSpeed * playerSpeedMultiplier;
        }

        if (playerBuffEffect != null)
        {
            playerEffect = SpawnEffect(playerBuffEffect, playerEffectPoint != null ? playerEffectPoint : PlayerTransform, playerEffectOffset);
        }

        if (enemyDebuffEffect == null)
        {
            Debug.LogWarning("[Fever] Enemy Debuff Effect is empty, so no effect will spawn on enemies.", this);
        }

        // Enemies in range: slower (only the ones in range right now)
        EnemyScript[] allEnemies = FindObjectsByType<EnemyScript>(FindObjectsSortMode.None);
        Vector3 center = PlayerTransform.position;
        float closest = float.MaxValue;

        foreach (EnemyScript enemy in allEnemies)
        {
            if (enemy.IsDead) continue;

            // Flat distance (ignores height), so an enemy standing higher or lower still counts
            Vector3 offset = enemy.transform.position - center;
            offset.y = 0f;
            float distance = offset.magnitude;
            closest = Mathf.Min(closest, distance);

            if (distance > enemyRadius) continue;

            Slowed slowed = new Slowed { enemy = enemy, originalSpeed = enemy.moveSpeed };
            enemy.moveSpeed = slowed.originalSpeed * enemySpeedMultiplier;

            if (enemyDebuffEffect != null)
            {
                slowed.effect = SpawnEffect(enemyDebuffEffect, enemy.transform, enemyEffectOffset);
            }

            slowedEnemies.Add(slowed);
        }

        string closestText = closest < float.MaxValue
            ? " Closest living enemy: " + closest.ToString("0.0") + " units away."
            : " No living enemy found.";

        Debug.Log("[Fever] Active for " + duration + "s. Enemies in the scene: " + allEnemies.Length +
                  ", slowed (within " + enemyRadius + " units): " + slowedEnemies.Count + "." + closestText);
    }

    void End()
    {
        if (!running) return;
        running = false;

        if (playerController != null)
        {
            playerController.walkSpeed = originalWalkSpeed;
            playerController.sprintSpeed = originalSprintSpeed;
        }

        if (playerEffect != null) Destroy(playerEffect);
        playerEffect = null;

        foreach (Slowed slowed in slowedEnemies)
        {
            if (slowed.enemy != null) slowed.enemy.moveSpeed = slowed.originalSpeed;   // enemy may be gone or in a pool
            if (slowed.effect != null) Destroy(slowed.effect);
        }
        slowedEnemies.Clear();

        Debug.Log("[Fever] Ended.");
    }

    // Spawns an effect as a child of 'parent' that looks the same size everywhere. Character models are often
    // imported with a scale like 0.01 or 100, and a child would inherit that and be tiny, huge or in the wrong place.
    GameObject SpawnEffect(GameObject prefab, Transform parent, Vector3 worldOffset)
    {
        GameObject effect = Instantiate(prefab, parent);

        Vector3 parentScale = parent.lossyScale;
        Vector3 prefabScale = prefab.transform.localScale;

        // Cancel the parent's scale, so the effect keeps the size it has in its prefab
        effect.transform.localScale = new Vector3(
            SafeDivide(prefabScale.x, parentScale.x),
            SafeDivide(prefabScale.y, parentScale.y),
            SafeDivide(prefabScale.z, parentScale.z));

        // The offset is in world units, so it is also divided by the parent's scale
        effect.transform.localPosition = new Vector3(
            SafeDivide(worldOffset.x, parentScale.x),
            SafeDivide(worldOffset.y, parentScale.y),
            SafeDivide(worldOffset.z, parentScale.z));

        return effect;
    }

    static float SafeDivide(float a, float b)
    {
        return Mathf.Abs(b) < 0.0001f ? a : a / b;
    }

    void OnDisable()
    {
        End();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.8f);
        Gizmos.DrawWireSphere(PlayerTransform.position, enemyRadius);
    }
}
