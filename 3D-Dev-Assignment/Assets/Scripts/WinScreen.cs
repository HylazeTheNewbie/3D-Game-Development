using UnityEngine;

// Win scene: frees the mouse and plays the intro animation
// (title zooms in, then the texts and the button fade in one after another),
// then keeps the title pulsing and the blood cells drifting.
public class WinScreen : MonoBehaviour
{
    [Header("Animated parts")]
    public RectTransform title;
    public CanvasGroup titleGroup;
    public CanvasGroup[] revealInOrder;     // shown one after another after the title
    public RectTransform[] floatingCells;   // drift upward in the background

    [Header("Timing")]
    public float titleDuration = 0.9f;
    public float revealDelay = 0.35f;
    public float revealDuration = 0.6f;
    public float cellSpeed = 40f;

    float startTime;
    float[] cellSpeeds;
    float[] cellSway;

    void Start()
    {
        Time.timeScale = 1f;
        startTime = Time.unscaledTime;

        if (titleGroup) titleGroup.alpha = 0f;
        foreach (CanvasGroup g in revealInOrder)
        {
            if (!g) continue;
            g.alpha = 0f;
            g.interactable = false;
            g.blocksRaycasts = false;
        }

        cellSpeeds = new float[floatingCells.Length];
        cellSway = new float[floatingCells.Length];
        for (int i = 0; i < floatingCells.Length; i++)
        {
            cellSpeeds[i] = cellSpeed * Random.Range(0.5f, 1.5f);
            cellSway[i] = Random.Range(0f, Mathf.PI * 2f);
        }
    }

    void Update()
    {
        // Same as GameOverScreen: make sure the player can use the mouse
        if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
        if (!Cursor.visible) Cursor.visible = true;

        float t = Time.unscaledTime - startTime;

        // Title: zoom in from big, then a slow "breathing" pulse
        if (title)
        {
            float k = Mathf.Clamp01(t / titleDuration);
            float ease = 1f - Mathf.Pow(1f - k, 3f);
            float pulse = k >= 1f ? 1f + Mathf.Sin((t - titleDuration) * 2f) * 0.025f : 1f;
            title.localScale = Vector3.one * Mathf.Lerp(1.8f, 1f, ease) * pulse;
            if (titleGroup) titleGroup.alpha = ease;
        }

        // The rest fades in one after another
        for (int i = 0; i < revealInOrder.Length; i++)
        {
            CanvasGroup g = revealInOrder[i];
            if (!g) continue;
            float begin = titleDuration + revealDelay * (i + 1);
            float a = Mathf.Clamp01((t - begin) / revealDuration);
            g.alpha = a;
            bool ready = a >= 1f;
            g.interactable = ready;
            g.blocksRaycasts = ready;
        }

        // Background cells drift up and wrap around
        for (int i = 0; i < floatingCells.Length; i++)
        {
            RectTransform cell = floatingCells[i];
            if (!cell) continue;
            Vector2 p = cell.anchoredPosition;
            p.y += cellSpeeds[i] * Time.unscaledDeltaTime;
            p.x += Mathf.Sin(t * 0.6f + cellSway[i]) * 12f * Time.unscaledDeltaTime;
            if (p.y > 700f) p.y = -700f;
            cell.anchoredPosition = p;
        }
    }
}
