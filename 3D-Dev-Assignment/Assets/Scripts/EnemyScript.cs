using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Audio;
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
    public float stopDistance = 1.8f;
    public float attackRange = 2.2f;
    public float attackDamage = 15f;
    public float attackCooldown = 1.5f;
    public float attackHitDelay = 0.35f;
    public float attackDuration = 1.5f;
    public float deathHideDelay = 1f;

    [Header("Drop")]
    public GameObject dropPrefab;
    public Vector3 dropOffset = new Vector3(0f, 0.5f, 0f);

    [Header("Audio")]
    public AudioMixerGroup sfxGroup;
    public AudioClip attackHitSFX;

    float currentHealth;
    float lastMaxHealth;
    bool isDead;
    bool isAttacking;
    float nextAttackTime;
    Vector3 lockedAttackPos;
    Action<EnemyScript> releaseCallback;

    Transform playerTarget;
    PlayerStateScript playerStateScript;
    NavMeshAgent agent;
    Animator anim;
    AudioSource audioSource;
    Rigidbody rb;
    RigidbodyConstraints defaultConstraints;

    public float CurrentHealth => currentHealth;
    public bool IsDead => isDead;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        anim = GetComponentInChildren<Animator>();
        rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.freezeRotation = true;
            defaultConstraints = rb.constraints;
        }

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;                 // use 1f if you want the sound to be 3D
        audioSource.outputAudioMixerGroup = sfxGroup;  // goes through the SFX slider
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
            agent.stoppingDistance = GetEffectiveStopDistance();
        }
    }

    float GetEffectiveStopDistance()
    {
        return Mathf.Clamp(stopDistance, 0.5f, attackRange * 0.95f);
    }

    float GetHorizontalDistance(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x;
        float dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    void FindPlayer()
    {
        if (playerTarget != null) return;

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerTarget = playerObj.transform;
            playerStateScript = playerObj.GetComponentInChildren<PlayerStateScript>();
            if (playerStateScript == null)
                playerStateScript = playerObj.GetComponentInParent<PlayerStateScript>();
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
            agent.stoppingDistance = GetEffectiveStopDistance();
        }
    }

    public void Initialize(Action<EnemyScript> onRelease)
    {
        releaseCallback = onRelease;
        lastMaxHealth = maxHealth;
        currentHealth = maxHealth;
        isDead = false;
        isAttacking = false;

        if (rb != null)
        {
            rb.constraints = defaultConstraints;
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
            }
        }

        if (headCollider != null) headCollider.enabled = true;
        if (bodyCollider != null) bodyCollider.enabled = true;

        FindPlayer();

        if (agent != null)
        {
            agent.enabled = true;
            agent.updatePosition = true;
            agent.speed = moveSpeed;
            agent.stoppingDistance = GetEffectiveStopDistance();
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
            agent.stoppingDistance = GetEffectiveStopDistance();
        }
    }

    void FixedUpdate()
    {
        if (rb != null && !rb.isKinematic)
        {
            Vector3 vel = rb.linearVelocity;
            vel.x = 0f;
            vel.z = 0f;
            if (vel.y > 0f || isAttacking)
            {
                vel.y = 0f;
            }
            rb.linearVelocity = vel;
        }
    }

    void Update()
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
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                transform.position = lockedAttackPos;
            }
            LookAtPlayer();
            return;
        }

        float horizontalDistance = GetHorizontalDistance(transform.position, playerTarget.position);
        float verticalDiff = Mathf.Abs(transform.position.y - playerTarget.position.y);

        if (horizontalDistance <= attackRange && verticalDiff <= 2.5f)
        {
            StopMoving();
            LookAtPlayer();

            if (Time.time >= nextAttackTime)
            {
                StartCoroutine(AttackRoutine());
            }
        }
        else if (horizontalDistance <= chaseRange && verticalDiff <= 8f)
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
        lockedAttackPos = transform.position;
        nextAttackTime = Time.time + attackCooldown;
        StopMoving();

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.updatePosition = false;
        }

        if (anim != null)
        {
            anim.SetBool("Walk", false);
            anim.SetTrigger("Attack");
        }

        yield return new WaitForSeconds(attackHitDelay);

        if (!isDead && playerTarget != null)
        {
            float horizontalDistance = GetHorizontalDistance(transform.position, playerTarget.position);
            float verticalDiff = Mathf.Abs(transform.position.y - playerTarget.position.y);
            if (horizontalDistance <= attackRange + 0.5f && verticalDiff <= 2.5f && playerStateScript != null)
            {
                if (attackHitSFX != null && audioSource != null)
                    audioSource.PlayOneShot(attackHitSFX);

                playerStateScript.TakeDamage(attackDamage);
            }
        }

        float remainingDuration = Mathf.Max(0f, attackDuration - attackHitDelay);
        if (remainingDuration > 0f)
        {
            yield return new WaitForSeconds(remainingDuration);
        }

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            transform.position = lockedAttackPos;
            agent.nextPosition = lockedAttackPos;
            agent.updatePosition = true;
        }

        isAttacking = false;
    }

    void MoveToPlayer()
    {
        float effectiveStop = GetEffectiveStopDistance();
        float horizontalDistance = GetHorizontalDistance(transform.position, playerTarget.position);

        if (horizontalDistance <= effectiveStop)
        {
            StopMoving();
            LookAtPlayer();
            return;
        }

        if (rb != null)
        {
            rb.constraints = defaultConstraints;
        }

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.stoppingDistance = effectiveStop;
            agent.nextPosition = transform.position;
            agent.updatePosition = true;
            agent.isStopped = false;
            agent.SetDestination(playerTarget.position);
        }
        else
        {
            LookAtPlayer();
            Vector3 targetPos = new Vector3(playerTarget.position.x, transform.position.y, playerTarget.position.z);
            transform.position = Vector3.MoveTowards(transform.position, targetPos, moveSpeed * Time.deltaTime);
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
            agent.velocity = Vector3.zero;
            agent.ResetPath();
        }

        if (rb != null)
        {
            RigidbodyConstraints lockConstraints = defaultConstraints | RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ;
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                lockConstraints |= RigidbodyConstraints.FreezePositionY;
            }
            rb.constraints = lockConstraints;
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
        if (SkillManagerScript.Instance != null) damage *= SkillManagerScript.Instance.DamageMultiplier;
        TakeDamage(damage);
    }

    public void TakeDamage(float damage)
    {
        if (isDead) return;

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