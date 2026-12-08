using System.Collections.Generic;
using UnityEngine;

public class RandomBoxScript : MonoBehaviour
{
    [Header("1. Random Drop Prefabs (1 of 3)")]
    public GameObject ammoPrefab;
    public GameObject healthPrefab;
    public GameObject expPrefab;

    [Header("2. Spawn & Box Disappear")]
    public Vector3 spawnOffset = new Vector3(0f, 0.5f, 0f);
    public bool snapToGround = true;
    [Tooltip("True = Destroy box immediately, False = SetActive(false)")]
    public bool destroyOnOpen = true;
    [Tooltip("Optional: drag Prompt Panel here so the [F] UI hides cleanly when the box disappears")]
    public GameObject promptPanel;

    [Header("3. Optional VFX & Audio")]
    public GameObject openEffectPrefab;
    public AudioClip openSound;
    [Range(0f, 1f)] public float openVolume = 0.8f;

    private bool _isOpened;

    // 在 Interactable 的交互事件里绑定这个方法
    public void OpenBox()
    {
        if (_isOpened) return;

        GameObject chosenPrefab = PickRandomPrefab();
        if (chosenPrefab == null) return;

        _isOpened = true;

        Vector3 spawnPos = transform.position + spawnOffset;
        if (snapToGround && Physics.Raycast(transform.position + Vector3.up * 1.5f, Vector3.down, out RaycastHit hit, 5f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform.root != transform.root)
            {
                spawnPos = hit.point + new Vector3(0f, spawnOffset.y, 0f);
            }
        }

        Instantiate(chosenPrefab, spawnPos, Quaternion.identity);

        if (openEffectPrefab != null)
        {
            Instantiate(openEffectPrefab, transform.position + spawnOffset, Quaternion.identity);
        }

        if (openSound != null)
        {
            AudioSource.PlayClipAtPoint(openSound, transform.position, openVolume);
        }

        if (promptPanel != null)
        {
            promptPanel.SetActive(false);
        }

        if (destroyOnOpen)
        {
            Destroy(gameObject);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    private GameObject PickRandomPrefab()
    {
        List<GameObject> pool = new List<GameObject>(3);
        if (ammoPrefab != null) pool.Add(ammoPrefab);
        if (healthPrefab != null) pool.Add(healthPrefab);
        if (expPrefab != null) pool.Add(expPrefab);

        if (pool.Count == 0) return null;
        return pool[Random.Range(0, pool.Count)];
    }
}