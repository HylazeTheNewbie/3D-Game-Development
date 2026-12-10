using BloodyHell.Interface;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(Animator), typeof(NavMeshAgent), typeof(HealthComponent))]
public sealed class BossCombatAI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform playerTarget;
    [SerializeField] private Animator animator;
    [SerializeField] private HealthComponent health;

    [Header("Attack ranges")]
    [SerializeField, Min(1f)] private float punchRange = 6f;
    [SerializeField, Min(1f)] private float stabRange = 7f;
    [SerializeField, Min(1f)] private float stompRange = 13f;
    [SerializeField, Min(1f)] private float laserMinRange = 10f;

    [Header("Attack timing")]
    [SerializeField, Min(0f)] private float leftPunchCooldown = 4f;
    [SerializeField, Min(0f)] private float rightPunchCooldown = 4f;
    [SerializeField, Min(0f)] private float stabCooldown = 20f;
    [SerializeField, Min(0f)] private float laserCooldown = 25f;
    [SerializeField, Min(0f)] private float stompCooldown = 30f;
    [SerializeField, Min(0f)] private float projectileCooldownMin = 15f;
    [SerializeField, Min(0f)] private float projectileCooldownMax = 20f;
    [SerializeField, Range(0.01f, 1f)] private float phaseTwoHealthRatio = 0.55f;

    private static readonly int PhaseTwo = Animator.StringToHash("PhaseTwo");
    private static readonly int Weakened = Animator.StringToHash("PlayWeakened");
    private static readonly int Dying = Animator.StringToHash("Dying");
    private static readonly int PunchLeft = Animator.StringToHash("PunchLeft");
    private static readonly int PunchRight = Animator.StringToHash("PunchRight");
    private static readonly int Projectile = Animator.StringToHash("Projectile");
    private static readonly int Stab = Animator.StringToHash("Stab");
    private static readonly int Stomp = Animator.StringToHash("Stomp");
    private static readonly int Laser = Animator.StringToHash("Laser");

    private bool phaseTwoTellPlayed;
    private bool vulnerabilityTellPlayed;
    private bool deathStarted;
    private bool attackAwaitingRecovery;
    private float leftPunchReadyTime, rightPunchReadyTime, stabReadyTime, laserReadyTime, stompReadyTime, projectileReadyTime;

    private void Awake()
    {
        if (!animator) animator = GetComponent<Animator>();
        if (!health) health = GetComponent<HealthComponent>();
        if (!playerTarget && GameObject.Find("Player"))
            playerTarget = GameObject.Find("Player").transform;
    }

    private void OnEnable()
    {
        if (!health) return;
        health.OnHealthChanged += HandleHealthChanged;
        health.OnKilled += HandleKilled;
    }

    private void Start()
    {
        if (!health) return;
        HandleHealthChanged(health.CurrentHealth, health.MaxHealth);
        if (!health.IsAlive) HandleKilled(default);
    }

    private void OnDisable()
    {
        if (!health) return;
        health.OnHealthChanged -= HandleHealthChanged;
        health.OnKilled -= HandleKilled;
    }

    private void Update()
    {
        if (deathStarted || !health || !health.IsAlive || !animator || !playerTarget)
            return;

        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        if (animator.IsInTransition(0) || !state.IsTag("Locomotion"))
            return;

        if (attackAwaitingRecovery)
        {
            attackAwaitingRecovery = false;
            return;
        }

        Vector3 offset = playerTarget.position - transform.position;
        offset.y = 0f;
        bool phaseTwo = health.MaxHealth > 0f &&
                        health.CurrentHealth / health.MaxHealth <= phaseTwoHealthRatio;

        int attack = ChooseAttack(offset.magnitude, phaseTwo);
        if (attack == 0) return;
        animator.SetTrigger(attack);
        StartCooldown(attack);
        attackAwaitingRecovery = true;
    }

    private void HandleHealthChanged(float currentHealth, float maxHealth)
    {
        if (deathStarted || maxHealth <= 0f || currentHealth <= 0f)
            return;

        float ratio = currentHealth / maxHealth;
        if (ratio > phaseTwoHealthRatio) return;

        animator.SetBool(PhaseTwo, true);
        if (!phaseTwoTellPlayed)
        {
            phaseTwoTellPlayed = true;
            if (ratio <= 0.1f) vulnerabilityTellPlayed = true;
            animator.SetTrigger(Weakened);
        }
        else if (ratio <= 0.1f && !vulnerabilityTellPlayed)
        {
            vulnerabilityTellPlayed = true;
            animator.SetTrigger(Weakened);
        }
    }

private void HandleKilled(DamageInfo info)
    {
        if (deathStarted) return;
        deathStarted = true;
        GetComponent<BossAnimationEventReceiver>()?.BossDying();
        if (!animator) return;

        animator.ResetTrigger(Dying);
        animator.SetTrigger(Dying);
        animator.Play("bossDyingAnim", 0, 0f);
    }

    private int ChooseAttack(float distance, bool phaseTwo)
    {
        var choices = new System.Collections.Generic.List<int>(6);

        if (distance <= punchRange)
        {
            if (IsReady(PunchLeft)) choices.Add(PunchLeft);
            if (IsReady(PunchRight)) choices.Add(PunchRight);
        }
        else if (IsReady(Projectile))
        {
            choices.Add(Projectile);
        }

        if (phaseTwo)
        {
            if (distance <= stabRange && IsReady(Stab)) choices.Add(Stab);
            if (distance <= stompRange && IsReady(Stomp)) choices.Add(Stomp);
            if (distance >= laserMinRange && IsReady(Laser)) choices.Add(Laser);
        }

        return choices.Count == 0 ? 0 : choices[Random.Range(0, choices.Count)];
    }

    private bool IsReady(int attack)
    {
        if (attack == PunchLeft) return Time.time >= leftPunchReadyTime;
        if (attack == PunchRight) return Time.time >= rightPunchReadyTime;
        if (attack == Stab) return Time.time >= stabReadyTime;
        if (attack == Laser) return Time.time >= laserReadyTime;
        if (attack == Stomp) return Time.time >= stompReadyTime;
        return Time.time >= projectileReadyTime;
    }

    private void StartCooldown(int attack)
    {
        float cooldown = attack == PunchLeft ? leftPunchCooldown :
            attack == PunchRight ? rightPunchCooldown :
            attack == Stab ? stabCooldown :
            attack == Laser ? laserCooldown :
            attack == Stomp ? stompCooldown :
            Random.Range(projectileCooldownMin, Mathf.Max(projectileCooldownMin, projectileCooldownMax));
        float readyTime = Time.time + cooldown;

        if (attack == PunchLeft) leftPunchReadyTime = readyTime;
        else if (attack == PunchRight) rightPunchReadyTime = readyTime;
        else if (attack == Stab) stabReadyTime = readyTime;
        else if (attack == Laser) laserReadyTime = readyTime;
        else if (attack == Stomp) stompReadyTime = readyTime;
        else projectileReadyTime = readyTime;
    }
}
