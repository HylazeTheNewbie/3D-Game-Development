using UnityEngine;

public class TeleportAction : MonoBehaviour
{
    public Transform destination;    // an empty object where the player lands

    public void Teleport()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null || destination == null) return;

        // A Character Controller overrides the position, so switch it off for a moment
        CharacterController controller = player.GetComponent<CharacterController>();
        if (controller != null) controller.enabled = false;

        player.transform.position = destination.position;

        if (controller != null) controller.enabled = true;
    }
}