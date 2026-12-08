using System.Collections;
using TMPro;
using UnityEngine;

public class ScienceFactTriggerScript : MonoBehaviour
{
    [Header("UI References")]
    public GameObject scienceFactPanel;
    public TMP_Text contentText;

    [Header("Content & Duration")]
    [TextArea(3, 8)]
    public string factContent = "Red blood cells carry oxygen throughout the body.";
    public float showDuration = 4f;

    [Header("Trigger Settings")]
    public bool triggerOnce = true;

    private bool _hasTriggered;
    private static int _displayToken;

    private void Awake()
    {
        Collider col = GetComponentInChildren<Collider>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    private void Start()
    {
        if (_displayToken == 0 && scienceFactPanel != null)
        {
            scienceFactPanel.SetActive(false);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsPlayer(other)) return;
        ShowFact();
    }

    private bool IsPlayer(Collider other)
    {
        if (other.GetComponentInParent<PlayerStateScript>() != null) return true;
        if (other.GetComponentInParent<CharacterController>() != null) return true;
        if (other.GetComponentInParent<ProceduralFPSWeaponScript>() != null) return true;
        return other.CompareTag("Player") || other.transform.root.CompareTag("Player");
    }

    public void ShowFact()
    {
        ShowFact(factContent);
    }

    public void ShowFact(string content)
    {
        if (scienceFactPanel == null) return;
        if (triggerOnce && _hasTriggered) return;

        _hasTriggered = true;
        _displayToken++;

        if (contentText != null)
        {
            contentText.text = content;
        }

        scienceFactPanel.SetActive(true);
        StartCoroutine(HideAfterDelayRoutine(_displayToken));
    }

    private IEnumerator HideAfterDelayRoutine(int token)
    {
        yield return new WaitForSeconds(showDuration);

        if (token == _displayToken && scienceFactPanel != null)
        {
            scienceFactPanel.SetActive(false);
        }
    }
}