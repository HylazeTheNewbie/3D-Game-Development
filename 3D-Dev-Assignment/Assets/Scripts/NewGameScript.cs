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

    [Header("Player Start Values")]
    [Min(1)] public int startLevel = 1;
    [Min(1f)] public float startHealth = 100f;

    void Awake()
    {
        // Only if this object is a UI Button
        Button button = GetComponent<Button>();
        if (button != null) button.onClick.AddListener(StartNewGame);
    }

    public void StartNewGame()
    {
        SkillManagerScript.StartNewGame();
        PlayerStateScript.ResetSavedLevel();
        ProceduralFPSWeaponScript.ResetSavedWeapons();

        // If a player already exists in this scene, reset it too
        PlayerStateScript player = PlayerStateScript.Instance;
        if (player != null)
        {
            player.currentLevel = startLevel;
            player.currentExp = 0f;
            player.currentHealth = startHealth;
        }

        if (alsoResetLevelProgress)
        {
            Level1Script.ResetAllProgress();
            DNACollectionScript.dnaCount = 0;
        }

        Debug.Log("[NewGame] Skills" + (alsoResetLevelProgress ? " and progress" : "") + " reset.");
    }
}
