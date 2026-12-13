using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Little platelet helper.
/// Waiting       : stands still until the player comes close.
/// Following     : walks after the player, keeping a small distance.
/// GoingToWound  : once it enters a WoundZoneScript area, it walks to its work spot (ignores the player now).
/// Working       : stays at the wound to work. If the wound shrinks and its spot moves away, it walks after it.
/// Finished      : the wound is healed, it just stands there.
/// Uses a NavMeshAgent if the object has one on a baked NavMesh, otherwise walks straight (like EnemyScript).
/// </summary>
public class PlateletScript : MonoBehaviour
{
    public enum State { Waiting, Following, GoingToWound, Working, Finished }

    [Header("Recruit & Follow")]
    [Tooltip("Who to follow. Leave empty to find the object tagged Player when the game starts.")]
    public Transform player;
    [Tooltip("Optional trigger collider (e.g. a SphereCollider on a child object). While the player is inside it, " +
             "the platelet starts following. Leave empty to use Recruit Range instead.")]
    public Collider recruitZone;
    public float recruitRange = 5f;          // only used when Recruit Zone is empty
    public float followDistance = 2.5f;      // how close it stays behind the player
    public float moveSpeed = 3.5f;
    public float catchUpDistance = 8f;       // farther than this, it runs faster
    public float catchUpMultiplier = 1.6f;
    public float rotateSpeed = 10f;

    [Header("Wound")]
    [Tooltip("Optional. Leave empty to use whichever wound zone it walks into.")]
    public WoundZoneScript wound;
    public float arriveDistance = 0.4f;      // how close to its work spot counts as "there"

    [Header("Ground (only used when walking without a NavMesh)")]
    [Tooltip("ON: keeps the height above the ground it has in the scene (best for a capsule whose pivot is in its middle).\n" +
             "OFF: uses Height Above Ground below.")]
    public bool keepStartHeight = true;
    public float heightAboveGround = 0f;

    [Header("Animator (optional)")]
    public string walkBool = "Walk";
    public string workBool = "Working";

    State state = State.Waiting;
    NavMeshAgent agent;
    Animator anim;
    WoundZoneScript currentWound;
    Vector3 workSpot;
    bool repositioning;
    float heightOffset;      // pivot height above the terrain
    bool hasWalkParam;
    bool hasWorkParam;

    public State CurrentState => state;

    // ---- Counting platelets (used by PlateletTaskScript)
    public static readonly List<PlateletScript> All = new List<PlateletScript>();
    public static event System.Action<PlateletScript> OnRecruited;   // fires when a platelet starts following the player

    public static int TotalCount => All.Count;

    // Every platelet that joined the player: following, walking to the wound, or already working
    public static int RecruitedCount
    {
        get
        {
            int count = 0;
            foreach (PlateletScript platelet in All)
            {
                if (platelet.state != State.Waiting) count++;
            }
            return count;
        }
    }

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        anim = GetComponentInChildren<Animator>();

        hasWalkParam = HasParameter(walkBool);
        hasWorkParam = HasParameter(workBool);
    }

    void Start()
    {
        FindPlayer();

        // Remember how high the pivot sits above the ground, so a capsule does not sink into it
        if (keepStartHeight && Terrain.activeTerrain != null)
            heightOffset = transform.position.y - TerrainHeightAt(transform.position);
        else
            heightOffset = heightAboveGround;
    }

    // If a platelet is disabled or destroyed while working, the wound must stop counting it
    void OnDisable()
    {
        All.Remove(this);
        if (state == State.Working && currentWound != null) currentWound.NotifyStoppedWorking(this);
    }

    void OnEnable()
    {
        All.Add(this);
        if (state == State.Working && currentWound != null) currentWound.NotifyWorking(this);
    }

    void FindPlayer()
    {
        if (player != null) return;

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) player = playerObj.transform;
    }

    void Update()
    {
        if (player == null)
        {
            FindPlayer();
            if (player == null) return;
        }

        switch (state)
        {
            case State.Waiting: UpdateWaiting(); break;
            case State.Following: UpdateFollowing(); break;
            case State.GoingToWound: UpdateGoingToWound(); break;
            case State.Working: UpdateWorking(); break;
        }
    }

    // ---------------------------------------------------------------- States

    void UpdateWaiting()
    {
        if (PlayerInRecruitRange())
        {
            state = State.Following;
            Debug.Log("[Platelet] " + name + " is following the player.");
            OnRecruited?.Invoke(this);
        }
    }

    void UpdateFollowing()
    {
        // Did we reach the wound?
        WoundZoneScript reached = FindReachedWound();
        if (reached != null)
        {
            currentWound = reached;
            workSpot = currentWound.AssignWorkSpot(this);
            state = State.GoingToWound;
            Debug.Log("[Platelet] " + name + " reached the wound.");
            return;
        }

        // Follow the player, run faster if far behind
        float distance = FlatDistance(transform.position, player.position);
        float speed = distance > catchUpDistance ? moveSpeed * catchUpMultiplier : moveSpeed;
        MoveTo(player.position, followDistance, speed);
    }

    void UpdateGoingToWound()
    {
        if (currentWound == null || currentWound.IsHealed)
        {
            FinishWork();
            return;
        }

        workSpot = currentWound.GetWorkSpot(this);   // the spot moves while the wound shrinks

        if (MoveTo(workSpot, arriveDistance, moveSpeed))
        {
            state = State.Working;
            repositioning = false;
            SetWorking(true);
            currentWound.NotifyWorking(this);
            Debug.Log("[Platelet] " + name + " is working at the wound.");
        }
    }

    void UpdateWorking()
    {
        if (currentWound == null || currentWound.IsHealed)
        {
            FinishWork();
            return;
        }

        // The wound shrinks, so our spot slides towards its center. Walk after it when it gets too far.
        Vector3 spot = currentWound.GetWorkSpot(this);
        float distance = FlatDistance(transform.position, spot);

        if (!repositioning && distance > arriveDistance * 3f)
        {
            repositioning = true;
            SetWorking(false);
        }

        if (repositioning)
        {
            if (MoveTo(spot, arriveDistance, moveSpeed))
            {
                repositioning = false;
                SetWorking(true);
            }
            return;
        }

        FaceTowards(currentWound.Center);   // face the middle of the wound while working
    }

    void FinishWork()
    {
        if (currentWound != null) currentWound.NotifyStoppedWorking(this);

        state = State.Finished;
        repositioning = false;
        StopMoving();
        SetWorking(false);
    }

    bool PlayerInRecruitRange()
    {
        if (recruitZone != null) return PointInsideFlat(recruitZone, player.position);
        return FlatDistance(transform.position, player.position) <= recruitRange;
    }

    // True if the point is inside the collider's shape, ignoring height
    static bool PointInsideFlat(Collider col, Vector3 point)
    {
        point.y = col.bounds.center.y;
        Vector3 closest = col.ClosestPoint(point);
        return (closest - point).sqrMagnitude < 0.0001f;
    }

    WoundZoneScript FindReachedWound()
    {
        if (wound != null)
            return wound.Contains(transform.position) ? wound : null;

        foreach (WoundZoneScript zone in WoundZoneScript.All)
        {
            if (zone.Contains(transform.position)) return zone;
        }
        return null;
    }

    // ---------------------------------------------------------------- Movement

    // Returns true when it has arrived (within stopDistance)
    bool MoveTo(Vector3 target, float stopDistance, float speed)
    {
        float distance = FlatDistance(transform.position, target);
        if (distance <= stopDistance)
        {
            StopMoving();
            return true;
        }

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.speed = speed;
            agent.isStopped = false;
            agent.SetDestination(target);
        }
        else
        {
            // No NavMesh: walk straight towards the target
            FaceTowards(target);
            Vector3 flatTarget = new Vector3(target.x, transform.position.y, target.z);
            transform.position = Vector3.MoveTowards(transform.position, flatTarget, speed * Time.deltaTime);

            if (Terrain.activeTerrain != null)
            {
                float y = TerrainHeightAt(transform.position) + heightOffset;
                transform.position = new Vector3(transform.position.x, y, transform.position.z);
            }
        }

        SetWalking(true);
        return false;
    }

    void StopMoving()
    {
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
        }
        SetWalking(false);
    }

    void FaceTowards(Vector3 target)
    {
        Vector3 dir = target - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), rotateSpeed * Time.deltaTime);
        }
    }

    static float TerrainHeightAt(Vector3 position)
    {
        Terrain terrain = Terrain.activeTerrain;
        return terrain.SampleHeight(position) + terrain.transform.position.y;
    }

    static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }

    // ---------------------------------------------------------------- Animator (safe if parameters are missing)

    bool HasParameter(string paramName)
    {
        if (anim == null || anim.runtimeAnimatorController == null || string.IsNullOrEmpty(paramName)) return false;

        foreach (AnimatorControllerParameter p in anim.parameters)
        {
            if (p.name == paramName && p.type == AnimatorControllerParameterType.Bool) return true;
        }
        return false;
    }

    void SetWalking(bool value)
    {
        if (hasWalkParam) anim.SetBool(walkBool, value);
    }

    void SetWorking(bool value)
    {
        if (hasWorkParam) anim.SetBool(workBool, value);
    }

    void OnDrawGizmosSelected()
    {
        if (recruitZone == null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, recruitRange);
        }
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, followDistance);
    }
}