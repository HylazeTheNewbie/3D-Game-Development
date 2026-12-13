using UnityEngine;
using UnityEngine.Events;

public class KeyCollectScript : MonoBehaviour
{
    [Header("Collection Settings")]
    public string playerTag = "Player";
    public bool collectOnTrigger = true;
    public AudioClip collectSound;

    [Header("Events")]
    public UnityEvent onKeyCollected;

    bool isCollected;

    void OnEnable()
    {
        isCollected = Level1Script.hasGateKey;
    }

    void OnTriggerEnter(Collider other)
    {
        TryCollectFrom(other);
    }

    void OnTriggerStay(Collider other)
    {
        TryCollectFrom(other);
    }

    void TryCollectFrom(Collider other)
    {
        if (!collectOnTrigger || isCollected) return;

        if (IsPlayerCollider(other))
        {
            CollectKey();
        }
    }

    bool IsPlayerCollider(Collider other)
    {
        if (other.CompareTag(playerTag)) return true;

        if (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag(playerTag)) return true;

        Transform t = other.transform.parent;
        while (t != null)
        {
            if (t.CompareTag(playerTag)) return true;
            t = t.parent;
        }

        return false;
    }

    public void CollectKey()
    {
        if (isCollected || !Level1Script.levelStarted) return;

        isCollected = true;
        Level1Script.hasGateKey = true;

        if (collectSound != null)
        {
            AudioSource.PlayClipAtPoint(collectSound, transform.position);
        }

        onKeyCollected?.Invoke();
        gameObject.SetActive(false);
    }
}