using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Put this on the main menu's Start button, next to FadeSceneButton.
/// When the button is clicked, a NEW game begins: skills and skill points go back to the start.
/// </summary>
[RequireComponent(typeof(Button))]
public class NewGameScript : MonoBehaviour
{
    [Tooltip("Also resets the quest progress that Level1Script keeps, and the DNA counter.")]
    public bool alsoResetLevelProgress = true;

    void Awake()
    {
        GetComponent<Button>().onClick.AddListener(StartNewGame);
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