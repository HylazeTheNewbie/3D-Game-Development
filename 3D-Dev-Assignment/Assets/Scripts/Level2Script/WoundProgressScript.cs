using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

/// <summary>
/// Shrinks the wound while platelets work on it (more platelets = faster) and closes spawners as it shrinks.
/// The enemy type each remaining WoundSpawnerScript spawns changes by itself, because it counts the active spawners.
///
/// Hierarchy tip: do NOT put the spawners inside the scaled rectangle, or they get stretched with it.
///   WoundRoot (scale 1,1,1)    WoundProgressScript + WoundZoneScript
///   ├── WoundVisual (scaled 350,1,50, trigger BoxCollider)
///   └── Spawner1 ... Spawner5  (each with WoundSpawnerScript)
/// </summary>
public class WoundProgressScript : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Leave empty to use the WoundZoneScript on this object.")]
    public WoundZoneScript zone;
    [Tooltip("The rectangle that shrinks (the object scaled 350, 1, 50). Its X and Z scale shrink, Y stays.")]
    public Transform visual;

    [Header("Shrinking")]
    [Tooltip("Time to fully heal with ONE platelet working. 2 platelets = half the time, 3 = a third, and so on.")]
    [Min(1f)] public float secondsToHealWithOnePlatelet = 60f;

    [Header("Spawners")]
    [Tooltip("The first one in the list closes first. They close evenly: with 5, one closes every 20% of shrinking.")]
    public GameObject[] spawners;
    [Tooltip("OFF: a closed spawner is switched off completely (its enemies disappear with it).\n" +
             "ON: only stops spawning new enemies, enemies already alive stay.")]
    public bool keepLivingEnemies = false;

    [Header("Events")]
    public UnityEvent onHealed;

    [Header("Debug")]
    [Tooltip("Press the key below in Play mode to heal the wound instantly.")]
    public bool enableDebugKey = true;
    public Key debugHealKey = Key.F10;

    float remaining = 1f;        // 1 = full size, 0 = gone
    Vector3 startScale;
    int spawnersLeft;
    bool healed;

    public float Remaining => remaining;
    public int SpawnersLeft => spawnersLeft;
    public bool IsHealed => healed;

    void Start()
    {
        if (zone == null) zone = GetComponent<WoundZoneScript>();
        if (visual == null && zone != null) visual = zone.transform;

        if (zone == null || visual == null)
        {
            Debug.LogError("[WoundProgress] Needs a WoundZoneScript and a visual (the shrinking rectangle).", this);
            enabled = false;
            return;
        }

        startScale = visual.localScale;
        spawnersLeft = spawners.Length;

        foreach (GameObject spawner in spawners)
        {
            if (spawner != null && spawner.transform.IsChildOf(visual))
            {
                Debug.LogWarning("[WoundProgress] Spawner " + spawner.name + " is inside the shrinking wound object, " +
                                 "so it will be stretched and shrunk with it. Move it out (see the hierarchy tip).", this);
            }
        }
    }

    void Update()
    {
        if (healed) return;

        if (enableDebugKey && Keyboard.current != null && Keyboard.current[debugHealKey].wasPressedThisFrame)
        {
            ForceHeal();
            return;
        }

        int workers = zone.WorkingCount;
        if (workers <= 0) return;

        // 1 platelet = 1/seconds per second, 3 platelets = 3x faster
        Progress(workers * Time.deltaTime / secondsToHealWithOnePlatelet);
    }

    void Progress(float amount)
    {
        remaining = Mathf.Max(0f, remaining - amount);

        UpdateSpawners();

        if (remaining <= 0f)
        {
            Heal();
            return;
        }

        float f = Mathf.Max(remaining, 0.001f);
        visual.localScale = new Vector3(startScale.x * f, startScale.y, startScale.z * f);
    }

    void UpdateSpawners()
    {
        // 5 spawners: 100%-81% -> 5, 80%-61% -> 4, ... 20%-1% -> 1, 0% -> 0
        int shouldRemain = Mathf.CeilToInt(remaining * spawners.Length);

        while (spawnersLeft > shouldRemain)
        {
            CloseNextSpawner();
        }
    }

    void CloseNextSpawner()
    {
        int index = spawners.Length - spawnersLeft;
        spawnersLeft--;

        GameObject spawner = spawners[index];
        if (spawner != null)
        {
            if (keepLivingEnemies)
            {
                // Only stop spawning. The spawner script is disabled, so it leaves the active spawner count too.
                WoundSpawnerScript script = spawner.GetComponentInChildren<WoundSpawnerScript>(true);
                if (script != null) script.enabled = false;
            }
            else
            {
                spawner.SetActive(false);
            }
        }

        Debug.Log("[WoundProgress] Spawner " + (index + 1) + " closed. Spawners left: " + spawnersLeft);
    }

    void Heal()
    {
        healed = true;
        zone.MarkHealed();
        visual.gameObject.SetActive(false);

        Debug.Log("[WoundProgress] Wound healed!");
        onHealed?.Invoke();
    }

    // Heals the wound at once: closes every spawner, hides the wound and fires On Healed
    [ContextMenu("Debug: heal instantly")]
    public void ForceHeal()
    {
        if (!Application.isPlaying || healed) return;

        Debug.Log("[WoundProgress] Debug: healing the wound instantly.");
        Progress(remaining);
    }

    // Right-click the component header in Play mode to test without platelets
    [ContextMenu("Debug: shrink 20%")]
    void DebugShrink()
    {
        if (Application.isPlaying && !healed) Progress(0.2f);
    }
}
