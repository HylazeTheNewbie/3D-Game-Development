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

    [SerializeField] private string gameSceneName = "GameScene";

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;//mouse open
        Cursor.visible = true;

        // Load saved volumes
        float music = PlayerPrefs.GetFloat("MusicVolume", 1);
        float sfx = PlayerPrefs.GetFloat("SFXVolume", 1);
        //Moves the sliders to the saved values without triggering the “value changed” event.
        musicSlider.SetValueWithoutNotify(music);
        sfxSlider.SetValueWithoutNotify(sfx);
        //Sends the saved volumes to the mixer. The text in quotes is the exposed parameter name in the mixer.
        ApplyVolume("MusicVolume", music);
        ApplyVolume("SFXVolume", sfx);

        // Main buttons
        //startButton.onClick.AddListener(StartGame);
        settingsButton.onClick.AddListener(() => ShowPanel(settingsPanel));
        exitButton.onClick.AddListener(ExitGame);

        // Settings buttons
        musicButton.onClick.AddListener(() => ShowPanel(musicPanel));
        controlsButton.onClick.AddListener(() => ShowPanel(controlsPanel));
        backButton.onClick.AddListener(() => ShowPanel(mainPanel));

        // Back buttons in sub-panels go to Settings
        musicBackButton.onClick.AddListener(() => ShowPanel(settingsPanel));
        controlsBackButton.onClick.AddListener(() => ShowPanel(settingsPanel));

        // Sliders
        musicSlider.onValueChanged.AddListener(v => SetVolume("MusicVolume", v));
        sfxSlider.onValueChanged.AddListener(v => SetVolume("SFXVolume", v));

        ShowPanel(mainPanel);
    }

    // Shows one panel and hides all the others
    void ShowPanel(GameObject panelToShow)
    {
        mainPanel.SetActive(false);
        settingsPanel.SetActive(false);
        musicPanel.SetActive(false);
        controlsPanel.SetActive(false);

        panelToShow.SetActive(true);
    }

    void SetVolume(string parameter, float value)
    {
        ApplyVolume(parameter, value);
        PlayerPrefs.SetFloat(parameter, value);
    }

    void ApplyVolume(string parameter, float value)
    {
        // Slider 0.0001-1 -> decibels (-80 to 0)
        mixer.SetFloat(parameter, Mathf.Log10(Mathf.Max(value, 0.0001f)) * 20f);
    }

    /*void StartGame()
    {
        SceneManager.LoadScene(gameSceneName);
    }*/

    void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}