using UnityEngine;
using UnityEngine.InputSystem;

//Put this on the Player. Pressing a hotkey tries to use that active skill.
//Keys are Z / X / C on purpose: Interactable.cs and PromptUI use number keys (Digit1...) for dialogue options.
public class SkillUserScript : MonoBehaviour
{
    public Key activeSkill1Key = Key.Z;   // Throw Grenade
    public Key activeSkill2Key = Key.X;   // Fever
    public Key activeSkill3Key = Key.C;   // Heal

    void Update()
    {
        if (Time.timeScale == 0f) return;                 // menu is open
        if (Keyboard.current == null || SkillManagerScript.Instance == null) return;

        if (Keyboard.current[activeSkill1Key].wasPressedThisFrame)
            SkillManagerScript.Instance.UseActive(SkillManagerScript.ActiveSkill1);

        if (Keyboard.current[activeSkill2Key].wasPressedThisFrame)
            SkillManagerScript.Instance.UseActive(SkillManagerScript.ActiveSkill2);

        if (Keyboard.current[activeSkill3Key].wasPressedThisFrame)
            SkillManagerScript.Instance.UseActive(SkillManagerScript.ActiveSkill3);
    }
}