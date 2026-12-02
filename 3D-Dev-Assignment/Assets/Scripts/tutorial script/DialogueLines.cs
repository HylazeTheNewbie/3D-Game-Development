using UnityEngine;

public class DialogueLines : MonoBehaviour
{
    public string speakerName = "Guide";

    [TextArea(2, 4)]
    public string[] lines;

    // The option calls this, so no InteractUI needs to be dragged in
    public void Play()
    {
        if (MessageBox.Instance != null)
            MessageBox.Instance.ShowDialogue(this);
    }
}