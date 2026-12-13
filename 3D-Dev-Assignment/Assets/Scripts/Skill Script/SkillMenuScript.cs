using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

//Put this on an object that is ALWAYS active (e.g. the Canvas root), NOT on the panel itself,
//because a disabled panel cannot listen for the open key.
public class SkillMenuScript : MonoBehaviour
{
    [Header("Open / Close")]
    public GameObject panel;                  // the skill menu panel (starts hidden)
    public Key toggleKey = Key.K;
    [Tooltip("Drag PlayerController and WeaponShootScript here. They are switched off while the menu is open, " +
             "so the camera does not spin and clicking Unlock does not shoot.")]
    public MonoBehaviour[] disableWhileOpen;
    [Tooltip("Drag other panels / HUD / cameras here. They are hidden while the menu is open " +
             "and go back to how they were when it closes.")]
    public GameObject[] hideWhileOpen;

    [Header("Icons")]
    public SkillIconScript[] icons;

    [Header("UI")]
    public Button unlockButton;
    public TMP_Text unlockButtonLabel;
    public TMP_Text pointsText;
    public TMP_Text nameText;                 // optional
    public TMP_Text descriptionText;          // optional

    SkillIconScript selected;
    bool isOpen;
    bool[] wasActive;

    void OnEnable()
    {
        if (SkillManagerScript.Instance != null)
            SkillManagerScript.Instance.OnChanged += Refresh;
    }

    void OnDisable()
    {
        if (SkillManagerScript.Instance != null)
            SkillManagerScript.Instance.OnChanged -= Refresh;

        // Never leave the game frozen if the scene changes while the menu is open
        if (isOpen)
        {
            Time.timeScale = 1f;
            ShowHidden();
        }
    }

    void Start()
    {
        if (SkillManagerScript.Instance != null)
        {
            SkillManagerScript.Instance.OnChanged -= Refresh;
            SkillManagerScript.Instance.OnChanged += Refresh;
        }

        foreach (SkillIconScript icon in icons) icon.Setup(this);
        unlockButton.onClick.AddListener(OnUnlockPressed);

        SetOpen(false);
        Refresh();
    }

    void Update()
    {
        if (Keyboard.current == null) return;

        if (Keyboard.current[toggleKey].wasPressedThisFrame)
            SetOpen(!isOpen);
    }

    void SetOpen(bool open)
    {
        isOpen = open;
        panel.SetActive(open);
        Time.timeScale = open ? 0f : 1f;

        Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = open;

        foreach (MonoBehaviour m in disableWhileOpen)
        {
            if (m != null) m.enabled = !open;
        }

        if (open) HideOthers();
        else ShowHidden();

        if (!open) selected = null;
        Refresh();
    }

    void HideOthers()
    {
        wasActive = new bool[hideWhileOpen.Length];
        for (int i = 0; i < hideWhileOpen.Length; i++)
        {
            if (hideWhileOpen[i] == null) continue;
            wasActive[i] = hideWhileOpen[i].activeSelf;
            hideWhileOpen[i].SetActive(false);
        }
    }

    void ShowHidden()
    {
        if (wasActive == null) return;   // nothing was hidden yet

        for (int i = 0; i < hideWhileOpen.Length && i < wasActive.Length; i++)
        {
            if (hideWhileOpen[i] != null) hideWhileOpen[i].SetActive(wasActive[i]);
        }
        wasActive = null;
    }

    public void Select(SkillIconScript icon)
    {
        selected = icon;
        Refresh();
    }

    void OnUnlockPressed()
    {
        if (selected == null) return;
        SkillManagerScript.Instance.TryUpgrade(selected.skillId);   // fires OnChanged -> Refresh
    }

    void Refresh()
    {
        SkillManagerScript m = SkillManagerScript.Instance;
        if (m == null) return;

        pointsText.text = "DNA Points: " + m.skillPoints;

        foreach (SkillIconScript icon in icons)
        {
            icon.Refresh(
                icon == selected,
                m.GetLevel(icon.skillId),
                m.GetMaxLevel(icon.skillId),
                m.GetInfo(icon.skillId).isActive);
        }

        if (selected == null)
        {
            unlockButton.interactable = false;
            unlockButtonLabel.text = "Select a skill";
            if (nameText != null) nameText.text = "";
            if (descriptionText != null) descriptionText.text = "";
            return;
        }

        string id = selected.skillId;
        SkillManagerScript.SkillInfo info = m.GetInfo(id);
        int level = m.GetLevel(id);

        if (nameText != null)
        {
            nameText.text = info.isActive ? info.name : info.name + "  Lv " + level + "/" + m.GetMaxLevel(id);
        }
        if (descriptionText != null) descriptionText.text = m.GetDescription(id);

        if (m.IsMaxed(id))
        {
            unlockButton.interactable = false;
            unlockButtonLabel.text = info.isActive ? "Unlocked" : "Max level";
        }
        else
        {
            unlockButton.interactable = m.CanUpgrade(id);
            unlockButtonLabel.text = (level == 0 ? "Unlock (" : "Upgrade (") + m.GetCost(id) + ")";
        }
    }
}