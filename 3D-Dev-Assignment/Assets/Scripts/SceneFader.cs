using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneFader : MonoBehaviour
{
    public static SceneFader Instance;

    public float fadeTime = 1.5f;
    public Color fadeColor = Color.black;

    CanvasGroup group;
    AudioSource ownSource;     // plays the "game start" sound
    bool isLoading = false;

    void Awake()
    {
        // Only one fader can exist (important if you come back to the menu later)
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);   // stays alive in the next scene, so it can fade in there too

        BuildFadeScreen();

        ownSource = gameObject.AddComponent<AudioSource>();
        ownSource.playOnAwake = false;

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void Start()
    {
        StartCoroutine(FadeIn());        // fade in when the menu opens
    }

    void OnDestroy()
    {
        if (Instance == this)
            SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    // Draws a full-screen black image using code
    void BuildFadeScreen()
    {
        GameObject canvasObject = new GameObject("FadeCanvas");
        canvasObject.transform.SetParent(transform);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;                       // draw on top of everything
        canvasObject.AddComponent<GraphicRaycaster>();   // so it can block clicks
        group = canvasObject.AddComponent<CanvasGroup>();

        GameObject imageObject = new GameObject("FadeImage");
        imageObject.transform.SetParent(canvasObject.transform, false);

        Image image = imageObject.AddComponent<Image>();
        image.color = fadeColor;

        RectTransform rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;    // stretch to fill the screen
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        group.alpha = 1f;                 // start fully black
    }

    // Buttons call this
    public void LoadSceneWithFade(string sceneName, AudioClip startSound)
    {
        if (isLoading) return;            // stops double clicks

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogWarning("Scene not found: " + sceneName + ". Add it in Build Profiles > Scene List.");
            return;
        }

        isLoading = true;
        StartCoroutine(FadeOutAndLoad(sceneName, startSound));
    }

    IEnumerator FadeOutAndLoad(string sceneName, AudioClip startSound)
    {
        if (startSound != null) ownSource.PlayOneShot(startSound);

        string sceneAtClick = SceneManager.GetActiveScene().name;

        AudioSource[] sources = FindObjectsByType<AudioSource>(FindObjectsSortMode.None);
        float[] startVolumes = new float[sources.Length];
        for (int i = 0; i < sources.Length; i++)
        {
            startVolumes[i] = sources[i].volume;
        }

        group.blocksRaycasts = true;

        float timer = 0f;
        while (timer < fadeTime)
        {
            // Something else already changed the scene, so stop this fade
            if (SceneManager.GetActiveScene().name != sceneAtClick)
            {
                isLoading = false;
                yield break;
            }

            timer += Time.deltaTime;
            float t = timer / fadeTime;

            group.alpha = t;

            for (int i = 0; i < sources.Length; i++)
            {
                if (sources[i] != null && sources[i] != ownSource)
                    sources[i].volume = Mathf.Lerp(startVolumes[i], 0f, t);
            }

            yield return null;
        }

        group.alpha = 1f;
        SceneManager.LoadScene(sceneName);
    }

    // Runs every time a new scene finishes loading
    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        isLoading = false;
        StartCoroutine(FadeIn());
    }

    IEnumerator FadeIn()
    {
        group.blocksRaycasts = true;
        group.alpha = 1f;

        float timer = 0f;
        while (timer < fadeTime)
        {
            timer += Time.deltaTime;
            group.alpha = 1f - (timer / fadeTime);
            yield return null;
        }

        group.alpha = 0f;
        group.blocksRaycasts = false;     // buttons can be clicked again
    }
}