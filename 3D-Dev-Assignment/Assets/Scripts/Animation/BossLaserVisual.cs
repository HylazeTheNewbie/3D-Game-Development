using UnityEngine;

[DisallowMultipleComponent]
public sealed class BossLaserVisual : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField, Min(0f)] private float turnSpeed = 100f;
    [SerializeField, Min(1f)] private float beamLength = 40f;
    private LineRenderer beam;
    private Vector3 aimDirection;
    private bool tracking; public bool IsActive => beam && beam.enabled && tracking;

    private void Awake()
    {
        if (!target && GameObject.Find("Player")) target = GameObject.Find("Player").transform;
        var go = new GameObject("BossLaserBeam"); go.transform.SetParent(transform, false);
        beam = go.AddComponent<LineRenderer>(); beam.positionCount = 2; beam.useWorldSpace = true;
        beam.enabled = false; beam.startWidth = .75f; beam.endWidth = .55f;
        beam.alignment = LineAlignment.View; beam.textureMode = LineTextureMode.Stretch;
        var shader = Shader.Find("Sprites/Default");
        if (shader) beam.material = new Material(shader);
        beam.startColor = new Color(.9f,.1f,1f,.95f); beam.endColor = new Color(1f,.25f,.8f,.75f);
    }

    private Vector3 Origin => transform.position + transform.forward*2f + Vector3.up*6f;

    private void LateUpdate()
    {
        if (!beam || !beam.enabled) return;
        if (tracking && target)
        {
            Vector3 desired = (target.position + Vector3.up - Origin).normalized;
            aimDirection = Vector3.RotateTowards(aimDirection, desired, turnSpeed*Mathf.Deg2Rad*Time.deltaTime, 0f);
        }
        beam.SetPosition(0, Origin);
        beam.SetPosition(1, Origin + aimDirection*beamLength);
    }

    public void Charge()
    {
        if (!target || !beam) return;
        aimDirection = (target.position + Vector3.up - Origin).normalized;
        tracking = false; beam.enabled = true;
        beam.startWidth = .12f; beam.endWidth = .08f;
    }

    public void StartBeam()
    {
        if (!beam) return;
        beam.enabled = true; tracking = true;
        beam.startWidth = .75f; beam.endWidth = .55f;
    }

    public bool TryGetBeamSegment(out Vector3 start, out Vector3 end) { start = Origin; end = Origin + aimDirection * beamLength; return IsActive; }
    public void StopBeam() { if (beam) beam.enabled = false; tracking = false; }
}
