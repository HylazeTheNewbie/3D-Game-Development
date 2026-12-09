using System;
using System.Collections;
using System.Reflection;
using TMPro;
using UnityEngine;

public class WeaponBoxUIScript : MonoBehaviour
{
    [Header("References (Auto-Found if Empty)")]
    public ProceduralFPSWeaponScript playerWeapon;
    public GameObject promptPanel;
    public TMP_Text titleTMPText;
    public TMP_Text optionLabelTMPText;

    private static Type _interactableType;
    private static FieldInfo _itemNameField;
    private static FieldInfo _rangeField;
    private static FieldInfo _optionsField;
    private static FieldInfo _optionLabelField;
    private static bool _reflectionInitialized;

    private Component _interactable;
    private Collider _boxCollider;
    private Transform _movingPlayerTransform;

    private void Awake()
    {
        _boxCollider = GetComponentInChildren<Collider>();
        FindInteractableComponent();
    }

    private void Start()
    {
        FindPlayerAndTransform();
        RefreshWeaponLabel();
    }

    private void LateUpdate()
    {
        if (playerWeapon == null || _movingPlayerTransform == null)
        {
            FindPlayerAndTransform();
            if (playerWeapon == null) return;
        }

        if (IsClosestWeaponBox())
        {
            RefreshWeaponLabel();
        }
    }

    private void FindInteractableComponent()
    {
        MonoBehaviour[] components = GetComponents<MonoBehaviour>();
        for (int i = 0; i < components.Length; i++)
        {
            if (components[i] != null && components[i].GetType().Name.Equals("Interactable", StringComparison.OrdinalIgnoreCase))
            {
                _interactable = components[i];
                CacheInteractableReflection(_interactable.GetType());
                break;
            }
        }
    }

    private static void CacheInteractableReflection(Type type)
    {
        if (_reflectionInitialized && _interactableType == type) return;

        _interactableType = type;
        BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.IgnoreCase;
        _itemNameField = type.GetField("itemName", flags);
        _rangeField = type.GetField("range", flags);
        _optionsField = type.GetField("options", flags);
        _reflectionInitialized = true;
    }

    private void FindPlayerAndTransform()
    {
        if (playerWeapon == null)
        {
            playerWeapon = FindFirstObjectByType<ProceduralFPSWeaponScript>();
        }

        if (_movingPlayerTransform == null)
        {
            if (Camera.main != null)
            {
                _movingPlayerTransform = Camera.main.transform;
            }
            else
            {
                CharacterController cc = FindFirstObjectByType<CharacterController>();
                if (cc != null)
                {
                    _movingPlayerTransform = cc.transform;
                }
                else if (playerWeapon != null)
                {
                    _movingPlayerTransform = playerWeapon.transform;
                }
            }
        }
    }

    private float GetDistanceToPlayer()
    {
        if (_movingPlayerTransform == null) return 0f;

        Vector3 playerPos = _movingPlayerTransform.position;
        if (_boxCollider != null)
        {
            Vector3 closest = _boxCollider.ClosestPoint(playerPos);
            return Vector3.Distance(closest, playerPos);
        }

        return Vector3.Distance(transform.position, playerPos);
    }

    private bool IsClosestWeaponBox()
    {
        if (_movingPlayerTransform == null) return true;

        float myDistance = GetDistanceToPlayer();
        float maxRange = GetInteractRange();
        if (myDistance > maxRange + 2f) return false;

        WeaponBoxUIScript[] boxes = FindObjectsByType<WeaponBoxUIScript>(FindObjectsSortMode.None);
        for (int i = 0; i < boxes.Length; i++)
        {
            WeaponBoxUIScript other = boxes[i];
            if (other == null || other == this || !other.isActiveAndEnabled) continue;

            float otherDistance = other.GetDistanceToPlayer();
            if (otherDistance < myDistance - 0.05f)
            {
                return false;
            }
        }

        return true;
    }

    private float GetInteractRange()
    {
        if (_interactable != null && _rangeField != null && _rangeField.FieldType == typeof(float))
        {
            return (float)_rangeField.GetValue(_interactable);
        }
        return 10f;
    }

    public void ToggleWeapon()
    {
        if (playerWeapon == null)
        {
            FindPlayerAndTransform();
            if (playerWeapon == null) return;
        }

        int nextPoolIndex = GetNextAvailableWeaponIndex();
        if (nextPoolIndex < 0) return;

        playerWeapon.ReplaceCurrentWeapon(nextPoolIndex);
        RefreshWeaponLabel();
        StartCoroutine(RefreshNextFrame());
    }

    private IEnumerator RefreshNextFrame()
    {
        yield return null;
        RefreshWeaponLabel();
    }

    public void RefreshWeaponLabel()
    {
        if (playerWeapon == null || playerWeapon.allWeapons == null || playerWeapon.allWeapons.Length == 0)
            return;

        int currentPoolIndex = GetCurrentActivePoolIndex();
        int nextPoolIndex = GetNextAvailableWeaponIndex();

        string currentName = (currentPoolIndex >= 0 && currentPoolIndex < playerWeapon.allWeapons.Length)
            ? playerWeapon.allWeapons[currentPoolIndex].weaponName
            : "Weapon";

        string nextName = (nextPoolIndex >= 0 && nextPoolIndex < playerWeapon.allWeapons.Length)
            ? playerWeapon.allWeapons[nextPoolIndex].weaponName
            : "Weapon";

        string labelText = $"Swap {currentName} -> {nextName}";

        UpdateInteractableData(nextName, labelText);
        UpdateActiveOnScreenPromptUI(nextName, labelText);
    }

    private void UpdateInteractableData(string nextName, string labelText)
    {
        if (_interactable == null) return;

        if (_itemNameField != null && _itemNameField.FieldType == typeof(string))
        {
            _itemNameField.SetValue(_interactable, nextName);
        }

        if (_optionsField != null)
        {
            IList options = _optionsField.GetValue(_interactable) as IList;
            if (options != null && options.Count > 0 && options[0] != null)
            {
                object option0 = options[0];
                if (_optionLabelField == null)
                {
                    BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.IgnoreCase;
                    _optionLabelField = option0.GetType().GetField("label", flags);
                }

                if (_optionLabelField != null && _optionLabelField.FieldType == typeof(string))
                {
                    _optionLabelField.SetValue(option0, labelText);
                    options[0] = option0;
                }
            }
        }
    }

    private void UpdateActiveOnScreenPromptUI(string nextName, string labelText)
    {
        if (promptPanel != null && promptPanel.activeInHierarchy)
        {
            ApplyTextsInRoot(promptPanel.transform, nextName, labelText);
            return;
        }

        Canvas[] activeCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int c = 0; c < activeCanvases.Length; c++)
        {
            Canvas canvas = activeCanvases[c];
            if (canvas == null || !canvas.isActiveAndEnabled) continue;

            Transform[] allTransforms = canvas.GetComponentsInChildren<Transform>(false);
            for (int i = 0; i < allTransforms.Length; i++)
            {
                Transform tr = allTransforms[i];
                if (tr == null) continue;

                string n = tr.name;
                if (n.Contains("PromptPanel", StringComparison.OrdinalIgnoreCase) ||
                    n.Contains("InteractUI", StringComparison.OrdinalIgnoreCase))
                {
                    ApplyTextsInRoot(tr, nextName, labelText);
                    return;
                }
            }
        }
    }

    private void ApplyTextsInRoot(Transform root, string nextName, string labelText)
    {
        TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(false);
        for (int i = 0; i < texts.Length; i++)
        {
            TMP_Text t = texts[i];
            if (t == null) continue;

            string objName = t.gameObject.name;
            string parentName = t.transform.parent != null ? t.transform.parent.name : string.Empty;
            string raw = (t.text ?? string.Empty).Trim();

            // 保护独立的按键框（自身或父物体含 Key，或纯单字符按键）
            if (objName.Contains("Key", StringComparison.OrdinalIgnoreCase) ||
                parentName.Contains("Key", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(raw, "F", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(raw, "[F]", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (objName.Contains("Title", StringComparison.OrdinalIgnoreCase) ||
                objName.Contains("Header", StringComparison.OrdinalIgnoreCase))
            {
                t.text = nextName;
            }
            else
            {
                // 如果原文本带有 "[F] " 前缀，保留按键前缀不覆盖
                int closeBracket = raw.IndexOf(']');
                if (raw.StartsWith("[") && closeBracket > 0 && closeBracket <= 4)
                {
                    string keyPrefix = raw.Substring(0, closeBracket + 1);
                    t.text = $"{keyPrefix} {labelText}";
                }
                else
                {
                    t.text = labelText;
                }
            }
        }
    }

    private int GetCurrentActivePoolIndex()
    {
        if (playerWeapon == null || playerWeapon.allWeapons == null) return -1;

        if (playerWeapon.equippedIndices != null)
        {
            for (int i = 0; i < playerWeapon.equippedIndices.Length; i++)
            {
                int poolIdx = playerWeapon.equippedIndices[i];
                if (poolIdx >= 0 && poolIdx < playerWeapon.allWeapons.Length)
                {
                    GameObject weaponObj = playerWeapon.allWeapons[poolIdx].weaponObject;
                    if (weaponObj != null && weaponObj.activeInHierarchy)
                    {
                        return poolIdx;
                    }
                }
            }
        }

        for (int i = 0; i < playerWeapon.allWeapons.Length; i++)
        {
            GameObject weaponObj = playerWeapon.allWeapons[i].weaponObject;
            if (weaponObj != null && weaponObj.activeInHierarchy)
            {
                return i;
            }
        }

        return 0;
    }

    private int GetNextAvailableWeaponIndex()
    {
        if (playerWeapon == null || playerWeapon.allWeapons == null || playerWeapon.allWeapons.Length == 0)
            return -1;

        int total = playerWeapon.allWeapons.Length;
        int currentIdx = Mathf.Max(0, GetCurrentActivePoolIndex());

        for (int offset = 1; offset <= total; offset++)
        {
            int candidate = (currentIdx + offset) % total;
            if (!IsPoolIndexEquipped(candidate))
            {
                return candidate;
            }
        }

        return (currentIdx + 1) % total;
    }

    private bool IsPoolIndexEquipped(int poolIndex)
    {
        if (playerWeapon == null || playerWeapon.equippedIndices == null) return false;

        for (int i = 0; i < playerWeapon.equippedIndices.Length; i++)
        {
            if (playerWeapon.equippedIndices[i] == poolIndex)
            {
                return true;
            }
        }
        return false;
    }
}