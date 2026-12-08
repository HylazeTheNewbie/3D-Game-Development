using UnityEngine;
using UnityEngine.AI;

[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class BossSceneNavMeshDataLoader : MonoBehaviour
{
    [SerializeField] private NavMeshData navMeshData;
    private NavMeshDataInstance instance;

    private void OnEnable()
    {
        if (navMeshData != null && !instance.valid)
            instance = NavMesh.AddNavMeshData(navMeshData);
    }

    private void OnDisable()
    {
        if (instance.valid) instance.Remove();
    }

    public void SetNavMeshData(NavMeshData data)
    {
        if (instance.valid) instance.Remove();
        navMeshData = data;
        if (isActiveAndEnabled && navMeshData != null)
            instance = NavMesh.AddNavMeshData(navMeshData);
    }
}
