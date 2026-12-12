using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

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
    [SerializeField, Min(1)] private int minimumDeathAmmoPickups = 7;
    [SerializeField, Min(1)] private int maximumDeathAmmoPickups = 10;
    [SerializeField, Min(0f)] private float ammoRingInnerRadius = 12f;
    [SerializeField, Min(0f)] private float ammoRingOuterRadius = 22f;
    [SerializeField, Min(0f)] private float caveSpawnOffset = 2f;
    [SerializeField, Min(0f)] private float caveSpawnScatter = 3f;
    [SerializeField] private LayerMask spawnGroundMask = ~0;
    [SerializeField, Min(1f)] private float spawnGroundRayHeight = 100f;
    [SerializeField, Min(0.1f)] private float navMeshSnapDistance = 1.5f;
    [SerializeField, Min(0.05f)] private float maximumGroundToNavMeshHeightDifference = 0.75f;

    private const int SpawnPositionAttempts = 8;

    private readonly List<EnemyScript> livingEnemies = new List<EnemyScript>();
    private readonly List<GameObject> timedAmmoPickups = new List<GameObject>();
    private float nextSpawnerWaveTime;
    private float nextAmmoDropTime;
    private float nextBossThreshold = 0.75f;
    private int nextCaveSpawnIndex;
    private bool spawnerDead;
    private bool bossDead;
    private bool spawnerWasBelowHalfHealth;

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
        spawnerWasBelowHalfHealth = spawnerHealth && spawnerHealth.HealthPercentage <= 0.5f;
        nextSpawnerWaveTime = Time.time + (spawnerWasBelowHalfHealth
            ? Random.Range(weakenedWaveMinInterval, weakenedWaveMaxInterval)
            : normalWaveInterval);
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
        if (spawnerDead || max <= 0f) return;

        bool isBelowHalfHealth = current / max <= 0.5f;
        if (isBelowHalfHealth && !spawnerWasBelowHalfHealth)
            nextSpawnerWaveTime = Time.time + Random.Range(weakenedWaveMinInterval, weakenedWaveMaxInterval);

        spawnerWasBelowHalfHealth = isBelowHalfHealth;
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
            enemy.TakeDamage(enemy.CurrentHealth * 0.25f);
            NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();
            if (agent && agent.enabled) agent.speed *= 0.75f;
            enemy.moveSpeed *= 0.75f;
        }

        if (ammoPickupPrefab)
        {
            int rewardCount = Random.Range(minimumDeathAmmoPickups, maximumDeathAmmoPickups + 1);
            for (int i = 0; i < rewardCount; i++)
                SpawnAmmoPickup(GetAmmoRingPoint(), false);
        }
        else
        {
            Debug.LogError("[BossSceneWaveDirector] Ammo pickup prefab is not assigned; spawner death ammo reward was skipped.", this);
        }
    }

    private void HandleBossKilled(BloodyHell.Interface.DamageInfo _) => bossDead = true;

    private void SpawnWave(int count, bool useElites)
    {
        if (!basicEnemyPrefab)
        {
            Debug.LogError("[BossSceneWaveDirector] Basic enemy prefab is not assigned; wave was not spawned.", this);
            return;
        }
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

        int spawnedCount = 0;
        for (int i = 0; i < count; i++)
        {
            EnemyScript prefab = basicEnemyPrefab;
            bool elite = eliteSlots.Contains(i);
            if (elite) prefab = eliteEnemyPrefabs[Random.Range(0, eliteEnemyPrefabs.Length)];
            if (!prefab)
            {
                Debug.LogWarning("[BossSceneWaveDirector] Selected enemy prefab is missing; using the basic enemy for this slot.", this);
                prefab = basicEnemyPrefab;
            }

            if (!TryGetSpawnPoint(out Vector3 position))
                continue;

            EnemyScript enemy = Instantiate(prefab, position, Quaternion.identity);
            if (useElites)
            {
                enemy.maxHealth *= weakenedHealthMultiplier;
                enemy.moveSpeed *= weakenedSpeedMultiplier;
            }
            enemy.Initialize(null);
            livingEnemies.Add(enemy);
            spawnedCount++;
        }

        if (spawnedCount < count)
            Debug.LogWarning("[BossSceneWaveDirector] Spawned " + spawnedCount + " of " + count +
                             " requested enemies. No valid ground/NavMesh point was found at any cave or the master spawner.", this);
    }

    private bool TryGetSpawnPoint(out Vector3 spawnPosition)
    {
        spawnPosition = default;
        if (caveEntrances != null && caveEntrances.Length > 0)
        {
            int firstCave = nextCaveSpawnIndex;
            nextCaveSpawnIndex = (nextCaveSpawnIndex + 1) % caveEntrances.Length;
            for (int offset = 0; offset < caveEntrances.Length; offset++)
            {
                Transform cave = caveEntrances[(firstCave + offset) % caveEntrances.Length];
                if (TryGetCaveMouthPoint(cave, out spawnPosition))
                    return true;
            }
        }

        return TryGetCaveMouthPoint(transform, out spawnPosition);
    }

    private bool TryGetCaveMouthPoint(Transform cave, out Vector3 spawnPosition)
    {
        spawnPosition = default;
        if (!cave) return false;

        Vector3 forward = cave.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
        forward.Normalize();
        Bounds bounds = new Bounds(cave.position, Vector3.zero);
        Renderer[] renderers = cave.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return false;
        foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
        float projectedExtent = Mathf.Abs(forward.x) * bounds.extents.x + Mathf.Abs(forward.z) * bounds.extents.z;
        Vector3 lateral = Vector3.Cross(Vector3.up, forward).normalized;

        for (int attempt = 0; attempt < SpawnPositionAttempts; attempt++)
        {
            float lateralOffset = Random.Range(-caveSpawnScatter, caveSpawnScatter);
            float outwardOffset = attempt * 0.5f;
            Vector3 point = bounds.center + forward * (projectedExtent + caveSpawnOffset + outwardOffset) + lateral * lateralOffset;
            Vector3 rayOrigin = new Vector3(point.x, bounds.max.y + spawnGroundRayHeight, point.z);
            RaycastHit[] hits = Physics.RaycastAll(rayOrigin, Vector3.down, spawnGroundRayHeight + bounds.size.y + 100f,
                spawnGroundMask, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (RaycastHit hit in hits)
            {
                Transform hitTransform = hit.collider.transform;
                if (IsCaveCollider(hitTransform) || hitTransform == transform || hitTransform.IsChildOf(transform))
                    continue;

                if (!NavMesh.SamplePosition(hit.point, out NavMeshHit navHit, navMeshSnapDistance, NavMesh.AllAreas))
                    continue;
                if (Mathf.Abs(navHit.position.y - hit.point.y) > maximumGroundToNavMeshHeightDifference)
                    continue;

                spawnPosition = navHit.position;
                return true;
            }
        }

        return false;
    }

    private bool IsCaveCollider(Transform candidate)
    {
        if (caveEntrances == null) return false;
        foreach (Transform cave in caveEntrances)
            if (cave && (candidate == cave || candidate.IsChildOf(cave)))
                return true;
        return false;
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
        Vector3 lateral = Vector3.Cross(Vector3.up, forward).normalized;
        float projectedExtent = Mathf.Abs(forward.x) * bounds.extents.x + Mathf.Abs(forward.z) * bounds.extents.z;
        float lateralExtent = Mathf.Abs(lateral.x) * bounds.extents.x + Mathf.Abs(lateral.z) * bounds.extents.z;
        const float blockerDepth = 1f;
        Vector3 worldCenter = bounds.center + forward * (projectedExtent - blockerDepth * 0.5f);
        BoxCollider blocker = cave.GetComponent<BoxCollider>();
        if (!blocker) blocker = cave.gameObject.AddComponent<BoxCollider>();
        blocker.enabled = true;
        blocker.isTrigger = false;
        blocker.center = cave.InverseTransformPoint(worldCenter);
        blocker.size = new Vector3(
            (lateralExtent * 2f + 1f) / Mathf.Max(0.01f, Mathf.Abs(scale.x)),
            (bounds.size.y + 2f) / Mathf.Max(0.01f, Mathf.Abs(scale.y)),
            blockerDepth / Mathf.Max(0.01f, Mathf.Abs(scale.z)));
    }

    private void PruneTrackedObjects()
    {
        livingEnemies.RemoveAll(enemy => !enemy || !enemy.gameObject.activeInHierarchy || enemy.IsDead);
        timedAmmoPickups.RemoveAll(pickup => !pickup);
    }
}
