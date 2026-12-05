using TMPro;
using UnityEngine;

public class NameTag : MonoBehaviour
{
    public string displayName = "Enemy";
    public Color textColor = Color.white;
    public float hideDistance = 40f;       // too far away = hidden. 0 = always show

    TextMeshProUGUI label;
    Canvas canvas;
    Transform cam;

    void Start()
    {
        label = GetComponentInChildren<TextMeshProUGUI>(true);
        canvas = GetComponentInChildren<Canvas>(true);

        if (label != null)
        {
            label.text = displayName;
            label.color = textColor;
        }

        if (Camera.main != null) cam = Camera.main.transform;
    }

    void LateUpdate()
    {
        if (cam == null)
        {
            if (Camera.main != null) cam = Camera.main.transform;
            return;
        }

        // Face the camera (copy its rotation so the text is never backwards)
        transform.rotation = cam.rotation;

        // Hide when far away
        if (canvas != null && hideDistance > 0f)
        {
            float distance = Vector3.Distance(cam.position, transform.position);
            canvas.enabled = distance <= hideDistance;
        }
    }
}