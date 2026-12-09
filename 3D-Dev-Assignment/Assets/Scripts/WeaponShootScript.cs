using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using SwitchbackGames.BulletTracers;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;
using UnityEngine.Pool;

public class WeaponShootScript : MonoBehaviour
{
    public Camera playerCamera;
    public Transform muzzlePoint;
    public TMP_Text ammoText;
    public GameObject weaponIconUI;
    public PlayerStateScript playerState;

    public float maxRange = 1000f;
    public float fireRate = 0.12f;
    public float hipfireSpread = 0.05f;
    public LayerMask hitLayers = ~0;

    [Header("3. Damage & Mobility")]
    public float damage = 25f;
    public float headshotMultiplier = 2f;
    [Tooltip("Bonus damage per level from PlayerStateScript (0.15 = +15% per level)")]
    public float damageBonusPerLevel = 0.15f;
    [Tooltip("1.0 = normal speed, 1.15 = +15% faster (SMG), 0.92 = -8% slower (Shotgun)")]
    public float moveSpeedMultiplier = 1f;

    [Header("4. Spread & Recoil")]
    public float hipfireSpread = 0.012f;
    public float adsSpread = 0.001f;
    public float recoilKickback = 0.03f;
    public float recoilUpAngle = 0.8f;
    public float recoilReturnSpeed = 15f;

    [Header("5. Ammo & Reload (Manual R Key Only)")]
    public int magazineSize = 30;
    public int reserveAmmo = 90;
    public int maxReserveAmmo = 90;
    public bool infiniteReserveAmmo = false;
    public float reloadTime = 1.5f;

    [Header("6. Procedural Reload Transform Animation")]
    public bool useProceduralReload = true;
    public Vector3 reloadPositionOffset = new Vector3(0.04f, -0.12f, -0.04f);
    public Vector3 reloadRotationOffset = new Vector3(22f, -15f, 38f);
    public float reloadAnimSpeed = 10f;
    public float magInsertBump = 0.025f;

    [Header("7. Visual Effects")]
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

    private static readonly Dictionary<(EntityId, string), float> _baseSpeedCache = new Dictionary<(EntityId, string), float>();
    private static readonly HashSet<string> _targetSpeedFieldNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "movespeed", "walkspeed", "sprintspeed", "runspeed", "speed", "maxspeed"
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSpeedCache()
    {
        _baseSpeedCache.Clear();
    }

    private AudioSource[] _audioSources;
    private int _audioIndex;
    private InputAction _fireAction;
    private InputAction _reloadAction;
    private ObjectPool<VisualTracer> _tracerPool;
    private Action<VisualTracer> _releaseTracerAction;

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

        _proceduralWeapon = GetComponentInParent<ProceduralFPSWeaponScript>();

        if (playerState == null)
        {
            playerState = GetComponentInParent<PlayerStateScript>();
            if (playerState == null) playerState = FindFirstObjectByType<PlayerStateScript>();
        }

        if (ammoText == null && transform.root != null)
        {
            WeaponShootScript[] siblingWeapons = transform.root.GetComponentsInChildren<WeaponShootScript>(true);
            for (int i = 0; i < siblingWeapons.Length; i++)
            {
                if (siblingWeapons[i] != this && siblingWeapons[i].ammoText != null)
                {
                    ammoText = siblingWeapons[i].ammoText;
                    break;
                }
            }
        }

        if (InputSystem.actions != null)
        {
            _fireAction = InputSystem.actions.FindAction("Player/Attack");
            _reloadAction = InputSystem.actions.FindAction("Player/Reload");
        }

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

    private float GetPlayerStateDamageMultiplier()
    {
        if (playerState == null)
        {
            playerState = GetComponentInParent<PlayerStateScript>();
            if (playerState == null) playerState = FindFirstObjectByType<PlayerStateScript>();
            if (playerState == null) return 1f;
        }

        return 1f + Mathf.Max(0, playerState.CurrentLevel - 1) * damageBonusPerLevel;
    }

    private void OnEnable()
    {
        if (fireAction != null)
        {
            _fireAction.Enable();
            _fireAction.started += OnFireStarted;
        }
        if (_reloadAction != null)
        {
            _reloadAction.Enable();
        }

        ApplyMoveSpeedMultiplier(moveSpeedMultiplier);
        SetWeaponIconActive(true);
        UpdateAmmoUI();
    }

    private void OnDisable()
    {
        if (_reloadCoroutine != null)
        {
            StopCoroutine(_reloadCoroutine);
            _reloadCoroutine = null;
        }
        _isReloading = false;
        _inReloadPose = false;
        RestoreAdsAfterReload();
        ApplyMoveSpeedMultiplier(1f);
        SetWeaponIconActive(false);

        if (_fireAction != null)
        {
            _fireAction.started -= OnFireStarted;
        }
    }

    void OnDestroy()
    {
        tracerPool?.Clear();
    }

    void Update()
    {
        if (Time.timeScale == 0f)//pause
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
        if (Time.timeScale == 0f)//pause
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
        if (enemy == null) return;

        bool isHeadshot = (hit.collider == enemy.headCollider);
        float scaledDamage = damage * GetPlayerStateDamageMultiplier();
        float finalDamage = isHeadshot ? scaledDamage * headshotMultiplier : scaledDamage;

        BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        Type enemyType = enemy.GetType();

        MethodInfo onHitWithDamageFloat = enemyType.GetMethod("OnHit", flags, null, new Type[] { typeof(Collider), typeof(float) }, null);
        MethodInfo onHitWithDamageInt = enemyType.GetMethod("OnHit", flags, null, new Type[] { typeof(Collider), typeof(int) }, null);

        if (onHitWithDamageFloat != null)
        {
            bool isHeadshot = (hit.collider == enemy.headCollider);
            enemy.OnHit(hit.collider);
        }
        
    }

    private void ApplyMoveSpeedMultiplier(float multiplier)
    {
        Transform root = transform.root;
        if (root == null) return;

        MonoBehaviour[] components = root.GetComponentsInChildren<MonoBehaviour>(true);
        BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        for (int i = 0; i < components.Length; i++)
        {
            MonoBehaviour comp = components[i];
            if (comp == null || comp is WeaponShootScript || comp is ProceduralFPSWeaponScript) continue;

            Type type = comp.GetType();
            string ns = type.Namespace ?? "";
            if (ns.StartsWith("UnityEngine") || ns.StartsWith("TMPro") || ns.StartsWith("SwitchbackGames")) continue;

            FieldInfo[] fields = type.GetFields(flags);
            for (int f = 0; f < fields.Length; f++)
            {
                FieldInfo field = fields[f];
                if (field.FieldType != typeof(float)) continue;
                if (!_targetSpeedFieldNames.Contains(field.Name)) continue;

                var key = (comp.GetEntityId(), field.Name);
                if (!_baseSpeedCache.TryGetValue(key, out float baseVal))
                {
                    baseVal = (float)field.GetValue(comp);
                    _baseSpeedCache[key] = baseVal;
                }

                field.SetValue(comp, baseVal * multiplier);
            }
        }
    }

    private void ApplyRecoilKick()
    {
        if (shootSound == null || audioSources == null) return;

    private void UpdateTransformPose()
    {
        _currentRecoilPos = Vector3.Lerp(_currentRecoilPos, Vector3.zero, Time.deltaTime * recoilReturnSpeed);
        _currentRecoilRot = Vector3.Lerp(_currentRecoilRot, Vector3.zero, Time.deltaTime * recoilReturnSpeed);

        Vector3 targetReloadPos = (_inReloadPose && useProceduralReload) ? reloadPositionOffset : Vector3.zero;
        Quaternion targetReloadRot = (_inReloadPose && useProceduralReload) ? Quaternion.Euler(reloadRotationOffset) : Quaternion.identity;

        _currentReloadPos = Vector3.Lerp(_currentReloadPos, targetReloadPos, Time.deltaTime * reloadAnimSpeed);
        _currentReloadRot = Quaternion.Slerp(_currentReloadRot, targetReloadRot, Time.deltaTime * reloadAnimSpeed);

        transform.localPosition = _initialLocalPos + _currentRecoilPos + _currentReloadPos;
        transform.localRotation = _initialLocalRot * _currentReloadRot * Quaternion.Euler(_currentRecoilRot);
    }

    private void StartReload()
    {
        if (_isReloading) return;
        _reloadCoroutine = StartCoroutine(ReloadRoutine());
    }

    private IEnumerator ReloadRoutine()
    {
        _isReloading = true;
        _inReloadPose = true;

        if (_proceduralWeapon != null && _proceduralWeapon.useRightClickInput)
        {
            _proceduralWeapon.useRightClickInput = false;
            _proceduralWeapon.aiming = false;
            _disabledAdsForReload = true;
        }

        if (reloadSound != null)
        {
            PlaySound(reloadSound, reloadVolume, 1f);
        }

        if (ammoText != null)
        {
            ammoText.text = "Reloading...";
        }

        yield return new WaitForSeconds(reloadTime * 0.6f);

        if (useProceduralReload && magInsertBump > 0f)
        {
            _currentRecoilPos += new Vector3(0f, magInsertBump, 0f);
            _currentRecoilRot += new Vector3(-5f, 0f, -8f);
        }

        yield return new WaitForSeconds(reloadTime * 0.22f);

        _inReloadPose = false;

        yield return new WaitForSeconds(reloadTime * 0.18f);

        int needed = magazineSize - _currentAmmo;
        if (infiniteReserveAmmo)
        {
            _currentAmmo = magazineSize;
        }
        else
        {
            int toLoad = Mathf.Min(needed, reserveAmmo);
            _currentAmmo += toLoad;
            reserveAmmo -= toLoad;
        }

        RestoreAdsAfterReload();
        _isReloading = false;
        _reloadCoroutine = null;
        UpdateAmmoUI();
    }

    private void RestoreAdsAfterReload()
    {
        if (_disabledAdsForReload && _proceduralWeapon != null)
        {
            _proceduralWeapon.useRightClickInput = true;
            _disabledAdsForReload = false;
        }
    }

    private void SetWeaponIconActive(bool isActive)
    {
        if (weaponIconUI == null) return;

        if (isActive && weaponIconUI.transform.parent != null)
        {
            Transform parent = weaponIconUI.transform.parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                GameObject sibling = parent.GetChild(i).gameObject;
                if (sibling != weaponIconUI)
                {
                    sibling.SetActive(false);
                }
            }
        }

        weaponIconUI.SetActive(isActive);
    }

    private void UpdateAmmoUI()
    {
        if (ammoText == null) return;
        string reserveDisplay = infiniteReserveAmmo ? "∞" : reserveAmmo.ToString();
        ammoText.text = $"{_currentAmmo} / {reserveDisplay}";
    }

    public void AddAmmo(int amount)
    {
        reserveAmmo += amount;
        if (isActiveAndEnabled && !_isReloading)
        {
            UpdateAmmoUI();
        }
    }

    public bool AddReserveAmmoPercent(float percent)
    {
        if (infiniteReserveAmmo) return false;

        int cap = maxReserveAmmo > 0 ? maxReserveAmmo : reserveAmmo;
        if (reserveAmmo >= cap) return false;

        int addAmount = Mathf.Max(1, Mathf.CeilToInt(cap * percent));
        reserveAmmo = Mathf.Min(cap, reserveAmmo + addAmount);

        if (isActiveAndEnabled && !_isReloading)
        {
            UpdateAmmoUI();
        }
        return true;
    }

    private void PlaySound(AudioClip clip, float volume, float pitch)
    {
        if (clip == null || _audioSources == null) return;

        AudioSource current = _audioSources[_audioIndex];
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