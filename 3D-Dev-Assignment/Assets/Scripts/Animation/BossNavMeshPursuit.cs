using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public sealed class BossNavMeshPursuit : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField, Min(0.05f)] private float repathInterval = 0.2f;
    [SerializeField, Min(0.01f)] private float animationDampTime = 0.12f;

    private NavMeshAgent agent;
    private Animator animator;
    private float nextRepath;
    private bool attackPaused;
    private static readonly int MoveSpeedHash = Animator.StringToHash("MoveSpeed");

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        if (target == null)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) target = player.transform;
        }
    }

    private void Update()
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;
        if (animator != null)
        {
            float speed = Mathf.Clamp(agent.velocity.magnitude, 0f, agent.speed);
            animator.SetFloat(MoveSpeedHash, speed, animationDampTime, Time.deltaTime);
        }
        if (attackPaused) return;
        if (target != null && Time.time >= nextRepath)
        {
            agent.SetDestination(target.position);
            nextRepath = Time.time + repathInterval;
        }
    }

    public void SetAttackPaused(bool paused)
    {
        attackPaused = paused;
        if (agent != null && agent.enabled && agent.isOnNavMesh)
            agent.isStopped = paused;
        if (!paused) nextRepath = 0f;
    }

    public void SetTarget(Transform value) { target = value; }
}