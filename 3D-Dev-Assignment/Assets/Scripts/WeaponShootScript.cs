using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class WeaponShootScript : MonoBehaviour
{
    public InputAction fireAction = new InputAction("Fire", InputActionType.Button, "<Mouse>/leftButton");
    public Camera mainCam;
    public Transform muzzlePoint;
    public GameObject bulletTracerPrefab;
    public float tracerSpeed = 150f;
    public float damage = 25f;
    public float range = 100f;
    public float fireRate = 10f;
    public bool isAutomatic = true;
    public LayerMask hitLayers = ~0;

    private float nextTimeToFire = 0f;

    private void Start()
    {
        if (mainCam == null)
            mainCam = Camera.main;
    }

    private void OnEnable()
    {
        fireAction.Enable();
    }

    private void OnDisable()
    {
        fireAction.Disable();
    }

    private void Update()
    {
        bool firePressed = isAutomatic ? fireAction.IsPressed() : fireAction.WasPressedThisFrame();
        if (firePressed && Time.time >= nextTimeToFire)
        {
            nextTimeToFire = Time.time + 1f / fireRate;
            Shoot();
        }
    }

    private void Shoot()
    {
        if (mainCam == null) return;

        Ray ray = mainCam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        Vector3 targetPoint;

        if (Physics.Raycast(ray, out RaycastHit hit, range, hitLayers))
        {
            targetPoint = hit.point;
        }
        else
        {
            targetPoint = ray.GetPoint(range);
        }

        SpawnBulletTracer(targetPoint);
    }

    private void SpawnBulletTracer(Vector3 targetPoint)
    {
        if (bulletTracerPrefab == null || muzzlePoint == null) return;

        Vector3 dir = (targetPoint - muzzlePoint.position).normalized;
        GameObject tracer = Instantiate(bulletTracerPrefab, muzzlePoint.position, Quaternion.LookRotation(dir));

        StartCoroutine(MoveTracerRoutine(tracer, targetPoint));
    }

    private IEnumerator MoveTracerRoutine(GameObject tracer, Vector3 targetPoint)
    {
        while (tracer != null && Vector3.Distance(tracer.transform.position, targetPoint) > 0.5f)
        {
            tracer.transform.position = Vector3.MoveTowards(tracer.transform.position, targetPoint, tracerSpeed * Time.deltaTime);
            yield return null;
        }

        if (tracer != null)
        {
            Destroy(tracer, 0.05f);
        }
    }
}