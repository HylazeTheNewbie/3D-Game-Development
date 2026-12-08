using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class ScienceFactTriggerScript : MonoBehaviour
{
    [Header("1. Shared UI Panel References")]
    public GameObject scienceFactPanel;
    public TMP_Text titleText;
    public TMP_Text factContentText;
    public Image factImage;
    public Button closeButton;

    [Header("2. Science Fact Content (Unique Per Object)")]
    public string factTitle = "Red Blood Cells (Erythrocytes)";
    [TextArea(4, 10)]
    public string factDescription = "Red blood cells carry oxygen from the lungs to tissues throughout the body using hemoglobin.";
    public Sprite factSprite;

    [Header("3. Trigger Settings")]
    [Tooltip("Check this if walking into a Trigger Collider should open the panel automatically")]
    public bool triggerOnEnter = false;
    public bool triggerOnce = true;
    public string playerTag = "Player";

    [Header("4. Gameplay Pause & Cursor")]
    public bool pauseGameWhenOpen = true;
    public bool unlockCursorWhenOpen = true;
    public bool allowKeyboardClose = true;

    private static ScienceFactTriggerScript _currentOpenTrigger;
    private bool _hasTriggered;
    private float _openedUnscaledTime;
    private WeaponShootScript[] _disabledWeapons;

    private void Start()
    {
        if (scienceFactPanel != null)
        {
            scienceFactPanel.SetActive(false);
        }
    }

    private void Update()
    {
        if (_currentOpenTrigger != this || scienceFactPanel == null || !scienceFactPanel.activeSelf)
            return;

        if (allowKeyboardClose && Time.unscaledTime - _openedUnscaledTime > 0.25f && IsCloseKeyPressed())
        {
            ClosePanel();
        }
    }

    private bool IsCloseKeyPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            if (Keyboard.current.escapeKey.wasPressedThisFrame ||
                Keyboard.current.fKey.wasPressedThisFrame ||
                Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                return true;
            }
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Space))
        {
            return true;
        }
#endif

        return false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!triggerOnEnter) return;
        if (triggerOnce && _hasTriggered) return;

        if (other.CompareTag(playerTag) || other.transform.root.CompareTag(playerTag))
        {
            OpenPanel();
        }
    }

    public void OpenPanel()
    {
        if (scienceFactPanel == null) return;
        if (triggerOnce && _hasTriggered && triggerOnEnter) return;

        _hasTriggered = true;
        _currentOpenTrigger = this;
        _openedUnscaledTime = Time.unscaledTime;

        if (titleText != null)
        {
            titleText.text = factTitle;
        }

        if (factContentText != null)
        {
            factContentText.text = factDescription;
        }

        if (factImage != null)
        {
            if (factSprite != null)
            {
                factImage.sprite = factSprite;
                factImage.gameObject.SetActive(true);
            }
            else
            {
                factImage.gameObject.SetActive(false);
            }
        }

        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(ClosePanel);
            closeButton.onClick.AddListener(ClosePanel);
        }

        scienceFactPanel.SetActive(true);

        if (pauseGameWhenOpen)
        {
            Time.timeScale = 0f;
        }

        if (unlockCursorWhenOpen)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        SetPlayerShootingEnabled(false);
    }

    public void ClosePanel()
    {
        if (scienceFactPanel != null)
        {
            scienceFactPanel.SetActive(false);
        }

        if (pauseGameWhenOpen)
        {
            Time.timeScale = 1f;
        }

        if (unlockCursorWhenOpen)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        SetPlayerShootingEnabled(true);

        if (_currentOpenTrigger == this)
        {
            _currentOpenTrigger = null;
        }
    }

    public void TogglePanel()
    {
        if (scienceFactPanel != null && scienceFactPanel.activeSelf)
        {
            ClosePanel();
        }
        else
        {
            OpenPanel();
        }
    }

    private void SetPlayerShootingEnabled(bool enabledState)
    {
        if (!enabledState)
        {
            _disabledWeapons = FindObjectsByType<WeaponShootScript>(FindObjectsSortMode.None);
            for (int i = 0; i < _disabledWeapons.Length; i++)
            {
                if (_disabledWeapons[i] != null)
                {
                    _disabledWeapons[i].enabled = false;
                }
            }
        }
        else if (_disabledWeapons != null)
        {
            for (int i = 0; i < _disabledWeapons.Length; i++)
            {
                if (_disabledWeapons[i] != null)
                {
                    _disabledWeapons[i].enabled = true;
                }
            }
            _disabledWeapons = null;
        }
    }
}