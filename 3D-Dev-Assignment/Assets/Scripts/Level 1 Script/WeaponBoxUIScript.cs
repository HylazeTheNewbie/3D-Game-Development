using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using TMPro;

public class WeaponBoxUIScript : MonoBehaviour
{
    [Header("References")]
    public ProceduralFPSWeaponScript playerWeapon;
    public MonoBehaviour interactable;
    public Transform promptPanel;
    public TMP_Text titleTMPText;
    [Tooltip("Drag the action label TMP_Text inside Prompt Panel here (optional, auto-detected if empty)")]
    public TMP_Text promptLabelTMPText;

    private static readonly List<WeaponBoxUIScript> _activeBoxes = new List<WeaponBoxUIScript>();

    private int _currentIndex;
    private int _lastSlot = -1;
    private string _lastWeaponName = "";
    private bool _wasPromptActive;

    private IList _optionsList;
    private FieldInfo _labelField;
    private PropertyInfo _labelProp;
    private bool _reflectionCached;

    private void OnEnable()
    {
        if (!_activeBoxes.Contains(this))
        {
            _activeBoxes.Add(this);
        }
    }

    private void OnDisable()
    {
        _activeBoxes.Remove(this);
    }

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

        CacheInteractableReflection();
        RefreshWeaponLabel(false);
    }

    private void LateUpdate()
    {
        if (playerWeapon == null) return;

        bool isPromptActive = promptPanel != null && promptPanel.gameObject.activeInHierarchy;
        bool weaponChanged = playerWeapon.ActiveSlot != _lastSlot || playerWeapon.CurrentWeaponName != _lastWeaponName;
        bool promptJustOpened = isPromptActive && !_wasPromptActive;

        if (weaponChanged || promptJustOpened || isPromptActive)
        {
            bool shouldUpdateSharedUI = isPromptActive && IsClosestBoxToPlayer();
            if (weaponChanged || shouldUpdateSharedUI)
            {
                RefreshWeaponLabel(shouldUpdateSharedUI);
            }
        }

        _wasPromptActive = isPromptActive;
    }

    public void ToggleWeapon()
    {
        if (playerWeapon == null || playerWeapon.allWeapons == null || playerWeapon.allWeapons.Length == 0) return;

        int total = playerWeapon.allWeapons.Length;
        int startIndex = _currentIndex;

        if (playerWeapon.equippedIndices != null &&
            playerWeapon.ActiveSlot >= 0 &&
            playerWeapon.ActiveSlot < playerWeapon.equippedIndices.Length)
        {
            startIndex = playerWeapon.equippedIndices[playerWeapon.ActiveSlot];
        }

        string expectedNextName = playerWeapon.GetNextAvailableWeaponName();
        int fallbackIndex = -1;

        for (int i = 1; i <= total; i++)
        {
            int nextIndex = (startIndex + i) % total;
            bool alreadyEquipped = playerWeapon.equippedIndices != null &&
                                   Array.IndexOf(playerWeapon.equippedIndices, nextIndex) >= 0;

            if (alreadyEquipped) continue;

            if (fallbackIndex == -1)
            {
                fallbackIndex = nextIndex;
            }

            if (GetWeaponEntryName(playerWeapon.allWeapons[nextIndex]) == expectedNextName)
            {
                _currentIndex = nextIndex;
                playerWeapon.ReplaceCurrentWeapon(_currentIndex);
                RefreshWeaponLabel(true);
                return;
            }
        }

        if (fallbackIndex != -1)
        {
            _currentIndex = fallbackIndex;
            playerWeapon.ReplaceCurrentWeapon(_currentIndex);
            RefreshWeaponLabel(true);
        }
    }

    private bool IsClosestBoxToPlayer()
    {
        if (_activeBoxes.Count <= 1 || playerWeapon == null) return true;

        Vector3 playerPos = playerWeapon.transform.position;
        float myDistSqr = (transform.position - playerPos).sqrMagnitude;

        for (int i = 0; i < _activeBoxes.Count; i++)
        {
            WeaponBoxUIScript other = _activeBoxes[i];
            if (other == null || other == this) continue;

            float otherDistSqr = (other.transform.position - playerPos).sqrMagnitude;
            if (otherDistSqr < myDistSqr)
            {
                return false;
            }
        }

        return true;
    }

    private string GetWeaponEntryName(object weaponEntry)
    {
        if (weaponEntry is WeaponShootScript shootScript)
        {
            return string.IsNullOrEmpty(shootScript.weaponName) ? shootScript.name : shootScript.weaponName;
        }

        if (weaponEntry is GameObject go)
        {
            WeaponShootScript ws = go.GetComponent<WeaponShootScript>();
            return (ws != null && !string.IsNullOrEmpty(ws.weaponName)) ? ws.weaponName : go.name;
        }

        if (weaponEntry is UnityEngine.Object unityObj)
        {
            return unityObj.name;
        }

        return string.Empty;
    }

    private void RefreshWeaponLabel(bool updatePromptUI)
    {
        if (playerWeapon == null) return;

        _lastSlot = playerWeapon.ActiveSlot;
        _lastWeaponName = playerWeapon.CurrentWeaponName;

        string nextName = playerWeapon.GetNextAvailableWeaponName();
        string newLabel = $"Swap {_lastWeaponName} -> {nextName}";

        SetInteractableLabel(newLabel);

        if (!updatePromptUI) return;

        if (titleTMPText != null && titleTMPText.gameObject.activeInHierarchy)
        {
            titleTMPText.text = "Weapon Box";
        }

        if (promptLabelTMPText != null)
        {
            promptLabelTMPText.text = promptLabelTMPText.text.Contains("[") ? $"[F] {newLabel}" : newLabel;
            return;
        }

        if (promptPanel != null && promptPanel.gameObject.activeInHierarchy)
        {
            TMP_Text[] texts = promptPanel.GetComponentsInChildren<TMP_Text>(true);
            TMP_Text fallbackText = null;

            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] == titleTMPText || !texts[i].gameObject.activeInHierarchy) continue;

                if (texts[i].text.Contains("["))
                {
                    promptLabelTMPText = texts[i];
                    promptLabelTMPText.text = $"[F] {newLabel}";
                    return;
                }

                if (fallbackText == null && texts[i].text.Trim() != "F")
                {
                    fallbackText = texts[i];
                }
            }

            if (fallbackText != null)
            {
                promptLabelTMPText = fallbackText;
                promptLabelTMPText.text = newLabel;
            }
        }
    }

    private void CacheInteractableReflection()
    {
        if (_reflectionCached || interactable == null) return;
        _reflectionCached = true;

        Type type = interactable.GetType();
        BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.IgnoreCase;

        FieldInfo optionsField = type.GetField("options", flags)
                              ?? type.GetField("interactOptions", flags)
                              ?? type.GetField("actions", flags);
        if (optionsField == null) return;

        _optionsList = optionsField.GetValue(interactable) as IList;
        if (_optionsList == null || _optionsList.Count == 0 || _optionsList[0] == null) return;

        Type elemType = _optionsList[0].GetType();
        _labelField = elemType.GetField("label", flags)
                   ?? elemType.GetField("text", flags)
                   ?? elemType.GetField("prompt", flags)
                   ?? elemType.GetField("actionName", flags);

        if (_labelField == null)
        {
            _labelProp = elemType.GetProperty("label", flags)
                      ?? elemType.GetProperty("text", flags)
                      ?? elemType.GetProperty("prompt", flags)
                      ?? elemType.GetProperty("actionName", flags);
        }
    }

    private void SetInteractableLabel(string text)
    {
        if (!_reflectionCached)
        {
            CacheInteractableReflection();
        }

        if (_optionsList == null || _optionsList.Count == 0 || _optionsList[0] == null) return;

        object element0 = _optionsList[0];

        if (_labelField != null)
        {
            _labelField.SetValue(element0, text);
            _optionsList[0] = element0;
        }
        else if (_labelProp != null && _labelProp.CanWrite)
        {
            _labelProp.SetValue(element0, text);
            _optionsList[0] = element0;
        }
    }
}