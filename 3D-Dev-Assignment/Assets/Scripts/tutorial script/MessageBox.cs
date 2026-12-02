using System.Collections;
using TMPro;
using UnityEngine;

public class MessageBox : MonoBehaviour
{
    public GameObject messagePanel;            // the whole box (your dialogue image)
    public TextMeshProUGUI messageText;        // the sentence
    public TextMeshProUGUI speakerText;        // optional: the name of who is talking
    public float secondsPerLine = 3f;

    Coroutine running;

    public static MessageBox Instance;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        messagePanel.SetActive(false);
    }

    // One sentence
    public void Show(string message)
    {
        Play("", new string[] { message });
    }

    // Many sentences from a DialogueLines component
    public void ShowDialogue(DialogueLines dialogue)
    {
        if (dialogue == null || dialogue.lines.Length == 0) return;
        Play(dialogue.speakerName, dialogue.lines);
    }

    void Play(string speaker, string[] lines)
    {
        if (running != null) StopCoroutine(running);
        running = StartCoroutine(PlayRoutine(speaker, lines));
    }

    IEnumerator PlayRoutine(string speaker, string[] lines)
    {
        messagePanel.SetActive(true);

        if (speakerText != null)
        {
            speakerText.text = speaker;
            speakerText.gameObject.SetActive(speaker != "");
        }

        foreach (string line in lines)
        {
            messageText.text = line;
            yield return new WaitForSeconds(secondsPerLine);
        }

        messagePanel.SetActive(false);
        running = null;
    }
}