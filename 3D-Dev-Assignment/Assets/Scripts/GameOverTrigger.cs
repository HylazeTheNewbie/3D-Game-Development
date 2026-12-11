using System.Collections;
using UnityEngine;

public class GameOverTrigger : MonoBehaviour
{
    public string gameOverScene = "GameOverScene";
    public float delayBeforeFade = 1.5f;   // time to see the death before the screen fades

    PlayerStateScript state;
    bool triggered;

    void Start()
    {
        state = GetComponentInChildren<PlayerStateScript>();
        if (state == null) state = GetComponentInParent<PlayerStateScript>();

        if (state != null) state.OnPlayerDeath += OnDeath;
        else Debug.LogWarning("GameOverTrigger: no PlayerStateScript found.");
    }

    void OnDestroy()
    {
        if (state != null) state.OnPlayerDeath -= OnDeath;
    }

    void OnDeath()
    {
        foreach (MonoBehaviour m in GetComponentsInChildren<MonoBehaviour>())
        {
            if (m is PlayerController || m is WeaponShootScript) m.enabled = false;
        }
        if (triggered) return;
        triggered = true;
        StartCoroutine(Routine());
    }

    IEnumerator Routine()
    {
        yield return new WaitForSeconds(delayBeforeFade);

        if (SceneFader.Instance != null)
            SceneFader.Instance.LoadSceneWithFade(gameOverScene, null);   // fades to black, loads, fades back in
        else
            UnityEngine.SceneManagement.SceneManager.LoadScene(gameOverScene);
    }
}