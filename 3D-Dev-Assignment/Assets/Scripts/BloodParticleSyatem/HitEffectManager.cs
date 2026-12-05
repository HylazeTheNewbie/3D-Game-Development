using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class HitEffectEntry
{
    public string targetTag = "Enemy";        // which tag this entry reacts to

    public GameObject spurtPrefab;            // burst at the hit point
    public float spurtLifetime = 3f;

    public GameObject bleedPrefab;            // keeps bleeding after the hit
    [Tooltip("Seconds the wound keeps bleeding. 0 = until the target is disabled")]
    public float bleedDuration = 6f;
}

public class HitEffectManager : MonoBehaviour
{
    [Header("Used when the hit object matches no tag below")]
    public GameObject defaultImpactPrefab;
    public float defaultLifetime = 3f;

    [Header("One row per tag (Enemy, Metal, Wood...)")]
    public List<HitEffectEntry> entries = new List<HitEffectEntry>();

    // One active wound per collider (head, body...), so shots do not stack hundreds of bleeds
    readonly Dictionary<Collider, BleedEffect> activeBleeds = new Dictionary<Collider, BleedEffect>();

    public void Spawn(RaycastHit hit)
    {
        Quaternion rotation = (hit.normal != Vector3.zero)
            ? Quaternion.LookRotation(hit.normal)
            : Quaternion.identity;

        HitEffectEntry entry = FindEntry(hit.collider.transform);

        if (entry == null)
        {
            SpawnOnce(defaultImpactPrefab, hit.point + hit.normal * 0.01f, rotation, defaultLifetime);
            return;
        }

        SpawnOnce(entry.spurtPrefab, hit.point, rotation, entry.spurtLifetime);
        StartBleed(entry, hit);
    }

    // Checks the hit object, then its parents (the collider is often on a child)
    HitEffectEntry FindEntry(Transform start)
    {
        for (Transform t = start; t != null; t = t.parent)
        {
            foreach (HitEffectEntry entry in entries)
            {
                if (!string.IsNullOrEmpty(entry.targetTag) && t.tag == entry.targetTag)
                    return entry;
            }
        }
        return null;
    }

    void SpawnOnce(GameObject prefab, Vector3 position, Quaternion rotation, float lifetime)
    {
        if (prefab == null) return;
        GameObject go = Instantiate(prefab, position, rotation);
        Destroy(go, lifetime);
    }

    void StartBleed(HitEffectEntry entry, RaycastHit hit)
    {
        if (entry.bleedPrefab == null) return;

        Collider col = hit.collider;

        // Already bleeding here: move the wound to the newest hit instead of adding another
        if (activeBleeds.TryGetValue(col, out BleedEffect existing) && existing != null)
        {
            existing.Begin(col.transform, hit.point, entry.bleedDuration);
            return;
        }

        GameObject go = Instantiate(entry.bleedPrefab, hit.point, Quaternion.identity);
        BleedEffect bleed = go.GetComponent<BleedEffect>();
        if (bleed == null) bleed = go.AddComponent<BleedEffect>();

        bleed.Begin(col.transform, hit.point, entry.bleedDuration);
        activeBleeds[col] = bleed;

        if (activeBleeds.Count > 50) RemoveDeadEntries();
    }

    void RemoveDeadEntries()
    {
        List<Collider> dead = new List<Collider>();
        foreach (var pair in activeBleeds)
        {
            if (pair.Key == null || pair.Value == null) dead.Add(pair.Key);
        }
        foreach (Collider c in dead) activeBleeds.Remove(c);
    }
}