using UnityEngine;

/// <summary>
/// Put this on the large cube that blocks the way back.
/// When the wound is healed it plays a particle effect, then the cube is destroyed.
/// </summary>
public class DoorDestroyScript : MonoBehaviour
{
    [Header("Trigger")]
    [Tooltip("Drag the WoundProgressScript here and the door opens by itself when the wound is healed.\n" +
             "Or leave it empty and call DestroyDoor() from a UnityEvent (e.g. WoundProgressScript > On Healed).")]
    public WoundProgressScript wound;

    [Header("Effect")]
    [Tooltip("YOUR particle prefab. It is spawned in the world, so it keeps playing after the door is gone.")]
    public GameObject destroyEffect;
    [Tooltip("Optional. Where the effect plays. Leave empty to use the center of the door.")]
    public Transform effectPoint;
    [Tooltip("Seconds between the effect starting and the door disappearing. 0 = at once.")]
    public float destroyDelay = 0.5f;

    bool opened;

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
        Destroy(gameObject, destroyDelay);
    }

    Vector3 GetCenter()
    {
        Collider col = GetComponent<Collider>();
        return col != null ? col.bounds.center : transform.position;
    }
}