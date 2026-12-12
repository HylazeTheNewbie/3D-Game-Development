using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Coordinates BossScene enemy waves, cave-mouth spawn points, and ammo drops.</summary>
public sealed class BossSceneWaveDirector : MonoBehaviour
{
    [Header("Required references")]
    [SerializeField] private HealthComponent spawnerHealth;
    [SerializeField] private HealthComponent bossHealth;
    [SerializeField] private PlayerCombatHealth playerHealth;
    [SerializeField] private EnemyScript basicEnemyPrefab;
    [SerializeField] private EnemyScript[] eliteEnemyPrefabs;
    [SerializeField] private GameObject ammoPickupPrefab;
    [SerializeField] private Transform[] caveEntrances;

    [Header("Normal and weakened waves")]
    [SerializeField, Min(1f)] private float normalWaveInterval = 30f;
    [SerializeField, Min(1f)] private float weakenedWaveMinInterval = 25f;
    [SerializeField, Min(1f)] private float weakenedWaveMaxInterval = 30f;
    [SerializeField, Min(1)] private int normalWaveCount = 5;
    [SerializeField, Min(1)] private int weakenedWaveMinCount = 5;
    [SerializeField, Min(1)] private int weakenedWaveMaxCount = 6;
    [SerializeField, Range(0f, 1f)] private float eliteChance = 0.15f;
    [SerializeField, Min(0f)] private float weakenedHealthMultiplier = 1.15f;
    [SerializeField, Min(0f)] private float weakenedSpeedMultiplier = 1.15f;

    [Header("Boss threshold waves")]
    [SerializeField, Min(1)] private int bossWaveMinCount = 5;
    [SerializeField, Min(1)] private int bossWaveMaxCount = 8;

    [Header("Ammo drops")]
    [SerializeField, Min(1f)] private float ammoDropMinInterval = 25f;
    [SerializeField, Min(1f)] private float ammoDropMaxInterval = 30f;
    [SerializeField, Min(1)] private int maxTimedAmmoPickups = 5;
    [SerializeField, Min(0f)] private float ammoRingInnerRadius = 12f;
    [SerializeField, Min(0f)] private float ammoRingOuterRadius = 22f;
    [SerializeField, Min(0f)] private float caveSpawnOffset = 2f;
    [SerializeField, Min(0f)] private float caveSpawnScatter = 3f;

    private readonly List<EnemyScript> livingEnemies = new List<EnemyScript>();
    private readonly List<GameObject> timedAmmoPickups = new List<GameObject>();
    private float nextSpawnerWaveTime;
    private float nextAmmoDropTime;
    private float nextBossThreshold = 0.75f;
    private int nextCaveSpawnIndex;
    private bool spawnerDead;
    private bool bossDead;

    private void Awake()
    {
        if (!spawnerHealth) spawnerHealth = GetComponent<HealthComponent>();
        if (!bossHealth)
        {
            GameObject boss = GameObject.Find("BossMutant");
            if (boss) bossHealth = boss.GetComponent<HealthComponent>();
        }
        if (!playerHealth) playerHealth = FindFirstObjectByType<PlayerCombatHealth>();
        if (caveEntrances == null || caveEntrances.Length == 0)
        {
            var found = new List<Transform>();
            for (int i = 1; i <= 7; i++)
            {
                GameObject cave = GameObject.Find("FibrinCave_" + i);
                if (cave) found.Add(cave.transform);
            }
            caveEntrances = found.ToArray();
        }
        foreach (Transform cave in caveEntrances)
            if (cave) EnsureCaveCollision(cave);
    }

    private void OnEnable()
    {
        if (spawnerHealth)
        {
            spawnerHealth.OnKilled += HandleSpawnerKilled;
            spawnerHealth.OnHealthChanged += HandleSpawnerHealthChanged;
        }
        if (bossHealth)
        {
            bossHealth.OnKilled += HandleBossKilled;
            bossHealth.OnHealthChanged += HandleBossHealthChanged;
        }
    }

    private void Start()
    {
        nextSpawnerWaveTime = Time.time + normalWaveInterval;
        nextAmmoDropTime = Time.time + Random.Range(ammoDropMinInterval, ammoDropMaxInterval);
    }

    private void OnDisable()
    {
        if (spawnerHealth)
        {
            spawnerHealth.OnKilled -= HandleSpawnerKilled;
            spawnerHealth.OnHealthChanged -= HandleSpawnerHealthChanged;
        }
        if (bossHealth)
        {
            bossHealth.OnKilled -= HandleBossKilled;
            bossHealth.OnHealthChanged -= HandleBossHealthChanged;
        }
    }

    private void Update()
    {
        PruneTrackedObjects();
        if (!spawnerDead && Time.time >= nextSpawnerWaveTime)
        {
            bool weakened = spawnerHealth && spawnerHealth.HealthPercentage <= 0.5f;
            int count = weakened
                ? Random.Range(weakenedWaveMinCount, weakenedWaveMaxCount + 1)
                : normalWaveCount;
            SpawnWave(count, weakened);
            nextSpawnerWaveTime = Time.time + (weakened
                ? Random.Range(weakenedWaveMinInterval, weakenedWaveMaxInterval)
                : normalWaveInterval);
        }

        if (!(spawnerDead && bossDead) && Time.time >= nextAmmoDropTime)
        {
            if (timedAmmoPickups.Count < maxTimedAmmoPickups)
                SpawnAmmoPickup(GetAmmoRingPoint(), true);
            nextAmmoDropTime = Time.time + Random.Range(ammoDropMinInterval, ammoDropMaxInterval);
        }
    }

    private void HandleSpawnerHealthChanged(float current, float max)
    {
        if (!spawnerDead && max > 0f && current / max <= 0.5f && nextSpawnerWaveTime > Time.time + weakenedWaveMaxInterval)
            nextSpawnerWaveTime = Time.time + Random.Range(weakenedWaveMinInterval, weakenedWaveMaxInterval);
    }

    private void HandleBossHealthChanged(float current, float max)
    {
        if (max <= 0f) return;
        float ratio = current / max;
        while (nextBossThreshold >= 0f && ratio <= nextBossThreshold)
        {
            SpawnWave(Random.Range(bossWaveMinCount, bossWaveMaxCount + 1),
                spawnerHealth && spawnerHealth.HealthPercentage <= 0.5f);
            nextBossThreshold -= 0.25f;
        }
    }

    private void HandleSpawnerKilled(BloodyHell.Interface.DamageInfo _)
    {
        if (spawnerDead) return;
        spawnerDead = true;
        foreach (EnemyScript enemy in livingEnemies)
        {
            if (!enemy || enemy.IsDead) continue;
            enemy.takeDamage(enemy.CurrentHealth * 0.25f);
            NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();
            if (agent && agent.enabled) agent.speed *= 0.75f;
            enemy.moveSpeed *= 0.75f;
        }

    }

    private void HandleBossKilled(BloodyHell.Interface.DamageInfo _) => bossDead = true;

    private void SpawnWave(int count, bool useElites)
    {
        if (!basicEnemyPrefab) return;
        int eliteCount = 0;
        if (useElites && eliteEnemyPrefabs != null && eliteEnemyPrefabs.Length > 0)
        {
            for (int i = 0; i < count; i++)
                if (Random.value < eliteChance) eliteCount++;
            eliteCount = Mathf.Clamp(eliteCount, 1, Mathf.Min(3, count));
        }

        List<int> eliteSlots = new List<int>();
        while (eliteSlots.Count < eliteCount)
        {
            int slot = Random.Range(0, count);
            if (!eliteSlots.Contains(slot)) eliteSlots.Add(slot);
        }

        for (int i = 0; i < count; i++)
        {
            EnemyScript prefab = basicEnemyPrefab;
            bool elite = eliteSlots.Contains(i);
            if (elite) prefab = eliteEnemyPrefabs[Random.Range(0, eliteEnemyPrefabs.Length)];
            if (!prefab) continue;

            Transform cave = caveEntrances != null && caveEntrances.Length > 0
                ? caveEntrances[nextCaveSpawnIndex++ % caveEntrances.Length]
                : transform;
            Vector3 position = GetCaveMouthPoint(cave, false);
            EnemyScript enemy = Instantiate(prefab, position, Quaternion.identity);
            if (useElites)
            {
                enemy.maxHealth *= weakenedHealthMultiplier;
                enemy.moveSpeed *= weakenedSpeedMultiplier;
            }
            enemy.Initialize(null);
            livingEnemies.Add(enemy);
        }
    }

    private Vector3 GetCaveMouthPoint(Transform cave, bool scatter)
    {
        Vector3 forward = cave.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
        forward.Normalize();
        Bounds bounds = new Bounds(cave.position, Vector3.zero);
        Renderer[] renderers = cave.GetComponentsInChildren<Renderer>();
        foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
        float projectedExtent = Mathf.Abs(forward.x) * bounds.extents.x + Mathf.Abs(forward.z) * bounds.extents.z;
        Vector3 point = bounds.center + forward * (projectedExtent + caveSpawnOffset);
        if (scatter) point += Random.insideUnitSphere * 2f;
        else point += Random.insideUnitSphere * caveSpawnScatter;
        point.y = bounds.max.y + 10f;
        if (Physics.Raycast(point, Vector3.down, out RaycastHit hit, 1000f, ~0, QueryTriggerInteraction.Ignore))
            point = hit.point;
        if (NavMesh.SamplePosition(point, out NavMeshHit navHit, 8f, NavMesh.AllAreas))
            point = navHit.position;
        return point;
    }

    private Vector3 GetAmmoRingPoint()
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float radius = Random.Range(ammoRingInnerRadius, Mathf.Max(ammoRingInnerRadius, ammoRingOuterRadius));
        Vector3 point = transform.position + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
        point.y += 100f;
        if (Physics.Raycast(point, Vector3.down, out RaycastHit hit, 500f, ~0, QueryTriggerInteraction.Ignore))
            return hit.point + Vector3.up * 0.5f;
        return transform.position + new Vector3(Mathf.Cos(angle) * radius, 0.5f, Mathf.Sin(angle) * radius);
    }

    private void SpawnAmmoPickup(Vector3 position, bool timed)
    {
        if (!ammoPickupPrefab) return;
        GameObject pickup = Instantiate(ammoPickupPrefab, position, Quaternion.identity);
        if (timed) timedAmmoPickups.Add(pickup);
    }

    private Vector3 GetGroundPointNear(Vector3 center, Vector2 offset)
    {
        Vector3 point = center + new Vector3(offset.x, 100f, offset.y);
        return Physics.Raycast(point, Vector3.down, out RaycastHit hit, 500f, ~0, QueryTriggerInteraction.Ignore)
            ? hit.point + Vector3.up * 0.5f
            : center + new Vector3(offset.x, 0.5f, offset.y);
    }

    private void EnsureCaveCollision(Transform cave)
    {
        Renderer[] renderers = cave.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);

        foreach (MeshFilter meshFilter in cave.GetComponentsInChildren<MeshFilter>())
        {
            if (meshFilter.sharedMesh == null || meshFilter.GetComponent<Collider>()) continue;
            MeshCollider meshCollider = meshFilter.gameObject.AddComponent<MeshCollider>();
            meshCollider.sharedMesh = meshFilter.sharedMesh;
            meshCollider.convex = false;
        }

        NavMeshObstacle navObstacle = cave.GetComponent<NavMeshObstacle>();
        if (!navObstacle) navObstacle = cave.gameObject.AddComponent<NavMeshObstacle>();
        Vector3 scale = cave.lossyScale;
        navObstacle.shape = NavMeshObstacleShape.Box;
        navObstacle.center = cave.InverseTransformPoint(bounds.center);
        navObstacle.size = new Vector3(
            bounds.size.x / Mathf.Max(0.01f, Mathf.Abs(scale.x)),
            bounds.size.y / Mathf.Max(0.01f, Mathf.Abs(scale.y)),
            bounds.size.z / Mathf.Max(0.01f, Mathf.Abs(scale.z)));
        navObstacle.carving = true;

        Vector3 forward = cave.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
        forward.Normalize();
        float projectedExtent = Mathf.Abs(forward.x) * bounds.extents.x + Mathf.Abs(forward.z) * bounds.extents.z;
        Vector3 worldCenter = bounds.center + forward * projectedExtent * 0.35f;
        if (!cave.GetComponent<BoxCollider>())
        {
            BoxCollider blocker = cave.gameObject.AddComponent<BoxCollider>();
            blocker.center = cave.InverseTransformPoint(worldCenter);
            blocker.size = new Vector3(
                bounds.size.x * 0.55f / Mathf.Max(0.01f, Mathf.Abs(scale.x)),
                bounds.size.y * 0.55f / Mathf.Max(0.01f, Mathf.Abs(scale.y)),
                0.5f / Mathf.Max(0.01f, Mathf.Abs(scale.z)));
        }
    }

    private void PruneTrackedObjects()
    {
        livingEnemies.RemoveAll(enemy => !enemy || !enemy.gameObject.activeInHierarchy || enemy.IsDead);
        timedAmmoPickups.RemoveAll(pickup => !pickup);
    }
}
