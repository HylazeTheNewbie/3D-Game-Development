using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using SwitchbackGames.BulletTracers;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;
using UnityEngine.Pool;
using TMPro;

public class WeaponShootScript : MonoBehaviour
{
    [Header("1. Weapon Info & References")]
    public string weaponName = "Rifle";
    public Camera playerCamera;
    public Transform muzzlePoint;
    public TMP_Text ammoText;
    public GameObject weaponIconUI;
    public RectTransform crosshairRect;
    public PlayerStateScript playerState;

    [Header("2. Fire Mode & Ballistics")]
    public bool isAutomatic = true;
    public float fireRate = 0.12f;
    public int pelletsPerShot = 1;
    public float maxRange = 1000f;
    public LayerMask hitLayers = ~0;

    [Header("3. Damage & Mobility")]
    public float damage = 25f;
    public float headshotMultiplier = 2f;
    [Tooltip("Bonus damage per level from PlayerStateScript (0.15 = +15% per level)")]
    public float damageBonusPerLevel = 0.15f;
    [Tooltip("1.0 = normal speed, 1.15 = +15% faster (SMG), 0.92 = -8% slower (Shotgun)")]
    public float moveSpeedMultiplier = 1f;

    [Header("4. Spread, Recoil & Dynamic Crosshair")]
    public float hipfireSpread = 0.012f;
    public float adsSpread = 0.001f;
    public float recoilKickback = 0.03f;
    public float recoilUpAngle = 0.8f;
    public float recoilReturnSpeed = 15f;
    public float adsCrosshairScale = 0.65f;
    public float crosshairShootKick = 0.35f;
    public float crosshairRecoverSpeed = 12f;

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
    public ParticleSystem muzzleFlash;
    public ParticleSystem muzzleSparks;
    public ParticleSystem muzzleSmoke;

    [Header("8. Weapon Audio (Unique Per Gun)")]
    public AudioMixerGroup sfxGroup;
    public AudioClip shootSound;
    [Range(0f, 1f)] public float shootVolume = 0.7f;
    [Range(0f, 0.3f)] public float pitchVariation = 0.05f;
    public AudioClip reloadSound;
    [Range(0f, 1f)] public float reloadVolume = 0.8f;
    public AudioClip emptyClickSound;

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

    private ProceduralFPSWeaponScript _proceduralWeapon;
    private MonoBehaviour _hitEffectManager;
    private MethodInfo _hitEffectSpawnMethod;

    private int _currentAmmo;
    private float _nextFireTime;
    private bool _isReloading;
    private bool _inReloadPose;
    private bool _disabledAdsForReload;
    private Coroutine _reloadCoroutine;

    private Vector3 _initialLocalPos;
    private Quaternion _initialLocalRot;
    private Vector3 _currentRecoilPos;
    private Vector3 _currentRecoilRot;
    private Vector3 _currentReloadPos;
    private Quaternion _currentReloadRot = Quaternion.identity;

    private Vector3 _crosshairBaseScale = Vector3.one;
    private float _currentCrosshairExpand;

    private void Awake()
    {
        _initialLocalPos = transform.localPosition;
        _initialLocalRot = transform.localRotation;
        _currentAmmo = magazineSize;

        _audioSources = new AudioSource[5];
        for (int i = 0; i < _audioSources.Length; i++)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.outputAudioMixerGroup = sfxGroup;
            _audioSources[i] = source;
        }

        if (playerCamera == null)
        {
            playerCamera = GetComponentInParent<Camera>();
            if (playerCamera == null) playerCamera = Camera.main;
        }

        _proceduralWeapon = GetComponentInParent<ProceduralFPSWeaponScript>();

        if (playerState == null)
        {
            playerState = GetComponentInParent<PlayerStateScript>();
            if (playerState == null) playerState = FindFirstObjectByType<PlayerStateScript>();
        }

        CacheHitEffectManager();
        AutoResolveUIReferences();

        if (InputSystem.actions != null)
        {
            _fireAction = InputSystem.actions.FindAction("Player/Attack");
            _reloadAction = InputSystem.actions.FindAction("Player/Reload");
        }

        if (tracerPrefab != null)
        {
            _tracerPool = new ObjectPool<VisualTracer>(
                createFunc: () => Instantiate(tracerPrefab),
                actionOnGet: t => { if (t != null) t.gameObject.SetActive(true); },
                actionOnRelease: t => { if (t != null) t.gameObject.SetActive(false); },
                actionOnDestroy: t => { if (t != null) Destroy(t.gameObject); },
                collectionCheck: false,
                defaultCapacity: 20,
                maxSize: 100
            );
            _releaseTracerAction = t => { if (t != null && _tracerPool != null) _tracerPool.Release(t); };
        }
    }

    private void CacheHitEffectManager()
    {
        if (_hitEffectManager != null) return;

        MonoBehaviour[] behaviours = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < behaviours.Length; i++)
        {
            MonoBehaviour b = behaviours[i];
            if (b != null && b.GetType().Name.Equals("HitEffectManager", StringComparison.OrdinalIgnoreCase))
            {
                _hitEffectManager = b;
                BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.IgnoreCase;
                _hitEffectSpawnMethod = b.GetType().GetMethod("Spawn", flags, null, new Type[] { typeof(RaycastHit) }, null);
                break;
            }
        }
    }

    private void AutoResolveUIReferences()
    {
        Transform iconContainer = null;

        if (transform.root != null)
        {
            WeaponShootScript[] siblingWeapons = transform.root.GetComponentsInChildren<WeaponShootScript>(true);
            for (int i = 0; i < siblingWeapons.Length; i++)
            {
                WeaponShootScript sibling = siblingWeapons[i];
                if (sibling == null || sibling == this) continue;

                if (ammoText == null && sibling.ammoText != null)
                {
                    ammoText = sibling.ammoText;
                }
                if (crosshairRect == null && sibling.crosshairRect != null)
                {
                    crosshairRect = sibling.crosshairRect;
                }
                if (iconContainer == null && sibling.weaponIconUI != null && sibling.weaponIconUI.transform.parent != null)
                {
                    iconContainer = sibling.weaponIconUI.transform.parent;
                }
            }
        }

        // 自动匹配武器图标 UI（针对武器箱新切换/生成的武器）
        if (weaponIconUI == null && !string.IsNullOrWhiteSpace(weaponName))
        {
            if (iconContainer != null)
            {
                for (int i = 0; i < iconContainer.childCount; i++)
                {
                    Transform child = iconContainer.GetChild(i);
                    if (child.name.Contains(weaponName, StringComparison.OrdinalIgnoreCase))
                    {
                        weaponIconUI = child.gameObject;
                        break;
                    }
                }
            }
            else
            {
                Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (int c = 0; c < canvases.Length && weaponIconUI == null; c++)
                {
                    Transform[] allChildren = canvases[c].GetComponentsInChildren<Transform>(true);
                    for (int i = 0; i < allChildren.Length; i++)
                    {
                        string n = allChildren[i].name;
                        if (n.Contains(weaponName, StringComparison.OrdinalIgnoreCase) &&
                            (n.Contains("Icon", StringComparison.OrdinalIgnoreCase) || n.Contains("Weapon", StringComparison.OrdinalIgnoreCase)))
                        {
                            weaponIconUI = allChildren[i].gameObject;
                            break;
                        }
                    }
                }
            }
        }

        // 自动查找 HUD 里的 Crosshair
        if (crosshairRect == null)
        {
            Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int c = 0; c < canvases.Length && crosshairRect == null; c++)
            {
                Transform[] allChildren = canvases[c].GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < allChildren.Length; i++)
                {
                    if (allChildren[i].name.Equals("Crosshair", StringComparison.OrdinalIgnoreCase))
                    {
                        crosshairRect = allChildren[i] as RectTransform;
                        break;
                    }
                }
            }
        }

        if (crosshairRect != null)
        {
            _crosshairBaseScale = crosshairRect.localScale;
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
        _isReloading = false;
        _inReloadPose = false;
        _currentRecoilPos = Vector3.zero;
        _currentRecoilRot = Vector3.zero;
        _currentReloadPos = Vector3.zero;
        _currentReloadRot = Quaternion.identity;
        _currentCrosshairExpand = 0f;
        transform.localPosition = _initialLocalPos;
        transform.localRotation = _initialLocalRot;

        if (_fireAction != null)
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
        _currentCrosshairExpand = 0f;
        if (crosshairRect != null)
        {
            crosshairRect.localScale = _crosshairBaseScale;
        }

        RestoreAdsAfterReload();
        ApplyMoveSpeedMultiplier(1f);
        SetWeaponIconActive(false);

        if (_fireAction != null)
        {
            _fireAction.started -= OnFireStarted;
        }
    }

    private void OnDestroy()
    {
        _tracerPool?.Clear();
    }

    private void Update()
    {
        if (!isActiveAndEnabled || Time.timeScale <= 0f) return;

        UpdateTransformPose();
        UpdateCrosshairScale();

        if (_isReloading) return;

        if (IsReloadPressed() && _currentAmmo < magazineSize && (infiniteReserveAmmo || reserveAmmo > 0))
        {
            StartReload();
            return;
        }

        if (isAutomatic && _fireAction != null && _fireAction.IsPressed() && Time.time >= _nextFireTime)
        {
            TryShoot();
        }
    }

    private bool IsReloadPressed()
    {
        if (_reloadAction != null && _reloadAction.WasPressedThisFrame())
            return true;

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            return true;
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.R))
            return true;
#endif

        return false;
    }

    private void OnFireStarted(InputAction.CallbackContext context)
    {
        if (!isActiveAndEnabled || Time.timeScale <= 0f || _isReloading) return;

        if (!isAutomatic && Time.time >= _nextFireTime)
        {
            TryShoot();
        }
    }

    private void TryShoot()
    {
        if (CheatModeScript.IsActive)
        {
            _nextFireTime = Time.time + fireRate;
            _currentAmmo = magazineSize;
            UpdateAmmoUI();
            Shoot();
            return;
        }

        if (_currentAmmo <= 0)
        {
            _nextFireTime = Time.time + Mathf.Max(0.15f, fireRate);
            if (emptyClickSound != null)
            {
                PlaySound(emptyClickSound, shootVolume, 1f);
            }
            return;
        }

        _nextFireTime = Time.time + fireRate;
        _currentAmmo--;
        UpdateAmmoUI();
        Shoot();
    }

    private void Shoot()
    {
        if (playerCamera == null || muzzlePoint == null) return;

        float randomPitch = 1f + UnityEngine.Random.Range(-pitchVariation, pitchVariation);
        PlaySound(shootSound, shootVolume, randomPitch);
        PlayMuzzleParticle(muzzleFlash);
        PlayMuzzleParticle(muzzleSparks);
        PlayMuzzleParticle(muzzleSmoke);

        ApplyRecoilKick();
        _currentCrosshairExpand = Mathf.Min(1.2f, _currentCrosshairExpand + crosshairShootKick);

        bool isAiming = _proceduralWeapon != null && _proceduralWeapon.aiming;
        float currentSpread = isAiming ? adsSpread : hipfireSpread;

        int pellets = Mathf.Max(1, pelletsPerShot);
        for (int i = 0; i < pellets; i++)
        {
            FireSinglePellet(currentSpread);
        }
    }

    private void FireSinglePellet(float spread)
    {
        Vector3 rayOrigin = playerCamera.transform.position;
        Vector3 rayDirection = playerCamera.transform.forward;

        rayDirection += new Vector3(
            UnityEngine.Random.Range(-spread, spread),
            UnityEngine.Random.Range(-spread, spread),
            UnityEngine.Random.Range(-spread, spread)
        );
        rayDirection.Normalize();

        Vector3 targetPoint = rayOrigin + rayDirection * maxRange;

        RaycastHit[] hits = Physics.RaycastAll(rayOrigin, rayDirection, maxRange, hitLayers, QueryTriggerInteraction.Collide);
        if (hits.Length > 0)
        {
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].transform.root == transform.root) continue;

                EnemyScript enemy = hits[i].collider.GetComponentInParent<EnemyScript>();
                NormalEnemyScript normalEnemy = enemy == null ? hits[i].collider.GetComponentInParent<NormalEnemyScript>() : null;
                if (normalEnemy != null && normalEnemy.IsDead) continue;
                HealthComponent health = hits[i].collider.GetComponentInParent<HealthComponent>();
                if (hits[i].collider.isTrigger && enemy == null && normalEnemy == null && health == null) continue;

                targetPoint = hits[i].point;
                TriggerHitEffect(hits[i]);
                if (normalEnemy != null)
                    OnHitNormalEnemy(hits, i, normalEnemy);
                else
                    OnHit(hits[i], enemy);
                break;
            }
        }

        if (_tracerPool != null)
        {
            VisualTracer tracer = _tracerPool.Get();
            tracer.SetReleaseAction(_releaseTracerAction);
            tracer.Initialize(muzzlePoint, targetPoint, playerCamera);
        }

        if (smokeTrailPrefab != null)
        {
            SmokeTrail smoke = Instantiate(smokeTrailPrefab, muzzlePoint.position, Quaternion.identity);
            smoke.Initialize(muzzlePoint, targetPoint, smokeSpeed);
        }
    }

    private void TriggerHitEffect(RaycastHit hit)
    {
        if (_hitEffectManager == null)
        {
            CacheHitEffectManager();
        }

        if (_hitEffectManager != null && _hitEffectSpawnMethod != null)
        {
            _hitEffectSpawnMethod.Invoke(_hitEffectManager, new object[] { hit });
        }
    }

    private void OnHit(RaycastHit hit, EnemyScript enemy)
    {
        if (enemy == null)
        {
            HealthComponent health = hit.collider.GetComponentInParent<HealthComponent>();
            if (health == null) return;

            bool isBossHeadshot = health.gameObject.name == "BossMutant" && hit.collider == health.GetComponent<SphereCollider>();
            // Shotgun damage is applied per pellet to BossScene health targets.
            float healthDamage = pelletsPerShot > 1 ? damage : damage * GetPlayerStateDamageMultiplier();
            if (isBossHeadshot && pelletsPerShot <= 1) healthDamage *= headshotMultiplier;
            if (CheatModeScript.IsActive) healthDamage = CheatModeScript.CheatDamage;
            health.TakeDamage(healthDamage);
            return;
        }

        bool isHeadshot = (hit.collider == enemy.headCollider);
        float scaledDamage = damage * GetPlayerStateDamageMultiplier();
        float finalDamage = isHeadshot ? scaledDamage * headshotMultiplier : scaledDamage;
        if (CheatModeScript.IsActive) finalDamage = CheatModeScript.CheatDamage;

        BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        Type enemyType = enemy.GetType();

        MethodInfo onHitWithDamageFloat = enemyType.GetMethod("OnHit", flags, null, new Type[] { typeof(Collider), typeof(float) }, null);
        MethodInfo onHitWithDamageInt = enemyType.GetMethod("OnHit", flags, null, new Type[] { typeof(Collider), typeof(int) }, null);

        if (onHitWithDamageFloat != null)
        {
            onHitWithDamageFloat.Invoke(enemy, new object[] { hit.collider, finalDamage });
            return;
        }
        if (onHitWithDamageInt != null)
        {
            onHitWithDamageInt.Invoke(enemy, new object[] { hit.collider, Mathf.RoundToInt(finalDamage) });
            return;
        }

        MethodInfo takeDamageFloat = enemyType.GetMethod("TakeDamage", flags, null, new Type[] { typeof(float) }, null);
        if (takeDamageFloat != null)
        {
            takeDamageFloat.Invoke(enemy, new object[] { finalDamage });
            return;
        }

        MethodInfo takeDamageInt = enemyType.GetMethod("TakeDamage", flags, null, new Type[] { typeof(int) }, null);
        if (takeDamageInt != null)
        {
            takeDamageInt.Invoke(enemy, new object[] { Mathf.RoundToInt(finalDamage) });
            return;
        }

        enemy.OnHit(hit.collider);
    }

    private void OnHitNormalEnemy(RaycastHit[] hits, int startIndex, NormalEnemyScript enemy)
    {
        bool isHeadshot = false;
        if (enemy.headCollider != null)
        {
            for (int j = startIndex; j < hits.Length; j++)
            {
                if (hits[j].collider == enemy.headCollider)
                {
                    isHeadshot = true;
                    break;
                }
            }
        }

        float scaledDamage = damage * GetPlayerStateDamageMultiplier();
        float finalDamage = isHeadshot ? scaledDamage * headshotMultiplier : scaledDamage;
        if (CheatModeScript.IsActive) finalDamage = CheatModeScript.CheatDamage;
        enemy.TakeDamage(finalDamage);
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
        _currentRecoilPos += new Vector3(0f, 0f, -recoilKickback);
        _currentRecoilRot += new Vector3(-recoilUpAngle, UnityEngine.Random.Range(-0.5f, 0.5f), 0f);
    }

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

    private void UpdateCrosshairScale()
    {
        if (crosshairRect == null) return;

        _currentCrosshairExpand = Mathf.Lerp(_currentCrosshairExpand, 0f, Time.deltaTime * crosshairRecoverSpeed);

        bool isAiming = _proceduralWeapon != null && _proceduralWeapon.aiming && !_isReloading;
        float baseMultiplier = isAiming ? adsCrosshairScale : 1f;
        float finalMultiplier = baseMultiplier + _currentCrosshairExpand;

        crosshairRect.localScale = Vector3.Lerp(
            crosshairRect.localScale,
            _crosshairBaseScale * finalMultiplier,
            Time.deltaTime * crosshairRecoverSpeed
        );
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

        int cap = maxReserveAmmo > 0 ? maxReserveAmmo : Mathf.Max(reserveAmmo, magazineSize * 3);

        if (reserveAmmo < cap)
        {
            int addAmount = Mathf.Max(1, Mathf.CeilToInt(cap * percent));
            reserveAmmo = Mathf.Min(cap, reserveAmmo + addAmount);

            if (isActiveAndEnabled && !_isReloading)
            {
                UpdateAmmoUI();
            }
            return true;
        }

        // 若备弹已满但当前弹夹未满，允许拾取弹药箱并直接补入当前弹夹
        if (_currentAmmo < magazineSize)
        {
            int magAdd = Mathf.Max(1, Mathf.CeilToInt(magazineSize * percent));
            _currentAmmo = Mathf.Min(magazineSize, _currentAmmo + magAdd);

            if (isActiveAndEnabled && !_isReloading)
            {
                UpdateAmmoUI();
            }
            return true;
        }

        return false;
    }

    private void PlaySound(AudioClip clip, float volume, float pitch)
    {
        if (clip == null || _audioSources == null) return;

        AudioSource current = _audioSources[_audioIndex];
        current.Stop();
        current.clip = clip;
        current.volume = volume;
        current.pitch = pitch;
        current.Play();

        _audioIndex = (_audioIndex + 1) % _audioSources.Length;
    }

    private void PlayMuzzleParticle(ParticleSystem ps)
    {
        if (ps != null)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.Play(true);
        }
    }
}