using UnityEngine;

public class BleedEffect : MonoBehaviour
{
    Transform target;
    Vector3 localPoint;       // the wound position, relative to the target
    float endTime;
    bool stopping;
    ParticleSystem[] systems;

    void Awake()
    {
        systems = GetComponentsInChildren<ParticleSystem>();
    }

    // Called on the first hit and on every later hit of the same wound
    public void Begin(Transform newTarget, Vector3 worldPoint, float duration)
    {
        target = newTarget;
        localPoint = target.InverseTransformPoint(worldPoint);
        endTime = (duration > 0f) ? Time.time + duration : float.PositiveInfinity;
        transform.position = worldPoint;

        stopping = false;
        foreach (ParticleSystem ps in systems) ps.Play(false);
    }

    void Update()
    {
        if (!stopping)
        {
            // Stop when the time is over, or the target was destroyed / hidden (enemy died)
            bool targetGone = target == null || !target.gameObject.activeInHierarchy;

            if (targetGone || Time.time >= endTime) StopBleeding();
            else transform.position = target.TransformPoint(localPoint);   // follow the moving enemy
        }
        else if (!AnyParticleAlive())
        {
            Destroy(gameObject);   // wait until the last drop and puddle have faded
        }
    }

    void StopBleeding()
    {
        stopping = true;
        foreach (ParticleSystem ps in systems)
            ps.Stop(false, ParticleSystemStopBehavior.StopEmitting);
    }

    bool AnyParticleAlive()
    {
        foreach (ParticleSystem ps in systems)
            if (ps != null && ps.IsAlive(false)) return true;
        return false;
    }
}