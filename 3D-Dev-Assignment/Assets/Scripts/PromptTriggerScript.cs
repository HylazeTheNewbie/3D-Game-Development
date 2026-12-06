using System.Collections;
using TMPro;
using UnityEngine;

public class PromptTriggerScript : MonoBehaviour
{
    public TMP_Text promptText;
    [TextArea(2, 4)]
    public string message;
    public string targetTag = "Player";
    public float autoHideSeconds = 0f;

    Coroutine hideCoroutine;

    void Start()
    {
        if (promptText != null) promptText.gameObject.SetActive(false);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!string.IsNullOrEmpty(targetTag) && !other.CompareTag(targetTag)) return;

        if (promptText != null)
        {
            promptText.text = message;
            promptText.gameObject.SetActive(true);
        }

        if (hideCoroutine != null)
        {
            StopCoroutine(hideCoroutine);
            hideCoroutine = null;
        }

        if (autoHideSeconds > 0f)
        {
            hideCoroutine = StartCoroutine(AutoHideRoutine());
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (!string.IsNullOrEmpty(targetTag) && !other.CompareTag(targetTag)) return;

        if (hideCoroutine != null)
        {
            StopCoroutine(hideCoroutine);
            hideCoroutine = null;
        }

        if (promptText != null) promptText.gameObject.SetActive(false);
    }

    void OnDisable()
    {
        if (promptText != null) promptText.gameObject.SetActive(false);
    }

    IEnumerator AutoHideRoutine()
    {
        yield return new WaitForSeconds(autoHideSeconds);
        if (promptText != null) promptText.gameObject.SetActive(false);
    }
}