using System;
using SwitchbackGames.BulletTracers;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;
using UnityEngine.Pool;

public class WeaponShootScript : MonoBehaviour
{
    public Camera playerCamera;
    public Transform muzzlePoint;

    public float maxRange = 1000f;
    public float fireRate = 0.12f;
    public float hipfireSpread = 0.05f;
    public LayerMask hitLayers = ~0;

    public VisualTracer tracerPrefab;
    public SmokeTrail smokeTrailPrefab;
    public float smokeSpeed = 200f;
    public GameObject impactPrefab;

    public ParticleSystem muzzleFlash;
    public ParticleSystem muzzleSparks;
    public ParticleSystem muzzleSmoke;

    public AudioClip shootSound;
    [Range(0f, 1f)]
    public float shootVolume = 0.7f;

    AudioSource[] audioSources;
    int audioIndex;
    InputAction fireAction;
    ObjectPool<VisualTracer> tracerPool;
    Action<VisualTracer> releaseTracerAction;

    float nextFireTime;

    //blood particle effect
    HitEffectManager hitEffects;
    public AudioMixerGroup sfxGroup;
    void Awake()
    {
        audioSources = new AudioSource[5];
        for (int i = 0; i < audioSources.Length; i++)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.outputAudioMixerGroup = sfxGroup;   // here, once per speaker
            audioSources[i] = source;
        }

        if (playerCamera == null)
            playerCamera = Camera.main;

        fireAction = InputSystem.actions.FindAction("Player/Attack");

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
            releaseTracerAction = t => { if (t != null && tracerPool != null) tracerPool.Release(t); };
        }

        //blood effect
        hitEffects = GetComponentInParent<HitEffectManager>();
        if (hitEffects == null) hitEffects = FindFirstObjectByType<HitEffectManager>();
    }

    void OnEnable()
    {
        if (fireAction != null)
        {
            fireAction.Enable();
            fireAction.started += OnFireStarted;
        }
    }

    void OnDisable()
    {
        if (fireAction != null)
        {
            fireAction.started -= OnFireStarted;
            fireAction.Disable();
        }
    }

    void OnDestroy()
    {
        tracerPool?.Clear();
    }

    void Update()
    {
        if (Time.timeScale == 0)//pause all input
        {
            return;
        }
        if (fireAction != null && fireAction.IsPressed() && Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + fireRate;
            Shoot();
        }
    }

    void OnFireStarted(InputAction.CallbackContext context)
    {
        if (Time.timeScale == 0)
        {
            return;
        }
        if (Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + fireRate;
            Shoot();
        }
    }

    void Shoot()
    {
        if (playerCamera == null || muzzlePoint == null) return;

        PlayShootSound();
        PlayMuzzleParticle(muzzleFlash);
        PlayMuzzleParticle(muzzleSparks);
        PlayMuzzleParticle(muzzleSmoke);

        Vector3 rayOrigin = playerCamera.transform.position;
        Vector3 rayDirection = playerCamera.transform.forward;

        rayDirection += new Vector3(
            UnityEngine.Random.Range(-hipfireSpread, hipfireSpread),
            UnityEngine.Random.Range(-hipfireSpread, hipfireSpread),
            UnityEngine.Random.Range(-hipfireSpread, hipfireSpread)
        );
        rayDirection.Normalize();

        Vector3 targetPoint;

        if (Physics.Raycast(rayOrigin, rayDirection, out RaycastHit hit, maxRange, hitLayers))
        {
            targetPoint = hit.point;
            OnHit(hit);
        }
        else
        {
            targetPoint = rayOrigin + rayDirection * maxRange;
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

    void OnHit(RaycastHit hit)
    {
        if (impactPrefab != null)
        {
            Instantiate(impactPrefab, hit.point + hit.normal * 0.01f, Quaternion.LookRotation(hit.normal));
        }

        EnemyScript enemy = hit.collider.GetComponentInParent<EnemyScript>();
        if (enemy != null)
        {
            bool isHeadshot = (hit.collider == enemy.headCollider);
            enemy.OnHit(hit.collider);
        }//
        if (hitEffects != null)
        {
            hitEffects.Spawn(hit);
        }
        else if (impactPrefab != null)   // old behaviour if no manager exists
        {
            Instantiate(impactPrefab, hit.point + hit.normal * 0.01f, Quaternion.LookRotation(hit.normal));
        }

        /*EnemyScript enemy = hit.collider.GetComponentInParent<EnemyScript>();
        if (enemy != null)
        {
            enemy.OnHit(hit.collider);
        }*/

    }

    void PlayShootSound()
    {
        if (shootSound == null || audioSources == null) return;

        AudioSource current = audioSources[audioIndex];
        current.Stop();
        current.clip = shootSound;
        current.volume = shootVolume;
        current.pitch = 1f;
        current.Play();

        audioIndex = (audioIndex + 1) % audioSources.Length;
    }

    void PlayMuzzleParticle(ParticleSystem ps)
    {
        if (ps != null)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.Play(true);
        }
    }
}