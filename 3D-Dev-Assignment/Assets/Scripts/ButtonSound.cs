using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ButtonSound : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    public AudioClip customHover;   // optional: leave empty to use the default
    public AudioClip customClick;   // optional: leave empty to use the default

    Button button;

    void Awake()
    {
        button = GetComponent<Button>();
    }

    // Runs when the mouse moves over the button
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (button.interactable && UISoundManager.Instance != null)
            UISoundManager.Instance.PlayHover(customHover);
    }

    // Runs when the button is clicked
    public void OnPointerClick(PointerEventData eventData)
    {
        if (button.interactable && UISoundManager.Instance != null)
            UISoundManager.Instance.PlayClick(customClick);
    }
}