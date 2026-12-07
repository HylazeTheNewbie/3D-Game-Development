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

    private static readonly int MoveSpeed = Animator.StringToHash("MoveSpeed");

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();

        if (!target)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player) target = player.transform;
        }
    }

    private void Update()
    {
        if (!agent || !agent.enabled || !agent.isOnNavMesh) return;

        bool holdForAnimation = false;
        if (animator)
        {
            float speed = Mathf.Clamp(agent.velocity.magnitude, 0f, agent.speed);
            animator.SetFloat(MoveSpeed, speed, animationDampTime, Time.deltaTime);

            holdForAnimation = animator.GetCurrentAnimatorStateInfo(0).IsTag("Stationary");
            if (animator.IsInTransition(0))
                holdForAnimation |= animator.GetNextAnimatorStateInfo(0).IsTag("Stationary");
        }

        if (agent.isStopped != holdForAnimation)
            agent.isStopped = holdForAnimation;

        if (holdForAnimation) return;
        if (target && Time.time >= nextRepath)
        {
            agent.SetDestination(target.position);
            nextRepath = Time.time + repathInterval;
        }
    }

    public void SetTarget(Transform value)
    {
        target = value;
        nextRepath = 0f;
    }
}