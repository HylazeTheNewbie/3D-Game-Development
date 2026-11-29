using TMPro;
using UnityEngine;

public class PromptUI : MonoBehaviour
{
    public static PromptUI Instance;

    public GameObject panel;             // the box that appears
    public TextMeshProUGUI titleText;    // shows the item name
    public Transform rowParent;          // rows are created inside this
    public GameObject rowPrefab;         // one row = one option

    public Interactable Current { get; private set; }
    float currentDistance;

    void Awake()
    {
        Instance = this;
        panel.SetActive(false);
    }

    // Items call this every frame while the player is near
    public void Request(Interactable item, float distance)
    {
        // Show this item if nothing is shown, or it is the closest one
        if (Current == null || Current == item || distance < currentDistance)
        {
            if (Current != item) BuildRows(item);
            Current = item;
            currentDistance = distance;
        }
    }

    public void Release(Interactable item)
    {
        if (Current == item)
        {
            Current = null;
            panel.SetActive(false);
        }
    }

    void BuildRows(Interactable item)
    {
        // Remove the old rows
        foreach (Transform child in rowParent)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        titleText.text = item.itemName;

        // Make one row for each option
        foreach (InteractOption option in item.options)
        {
            GameObject row = Instantiate(rowPrefab, rowParent);
            TextMeshProUGUI text = row.GetComponentInChildren<TextMeshProUGUI>();
            text.text = "[" + option.key.ToString().Replace("Digit", "") + "]   " + option.label;
        }

        panel.SetActive(true);
    }
}