using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class EnemyScript : MonoBehaviour
{
    public static float bodyDamage = 35f;
    public static float headDamage = 105f;

    [Header("Unity Colliders")]
    public BoxCollider headCollider;
    public BoxCollider bodyCollider;

    [Header("Custom Stats")]
    public float maxHealth = 100f;
    public float moveSpeed = 3.5f;
    public float chaseRange = 25f;
    public float attackRange = 2.2f;
    public float attackDamage = 15f;
    public float attackCooldown = 1.5f;
    public float attackHitDelay = 0.35f;
    public float deathHideDelay = 1f;

    private float currentHealth;
    private float lastMaxHealth;
    private bool isDead;
    private bool isAttacking;
    private float nextAttackTime;
    private Action<EnemyScript> releaseCallback;

    private Transform playerTarget;
    private PlayerStateScript playerStateScript;
    private NavMeshAgent agent;
    private Animator anim;

    public float CurrentHealth => currentHealth;
    public bool IsDead => isDead;

    [Header("Drop")]
    public GameObject dropPrefab;
    public Vector3 dropOffset = new Vector3(0f, 0.5f, 0f);

    [Header("Audio")]
    public AudioClip attackHitSFX;
    private AudioSource audioSource;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        anim = GetComponentInChildren<Animator>();

        if (anim != null)
        {
            anim.applyRootMotion = false;
        }

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
    }

    private void Start()
    {
        FindPlayer();
        if (currentHealth <= 0f)
        {
            Initialize(releaseCallback);
        }
    }

    private void OnValidate()
    {
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (agent != null)
        {
            agent.speed = moveSpeed;
            agent.stoppingDistance = attackRange * 0.8f;
        }
    }

    private void FindPlayer()
    {
        if (playerTarget == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                CharacterController ccInPlayer = playerObj.GetComponentInChildren<CharacterController>();
                playerTarget = ccInPlayer != null ? ccInPlayer.transform : playerObj.transform;
            }
            else
            {
                CharacterController cc = FindFirstObjectByType<CharacterController>();
                if (cc != null)
                {
                    playerTarget = cc.transform;
                }
            }
        }

        if (playerStateScript == null)
        {
            if (playerTarget != null)
            {
                playerStateScript = playerTarget.GetComponentInChildren<PlayerStateScript>();
                if (playerStateScript == null)
                {
                    playerStateScript = playerTarget.GetComponentInParent<PlayerStateScript>();
                }
            }

            if (playerStateScript == null)
            {
                playerStateScript = FindFirstObjectByType<PlayerStateScript>();
            }
        }
    }

    public void SetCustomStats(float customHealth, float customSpeed, float customDamage)
    {
        maxHealth = customHealth;
        lastMaxHealth = customHealth;
        currentHealth = customHealth;
        moveSpeed = customSpeed;
        attackDamage = customDamage;

        if (agent != null)
        {
            agent.speed = moveSpeed;
            agent.stoppingDistance = attackRange * 0.8f;
        }
    }

    public void Initialize(Action<EnemyScript> onRelease)
    {
        releaseCallback = onRelease;
        lastMaxHealth = maxHealth;
        currentHealth = maxHealth;
        isDead = false;
        isAttacking = false;

        if (headCollider != null) headCollider.enabled = true;
        if (bodyCollider != null) bodyCollider.enabled = true;

        FindPlayer();

        if (agent != null)
        {
            agent.enabled = true;
            agent.speed = moveSpeed;
            agent.stoppingDistance = attackRange * 0.8f;
            SnapToNavMesh(15f);

            if (agent.isOnNavMesh)
            {
                agent.isStopped = false;
            }
        }

        if (anim != null)
        {
            anim.Rebind();
            anim.SetBool("Walk", false);
        }
    }

    private bool SnapToNavMesh(float maxSearchDistance)
    {
        if (agent == null || !agent.enabled) return false;
        if (agent.isOnNavMesh) return true;

        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, maxSearchDistance, NavMesh.AllAreas))
        {
            agent.Warp(hit.position);
            return true;
        }

        return false;
    }

    private void SyncInspectorStats()
    {
        if (!Mathf.Approximately(lastMaxHealth, maxHealth))
        {
            float ratio = lastMaxHealth > 0f ? currentHealth / lastMaxHealth : 1f;
            lastMaxHealth = maxHealth;
            currentHealth = maxHealth * ratio;
        }

        if (agent != null && agent.enabled)
        {
            agent.speed = moveSpeed;
            agent.stoppingDistance = attackRange * 0.8f;
        }
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;
        if (isDead) return;

        SyncInspectorStats();

        if (playerTarget == null)
        {
            FindPlayer();
            return;
        }

        if (playerStateScript != null && playerStateScript.IsDead)
        {
            StopMoving();
            return;
        }

        if (isAttacking)
        {
            LookAtPlayer();
            return;
        }

        float distance = Vector3.Distance(transform.position, playerTarget.position);

        if (distance <= attackRange)
        {
            StopMoving();
            LookAtPlayer();

            if (Time.time >= nextAttackTime)
            {
                StartCoroutine(AttackRoutine());
            }
        }
        else if (distance <= chaseRange)
        {
            MoveToPlayer();
        }
        else
        {
            StopMoving();
        }
    }

    private IEnumerator AttackRoutine()
    {
        isAttacking = true;
        nextAttackTime = Time.time + attackCooldown;

        if (anim != null)
        {
            anim.SetBool("Walk", false);
            anim.SetTrigger("Attack");
        }

        yield return new WaitForSeconds(attackHitDelay);

        if (!isDead && playerTarget != null)
        {
            float distance = Vector3.Distance(transform.position, playerTarget.position);
            if (distance <= attackRange + 0.5f && playerStateScript != null)
            {
                if (attackHitSFX != null && audioSource != null)
                    audioSource.PlayOneShot(attackHitSFX);

                playerStateScript.TakeDamage(attackDamage);
            }
        }

        isAttacking = false;
    }

    private void MoveToPlayer()
    {
        if (agent != null && agent.enabled && (agent.isOnNavMesh || SnapToNavMesh(15f)))
        {
            agent.isStopped = false;
            agent.SetDestination(playerTarget.position);
        }
        else
        {
            MoveGroundedWithoutNavMesh();
        }

        if (anim != null)
        {
            anim.SetBool("Walk", true);
        }
    }

    private void MoveGroundedWithoutNavMesh()
    {
        LookAtPlayer();

        Vector3 toPlayer = playerTarget.position - transform.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 0.001f) return;

        Vector3 moveDir = toPlayer.normalized;
        float step = moveSpeed * Time.deltaTime;

        if (Physics.SphereCast(transform.position + Vector3.up * 0.8f, 0.35f, moveDir, out RaycastHit wallHit, step + 0.3f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (wallHit.transform.root != transform.root && wallHit.transform.root != playerTarget.root && wallHit.normal.y < 0.65f)
            {
                Vector3 wallNormalFlat = new Vector3(wallHit.normal.x, 0f, wallHit.normal.z).normalized;
                moveDir = Vector3.ProjectOnPlane(moveDir, wallNormalFlat).normalized;
            }
        }

        Vector3 nextPos = transform.position + moveDir * step;

        if (Physics.Raycast(nextPos + Vector3.up * 1.5f, Vector3.down, out RaycastHit groundHit, 6f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (groundHit.transform.root != transform.root)
            {
                nextPos.y = groundHit.point.y;
            }
        }

        transform.position = nextPos;
    }

    private void StopMoving()
    {
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
        }

        if (anim != null)
        {
            anim.SetBool("Walk", false);
        }
    }

    private void LookAtPlayer()
    {
        Vector3 dir = playerTarget.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 10f * Time.deltaTime);
        }
    }

    public void OnHit(Collider hitCol)
    {
        float fallbackDamage = (hitCol == headCollider) ? headDamage : bodyDamage;
        OnHit(hitCol, fallbackDamage);
    }

    public void OnHit(Collider hitCol, float incomingDamage)
    {
        if (isDead) return;

        currentHealth -= incomingDamage;

        if (currentHealth <= 0f)
        {
            StopAllCoroutines();
            StartCoroutine(DieRoutine());
        }
    }
    //For grenade script, otherwise it doesn't know how to damage the enemy.
    public void takeDamage(float damage)
    {
        if (isDead) return;
        currentHealth -= damage;
        if (currentHealth <= 0f)
        {
            StopAllCoroutines();
            StartCoroutine(DieRoutine());
        }
    }
    private IEnumerator DieRoutine()
    {
        isDead = true;
        isAttacking = false;
        StopMoving();

        if (agent != null)
        {
            agent.enabled = false;
        }

        if (headCollider != null) headCollider.enabled = false;
        if (bodyCollider != null) bodyCollider.enabled = false;

        if (anim != null)
        {
            anim.SetTrigger("Dead");
        }

        yield return new WaitForSeconds(deathHideDelay);

        if (dropPrefab != null)
        {
            Vector3 spawnPos = transform.position + dropOffset;

            if (Physics.Raycast(transform.position + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 10f))
            {
                spawnPos = hit.point + new Vector3(0f, dropOffset.y, 0f);
            }

            Instantiate(dropPrefab, spawnPos, Quaternion.identity);
        }

        if (releaseCallback != null)
            releaseCallback(this);
        else
            gameObject.SetActive(false);
    }
}