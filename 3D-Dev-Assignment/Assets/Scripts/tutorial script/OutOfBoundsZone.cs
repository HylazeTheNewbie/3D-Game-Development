using UnityEngine;

public class OutOfBoundsZone : MonoBehaviour
{
    public Transform respawnPoint;        // where the player returns to
    public DialogueLines noobMessage;     // the sentence to show (optional)
    public float cooldown = 2f;           // stops the message from repeating

    float lastTime = -10f;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (Time.time - lastTime < cooldown) return;
        lastTime = Time.time;

        // Move the player back
        CharacterController controller = other.GetComponent<CharacterController>();
        if (controller != null) controller.enabled = false;   // needed, or the position is ignored

        other.transform.position = respawnPoint.position;

        if (controller != null) controller.enabled = true;

        // Show the message
        MessageBox box = FindFirstObjectByType<MessageBox>();
        if (box != null && noobMessage != null)
            box.ShowDialogue(noobMessage);
    }
}