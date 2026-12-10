using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Prevents a pause state from a previous Play Mode session or scene from
/// carrying into the next gameplay session.
/// </summary>
public static class GameplayTimeScaleBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ResetTimeScale()
    {
        Time.timeScale = 1f;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Time.timeScale = 1f;
    }
}
