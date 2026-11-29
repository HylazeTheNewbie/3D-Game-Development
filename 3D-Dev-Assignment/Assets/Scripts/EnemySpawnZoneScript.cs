using System;
using UnityEngine;
using UnityEngine.Pool;

public class EnemySpawnZoneScript : MonoBehaviour
{
    [Header("Enemy & Pool Settings")]
    public EnemyScript enemyPrefab;
    public int defaultPoolCapacity = 15;
    public int maxPoolSize = 30;
    public int maxActiveEnemies = 10;
    public float spawnInterval = 2f;

    [Header("Spawn Zone")]
    public Vector3 zoneSize = new Vector3(10f, 0f, 10f);
    public LayerMask groundLayer = ~0;
    public float raycastHeight = 10f;

    ObjectPool<EnemyScript> enemyPool;
    Action<EnemyScript> releaseAction;
    int activeCount;
    float nextSpawnTime;

    void Awake()
    {
        if (enemyPrefab == null) return;

        enemyPool = new ObjectPool<EnemyScript>(
            createFunc: () => Instantiate(enemyPrefab, transform),
            actionOnGet: enemy =>
            {
                if (enemy != null)
                {
                    enemy.gameObject.SetActive(true);
                }
            },
            actionOnRelease: enemy =>
            {
                if (enemy != null)
                {
                    enemy.gameObject.SetActive(false);
                }
            },
            actionOnDestroy: enemy =>
            {
                if (enemy != null)
                {
                    Destroy(enemy.gameObject);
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
                enemyPool.Release(enemy);
            }
        };
    }

    void OnDestroy()
    {
        enemyPool?.Clear();
    }

    void Update()
    {
        if (enemyPool == null) return;

        if (activeCount < maxActiveEnemies && Time.time >= nextSpawnTime)
        {
            nextSpawnTime = Time.time + spawnInterval;
            SpawnEnemy();
        }
    }

    public void SpawnEnemy()
    {
        if (enemyPool == null || activeCount >= maxActiveEnemies) return;

        Vector3 spawnPos = GetRandomPointInZone();
        Quaternion spawnRot = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);

        EnemyScript enemy = enemyPool.Get();
        enemy.transform.SetPositionAndRotation(spawnPos, spawnRot);
        enemy.Initialize(releaseAction);
        activeCount++;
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