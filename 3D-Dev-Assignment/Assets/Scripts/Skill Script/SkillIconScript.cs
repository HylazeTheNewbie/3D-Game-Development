using TMPro;
using UnityEngine;
using UnityEngine.UI;

//One skill icon in the menu. Clicking it only SELECTS the skill.
//Put this on each icon Button and type the skillId (activeSkill1, activeSkill2, passiveSkill1, passiveSkill2).
public class SkillIconScript : MonoBehaviour
{
    public string skillId;            // must match an ID in SkillManagerScript
    public Button button;
    public Image icon;                // the Button's own Image works fine

    [Header("Optional")]
    public TMP_Text levelText;        // the Button's default child "Text (TMP)", shows "3/10" on passives
    public Outline selectedOutline;   // an Outline component on the icon Image (leave it disabled)

    [Header("Look")]
    public float selectedScale = 1.1f;
    public Color lockedColor = new Color(1f, 1f, 1f, 0.5f);

    public void Setup(SkillMenuScript menu)
    {
        button.onClick.AddListener(() => menu.Select(this));
    }

    public void Refresh(bool isSelected, int level, int maxLevel, bool isActive)
    {
        bool unlocked = level > 0;

        // Selected: border (if you added an Outline) + a small size pop
        if (selectedOutline != null) selectedOutline.enabled = isSelected;
        transform.localScale = Vector3.one * (isSelected ? selectedScale : 1f);

        // Unlocked: full color. Locked: dimmed.
        if (icon != null) icon.color = unlocked ? Color.white : lockedColor;

        // Level text only makes sense for passive skills
        if (levelText != null)
        {
            levelText.gameObject.SetActive(!isActive);
            levelText.text = level + "/" + maxLevel;
        }
    }
}