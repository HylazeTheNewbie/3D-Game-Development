using UnityEngine;
using UnityEngine.Audio;

public class AudioController : MonoBehaviour
{
    [SerializeField] private AudioMixer mixer;

    void Start()
    {
        Set("MusicVolume");
        Set("SFXVolume");

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Set(string parameter)
    {
        float v = PlayerPrefs.GetFloat(parameter, 1f);
        mixer.SetFloat(parameter, Mathf.Log10(Mathf.Max(v, 0.0001f)) * 20f);
    }
}
