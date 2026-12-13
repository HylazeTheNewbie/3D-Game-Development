using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoader : MonoBehaviour
{
    [Header("Spawn (only used by LoadSceneAtSpawn)")]
    public string spawnPointId;

    public void LoadScene(string sceneName)
    {
        // Use the fade if the SceneFader exists, otherwise load directly
        if (SceneFader.Instance != null)
            SceneFader.Instance.LoadSceneWithFade(sceneName, null);
        else
            SceneManager.LoadScene(sceneName);
    }

    public void LoadSceneAtSpawn(string sceneName)
    {
        PlayerSpawnPointScript.PendingSpawnId = spawnPointId;
        LoadScene(sceneName);
    }
}
