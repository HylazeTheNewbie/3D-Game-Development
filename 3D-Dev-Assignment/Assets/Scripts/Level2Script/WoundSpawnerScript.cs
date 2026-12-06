using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// Enemy spawner for the wound. Has 3 enemy pools (one per enemy type).
/// Which type spawns depends on how many WoundSpawnerScripts are still active in the scene:
///   Enemy 1: Enemy 1 Min Spawners or more active (default 5)
///   Enemy 2: Enemy 2 Min Spawners or more active (default 3)
///   Enemy 3: fewer than that
/// Make the 3 enemies stronger by giving each prefab higher stats in its EnemyScript.
/// </summary>
public class WoundSpawnerScript : MonoBehaviour
{
    // Every active spawner. Closing a spawner (SetActive false) removes it from this list automatically.
    public static readonly List<WoundSpawnerScript> All = new List<WoundSpawnerScript>();

    [Header("Enemy types (one pool each)")]
    public EnemyScript enemy1;
    public EnemyScript enemy2;
    public EnemyScript enemy3;

    [Header("Which enemy spawns")]
    public int enemy1MinSpawners = 5;   // Enemy 1 while this many spawners (or more) are active
    public int enemy2MinSpawners = 3;   // Enemy 2 while this many (or more); below that, Enemy 3

    [Header("Spawning")]
    public float spawnInterval = 2f;    // seconds before each spawn
    public int maxActiveEnemies = 10;   // alive at the same time from this spawner

    [Header("Spawn Area")]
    public Vector3 zoneSize = new Vector3(10f, 0f, 10f);
    public LayerMask groundLayer = ~0;
    public float raycastHeight = 10f;

    ObjectPool<EnemyScript>[] pools = new ObjectPool<EnemyScript>[3];
    Action<EnemyScript>[] releaseActions = new Action<EnemyScript>[3];
    int activeCount;
    float nextSpawnTime;

    void Awake()
    {
        EnemyScript[] prefabs = { enemy1, enemy2, enemy3 };

        for (int i = 0; i < prefabs.Length; i++)
        {
            if (prefabs[i] == null)
            {
                Debug.LogWarning("[WoundSpawner] " + name + ": Enemy " + (i + 1) + " is not assigned.", this);
                continue;
            }

            ObjectPool<EnemyScript> pool = CreatePool(prefabs[i]);
            pools[i] = pool;

            // An enemy calls this when it dies, to go back to its own pool
            releaseActions[i] = enemy =>
            {
                if (enemy == null) return;
                activeCount = Mathf.Max(0, activeCount - 1);
                pool.Release(enemy);
            };
        }
    }

    ObjectPool<EnemyScript> CreatePool(EnemyScript prefab)
    {
        return new ObjectPool<EnemyScript>(
            createFunc: () => Instantiate(prefab, transform),
            actionOnGet: enemy => enemy.gameObject.SetActive(true),
            actionOnRelease: enemy => enemy.gameObject.SetActive(false),
            actionOnDestroy: enemy => Destroy(enemy.gameObject),
            collectionCheck: false,
            defaultCapacity: 10,
            maxSize: 30
        );
    }

    void OnEnable()
    {
        All.Add(this);
    }

    void OnDisable()
    {
        All.Remove(this);
    }

    void Update()
    {
        if (activeCount >= maxActiveEnemies || Time.time < nextSpawnTime) return;

        nextSpawnTime = Time.time + spawnInterval;
        Spawn();
    }

    void Spawn()
    {
        int type = PickType();
        if (pools[type] == null) return;

        EnemyScript enemy = pools[type].Get();
        enemy.transform.SetPositionAndRotation(
            GetRandomPoint(),
            Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));
        enemy.Initialize(releaseActions[type]);
        activeCount++;
    }

    // 0 = Enemy 1, 1 = Enemy 2, 2 = Enemy 3
    int PickType()
    {
        int activeSpawners = All.Count;

        if (activeSpawners >= enemy1MinSpawners) return 0;
        if (activeSpawners >= enemy2MinSpawners) return 1;
        return 2;
    }

    Vector3 GetRandomPoint()
    {
        Vector3 half = zoneSize * 0.5f;
        Vector3 local = new Vector3(
            UnityEngine.Random.Range(-half.x, half.x),
            0f,
            UnityEngine.Random.Range(-half.z, half.z));

        Vector3 world = transform.TransformPoint(local);
        Vector3 origin = world + Vector3.up * raycastHeight;

        // Ignore trigger colliders (like the wound area), so enemies land on real ground
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, raycastHeight * 2f, groundLayer, QueryTriggerInteraction.Ignore))
        {
            return hit.point;
        }

        return world;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.4f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawCube(Vector3.zero, new Vector3(zoneSize.x, 0.2f, zoneSize.z));
    }
}
