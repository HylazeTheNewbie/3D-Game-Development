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

    float currentHealth;
    float lastMaxHealth;
    bool isDead;
    bool isAttacking;
    float nextAttackTime;
    Action<EnemyScript> releaseCallback;

    Transform playerTarget;
    PlayerStateScript playerStateScript;
    NavMeshAgent agent;
    Animator anim;

    public float CurrentHealth => currentHealth;
    public bool IsDead => isDead;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        anim = GetComponentInChildren<Animator>();
    }

    void Start()
    {
        FindPlayer();
        if (currentHealth <= 0f)
        {
            Initialize(releaseCallback);
        }
    }

    void OnValidate()
    {
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (agent != null)
        {
            agent.speed = moveSpeed;
            agent.stoppingDistance = attackRange * 0.8f;
        }
    }

    void FindPlayer()
    {
        if (playerTarget != null) return;

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerTarget = playerObj.transform;
            playerStateScript = playerObj.GetComponentInChildren<PlayerStateScript>();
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

    void SyncInspectorStats()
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

    void Update()
    {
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

    IEnumerator AttackRoutine()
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
                playerStateScript.TakeDamage(attackDamage);
            }
        }

        isAttacking = false;
    }

    void MoveToPlayer()
    {
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = false;
            agent.SetDestination(playerTarget.position);
        }
        else
        {
            LookAtPlayer();
            Vector3 targetPos = new Vector3(playerTarget.position.x, transform.position.y, playerTarget.position.z);
            transform.position = Vector3.MoveTowards(transform.position, targetPos, moveSpeed * Time.deltaTime);

            if (Terrain.activeTerrain != null)
            {
                float terrainY = Terrain.activeTerrain.SampleHeight(transform.position) + Terrain.activeTerrain.transform.position.y;
                transform.position = new Vector3(transform.position.x, terrainY, transform.position.z);
            }
        }

        if (anim != null)
        {
            anim.SetBool("Walk", true);
        }
    }

    void StopMoving()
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

    void LookAtPlayer()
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
        if (isDead) return;

        float damage = (hitCol == headCollider) ? headDamage : bodyDamage;
        currentHealth -= damage;

        if (currentHealth <= 0f)
        {
            StopAllCoroutines();
            StartCoroutine(DieRoutine());
        }
    }

    IEnumerator DieRoutine()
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

        if (releaseCallback != null)
            releaseCallback(this);
        else
            gameObject.SetActive(false);
    }
}