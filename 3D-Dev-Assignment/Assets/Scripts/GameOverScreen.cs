using UnityEngine;

public class GameOverScreen : MonoBehaviour
{
    void Start()
    {
        Time.timeScale = 1f;
    }

    void Update()
    {
        if (Cursor.lockState != CursorLockMode.None)
        {
            Cursor.lockState = CursorLockMode.None;
        }
        if (!Cursor.visible)
        {
            Cursor.visible = true;
        }
    }
}