using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(AudioSource))]
public class UISoundManager : MonoBehaviour
{
    public static UISoundManager Instance;

    public AudioClip hoverSound;   // default hover sound for all buttons
    public AudioClip clickSound;   // default click sound for all buttons

    AudioSource source;

    void Awake()
    {
        Instance = this;
        source = GetComponent<AudioSource>();
    }

    void Start()
    {
        // Find EVERY button in the scene, even in hidden panels
        Button[] allButtons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (Button button in allButtons)
        {
            if (button.GetComponent<ButtonSound>() == null)
            {
                button.gameObject.AddComponent<ButtonSound>();
            }
        }
    }

    // A button can give its own sound. If it doesn't, we use the default.
    public void PlayHover(AudioClip custom)
    {
        AudioClip clip = (custom != null) ? custom : hoverSound;
        if (clip != null) source.PlayOneShot(clip);
    }

    public void PlayClick(AudioClip custom)
    {
        AudioClip clip = (custom != null) ? custom : clickSound;
        if (clip != null) source.PlayOneShot(clip);
    }
}