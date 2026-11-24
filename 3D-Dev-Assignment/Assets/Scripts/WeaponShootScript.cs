using SwitchbackGames.BulletTracers;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Pool;
using Kinemation.SightsAligner;

[RequireComponent(typeof(AudioSource))]
public class WeaponShoot : MonoBehaviour
{
    public Camera playerCamera;
    public Transform muzzlePoint;
    public Transform weaponTransform;
    public float maxRange = 1000f;
    public float fireRate = 0.1f;

    public int magazineSize = 30;
    public float reloadDuration = 1.8f;
    public AudioClip reloadSound;

    public VisualTracer tracerPrefab;
    public SmokeTrail smokeTrailPrefab;
    public float smokeSpeed = 200f;
    public GameObject impactPrefab;

    public ParticleSystem muzzleFlash;
    public ParticleSystem muzzleSparks;
    public ParticleSystem muzzleSmoke;

    public AudioClip shootSound;
    [Range(0f, 1f)]
    public float shootVolume = 0.8f;

    Animator anim;
    CoreAnimComponent coreAnim;
    AudioSource audioSource;
    InputAction fireAction;
    InputAction reloadAction;
    ObjectPool<VisualTracer> tracerPool;
    Action<VisualTracer> releaseTracerAction;

    int currentAmmo;
    bool isFiring;
    bool isReloading;
    float nextFireTime;

    void Awake()
    {
        anim = GetComponentInChildren<Animator>();
        coreAnim = GetComponent<CoreAnimComponent>();
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;

        currentAmmo = magazineSize;

        if (playerCamera == null)
        {
            playerCamera = Camera.main;
        }

        fireAction = InputSystem.actions.FindAction("Player/Attack");
        reloadAction = new InputAction("Reload", InputActionType.Button, "<Keyboard>/r");

        if (tracerPrefab != null)
        {
            tracerPool = new ObjectPool<VisualTracer>(
                createFunc: () => Instantiate(tracerPrefab),
                actionOnGet: t => { if (t != null) t.gameObject.SetActive(true); },
                actionOnRelease: t => { if (t != null) t.gameObject.SetActive(false); },
                actionOnDestroy: t => { if (t != null) Destroy(t.gameObject); },
                collectionCheck: false,
                defaultCapacity: 20,
                maxSize: 100
            );
            releaseTracerAction = t =>
            {
                if (t != null && tracerPool != null)
                {
                    tracerPool.Release(t);
                }
            };
        }
    }
    void OnDestroy()
    {
            if (tracerPool != null)
            {
                tracerPool.Clear();
            }
    }
    void OnEnable()
    {
        if (fireAction != null)
        {
            fireAction.Enable();
            fireAction.performed += OnFirePerformed;
            fireAction.canceled += OnFireCanceled;
        }

        if (reloadAction != null)
        {
            reloadAction.Enable();
            reloadAction.performed += OnReloadPerformed;
        }
    }

    void OnDisable()
    {
        if (fireAction != null)
        {
            fireAction.performed -= OnFirePerformed;
            fireAction.canceled -= OnFireCanceled;
            fireAction.Disable();
        }

        if (reloadAction != null)
        {
            reloadAction.performed -= OnReloadPerformed;
            reloadAction.Disable();
        }
    }

    void Update()
    {
        if (isReloading) return;

        if (isFiring && Time.time >= nextFireTime)
        {
            if (currentAmmo > 0)
            {
                nextFireTime = Time.time + fireRate;
                Shoot();
            }
            else
            {
                StartCoroutine(ReloadRoutine());
            }
        }
    }

    void OnFirePerformed(InputAction.CallbackContext context)
    {
        isFiring = true;
    }

    void OnFireCanceled(InputAction.CallbackContext context)
    {
        isFiring = false;
    }

    void OnReloadPerformed(InputAction.CallbackContext context)
    {
        if (!isReloading && currentAmmo < magazineSize)
        {
            StartCoroutine(ReloadRoutine());
        }
    }

    IEnumerator ReloadRoutine()
    {
        isReloading = true;
        isFiring = false;

        if (anim != null)
        {
            anim.SetBool("Fire", false);
        }

        if (reloadSound != null && audioSource != null)
        {
            audioSource.pitch = 1f;
            audioSource.PlayOneShot(reloadSound, shootVolume);
        }

        if (coreAnim != null)
        {
            coreAnim.aiming = false;
        }

        Quaternion originalRot = Quaternion.identity;
        Vector3 originalPos = Vector3.zero;

        if (weaponTransform != null)
        {
            originalRot = weaponTransform.localRotation;
            originalPos = weaponTransform.localPosition;
            weaponTransform.localRotation = originalRot * Quaternion.Euler(25f, 0f, -35f);
            weaponTransform.localPosition = originalPos + new Vector3(0f, -0.08f, 0f);
        }

        yield return new WaitForSeconds(reloadDuration);

        if (weaponTransform != null)
        {
            weaponTransform.localRotation = originalRot;
            weaponTransform.localPosition = originalPos;
        }

        currentAmmo = magazineSize;
        isReloading = false;
    }

    void Shoot()
    {
        if (playerCamera == null || muzzlePoint == null) return;

        currentAmmo--;

        if (shootSound != null && audioSource != null)
        {
            audioSource.pitch = UnityEngine.Random.Range(0.95f, 1.05f);
            audioSource.PlayOneShot(shootSound, shootVolume);
        }

        if (muzzleFlash != null) muzzleFlash.Play(true);
        if (muzzleSparks != null) muzzleSparks.Play(true);
        if (muzzleSmoke != null) muzzleSmoke.Play(true);

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        Vector3 targetPoint;

        if (Physics.Raycast(ray, out RaycastHit hit, maxRange))
        {
            targetPoint = hit.point;

            if (impactPrefab != null)
            {
                Instantiate(impactPrefab, hit.point + hit.normal * 0.01f, Quaternion.LookRotation(hit.normal));
            }
        }
        else
        {
            targetPoint = ray.origin + ray.direction * maxRange;
        }

        if (tracerPool != null)
        {
            VisualTracer tracer = tracerPool.Get();
            tracer.SetReleaseAction(releaseTracerAction);
            tracer.Initialize(muzzlePoint, targetPoint, playerCamera);
        }

        if (smokeTrailPrefab != null)
        {
            SmokeTrail smoke = Instantiate(smokeTrailPrefab, muzzlePoint.position, Quaternion.identity);
            smoke.Initialize(muzzlePoint, targetPoint, smokeSpeed);
        }
    }
}