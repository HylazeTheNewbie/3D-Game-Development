using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ScienceFactTriggerScript : MonoBehaviour
{
    [Header("UI References")]
    public GameObject scienceFactPanel;
    public TMP_Text contentText;

    [Header("Content & Duration")]
    [TextArea(3, 8)]
    public string factContent = "";
    public float showDelay = 2f;
    public float showDuration = 4f;

    [Header("Trigger Settings")]
    public bool triggerOnce = true;

    private bool _hasTriggered;
    private readonly HashSet<string> _triggeredFacts = new HashSet<string>();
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
        if (triggerOnce && _hasTriggered) return;
        _hasTriggered = true;
        TriggerFactRoutine(factContent);
    }

    public void ShowFact(string content)
    {
        string key = content ?? string.Empty;
        if (triggerOnce && _triggeredFacts.Contains(key)) return;
        _triggeredFacts.Add(key);
        TriggerFactRoutine(key);
    }

    private void TriggerFactRoutine(string content)
    {
        if (scienceFactPanel == null) return;

        _displayToken++;
        StartCoroutine(ShowAndHideRoutine(content, _displayToken));
    }

    private IEnumerator ShowAndHideRoutine(string content, int token)
    {
        if (showDelay > 0f)
        {
            yield return new WaitForSeconds(showDelay);
        }

        if (token != _displayToken || scienceFactPanel == null) yield break;

        if (contentText != null)
        {
            contentText.text = content;
        }

        scienceFactPanel.SetActive(true);

        yield return new WaitForSeconds(showDuration);

        if (token == _displayToken && scienceFactPanel != null)
        {
            scienceFactPanel.SetActive(false);
        }
    }
}