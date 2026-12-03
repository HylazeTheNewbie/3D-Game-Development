using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class MenuManager : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject musicPanel;
    [SerializeField] private GameObject controlsPanel;

    [Header("Main Buttons")]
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
    [SerializeField] private float slideTime = 0.5f;   // seconds

    // Directions: +1 = top of the screen, -1 = bottom of the screen
    const float Top = 1f;
    const float Bottom = -1f;
    const float Stay = 0f;

    bool isBusy = false;   // true while a panel is moving
    Vector2 mainHome, settingsHome, musicHome, controlsHome;

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Remember where each panel sits on the screen (this is its "center")
        mainHome = GetRect(mainPanel).anchoredPosition;
        settingsHome = GetRect(settingsPanel).anchoredPosition;
        musicHome = GetRect(musicPanel).anchoredPosition;
        controlsHome = GetRect(controlsPanel).anchoredPosition;

        // Load saved volumes
        float music = PlayerPrefs.GetFloat("MusicVolume", 1);
        float sfx = PlayerPrefs.GetFloat("SFXVolume", 1);
        musicSlider.SetValueWithoutNotify(music);
        sfxSlider.SetValueWithoutNotify(sfx);
        ApplyVolume("MusicVolume", music);
        ApplyVolume("SFXVolume", sfx);

        // Main panel
        settingsButton.onClick.AddListener(() =>
            Go(mainPanel, Stay, settingsPanel, Bottom));
        exitButton.onClick.AddListener(ExitGame);

        // Setting panel
        musicButton.onClick.AddListener(() =>
            Go(settingsPanel, Top, musicPanel, Bottom));
        controlsButton.onClick.AddListener(() =>
            Go(settingsPanel, Top, controlsPanel, Bottom));
        backButton.onClick.AddListener(() =>
            Go(settingsPanel, Bottom, mainPanel, Stay));

        // Music and control panels go back to Setting
        musicBackButton.onClick.AddListener(() =>
            Go(musicPanel, Bottom, settingsPanel, Top));
        controlsBackButton.onClick.AddListener(() =>
            Go(controlsPanel, Bottom, settingsPanel, Top));

        // Sliders
        musicSlider.onValueChanged.AddListener(v => SetVolume("MusicVolume", v));
        sfxSlider.onValueChanged.AddListener(v => SetVolume("SFXVolume", v));

        // Start with only the main panel visible (no animation)
        mainPanel.SetActive(true);
        settingsPanel.SetActive(false);
        musicPanel.SetActive(false);
        controlsPanel.SetActive(false);
    }

    RectTransform GetRect(GameObject panel)
    {
        return panel.GetComponent<RectTransform>();
    }

    // Home position of a panel
    Vector2 HomeOf(GameObject panel)
    {
        if (panel == mainPanel) return mainHome;
        if (panel == settingsPanel) return settingsHome;
        if (panel == musicPanel) return musicHome;
        return controlsHome;
    }

    // outPanel leaves toward outDir, inPanel arrives from inDir
    void Go(GameObject outPanel, float outDir, GameObject inPanel, float inDir)
    {
        if (isBusy) return;   // ignore clicks while moving
        StartCoroutine(Transition(outPanel, outDir, inPanel, inDir));
    }

    IEnumerator Transition(GameObject outPanel, float outDir, GameObject inPanel, float inDir)
    {
        isBusy = true;

        RectTransform outRect = GetRect(outPanel);
        RectTransform inRect = GetRect(inPanel);
        Vector2 outHome = HomeOf(outPanel);
        Vector2 inHome = HomeOf(inPanel);

        // How far is "off the screen"? One canvas height
        float height = ((RectTransform)inPanel.transform.parent).rect.height;

        Vector2 inStart = inHome + new Vector2(0, inDir * height);
        Vector2 outEnd = outHome + new Vector2(0, outDir * height);

        // Put the new panel at its starting spot, then show it
        inRect.anchoredPosition = inStart;
        inPanel.SetActive(true);

        float timer = 0f;
        while (timer < slideTime)
        {
            timer += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, timer / slideTime);   // easing

            inRect.anchoredPosition = Vector2.Lerp(inStart, inHome, t);
            outRect.anchoredPosition = Vector2.Lerp(outHome, outEnd, t);

            yield return null;
        }

        // Finish: hide the old panel and put both back at their home spots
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