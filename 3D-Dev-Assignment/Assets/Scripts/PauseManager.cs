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

    /*void Awake()
    {
        // every panel fills 70% x 76% of the screen, centered
        foreach (GameObject p in new[] { pausePanel, settingsPanel, musicPanel, controlsPanel })
        {
            RectTransform r = GetRect(p);
            if (r == null) continue;
            r.anchorMin = new Vector2(0.15f, 0.12f);
            r.anchorMax = new Vector2(0.85f, 0.88f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
            r.localScale = Vector3.one;
        }

        pauseHome = GetHome(pausePanel);
        settingsHome = GetHome(settingsPanel);
        musicHome = GetHome(musicPanel);
        controlsHome = GetHome(controlsPanel);
    }*/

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
        if(continueButton != null)
            continueButton.onClick.AddListener(ResumeGame);
        if (settingsButton != null && pausePanel != null && settingsPanel != null)
            settingsButton.onClick.AddListener(() => Go(pausePanel, Top, settingsPanel, Bottom));  


        // Reset Time.timeScale before FadeSceneButton triggers SceneFader
        if (mainMenuButton != null)
            mainMenuButton.onClick.AddListener(() => Time.timeScale = 1f);

        // Settings Panel Buttons (matches your MenuManager slide directions)
        if (musicButton != null)
        {
            musicButton.interactable = musicPanel != null;
            if (musicPanel != null && settingsPanel != null)
                musicButton.onClick.AddListener(() => Go(settingsPanel, Top, musicPanel, Bottom));
        }
        if (controlsButton != null)
        {
            controlsButton.interactable = controlsPanel != null;
            if (controlsPanel != null && settingsPanel != null)
                controlsButton.onClick.AddListener(() => Go(settingsPanel, Top, controlsPanel, Bottom));
        }
        if (settingsBackButton != null && settingsPanel != null && pausePanel != null)
            settingsBackButton.onClick.AddListener(() => Go(settingsPanel, Bottom, pausePanel, Top));

        // Sub-panels back to Settings
        if (musicBackButton != null && musicPanel != null && settingsPanel != null)
            musicBackButton.onClick.AddListener(() => Go(musicPanel, Bottom, settingsPanel, Top));
        if (controlsBackButton != null && controlsPanel != null && settingsPanel != null)
            controlsBackButton.onClick.AddListener(() => Go(controlsPanel, Bottom, settingsPanel, Top));

        // Ensure clean unpaused state on scene start
        ResetPanelsToDefault();
        if (pauseOverlayRoot != null) pauseOverlayRoot.SetActive(false);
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

    void ResetPanelsToDefault()
    {
        SetPosition(pausePanel, pauseHome);
        SetPosition(settingsPanel, settingsHome);
        SetPosition(musicPanel, musicHome);
        SetPosition(controlsPanel, controlsHome);

        if (pausePanel != null) pausePanel.SetActive(true);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (musicPanel != null) musicPanel.SetActive(false);
        if (controlsPanel != null) controlsPanel.SetActive(false);
    }

    RectTransform GetRect(GameObject panel) => panel != null ? panel.GetComponent<RectTransform>() : null;

    Vector2 GetHome(GameObject panel)
    {
        RectTransform rect = GetRect(panel);
        return rect != null ? rect.anchoredPosition : Vector2.zero;
    }

    void SetPosition(GameObject panel, Vector2 position)
    {
        RectTransform rect = GetRect(panel);
        if (rect != null) rect.anchoredPosition = position;
    }

    Vector2 HomeOf(GameObject panel)
    {
        if (panel == pausePanel) return pauseHome;
        if (panel == settingsPanel) return settingsHome;
        if (panel == musicPanel) return musicHome;
        return controlsHome;
    }

    void Go(GameObject outPanel, float outDir, GameObject inPanel, float inDir)
    {
        if (isBusy || outPanel == null || inPanel == null) return;
        StartCoroutine(Transition(outPanel, outDir, inPanel, inDir));
    }

    IEnumerator Transition(GameObject outPanel, float outDir, GameObject inPanel, float inDir)
    {
        isBusy = true;

        RectTransform outRect = GetRect(outPanel);
        RectTransform inRect = GetRect(inPanel);
        RectTransform parentRect = inPanel.transform.parent as RectTransform;
        if (outRect == null || inRect == null || parentRect == null)
        {
            isBusy = false;
            yield break;
        }
        Vector2 outHome = HomeOf(outPanel);
        Vector2 inHome = HomeOf(inPanel);

        float height = parentRect.rect.height;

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

    // The pause panel slides up from the bottom
    IEnumerator OpenRoutine()
    {
        isBusy = true;

        RectTransform rect = GetRect(pausePanel);
        float height = ((RectTransform)pausePanel.transform.parent).rect.height;
        Vector2 start = pauseHome + new Vector2(0, -height);

        rect.anchoredPosition = start;

        float timer = 0f;
        while (timer < slideTime)
        {
            timer += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, timer / slideTime);
            rect.anchoredPosition = Vector2.Lerp(start, pauseHome, t);
            yield return null;
        }

        rect.anchoredPosition = pauseHome;
        isBusy = false;
    }

    // Whichever panel is open slides down, then the game resumes
    IEnumerator CloseRoutine()
    {
        isBusy = true;

        // Find the panel that is showing (pause, settings, music or controls)
        GameObject open = pausePanel;
        foreach (GameObject p in new[] { settingsPanel, musicPanel, controlsPanel })
        {
            if (p != null && p.activeSelf) open = p;
        }

        RectTransform rect = GetRect(open);
        Vector2 home = HomeOf(open);
        float height = ((RectTransform)open.transform.parent).rect.height;
        Vector2 end = home + new Vector2(0, -height);

        float timer = 0f;
        while (timer < slideTime)
        {
            timer += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, timer / slideTime);
            rect.anchoredPosition = Vector2.Lerp(home, end, t);
            yield return null;
        }

        // Now really resume
        isPaused = false;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (pauseOverlayRoot != null) pauseOverlayRoot.SetActive(false);
        if (pauseHudButton != null) pauseHudButton.gameObject.SetActive(true);

        rect.anchoredPosition = home;   // ready for the next pause
        isBusy = false;
    }

    public void PauseGame()
    {
        if (isPaused || isBusy) return;
        isPaused = true;

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (pauseHudButton != null) pauseHudButton.gameObject.SetActive(false);

        ResetPanelsToDefault();
        if (pauseOverlayRoot != null) pauseOverlayRoot.SetActive(true);

        StartCoroutine(OpenRoutine());
    }

    public void ResumeGame()
    {
        if (!isPaused || isBusy) return;
        StartCoroutine(CloseRoutine());
    }
}
