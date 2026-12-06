using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PauseManager : MonoBehaviour
{
    [Header("HUD")]
    [SerializeField] private Button pauseHudButton;

    [Header("Panels")]
    [SerializeField] private GameObject pauseOverlayRoot; // Dark background + panels container
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject musicPanel;
    [SerializeField] private GameObject controlsPanel;

    [Header("Pause Panel Buttons")]
    [SerializeField] private Button continueButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button mainMenuButton; // Attach FadeSceneButton to this button!

    [Header("Settings Panel Buttons")]
    [SerializeField] private Button musicButton;
    [SerializeField] private Button controlsButton;
    [SerializeField] private Button settingsBackButton;

    [Header("Music Panel")]
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Button musicBackButton;

    [Header("Controls Panel")]
    [SerializeField] private Button controlsBackButton;

    [Header("Audio")]
    [SerializeField] private AudioMixer mixer;
    [SerializeField] private string musicVolumeParam = "MusicVolume";
    [SerializeField] private string sfxVolumeParam = "SFXVolume";

    [Header("Animation & Input")]
    [SerializeField] private float slideTime = 0.5f;
    [SerializeField] private KeyCode fallbackPauseKey = KeyCode.Escape;

    const float Top = 1f;
    const float Bottom = -1f;
    const float Stay = 0f;

    bool isPaused = false;
    bool isBusy = false;

    Vector2 pauseHome, settingsHome, musicHome, controlsHome;

    void Awake()
    {
        // Cache home positions before anything moves
        pauseHome = GetRect(pausePanel).anchoredPosition;
        settingsHome = GetRect(settingsPanel).anchoredPosition;
        musicHome = GetRect(musicPanel).anchoredPosition;
        controlsHome = GetRect(controlsPanel).anchoredPosition;
    }

    void Start()
    {
        //unloack cursor and set time scale to 1 on start
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        // Load saved volume settings
        float music = PlayerPrefs.GetFloat(musicVolumeParam, 1f);
        float sfx = PlayerPrefs.GetFloat(sfxVolumeParam, 1f);

        if (musicSlider != null)
        {
            musicSlider.SetValueWithoutNotify(music);
            musicSlider.onValueChanged.AddListener(v => SetVolume(musicVolumeParam, v));
        }

        if (sfxSlider != null)
        {
            sfxSlider.SetValueWithoutNotify(sfx);
            sfxSlider.onValueChanged.AddListener(v => SetVolume(sfxVolumeParam, v));
        }

        ApplyVolume(musicVolumeParam, music);
        ApplyVolume(sfxVolumeParam, sfx);

        // HUD Pause Button
        if (pauseHudButton != null)
            pauseHudButton.onClick.AddListener(PauseGame);

        // Pause Panel Buttons
        continueButton.onClick.AddListener(ResumeGame);
        settingsButton.onClick.AddListener(() => Go(pausePanel, Stay, settingsPanel, Bottom));

        // Reset Time.timeScale before FadeSceneButton triggers SceneFader
        if (mainMenuButton != null)
            mainMenuButton.onClick.AddListener(() => Time.timeScale = 1f);

        // Settings Panel Buttons (matches your MenuManager slide directions)
        musicButton.onClick.AddListener(() => Go(settingsPanel, Top, musicPanel, Bottom));
        controlsButton.onClick.AddListener(() => Go(settingsPanel, Top, controlsPanel, Bottom));
        settingsBackButton.onClick.AddListener(() => Go(settingsPanel, Bottom, pausePanel, Stay));

        // Sub-panels back to Settings
        musicBackButton.onClick.AddListener(() => Go(musicPanel, Bottom, settingsPanel, Top));
        controlsBackButton.onClick.AddListener(() => Go(controlsPanel, Bottom, settingsPanel, Top));

        // Ensure clean unpaused state on scene start
        ResetPanelsToDefault();
        pauseOverlayRoot.SetActive(false);
        if (pauseHudButton != null) pauseHudButton.gameObject.SetActive(true);
    }

    void Update()
    {
        if (WasPausePressed() && !isBusy)
        {
            if (isPaused)
                ResumeGame();
            else
                PauseGame();
        }
    }

    bool WasPausePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(fallbackPauseKey);
#endif
    }

    public void PauseGame()
    {
        if (isPaused) return;
        isPaused = true;

        Time.timeScale = 0f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (pauseHudButton != null) pauseHudButton.gameObject.SetActive(false);

        ResetPanelsToDefault();
        pauseOverlayRoot.SetActive(true);
    }

    public void ResumeGame()
    {
        if (!isPaused || isBusy) return;
        isPaused = false;

        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        pauseOverlayRoot.SetActive(false);
        if (pauseHudButton != null) pauseHudButton.gameObject.SetActive(true);
    }

    void ResetPanelsToDefault()
    {
        GetRect(pausePanel).anchoredPosition = pauseHome;
        GetRect(settingsPanel).anchoredPosition = settingsHome;
        GetRect(musicPanel).anchoredPosition = musicHome;
        GetRect(controlsPanel).anchoredPosition = controlsHome;

        pausePanel.SetActive(true);
        settingsPanel.SetActive(false);
        musicPanel.SetActive(false);
        controlsPanel.SetActive(false);
    }

    RectTransform GetRect(GameObject panel) => panel.GetComponent<RectTransform>();

    Vector2 HomeOf(GameObject panel)
    {
        if (panel == pausePanel) return pauseHome;
        if (panel == settingsPanel) return settingsHome;
        if (panel == musicPanel) return musicHome;
        return controlsHome;
    }

    void Go(GameObject outPanel, float outDir, GameObject inPanel, float inDir)
    {
        if (isBusy) return;
        StartCoroutine(Transition(outPanel, outDir, inPanel, inDir));
    }

    IEnumerator Transition(GameObject outPanel, float outDir, GameObject inPanel, float inDir)
    {
        isBusy = true;

        RectTransform outRect = GetRect(outPanel);
        RectTransform inRect = GetRect(inPanel);
        Vector2 outHome = HomeOf(outPanel);
        Vector2 inHome = HomeOf(inPanel);

        float height = ((RectTransform)inPanel.transform.parent).rect.height;

        Vector2 inStart = inHome + new Vector2(0, inDir * height);
        Vector2 outEnd = outHome + new Vector2(0, outDir * height);

        inRect.anchoredPosition = inStart;
        inPanel.SetActive(true);

        float timer = 0f;
        while (timer < slideTime)
        {
            timer += Time.unscaledDeltaTime; // Works while Time.timeScale == 0
            float t = Mathf.SmoothStep(0f, 1f, timer / slideTime);

            inRect.anchoredPosition = Vector2.Lerp(inStart, inHome, t);
            outRect.anchoredPosition = Vector2.Lerp(outHome, outEnd, t);

            yield return null;
        }

        inRect.anchoredPosition = inHome;
        outPanel.SetActive(false);
        outRect.anchoredPosition = outHome;

        isBusy = false;
    }

    void SetVolume(string parameter, float value)
    {
        ApplyVolume(parameter, value);
        PlayerPrefs.SetFloat(parameter, value);
    }

    void ApplyVolume(string parameter, float value)
    {
        if (mixer != null)
            mixer.SetFloat(parameter, Mathf.Log10(Mathf.Max(value, 0.0001f)) * 20f);
    }

    void OnDestroy()
    {
        // Safety net: never leave the game frozen if the scene unloads
        Time.timeScale = 1f;
    }
}