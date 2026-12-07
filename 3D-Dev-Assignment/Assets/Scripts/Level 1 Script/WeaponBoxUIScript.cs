using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using TMPro;

public class WeaponBoxUIScript : MonoBehaviour
{
    public ProceduralFPSWeaponScript playerWeapon;
    public MonoBehaviour interactable;
    public Transform promptPanel;
    public TMP_Text titleTMPText;

    private int _currentIndex = 0;
    private int _lastSlot = -1;
    private string _lastWeaponName = "";

    private void Start()
    {
        if (playerWeapon == null)
        {
            playerWeapon = FindAnyObjectByType<ProceduralFPSWeaponScript>();
        }

        if (interactable == null)
        {
            interactable = GetComponent("Interactable") as MonoBehaviour;
        }

        UpdatePromptLabel();
    }

    private void Update()
    {
        if (playerWeapon == null) return;

        if (playerWeapon.ActiveSlot != _lastSlot || playerWeapon.CurrentWeaponName != _lastWeaponName)
        {
            UpdatePromptLabel();
        }
    }

    public void ToggleWeapon()
    {
        if (playerWeapon == null || playerWeapon.allWeapons == null || playerWeapon.allWeapons.Length == 0) return;

        for (int i = 1; i <= playerWeapon.allWeapons.Length; i++)
        {
            int nextIndex = (_currentIndex + i) % playerWeapon.allWeapons.Length;
            if (nextIndex != playerWeapon.equippedIndices[0] && nextIndex != playerWeapon.equippedIndices[1])
            {
                _currentIndex = nextIndex;
                playerWeapon.ReplaceCurrentWeapon(_currentIndex);
                UpdatePromptLabel();
                return;
            }
        }
    }

    private void UpdatePromptLabel()
    {
        if (playerWeapon == null) return;

        _lastSlot = playerWeapon.ActiveSlot;
        _lastWeaponName = playerWeapon.CurrentWeaponName;

        string nextName = playerWeapon.GetNextAvailableWeaponName();
        string newLabel = $"Swap {_lastWeaponName} -> {nextName}";

        SetInteractableLabel(newLabel);

        if (titleTMPText != null && titleTMPText.gameObject.activeInHierarchy)
        {
            titleTMPText.text = "Weapon Box";
        }

        if (promptPanel != null && promptPanel.gameObject.activeInHierarchy)
        {
            foreach (TMP_Text tmp in promptPanel.GetComponentsInChildren<TMP_Text>(true))
            {
                if (tmp != titleTMPText && tmp.text.Contains("["))
                {
                    tmp.text = $"[F] {newLabel}";
                    break;
                }
            }
        }
    }

    private void SetInteractableLabel(string text)
    {
        if (interactable == null) return;

        Type type = interactable.GetType();
        BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        FieldInfo optionsField = type.GetField("options", flags) ?? type.GetField("Options", flags);
        if (optionsField == null) return;

        IList list = optionsField.GetValue(interactable) as IList;
        if (list == null || list.Count == 0 || list[0] == null) return;

        object element0 = list[0];
        Type elemType = element0.GetType();

        FieldInfo labelField = elemType.GetField("label", flags) ?? elemType.GetField("Label", flags);
        if (labelField != null)
        {
            labelField.SetValue(element0, text);
            list[0] = element0;
            return;
        }

        PropertyInfo labelProp = elemType.GetProperty("label", flags) ?? elemType.GetProperty("Label", flags);
        if (labelProp != null && labelProp.CanWrite)
        {
            labelProp.SetValue(element0, text);
            list[0] = element0;
        }
    }
}