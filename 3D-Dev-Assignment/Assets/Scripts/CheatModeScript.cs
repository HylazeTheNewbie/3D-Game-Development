using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class CheatModeScript : MonoBehaviour
{
    public static bool IsActive { get; private set; }
    public static float CheatDamage { get; private set; } = 99999f;

    [Header("Cheat Settings")]
    public float cheatDamage = 99999f;
    public int cheatSkillPoints = 999;

    [Header("UI (optional)")]
    public TMP_Text cheatIndicatorText;
    public string indicatorMessage = "CHEAT MODE";

    private void Awake()
    {
        IsActive = false;
        CheatDamage = cheatDamage;
        UpdateIndicator();
    }

    private void OnDestroy()
    {
        IsActive = false;
    }

    private void Update()
    {
        if (IsF5Pressed())
        {
            SetCheatMode(!IsActive);
        }
    }

    public void SetCheatMode(bool active)
    {
        IsActive = active;
        CheatDamage = cheatDamage;

        if (active)
        {
            PlayerStateScript player = PlayerStateScript.Instance;
            if (player != null)
            {
                player.Heal(player.maxHealth);
            }

            if (SkillManagerScript.Instance != null && cheatSkillPoints > 0)
            {
                SkillManagerScript.Instance.AddPoints(cheatSkillPoints);
            }
        }

        UpdateIndicator();
        Debug.Log(active ? "Cheat mode ON" : "Cheat mode OFF");
    }

    private void UpdateIndicator()
    {
        if (cheatIndicatorText == null) return;
        cheatIndicatorText.text = indicatorMessage;
        cheatIndicatorText.gameObject.SetActive(IsActive);
    }

    private bool IsF5Pressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.f5Key.wasPressedThisFrame)
        {
            return true;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.F5))
        {
            return true;
        }
#endif

        return false;
    }
}
