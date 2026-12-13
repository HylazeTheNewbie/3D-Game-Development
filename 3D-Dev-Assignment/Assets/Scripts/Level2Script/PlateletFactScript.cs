using UnityEngine;

/// <summary>
/// Shows a science fact the FIRST time the player approaches a platelet (the first platelet that starts following).
/// It uses your existing ScienceFactTriggerScript for the panel, so that script stays untouched.
/// Put this on any object that is always active (e.g. an empty object called PlateletFact).
/// </summary>
public class PlateletFactScript : MonoBehaviour
{
    [Tooltip("A ScienceFactTriggerScript with its panel and text assigned. Its object must stay active. " +
             "Give it no collider, so walking into it does not show the fact by itself.")]
    public ScienceFactTriggerScript fact;
    [Tooltip("Optional. Type the fact here to use it instead of the Fact Content on the ScienceFactTriggerScript.")]
    [TextArea(3, 8)]
    public string factText;

    // static: stays true when the scene reloads, so the fact is only shown once per game run
    static bool shown;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetShown()
    {
        shown = false;
    }

    void OnEnable()
    {
        PlateletScript.OnRecruited += OnPlateletRecruited;
    }

    void OnDisable()
    {
        PlateletScript.OnRecruited -= OnPlateletRecruited;
    }

    void OnPlateletRecruited(PlateletScript platelet)
    {
        if (shown) return;
        shown = true;

        if (fact == null)
        {
            Debug.LogWarning("[PlateletFact] No ScienceFactTriggerScript assigned.", this);
            return;
        }

        if (string.IsNullOrEmpty(factText)) fact.ShowFact();
        else fact.ShowFact(factText);

        Debug.Log("[PlateletFact] First platelet reached, showing the science fact.");
    }
}