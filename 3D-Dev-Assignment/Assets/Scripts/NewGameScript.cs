using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Resets skills and skill points for a NEW game. Two ways to use it:
/// 1. On a UI Button (like the main menu's Start button): it hooks the button's click by itself.
/// 2. On any other object (like an Interactable portal): call StartNewGame() from a UnityEvent,
///    for example Interactable > Options > On Press, BEFORE the scene loader.
/// </summary>
public class NewGameScript : MonoBehaviour
{
    [Tooltip("Also resets the quest progress that Level1Script keeps, and the DNA counter.")]
    public bool alsoResetLevelProgress = true;

    void Awake()
    {
        // Only if this object is a UI Button
        Button button = GetComponent<Button>();
        if (button != null) button.onClick.AddListener(StartNewGame);
    }

    public void StartNewGame()
    {
        SkillManagerScript.StartNewGame();

        if (alsoResetLevelProgress)
        {
            Level1Script.ResetAllProgress();
            DNACollectionScript.dnaCount = 0;
        }

        Debug.Log("[NewGame] Skills" + (alsoResetLevelProgress ? " and progress" : "") + " reset.");
    }
}