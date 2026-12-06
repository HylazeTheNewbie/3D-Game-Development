using System.Collections;
using System.Collections.Generic;
using BloodyHell.Interface;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(Animator), typeof(NavMeshAgent), typeof(HealthComponent))]
public sealed class BossCombatAI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform playerTarget;
    [SerializeField] private Animator animator;
    [SerializeField] private NavMeshAgent agent;
    [SerializeField] private HealthComponent health;
    [SerializeField] private BossNavMeshPursuit pursuit;

    [Header("Ranges (world units)")]
    [SerializeField, Min(1f)] private float punchRange = 6f;
    [SerializeField, Min(1f)] private float stabRange = 7f;
    [SerializeField, Min(1f)] private float stompRange = 13f;
    [SerializeField, Min(1f)] private float laserMinRange = 10f;

    [Header("Timing")]
    [SerializeField, Min(0f)] private float recoverySeconds = 0.65f;
    [SerializeField, Min(0f)] private float cooldownSeconds = 1.5f;
    [SerializeField, Min(0.05f)] private float crossfadeSeconds = 0.2f;
    [SerializeField, Min(0f)] private float priorityCrossfadeSeconds = 0.05f;
    [SerializeField, Range(0.01f, 1f)] private float phaseTwoHealthRatio = 0.55f;

    private bool attackActive;
    private bool useLeftPunch;
    private bool phaseTwoTellPlayed;
    private bool vulnerabilityTellPlayed;
    private bool deathStarted;
    private float nextAttackTime;
    private Coroutine activeActionRoutine;

    private void Awake()
    {
        if (animator == null) animator = GetComponent<Animator>();
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (health == null) health = GetComponent<HealthComponent>();
        if (pursuit == null) pursuit = GetComponent<BossNavMeshPursuit>();
        if (playerTarget == null)
        {
            var player = GameObject.Find("Player");
            if (player != null) playerTarget = player.transform;
        }
    }

    private void Update()
    {
        if (deathStarted || attackActive || health == null || !health.IsAlive || playerTarget == null)
            return;
        if (Time.time < nextAttackTime || agent == null)
            return;

        Vector3 offset = playerTarget.position - transform.position;
        offset.y = 0f;
        string state = ChooseAttack(offset.magnitude, health.MaxHealth > 0f && health.CurrentHealth / health.MaxHealth <= phaseTwoHealthRatio);
        if (!string.IsNullOrEmpty(state))
            activeActionRoutine = StartCoroutine(PlayAttack(state));
    }

    private void OnEnable()
    {
        if (health == null) return;
        health.OnHealthChanged += HandleHealthChanged;
        health.OnKilled += HandleKilled;
    }

    private void Start()
    {
        if (health != null && !health.IsAlive) HandleKilled(default);
    }

    private void OnDisable()
    {
        if (health == null) return;
        health.OnHealthChanged -= HandleHealthChanged;
        health.OnKilled -= HandleKilled;
    }

    private void HandleHealthChanged(float currentHealth, float maxHealth)
    {
        if (deathStarted || maxHealth <= 0f || currentHealth <= 0f) return;
        float ratio = currentHealth / maxHealth;
        string tell = null;

        // The lower-health tell takes precedence if one hit crosses both thresholds.
        if (ratio <= 0.1f && !vulnerabilityTellPlayed)
        {
            vulnerabilityTellPlayed = true;
            phaseTwoTellPlayed = true;
            tell = "bossWeakenedAnim";
        }
        else if (ratio <= phaseTwoHealthRatio && !phaseTwoTellPlayed)
        {
            phaseTwoTellPlayed = true;
            tell = "bossWeakenedAnim";
        }

        if (tell != null)
            InterruptWithPriorityTell(tell);
    }

    private void HandleKilled(DamageInfo info)
    {
        if (deathStarted) return;
        deathStarted = true;
        if (activeActionRoutine != null)
        {
            StopCoroutine(activeActionRoutine);
            activeActionRoutine = null;
        }
        attackActive = false;
        if (pursuit != null) pursuit.SetAttackPaused(true);
        else if (agent != null && agent.enabled && agent.isOnNavMesh) agent.isStopped = true;

        // CrossFade bypasses state exit-time conditions, so death can preempt any move.
        if (animator != null)
            animator.CrossFadeInFixedTime("bossDyingAnim", priorityCrossfadeSeconds);
    }

    private void InterruptWithPriorityTell(string stateName)
    {
        if (activeActionRoutine != null)
        {
            StopCoroutine(activeActionRoutine);
            activeActionRoutine = null;
        }
        attackActive = true;
        if (pursuit != null) pursuit.SetAttackPaused(true);
        else if (agent != null && agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
        activeActionRoutine = StartCoroutine(PlayPriorityTell(stateName));
    }

    private IEnumerator PlayPriorityTell(string stateName)
    {
        animator.CrossFadeInFixedTime(stateName, priorityCrossfadeSeconds);
        yield return null;
        AnimatorStateInfo stateInfo = animator.GetNextAnimatorStateInfo(0);
        if (!stateInfo.IsName(stateName)) stateInfo = animator.GetCurrentAnimatorStateInfo(0);
        yield return new WaitForSeconds(Mathf.Max(0.5f, stateInfo.length));

        if (deathStarted || health == null || !health.IsAlive)
        {
            activeActionRoutine = null;
            yield break;
        }

        animator.CrossFadeInFixedTime("bossIdleAnim", crossfadeSeconds);
        yield return new WaitForSeconds(crossfadeSeconds);
        if (pursuit != null) pursuit.SetAttackPaused(false);
        else if (agent != null && agent.enabled && agent.isOnNavMesh) agent.isStopped = false;
        nextAttackTime = Time.time + cooldownSeconds;
        attackActive = false;
        activeActionRoutine = null;
    }

    private string ChooseAttack(float distance, bool phaseTwo)
    {
        var choices = new List<string>();
        if (distance <= punchRange)
            choices.Add(useLeftPunch ? "bossLeftPunchAnim" : "bossRightPunchAnim");
        else
            choices.Add("bossProjectileCastAnim");

        if (phaseTwo)
        {
            if (distance <= stabRange)
                choices.Add("bossStabbingAnim");
            if (distance <= stompRange)
                choices.Add("bossJumpAnim");
            if (distance >= laserMinRange)
                choices.Add("bossLaserBeamAnim");
        }

        if (choices.Count == 0) return "bossProjectileCastAnim";
        string selected = choices[Random.Range(0, choices.Count)];
        if (selected == "bossLeftPunchAnim" || selected == "bossRightPunchAnim")
            useLeftPunch = !useLeftPunch;
        return selected;
    }

    private IEnumerator PlayAttack(string stateName)
    {
        attackActive = true;
        if (pursuit != null) pursuit.SetAttackPaused(true);
        else if (agent != null && agent.isOnNavMesh) agent.isStopped = true;

        animator.CrossFadeInFixedTime(stateName, crossfadeSeconds);
        yield return null;

        AnimatorStateInfo stateInfo = animator.GetNextAnimatorStateInfo(0);
        if (!stateInfo.IsName(stateName))
            stateInfo = animator.GetCurrentAnimatorStateInfo(0);
        float duration = Mathf.Max(0.5f, stateInfo.length);
        yield return new WaitForSeconds(duration + recoverySeconds);

        animator.CrossFadeInFixedTime("bossIdleAnim", crossfadeSeconds);
        yield return new WaitForSeconds(crossfadeSeconds);
        if (pursuit != null) pursuit.SetAttackPaused(false);
        else if (agent != null && agent.isOnNavMesh) agent.isStopped = false;
        nextAttackTime = Time.time + cooldownSeconds;
        attackActive = false;
        activeActionRoutine = null;
    }
}
