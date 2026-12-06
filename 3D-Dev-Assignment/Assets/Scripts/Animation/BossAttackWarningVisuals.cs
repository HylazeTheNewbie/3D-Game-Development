using UnityEngine;

[DisallowMultipleComponent]
public sealed class BossAttackWarningVisuals : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField, Min(0.1f)] private float impactRadius = 3f;

    private Animator animator;
    private GameObject exclamation;
    private ParticleSystem impactRing;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        if (target == null && GameObject.Find("Player") != null) target = GameObject.Find("Player").transform;
        CreateMarkers();
        HideWarning();
    }

    private void LateUpdate()
    {
        if (exclamation == null || !exclamation.activeSelf) return;
        Transform head = animator != null ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
        exclamation.transform.position = head != null ? head.position + Vector3.up * 1.25f : transform.position + Vector3.up * 8f;
        Camera camera = Camera.main;
        if (camera != null) exclamation.transform.rotation = Quaternion.LookRotation(exclamation.transform.position - camera.transform.position, Vector3.up);
    }

    public void ShowWarning()
    {
        if (exclamation != null) exclamation.SetActive(true);
        if (impactRing == null || target == null || animator == null) return;
        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        if (!state.IsName("bossProjectileCastAnim") && !state.IsName("bossJumpAnim")) return;
        Vector3 point = target.position;
        RaycastHit[] hits = Physics.RaycastAll(point + Vector3.up * 100f, Vector3.down, 200f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float groundY = point.y;
        foreach (var hit in hits)
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform) || hit.transform == target || hit.transform.IsChildOf(target)) continue;
            if (hit.point.y > groundY || Mathf.Approximately(groundY, point.y)) groundY = hit.point.y;
        }
        impactRing.transform.position = new Vector3(point.x, groundY + 0.08f, point.z);
        impactRing.Play(true);
    }

    public void HideWarning()
    {
        if (exclamation != null) exclamation.SetActive(false);
        if (impactRing != null) impactRing.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void CreateMarkers()
    {
        exclamation = new GameObject("BossWarning_Exclamation_WorldSpace");
        exclamation.transform.SetParent(transform, false);
        var text = exclamation.AddComponent<TextMesh>();
        text.text = "!"; text.anchor = TextAnchor.MiddleCenter; text.alignment = TextAlignment.Center;
        text.fontSize = 96; text.characterSize = 0.12f; text.fontStyle = FontStyle.Bold;
        text.color = new Color(1f, 0.82f, 0.05f, 1f);

        var ringObject = new GameObject("BossWarning_ImpactRing_WorldSpace");
        ringObject.transform.SetParent(transform, false);
        impactRing = ringObject.AddComponent<ParticleSystem>();
        // Unity starts a new ParticleSystem immediately with its default settings.
        // Stop and clear it before changing duration or other main-module values.
        impactRing.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = impactRing.main; main.loop = true; main.playOnAwake = false; main.duration = 1f;
        main.startLifetime = 0.55f; main.startSpeed = 0f; main.startSize = 0.22f;
        main.startColor = new Color(1f, 0.24f, 0.04f, 0.95f); main.maxParticles = 512;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = impactRing.emission; emission.rateOverTime = 72f;
        var shape = impactRing.shape; shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = impactRadius; shape.radiusThickness = 0.03f; shape.arc = 360f;
        var fade = impactRing.colorOverLifetime; fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(new Color(1f,0.2f,0.02f),0f), new GradientColorKey(new Color(1f,0.8f,0.05f),1f) },
            new[] { new GradientAlphaKey(0.9f,0f), new GradientAlphaKey(0.55f,0.8f), new GradientAlphaKey(0f,1f) });
        fade.color = gradient;
    }
}
