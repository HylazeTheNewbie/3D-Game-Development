using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

[System.Serializable]
public class InteractOption
{
    public Key key = Key.F;          // which key to press
    public string label = "Talk";    // text shown on screen
    public UnityEvent onPress;       // what happens (set in the Inspector)
}

public class Interactable : MonoBehaviour
{
    public string itemName = "Item";
    public float range = 3f;                 // how close the player must be
    public bool canInteract = true;
    public InteractOption[] options;

    Transform player;

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        else Debug.LogWarning("No object with the tag Player was found.");
    }

    void Update()
    {
        if (player == null || PromptUI.Instance == null) return;

        float distance = Vector3.Distance(player.position, transform.position);

        if (canInteract && distance <= range)
        {
            PromptUI.Instance.Request(this, distance);

            // Only the item shown on screen reacts to the keys
            if (PromptUI.Instance.Current == this)
                CheckKeys();
        }
        else
        {
            PromptUI.Instance.Release(this);
        }
    }

    void CheckKeys()
    {
        if (Keyboard.current == null) return;

        foreach (InteractOption option in options)
        {
            if (Keyboard.current[option.key].wasPressedThisFrame)
            {
                option.onPress.Invoke();
            }
        }
    }

    // UnityEvents can call this to unlock or lock the item
    public void SetInteractable(bool value)
    {
        canInteract = value;
    }

    void OnDisable()
    {
        if (PromptUI.Instance != null) PromptUI.Instance.Release(this);
    }

    // Draws the range as a circle in the Scene view
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, range);
    }
}