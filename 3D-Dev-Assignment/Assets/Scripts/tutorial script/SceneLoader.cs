using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoader : MonoBehaviour
{
    public void LoadScene(string sceneName)
    {
        // Use the fade if the SceneFader exists, otherwise load directly
        if (SceneFader.Instance != null)
            SceneFader.Instance.LoadSceneWithFade(sceneName, null);
        else
            SceneManager.LoadScene(sceneName);
    }
}