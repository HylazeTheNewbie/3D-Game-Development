using TMPro;
using UnityEngine;

/// <summary>
/// Shows the remaining cooldown of one active skill in a text object.
/// Put this on a TMP text in your HUD (NOT inside the skill menu panel, which is hidden until you press K)
/// and type the skillId (activeSkill1, activeSkill2 or activeSkill3).
/// </summary>
public class SkillCooldownTextScript : MonoBehaviour
{
    public string skillId = "activeSkill1";
    [Tooltip("Leave empty to use the TMP_Text on this same object.")]
    public TMP_Text text;

    [Header("What to show")]
    public string readyText = "";
    public string lockedText = "Locked";            // shown while the skill is not unlocked yet
    [Tooltip("OFF: whole seconds (5, 4, 3...). ON: one decimal (4.2).")]
    public bool showDecimal = false;

    string lastShown;

    void Awake()
    {
        if (text == null) text = GetComponent<TMP_Text>();
    }

void Update()
    {
        SkillManagerScript manager = SkillManagerScript.Instance;
        if (manager == null || text == null) return;

        string shown = manager.IsUnlocked(skillId) ? readyText : lockedText;
        if (shown == lastShown) return;

        text.text = shown;
        lastShown = shown;
    }
}