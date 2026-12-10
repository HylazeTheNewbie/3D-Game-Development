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
    [SerializeField, Min(0f)] private float cooldownSeconds = 1.5f;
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

    private bool leftPunchNext;
    private bool phaseTwoTellPlayed;
    private bool vulnerabilityTellPlayed;
    private bool deathStarted;
    private bool attackAwaitingRecovery;
    private float nextAttackTime;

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
            nextAttackTime = Time.time + cooldownSeconds;
            return;
        }

        if (Time.time < nextAttackTime) return;

        Vector3 offset = playerTarget.position - transform.position;
        offset.y = 0f;
        bool phaseTwo = health.MaxHealth > 0f &&
                        health.CurrentHealth / health.MaxHealth <= phaseTwoHealthRatio;

        animator.SetTrigger(ChooseAttack(offset.magnitude, phaseTwo));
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
        if (animator) animator.SetTrigger(Dying);
    }

    private int ChooseAttack(float distance, bool phaseTwo)
    {
        int punch = leftPunchNext ? PunchLeft : PunchRight;
        int[] choices;

        if (phaseTwo)
        {
            var options = new System.Collections.Generic.List<int>(6);
            if (distance <= punchRange) options.Add(punch);
            else options.Add(Projectile);
            if (distance <= stabRange) options.Add(Stab);
            if (distance <= stompRange) options.Add(Stomp);
            if (distance >= laserMinRange) options.Add(Laser);
            choices = options.ToArray();
        }
        else
        {
            choices = new[] { distance <= punchRange ? punch : Projectile };
        }

        int selected = choices[Random.Range(0, choices.Length)];
        if (selected == PunchLeft || selected == PunchRight)
            leftPunchNext = !leftPunchNext;
        return selected;
    }
}