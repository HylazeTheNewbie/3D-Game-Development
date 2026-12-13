using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerSpawnPointScript : MonoBehaviour
{
    public static string PendingSpawnId;

    [Tooltip("Must match the spawn point ID given to SceneLoader.")]
    public string spawnId;
    [Tooltip("Used when no spawn point ID was given.")]
    public bool isDefault;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Init()
    {
        PendingSpawnId = null;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        string id = PendingSpawnId;
        PendingSpawnId = null;

        PlayerSpawnPointScript target = null;
        PlayerSpawnPointScript[] points = FindObjectsByType<PlayerSpawnPointScript>(FindObjectsSortMode.None);

        foreach (PlayerSpawnPointScript p in points)
        {
            if (!string.IsNullOrEmpty(id) && p.spawnId == id)
            {
                target = p;
                break;
            }
        }

        if (target == null && !string.IsNullOrEmpty(id))
        {
            Debug.LogWarning($"PlayerSpawnPointScript: no spawn point with ID \"{id}\" in scene {scene.name}. Using default.");
        }

        if (target == null)
        {
            foreach (PlayerSpawnPointScript p in points)
            {
                if (p.isDefault)
                {
                    target = p;
                    break;
                }
            }
        }

        if (target != null)
        {
            target.MovePlayerHere();
        }
    }

    public void MovePlayerHere()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogWarning("PlayerSpawnPointScript: no object tagged Player found.");
            return;
        }

        CharacterController cc = player.GetComponent<CharacterController>();
        Rigidbody rb = player.GetComponent<Rigidbody>();

        if (cc != null) cc.enabled = false;

        player.transform.SetPositionAndRotation(transform.position, transform.rotation);

        if (rb != null)
        {
            rb.position = transform.position;
            rb.rotation = transform.rotation;
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }

        if (cc != null) cc.enabled = true;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = isDefault ? Color.yellow : Color.cyan;
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.1f, 0.3f);
        Gizmos.DrawLine(transform.position + Vector3.up * 0.1f, transform.position + Vector3.up * 0.1f + transform.forward * 0.8f);
    }
}
