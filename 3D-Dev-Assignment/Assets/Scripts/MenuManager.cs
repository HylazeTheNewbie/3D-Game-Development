using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuManager : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject musicPanel;
    [SerializeField] private GameObject controlsPanel;

    [Header("Main Buttons")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button exitButton;

    [Header("Settings Buttons")]
    [SerializeField] private Button musicButton;
    [SerializeField] private Button controlsButton;
    [SerializeField] private Button backButton;

    [Header("Music Panel")]
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Button musicBackButton;

    [Header("Controls Panel")]
    [SerializeField] private Button controlsBackButton;

    [Header("Audio")]
    [SerializeField] private AudioMixer mixer;

    [Header("Animation")]
    [SerializeField] private float slideTime = 0.5f;

    [SerializeField] private string gameSceneName = "GameScene";

    const float Top = 1f;
    const float Bottom = -1f;

    bool isBusy = false;
    Vector2 mainHome, settingsHome, musicHome, controlsHome;

    void Awake()
    {
        mainHome = GetHome(mainPanel);
        settingsHome = GetHome(settingsPanel);
        musicHome = GetHome(musicPanel);
        controlsHome = GetHome(controlsPanel);
    }

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Load saved volumes
        float music = PlayerPrefs.GetFloat("MusicVolume", 1f);
        float sfx = PlayerPrefs.GetFloat("SFXVolume", 1f);

        musicSlider.SetValueWithoutNotify(music);
        sfxSlider.SetValueWithoutNotify(sfx);

        ApplyVolume("MusicVolume", music);
        ApplyVolume("SFXVolume", sfx);

        // Main buttons (slide transitions matching PauseManager)
        settingsButton.onClick.AddListener(() => Go(mainPanel, Top, settingsPanel, Bottom));
        exitButton.onClick.AddListener(ExitGame);

        // Settings buttons
        musicButton.onClick.AddListener(() => Go(settingsPanel, Top, musicPanel, Bottom));
        controlsButton.onClick.AddListener(() => Go(settingsPanel, Top, controlsPanel, Bottom));
        backButton.onClick.AddListener(() => Go(settingsPanel, Bottom, mainPanel, Top));

        // Back buttons in sub-panels go to Settings
        musicBackButton.onClick.AddListener(() => Go(musicPanel, Bottom, settingsPanel, Top));
        controlsBackButton.onClick.AddListener(() => Go(controlsPanel, Bottom, settingsPanel, Top));

        // Sliders
        musicSlider.onValueChanged.AddListener(v => SetVolume("MusicVolume", v));
        sfxSlider.onValueChanged.AddListener(v => SetVolume("SFXVolume", v));

        ResetPanelsToDefault();
    }

    void ResetPanelsToDefault()
    {
        SetPosition(mainPanel, mainHome);
        SetPosition(settingsPanel, settingsHome);
        SetPosition(musicPanel, musicHome);
        SetPosition(controlsPanel, controlsHome);

        if (mainPanel != null) mainPanel.SetActive(true);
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
        if (panel == mainPanel) return mainHome;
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
            timer += Time.unscaledDeltaTime;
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

    void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}