using UnityEngine;

/// <summary>
/// Put this on the large cube that blocks the way back.
/// When the wound is healed: level 2 is marked complete, a particle effect plays, then the cube is destroyed
/// and the "ToLevel1" object is switched on (it stays off while the door exists).
/// </summary>
public class DoorDestroyScript : MonoBehaviour
{
    [Header("Trigger")]
    [Tooltip("Drag the WoundProgressScript here and the door opens by itself when the wound is healed.\n" +
             "Or leave it empty and call DestroyDoor() from a UnityEvent (e.g. WoundProgressScript > On Healed).")]
    public WoundProgressScript wound;

    [Header("Way back to level 1")]
    [Tooltip("The ToLevel1 object. It is switched OFF while the door exists and switched ON when the door is destroyed.")]
    public GameObject toLevel1Object;

    [Header("Effect")]
    [Tooltip("YOUR particle prefab. It is spawned in the world, so it keeps playing after the door is gone.")]
    public GameObject destroyEffect;
    [Tooltip("Optional. Where the effect plays. Leave empty to use the center of the door.")]
    public Transform effectPoint;
    [Tooltip("Seconds between the effect starting and the door disappearing. 0 = at once.")]
    public float destroyDelay = 0.5f;

    bool opened;

    void Awake()
    {
        // Closed while the door still blocks the way
        if (toLevel1Object != null) toLevel1Object.SetActive(false);
    }

    void OnEnable()
    {
        if (wound != null && wound.onHealed != null) wound.onHealed.AddListener(DestroyDoor);
    }

    void OnDisable()
    {
        if (wound != null && wound.onHealed != null) wound.onHealed.RemoveListener(DestroyDoor);
    }

    void Start()
    {
        // In case the wound was already healed before this door existed
        if (wound != null && wound.IsHealed) DestroyDoor();
    }

    // Can also be called from any UnityEvent
    [ContextMenu("Test: destroy door")]
    public void DestroyDoor()
    {
        if (opened) return;
        opened = true;

        Level1Script.MarkLevel2Completed();   // level 2 is finished, so level 1 shows its "after level 2" state

        if (destroyEffect != null)
        {
            Vector3 position = effectPoint != null ? effectPoint.position : GetCenter();

            // Keep the prefab's own rotation (particle prefabs are often rotated to shoot upward)
            Quaternion rotation = effectPoint != null
                ? effectPoint.rotation * destroyEffect.transform.rotation
                : destroyEffect.transform.rotation;

            GameObject effect = Instantiate(destroyEffect, position, rotation);

            // Clean the effect up after its animation finishes
            ParticleSystem ps = effect.GetComponentInChildren<ParticleSystem>();
            float lifetime = ps != null ? ps.main.duration + ps.main.startLifetime.constantMax : 5f;
            Destroy(effect, lifetime);
        }

        Debug.Log("[Door] " + name + " is opening.");

        if (destroyDelay > 0f) Invoke(nameof(Finish), destroyDelay);
        else Finish();
    }

    // The door disappears and the way back opens at the same moment
    void Finish()
    {
        if (toLevel1Object != null) toLevel1Object.SetActive(true);
        Destroy(gameObject);
    }

    Vector3 GetCenter()
    {
        Collider col = GetComponent<Collider>();
        return col != null ? col.bounds.center : transform.position;
    }
}