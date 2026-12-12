using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class NormalEnemyScript : MonoBehaviour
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

    [Header("Movement")]
    public float turnSpeed = 10f;
    public float groundStickSpeed = 2f;
    public float maxSlopeAngle = 50f;
    public float groundCheckRadius = 0.3f;
    public float groundCheckDistance = 0.25f;
    public LayerMask groundMask = ~0;

    [Header("Step / Height")]
    public float stepHeight = 0.5f;
    public float stepCheckDistance = 0.6f;
    public float stepUpSpeed = 4f;
    public float attackHeightTolerance = 2.5f;
    public float chaseHeightTolerance = 8f;

    [Header("Knockback")]
    public float knockbackRecoverTime = 0.3f;

    [Header("Drop")]
    public GameObject dropPrefab;
    public Vector3 dropOffset = new Vector3(0f, 0.5f, 0f);

    [Header("Audio")]
    public AudioClip attackHitSFX;

    float currentHealth;
    float lastMaxHealth;
    bool isDead;
    bool isAttacking;
    float nextAttackTime;
    Action<NormalEnemyScript> releaseCallback;

    Transform playerTarget;
    PlayerStateScript playerStateScript;
    Animator anim;
    AudioSource audioSource;
    Rigidbody rb;

    Vector3 desiredMove;
    bool facePlayer;
    bool isGrounded;
    Vector3 groundNormal = Vector3.up;
    float knockbackTimer;

    public float CurrentHealth => currentHealth;
    public bool IsDead => isDead;
    public bool IsGrounded => isGrounded;

    void Awake()
    {
        anim = GetComponentInChildren<Animator>();
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = false;
        rb.useGravity = true;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
    }

    void Start()
    {
        FindPlayer();
        if (currentHealth <= 0f)
        {
            Initialize(releaseCallback);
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

    bool IsOwnCollider(Collider col)
    {
        return col.transform == transform || col.transform.IsChildOf(transform);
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
    }

    public void Initialize(Action<NormalEnemyScript> onRelease)
    {
        releaseCallback = onRelease;
        lastMaxHealth = maxHealth;
        currentHealth = maxHealth;
        isDead = false;
        isAttacking = false;
        knockbackTimer = 0f;
        desiredMove = Vector3.zero;
        facePlayer = false;

        if (rb != null)
        {
            rb.isKinematic = false;
            rb.position = transform.position;
            rb.rotation = transform.rotation;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        if (headCollider != null) headCollider.enabled = true;
        if (bodyCollider != null) bodyCollider.enabled = true;

        FindPlayer();

        if (anim != null)
        {
            anim.Rebind();
            anim.SetBool("Walk", false);
        }
    }

    public void ApplyKnockback(Vector3 velocityChange)
    {
        if (rb == null) return;
        rb.AddForce(velocityChange, ForceMode.VelocityChange);
        knockbackTimer = knockbackRecoverTime;
    }

    void SyncInspectorStats()
    {
        if (!Mathf.Approximately(lastMaxHealth, maxHealth))
        {
            float ratio = lastMaxHealth > 0f ? currentHealth / lastMaxHealth : 1f;
            lastMaxHealth = maxHealth;
            currentHealth = maxHealth * ratio;
        }
    }

    void SetWalk(bool value)
    {
        if (anim != null) anim.SetBool("Walk", value);
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;

        desiredMove = Vector3.zero;
        facePlayer = false;

        if (isDead) return;

        SyncInspectorStats();

        if (playerTarget == null)
        {
            FindPlayer();
            SetWalk(false);
            return;
        }

        if (playerStateScript != null && playerStateScript.IsDead)
        {
            SetWalk(false);
            return;
        }

        if (isAttacking)
        {
            facePlayer = true;
            SetWalk(false);
            return;
        }

        bool walking = false;
        float horizontalDistance = GetHorizontalDistance(transform.position, playerTarget.position);
        float verticalDiff = Mathf.Abs(transform.position.y - playerTarget.position.y);

        if (horizontalDistance <= attackRange && verticalDiff <= attackHeightTolerance)
        {
            facePlayer = true;
            if (Time.time >= nextAttackTime)
            {
                StartCoroutine(AttackRoutine());
            }
        }
        else if (horizontalDistance <= chaseRange && verticalDiff <= chaseHeightTolerance)
        {
            facePlayer = true;
            if (horizontalDistance > GetEffectiveStopDistance())
            {
                Vector3 dir = playerTarget.position - transform.position;
                dir.y = 0f;
                desiredMove = dir.normalized * moveSpeed;
                walking = true;
            }
        }

        SetWalk(walking);
    }

    void FixedUpdate()
    {
        if (rb == null || rb.isKinematic) return;

        CheckGround();

        if (knockbackTimer > 0f)
        {
            knockbackTimer -= Time.fixedDeltaTime;
        }
        else
        {
            Vector3 vel = rb.linearVelocity;

            if (isGrounded)
            {
                Vector3 move = desiredMove;
                if (move.sqrMagnitude > 0.0001f)
                {
                    move = Vector3.ProjectOnPlane(move, groundNormal).normalized * desiredMove.magnitude;
                }
                if (move.sqrMagnitude > 0.0001f && CanStepUp(desiredMove))
                {
                    vel = desiredMove;
                    vel.y = stepUpSpeed;
                }
                else
                {
                    vel = move - groundNormal * groundStickSpeed;
                }
            }
            else
            {
                vel.x = desiredMove.x;
                vel.z = desiredMove.z;
            }

            rb.linearVelocity = vel;
        }

        if (facePlayer && playerTarget != null)
        {
            Vector3 dir = playerTarget.position - rb.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(dir);
                rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRot, turnSpeed * Time.fixedDeltaTime));
            }
        }
    }

    bool CanStepUp(Vector3 moveDir)
    {
        Vector3 dir = new Vector3(moveDir.x, 0f, moveDir.z).normalized;
        if (dir.sqrMagnitude < 0.0001f) return false;

        Vector3 lowOrigin = rb.position + Vector3.up * 0.05f;
        if (!RaycastIgnoreSelf(lowOrigin, dir, stepCheckDistance, out RaycastHit lowHit)) return false;
        if (Vector3.Angle(lowHit.normal, Vector3.up) <= maxSlopeAngle) return false;

        Vector3 highOrigin = rb.position + Vector3.up * (stepHeight + 0.05f);
        if (RaycastIgnoreSelf(highOrigin, dir, stepCheckDistance + 0.1f, out _)) return false;

        return true;
    }

    bool RaycastIgnoreSelf(Vector3 origin, Vector3 dir, float distance, out RaycastHit result)
    {
        result = default;
        RaycastHit[] hits = Physics.RaycastAll(origin, dir, distance, groundMask, QueryTriggerInteraction.Ignore);
        float closest = float.MaxValue;
        bool found = false;

        foreach (RaycastHit hit in hits)
        {
            if (IsOwnCollider(hit.collider)) continue;
            if (hit.distance < closest)
            {
                closest = hit.distance;
                result = hit;
                found = true;
            }
        }

        return found;
    }

    void CheckGround()
    {
        Vector3 origin = rb.position + Vector3.up * (groundCheckRadius + 0.1f);
        float distance = 0.1f + groundCheckDistance;

        RaycastHit[] hits = Physics.SphereCastAll(origin, groundCheckRadius, Vector3.down, distance, groundMask, QueryTriggerInteraction.Ignore);

        bool found = false;
        float closest = float.MaxValue;
        Vector3 normal = Vector3.up;

        foreach (RaycastHit hit in hits)
        {
            if (IsOwnCollider(hit.collider)) continue;
            if (hit.distance < closest)
            {
                closest = hit.distance;
                normal = hit.distance > 0f ? hit.normal : Vector3.up;
                found = true;
            }
        }

        isGrounded = found && Vector3.Angle(normal, Vector3.up) <= maxSlopeAngle;
        groundNormal = isGrounded ? normal : Vector3.up;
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

        isAttacking = false;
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

        if (headCollider != null) headCollider.enabled = false;
        if (bodyCollider != null) bodyCollider.enabled = false;

        if (anim != null)
        {
            anim.SetBool("Walk", false);
            anim.SetTrigger("Dead");
        }

        yield return new WaitForSeconds(deathHideDelay);

        if (dropPrefab != null)
        {
            Vector3 spawnPos = transform.position + dropOffset;
            Vector3 rayOrigin = transform.position + Vector3.up * 2f;
            RaycastHit[] hits = Physics.RaycastAll(rayOrigin, Vector3.down, 10f, ~0, QueryTriggerInteraction.Ignore);

            float closest = float.MaxValue;
            foreach (RaycastHit hit in hits)
            {
                if (IsOwnCollider(hit.collider)) continue;
                if (hit.distance < closest)
                {
                    closest = hit.distance;
                    spawnPos = hit.point + new Vector3(0f, dropOffset.y, 0f);
                }
            }

            Instantiate(dropPrefab, spawnPos, Quaternion.identity);
        }

        if (releaseCallback != null)
            releaseCallback(this);
        else
            gameObject.SetActive(false);
    }
}