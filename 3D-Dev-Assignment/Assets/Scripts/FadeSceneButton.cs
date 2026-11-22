using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class FadeSceneButton : MonoBehaviour
{
    public string sceneName;        // type the scene to load
    public AudioClip startSound;    // optional: a bigger sound when the game starts

    void Awake()
    {
        GetComponent<Button>().onClick.AddListener(OnClick);
    }

    void OnClick()
    {
        if (SceneFader.Instance != null)
        {
            SceneFader.Instance.LoadSceneWithFade(sceneName, startSound);
        }
        else
        {
            SceneManager.LoadScene(sceneName);   // no fader in the scene, so load directly
        }
    }
}