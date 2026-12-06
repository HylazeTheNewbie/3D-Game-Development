using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

/// <summary>
/// The wound area. Needs a trigger collider (Box, Sphere or Capsule) covering the wound.
/// Platelets that walk inside the collider get a work spot and stay there to work.
/// WoundProgressScript reads WorkingCount to decide how fast the wound shrinks.
/// </summary>
public class WoundZoneScript : MonoBehaviour
{
    // Every active wound, so platelets can find them without searching the scene
    public static readonly List<WoundZoneScript> All = new List<WoundZoneScript>();

    [Header("Wound Area")]
    [Tooltip("The trigger collider that defines the wound (usually on the scaled rectangle). " +
             "Leave empty to use the collider on this same object.")]
    public Collider zoneCollider;

    [Header("Work Spots")]
    [Tooltip("Optional. Empty objects placed around the wound (they do NOT follow the shrinking). " +
             "If empty, spots are spread automatically and follow the wound as it shrinks.")]
    public Transform[] workSpots;
    [Range(0.1f, 0.9f)]
    [Tooltip("How far from the center platelets stand, as a fraction of the collider's size.")]
    public float ringFraction = 0.5f;

    [Header("Events (set in the Inspector)")]
    public int requiredWorkers = 3;
    public UnityEvent onWorkerArrived;        // every time a platelet starts working
    public UnityEvent onAllWorkersArrived;    // once, when requiredWorkers platelets are working

    readonly List<PlateletScript> assigned = new List<PlateletScript>();
    readonly List<PlateletScript> working = new List<PlateletScript>();
    readonly Dictionary<PlateletScript, Transform> fixedSpots = new Dictionary<PlateletScript, Transform>();
    readonly Dictionary<PlateletScript, Vector2> ringOffsets = new Dictionary<PlateletScript, Vector2>();
    bool allArrivedFired;

    public bool IsHealed { get; private set; }
    public int WorkingCount => working.Count;   // platelets working RIGHT NOW
    public Vector3 Center => zoneCollider != null ? zoneCollider.bounds.center : transform.position;

    void Reset()
    {
        zoneCollider = GetComponent<Collider>();
        if (zoneCollider != null) zoneCollider.isTrigger = true;
    }

    void Awake()
    {
        if (zoneCollider == null) zoneCollider = GetComponent<Collider>();

        if (zoneCollider == null)
        {
            Debug.LogError("[Wound] " + name + " needs a Collider (Box, Sphere or Capsule) to define the wound area.", this);
            enabled = false;
            return;
        }

        zoneCollider.isTrigger = true;   // never block the player or platelets
    }

    void OnEnable()
    {
        All.Add(this);
    }

    void OnDisable()
    {
        All.Remove(this);
    }

    // True if the position is inside the collider's shape, ignoring height.
    public bool Contains(Vector3 position)
    {
        if (IsHealed || zoneCollider == null) return false;

        position.y = zoneCollider.bounds.center.y;
        Vector3 closest = zoneCollider.ClosestPoint(position);
        return (closest - position).sqrMagnitude < 0.0001f;
    }

    // Called by WoundProgressScript when the wound is fully gone
    public void MarkHealed()
    {
        IsHealed = true;
    }

    // ---------------------------------------------------------------- Work spots

    // A platelet calls this when it reaches the wound. Returns where it should stand.
    public Vector3 AssignWorkSpot(PlateletScript platelet)
    {
        if (!assigned.Contains(platelet))
        {
            int index = assigned.Count;
            assigned.Add(platelet);

            if (workSpots != null && workSpots.Length > 0)
            {
                fixedSpots[platelet] = workSpots[index % workSpots.Length];
            }
            else
            {
                // Golden angle spreads platelets evenly without knowing how many will come.
                // The offset is stored as a fraction of the wound's size, so it shrinks with the wound.
                float angle = index * 2.39996f;
                float fraction = Mathf.Min(ringFraction + (index / 6) * 0.1f, 0.9f);
                ringOffsets[platelet] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * fraction;
            }
        }

        return GetWorkSpot(platelet);
    }

    // Where this platelet should stand right now (moves as the wound shrinks)
    public Vector3 GetWorkSpot(PlateletScript platelet)
    {
        Vector3 spot = Center;

        if (fixedSpots.TryGetValue(platelet, out Transform fixedSpot) && fixedSpot != null)
        {
            spot = fixedSpot.position;
        }
        else if (ringOffsets.TryGetValue(platelet, out Vector2 offset) && zoneCollider != null)
        {
            Vector3 extents = zoneCollider.bounds.extents;
            spot = Center + new Vector3(offset.x * extents.x, 0f, offset.y * extents.z);
        }

        if (NavMesh.SamplePosition(spot, out NavMeshHit hit, 3f, NavMesh.AllAreas))
        {
            spot = hit.position;
        }

        return spot;
    }

    // ---------------------------------------------------------------- Working platelets

    public void NotifyWorking(PlateletScript platelet)
    {
        if (working.Contains(platelet)) return;

        working.Add(platelet);
        onWorkerArrived?.Invoke();

        if (!allArrivedFired && working.Count >= requiredWorkers)
        {
            allArrivedFired = true;
            Debug.Log("[Wound] All " + requiredWorkers + " platelets are working!");
            onAllWorkersArrived?.Invoke();
        }
    }

    public void NotifyStoppedWorking(PlateletScript platelet)
    {
        working.Remove(platelet);
    }
}