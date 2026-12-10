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
    [Tooltip("Offset from the attach point, e.g. (0, 1, 0) for chest height. The position saved inside the prefab is ignored.")]
    public Vector3 playerEffectOffset;

    [Header("Enemy debuff")]
    public float enemyRadius = 15f;
    public float enemySpeedMultiplier = 0.5f;
    [Tooltip("YOUR particle prefab for the 'stat down' effect. One copy is spawned on every slowed enemy.")]
    public GameObject enemyDebuffEffect;
    [Tooltip("Offset from the enemy's pivot. The position saved inside the prefab is ignored.")]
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
            playerEffect = Instantiate(playerBuffEffect, playerEffectPoint != null ? playerEffectPoint : transform);
            playerEffect.transform.localPosition = playerEffectOffset;   // ignore the position saved in the prefab
        }

        // Enemies in range: slower (only the ones in range right now)
        foreach (EnemyScript enemy in FindObjectsByType<EnemyScript>(FindObjectsSortMode.None))
        {
            if (enemy.IsDead) continue;
            if (Vector3.Distance(enemy.transform.position, transform.position) > enemyRadius) continue;

            Slowed slowed = new Slowed { enemy = enemy, originalSpeed = enemy.moveSpeed };
            enemy.moveSpeed = slowed.originalSpeed * enemySpeedMultiplier;

            if (enemyDebuffEffect != null)
            {
                slowed.effect = Instantiate(enemyDebuffEffect, enemy.transform);
                slowed.effect.transform.localPosition = enemyEffectOffset;
            }

            slowedEnemies.Add(slowed);
        }

        Debug.Log("[Fever] Active for " + duration + "s. Slowed " + slowedEnemies.Count + " enemies.");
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

    void OnDisable()
    {
        End();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, enemyRadius);
    }
}