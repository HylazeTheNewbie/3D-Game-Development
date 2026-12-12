using System;
using UnityEngine;
using UnityEngine.Pool;

public class EnemySpawnZoneScript : MonoBehaviour
{
    [Header("Enemy & Pool Settings")]
    public MonoBehaviour enemyPrefab;
    public int defaultPoolCapacity = 15;
    public int maxPoolSize = 30;
    public int maxActiveEnemies = 10;
    public float spawnInterval = 2f;

    [Header("Spawn Limits & Timing")]
    public bool limitTotalSpawns = true;
    public int maxTotalSpawns = 20;
    public float startDelay = 0f;
    public bool limitSpawnDuration = false;
    public float spawnDuration = 60f;
    public bool autoStartOnEnable = true;

    [Header("Spawn Zone")]
    public Vector3 zoneSize = new Vector3(10f, 0f, 10f);
    public LayerMask groundLayer = ~0;
    public float raycastHeight = 10f;
    public float spawnHeightOffset = 0.1f;

    ObjectPool<GameObject> enemyPool;
    Action<EnemyScript> releaseAction;
    Action<NormalEnemyScript> normalReleaseAction;
    GameObject prefabObject;
    bool isNormalEnemy;
    int activeCount;
    int totalSpawnedCount;
    float nextSpawnTime;
    float spawnerStartTime;
    bool isSpawningActive;

    public int ActiveCount => activeCount;
    public int TotalSpawnedCount => totalSpawnedCount;
    public bool IsSpawningActive => isSpawningActive;
    public bool IsAllCleared => (!isSpawningActive || (limitTotalSpawns && totalSpawnedCount >= maxTotalSpawns)) && activeCount <= 0;

    void Awake()
    {
        if (enemyPrefab == null) return;

        prefabObject = enemyPrefab.gameObject;
        isNormalEnemy = prefabObject.GetComponent<NormalEnemyScript>() != null;

        if (!isNormalEnemy && prefabObject.GetComponent<EnemyScript>() == null)
        {
            Debug.LogWarning($"{name}: enemyPrefab has neither EnemyScript nor NormalEnemyScript.", this);
            return;
        }

        enemyPool = new ObjectPool<GameObject>(
            createFunc: () => Instantiate(prefabObject, transform),
            actionOnGet: enemy =>
            {
                if (enemy != null)
                {
                    enemy.SetActive(true);
                }
            },
            actionOnRelease: enemy =>
            {
                if (enemy != null)
                {
                    enemy.SetActive(false);
                }
            },
            actionOnDestroy: enemy =>
            {
                if (enemy != null)
                {
                    Destroy(enemy);
                }
            },
            collectionCheck: false,
            defaultCapacity: defaultPoolCapacity,
            maxSize: maxPoolSize
        );

        releaseAction = enemy =>
        {
            if (enemy != null && enemyPool != null)
            {
                activeCount = Mathf.Max(0, activeCount - 1);
                enemyPool.Release(enemy.gameObject);
            }
        };

        normalReleaseAction = enemy =>
        {
            if (enemy != null && enemyPool != null)
            {
                activeCount = Mathf.Max(0, activeCount - 1);
                enemyPool.Release(enemy.gameObject);
            }
        };
    }

    void OnValidate()
    {
        if (enemyPrefab == null) return;

        GameObject go = enemyPrefab.gameObject;
        NormalEnemyScript normal = go.GetComponent<NormalEnemyScript>();
        EnemyScript enemy = go.GetComponent<EnemyScript>();

        if (normal != null && enemyPrefab != normal) enemyPrefab = normal;
        else if (normal == null && enemy != null && enemyPrefab != enemy) enemyPrefab = enemy;
        else if (normal == null && enemy == null)
        {
            Debug.LogWarning($"{name}: enemyPrefab must have EnemyScript or NormalEnemyScript.", this);
            enemyPrefab = null;
        }
    }

    void OnEnable()
    {
        if (autoStartOnEnable)
        {
            StartSpawning();
        }
    }

    void OnDestroy()
    {
        enemyPool?.Clear();
    }

    void Update()
    {
        if (enemyPool == null || !isSpawningActive) return;

        if (limitTotalSpawns && totalSpawnedCount >= maxTotalSpawns)
        {
            isSpawningActive = false;
            return;
        }

        if (limitSpawnDuration && Time.time >= spawnerStartTime + spawnDuration)
        {
            isSpawningActive = false;
            return;
        }

        if (activeCount < maxActiveEnemies && Time.time >= nextSpawnTime)
        {
            nextSpawnTime = Time.time + spawnInterval;
            SpawnEnemy();
        }
    }

    public void StartSpawning()
    {
        spawnerStartTime = Time.time;
        nextSpawnTime = Time.time + startDelay;
        isSpawningActive = true;
    }

    public void StopSpawning()
    {
        isSpawningActive = false;
    }

    public void ResetSpawner()
    {
        totalSpawnedCount = 0;
        StartSpawning();
    }

    public void SpawnEnemy()
    {
        if (enemyPool == null || activeCount >= maxActiveEnemies) return;
        if (limitTotalSpawns && totalSpawnedCount >= maxTotalSpawns) return;

        Vector3 spawnPos = GetRandomPointInZone();
        Quaternion spawnRot = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);

        GameObject enemyObj = enemyPool.Get();

        if (isNormalEnemy)
        {
            enemyObj.transform.SetPositionAndRotation(spawnPos + Vector3.up * spawnHeightOffset, spawnRot);
            enemyObj.GetComponent<NormalEnemyScript>().Initialize(normalReleaseAction);
        }
        else
        {
            enemyObj.transform.SetPositionAndRotation(spawnPos, spawnRot);
            enemyObj.GetComponent<EnemyScript>().Initialize(releaseAction);
        }
        activeCount++;
        totalSpawnedCount++;
    }

    Vector3 GetRandomPointInZone()
    {
        Vector3 halfExtents = zoneSize * 0.5f;
        Vector3 localOffset = new Vector3(
            UnityEngine.Random.Range(-halfExtents.x, halfExtents.x),
            0f,
            UnityEngine.Random.Range(-halfExtents.z, halfExtents.z)
        );

        Vector3 worldPoint = transform.TransformPoint(localOffset);
        Vector3 rayOrigin = worldPoint + Vector3.up * raycastHeight;

        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, raycastHeight * 2f, groundLayer))
        {
            return hit.point;
        }

        return worldPoint;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0f, 1f, 0.5f, 0.35f);
        Matrix4x4 oldMatrix = Gizmos.matrix;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawCube(Vector3.zero, new Vector3(zoneSize.x, 0.2f, zoneSize.z));
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(zoneSize.x, 0.2f, zoneSize.z));
        Gizmos.matrix = oldMatrix;
    }
}