using UnityEngine;
using Kinemation.SightsAligner;

[System.Serializable]
public class WeaponSlotData
{
    public string weaponName;
    public GameObject weaponObject;
    public Transform aimPoint;
    public Transform rightHandGrip;
    public Transform leftHandGrip;
}

public class ProceduralFPSWeaponScript : MonoBehaviour
{
    [Header("1. Camera & Weapon Nodes")]
    public Transform weaponHolder;
    public Transform aimTarget;
    public Transform aimPoint;

    [Header("2. Hand Grip Points")]
    public Transform rightHandGrip;
    public Transform leftHandGrip;

    [Header("3. Character Arm Bones")]
    public Transform rightHandBone;
    public Transform leftHandBone;
    public Transform rightElbowHint;
    public Transform leftElbowHint;

    [Header("4. Aiming & Input")]
    public bool aiming;
    public bool useRightClickInput = true;
    public float aimSpeed = 12f;
    public bool enableHandIK = true;

    [Header("5. Weapon Pool & Equipped Slots")]
    public WeaponSlotData[] allWeapons;
    public int[] equippedIndices = new int[2] { 0, 1 };

    private Vector3 _hipLocalPos;
    private Quaternion _hipLocalRot;
    private float _smoothAim;
    private bool _initialized;
    private Transform _autoRightHint;
    private Transform _autoLeftHint;
    private int _activeSlot = 0;

    private static bool _hasSavedWeapons;
    private static int[] _savedEquippedIndices;
    private static int _savedActiveSlot;

    public int ActiveSlot => _activeSlot;

    public string CurrentWeaponName
    {
        get
        {
            if (allWeapons == null || equippedIndices == null || _activeSlot >= equippedIndices.Length) return "None";
            int poolIdx = equippedIndices[_activeSlot];
            if (poolIdx < 0 || poolIdx >= allWeapons.Length) return "None";
            return string.IsNullOrEmpty(allWeapons[poolIdx].weaponName)
                ? allWeapons[poolIdx].weaponObject.name
                : allWeapons[poolIdx].weaponName;
        }
    }

    public string GetNextAvailableWeaponName()
    {
        if (allWeapons == null || allWeapons.Length == 0) return "None";
        int currentPoolIndex = equippedIndices[_activeSlot];
        for (int offset = 1; offset <= allWeapons.Length; offset++)
        {
            int candidate = (currentPoolIndex + offset) % allWeapons.Length;
            if (candidate != equippedIndices[0] && candidate != equippedIndices[1])
            {
                return string.IsNullOrEmpty(allWeapons[candidate].weaponName)
                    ? allWeapons[candidate].weaponObject.name
                    : allWeapons[candidate].weaponName;
            }
        }
        return "None";
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticOnPlay()
    {
        ResetSavedWeapons();
    }

    // Call this when a NEW game starts (e.g. the Start button in the main menu)
    public static void ResetSavedWeapons()
    {
        _hasSavedWeapons = false;
        _savedEquippedIndices = null;
        _savedActiveSlot = 0;
    }

    private void SaveWeapons()
    {
        _savedEquippedIndices = (int[])equippedIndices.Clone();
        _savedActiveSlot = _activeSlot;
        _hasSavedWeapons = true;
    }

    private void LoadSavedWeapons()
    {
        if (!_hasSavedWeapons || _savedEquippedIndices == null) return;
        if (allWeapons == null || allWeapons.Length == 0) return;

        for (int i = 0; i < equippedIndices.Length && i < _savedEquippedIndices.Length; i++)
        {
            int idx = _savedEquippedIndices[i];
            if (idx >= 0 && idx < allWeapons.Length)
            {
                equippedIndices[i] = idx;
            }
        }

        _activeSlot = Mathf.Clamp(_savedActiveSlot, 0, equippedIndices.Length - 1);
    }

    private void Start()
    {
        AutoFindHandBones();

        if (weaponHolder != null)
        {
            _hipLocalPos = weaponHolder.localPosition;
            _hipLocalRot = weaponHolder.localRotation;
            _initialized = true;
        }

        if (allWeapons != null && allWeapons.Length > 0)
        {
            LoadSavedWeapons();
            EquipSlot(_activeSlot);
        }
    }

    private void Update()
    {
        if (useRightClickInput)
        {
            aiming = Input.GetMouseButton(1);
        }

        if (Input.GetKeyDown(KeyCode.Alpha1)) EquipSlot(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) EquipSlot(1);
    }

    public void SetAiming(bool isAiming)
    {
        aiming = isAiming;
    }

    public void EquipSlot(int slot)
    {
        if (slot < 0 || slot >= equippedIndices.Length) return;
        _activeSlot = slot;
        ActivateWeaponByPoolIndex(equippedIndices[_activeSlot]);
        SaveWeapons();
    }

    public void ReplaceCurrentWeapon(int weaponPoolIndex)
    {
        if (equippedIndices[0] == weaponPoolIndex)
        {
            EquipSlot(0);
            return;
        }
        if (equippedIndices[1] == weaponPoolIndex)
        {
            EquipSlot(1);
            return;
        }

        equippedIndices[_activeSlot] = weaponPoolIndex;
        ActivateWeaponByPoolIndex(weaponPoolIndex);
        SaveWeapons();
    }

    private void ActivateWeaponByPoolIndex(int poolIndex)
    {
        if (allWeapons == null || poolIndex < 0 || poolIndex >= allWeapons.Length) return;

        aiming = false;
        _smoothAim = 0f;
        if (weaponHolder != null)
        {
            weaponHolder.localPosition = _hipLocalPos;
            weaponHolder.localRotation = _hipLocalRot;
        }

        for (int i = 0; i < allWeapons.Length; i++)
        {
            if (allWeapons[i].weaponObject != null)
                allWeapons[i].weaponObject.SetActive(i == poolIndex);
        }

        aimPoint = allWeapons[poolIndex].aimPoint;
        rightHandGrip = allWeapons[poolIndex].rightHandGrip;
        leftHandGrip = allWeapons[poolIndex].leftHandGrip;
    }

    private void LateUpdate()
    {
        if (!_initialized || weaponHolder == null) return;

        UpdateWeaponPose();

        if (enableHandIK)
        {
            UpdateHandsIK();
        }
    }

    private void UpdateWeaponPose()
    {
        _smoothAim = Mathf.Lerp(_smoothAim, aiming ? 1f : 0f, Time.deltaTime * aimSpeed);

        Vector3 targetLocalPos = _hipLocalPos;
        Quaternion targetLocalRot = _hipLocalRot;

        if (aimTarget != null && aimPoint != null && weaponHolder.parent != null)
        {
            Quaternion localAimRot = Quaternion.Inverse(weaponHolder.rotation) * aimPoint.rotation;
            Quaternion adsWorldRot = aimTarget.rotation * Quaternion.Inverse(localAimRot);

            Quaternion deltaWorldRot = adsWorldRot * Quaternion.Inverse(weaponHolder.rotation);
            Vector3 currentWorldOffset = aimPoint.position - weaponHolder.position;
            Vector3 adsWorldPos = aimTarget.position - (deltaWorldRot * currentWorldOffset);

            targetLocalPos = weaponHolder.parent.InverseTransformPoint(adsWorldPos);
            targetLocalRot = Quaternion.Inverse(weaponHolder.parent.rotation) * adsWorldRot;
        }

        weaponHolder.localPosition = Vector3.Lerp(_hipLocalPos, targetLocalPos, _smoothAim);
        weaponHolder.localRotation = Quaternion.Slerp(_hipLocalRot, targetLocalRot, _smoothAim);
    }

    private void UpdateHandsIK()
    {
        SolveArmIK(rightHandBone, rightHandGrip, GetOrCreateHint(ref _autoRightHint, rightElbowHint, 1f));
        SolveArmIK(leftHandBone, leftHandGrip, GetOrCreateHint(ref _autoLeftHint, leftElbowHint, -1f));
    }

    private Transform GetOrCreateHint(ref Transform autoHint, Transform userHint, float sideSign)
    {
        if (userHint != null) return userHint;

        if (autoHint == null)
        {
            var go = new GameObject(sideSign > 0 ? "AutoRightElbowHint" : "AutoLeftElbowHint");
            go.transform.SetParent(transform);
            autoHint = go.transform;
        }

        autoHint.position = transform.position + transform.up * 0.5f + transform.right * (sideSign * 1.5f) - transform.forward * 1.5f;
        return autoHint;
    }

    private void SolveArmIK(Transform handBone, Transform gripTarget, Transform hint)
    {
        if (handBone == null || gripTarget == null) return;
        if (handBone.parent == null || handBone.parent.parent == null) return;

        Transform forearm = handBone.parent;
        Transform upperArm = forearm.parent;

        AnimToolkitLib.SolveTwoBoneIK(upperArm, forearm, handBone, gripTarget, hint, 1f, 1f, 1f);
    }

    private void AutoFindHandBones()
    {
        if (rightHandBone != null && leftHandBone != null) return;

        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            string lower = t.name.ToLower();
            if (lower.Contains("thumb") || lower.Contains("index") || lower.Contains("middle")
                || lower.Contains("ring") || lower.Contains("pinky")) continue;

            if (rightHandBone == null && lower.EndsWith("righthand"))
                rightHandBone = t;
            else if (leftHandBone == null && lower.EndsWith("lefthand"))
                leftHandBone = t;
        }
    }
}