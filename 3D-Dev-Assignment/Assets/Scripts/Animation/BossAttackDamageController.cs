using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class BossAttackDamageController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerCombatHealth player;
    private PlayerStateScript playerState;
    [SerializeField] private BossLaserVisual laserVisual;

    [Header("Damage")]
    [SerializeField, Min(0f)] private float punchDamage = 12f;
    [SerializeField, Min(0f)] private float stabDamage = 20f;
    [SerializeField, Min(0f)] private float projectileDamage = 16f;
    [SerializeField, Min(0f)] private float stompDamage = 22f;
    [SerializeField, Min(0f)] private float laserDamage = 4f;

    [Header("Ranges")]
    [SerializeField, Min(0.1f)] private float punchRange = 6f;
    [SerializeField, Min(0.1f)] private float stabRange = 7f;
    [SerializeField, Min(0.1f)] private float stompRadius = 5f;
    [SerializeField, Min(0.1f)] private float projectileRadius = 2.5f;
    [SerializeField, Min(0.1f)] private float laserWidth = 1.2f;
    [SerializeField, Min(0f)] private float playerAimHeight = 1f;

    [Header("Timing")]
    [SerializeField, Min(0f)] private float damageGracePeriod = 0.65f;
    [SerializeField, Min(0.05f)] private float laserTickInterval = 0.65f;
    [SerializeField, Min(0f)] private float projectileFlightDuration = 0.8f;

    private float nextDamageTime;
    private float nextLaserTick;

    private void Awake()
    {
        if (!player && GameObject.FindGameObjectWithTag("Player"))
            player = GameObject.FindGameObjectWithTag("Player").GetComponent<PlayerCombatHealth>();

        if (!playerState && player)
        {
            playerState = player.GetComponent<PlayerStateScript>();
            if (!playerState) playerState = player.GetComponentInParent<PlayerStateScript>();
            if (!playerState) playerState = player.GetComponentInChildren<PlayerStateScript>(true);
        }
        if (!playerState) playerState = PlayerStateScript.Instance;
        if (!laserVisual) laserVisual = GetComponent<BossLaserVisual>();
    }

    private void Update()
    {
        if (!player || !player.IsAlive || !laserVisual || !laserVisual.IsActive) return;
        if (Time.time < nextLaserTick || !laserVisual.TryGetBeamSegment(out Vector3 start, out Vector3 end)) return;

        Vector3 target = player.transform.position + Vector3.up * playerAimHeight;
        Vector3 beam = end - start;
        float t = Mathf.Clamp01(Vector3.Dot(target - start, beam) / Mathf.Max(0.001f, beam.sqrMagnitude));
        if (Vector3.Distance(target, start + beam * t) > laserWidth) return;

        nextLaserTick = Time.time + laserTickInterval;
        ApplyDamage(laserDamage);
    }

    public void BossDamagePunchImpact() => TryMeleeHit(punchRange, punchDamage);
    public void BossDamageStabImpact() => TryMeleeHit(stabRange, stabDamage);

    public void BossDamageStompImpact()
    {
        if (!player || !player.IsAlive) return;
        Vector3 delta = player.transform.position - transform.position;
        delta.y = 0f;
        if (delta.magnitude <= stompRadius) ApplyDamage(stompDamage);
    }

    public void BossDamageProjectileRelease()
    {
        if (player && player.IsAlive)
            StartCoroutine(ProjectileImpact(player.transform.position));
    }

    private IEnumerator ProjectileImpact(Vector3 landingPoint)
    {
        yield return new WaitForSeconds(projectileFlightDuration);
        if (!player || !player.IsAlive) yield break;

        Vector3 playerPoint = player.transform.position;
        playerPoint.y = landingPoint.y;
        if (Vector3.Distance(playerPoint, landingPoint) <= projectileRadius)
            ApplyDamage(projectileDamage);
    }

    private void TryMeleeHit(float range, float damage)
    {
        if (!player || !player.IsAlive) return;
        Vector3 direction = player.transform.position - transform.position;
        direction.y = 0f;

        Vector3 forward = transform.forward;
        forward.y = 0f;
        if (direction.magnitude <= range && Vector3.Angle(forward, direction) <= 85f)
            ApplyDamage(damage);
    }

    private void ApplyDamage(float amount)
    {
        if (!playerState || playerState.IsDead || (player && !player.IsAlive) || Time.time < nextDamageTime) return;
        nextDamageTime = Time.time + damageGracePeriod;
        playerState.TakeDamage(amount);
    }
}