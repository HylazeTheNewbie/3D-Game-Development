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
        if (!collectOnTrigger || isCollected) return;

        if (other.CompareTag(playerTag))
        {
            CollectKey();
        }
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