using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class PlayerStateScript : MonoBehaviour
{
    public static PlayerStateScript Instance { get; private set; }

    [Header("Health Settings")]
    public float maxHealth = 100f;
    public float currentHealth = 100f;
    public Image healthFillImage;

    [Header("Hurt Audio Settings")]
    public AudioMixerGroup sfxGroup;
    public AudioClip hurtSound;
    public AudioClip[] hurtSounds;
    [Range(0f, 1f)] public float hurtVolume = 0.8f;
    [Range(0f, 0.3f)] public float hurtPitchVariation = 0.05f;
    public float hurtSoundCooldown = 0.25f;

    [Header("Level & Experience Settings")]
    public int maxLevel = 10;
    public int currentLevel = 1;
    public float baseExpRequired = 100f;
    public float expIncreasePerLevel = 50f;
    [Min(0)] public int skillPointsPerLevel = 3;
    public float currentExp = 0f;
    public Image expFillImage;
    public TMP_Text currentLevelText;
    public TMP_Text currentExpText;
    public TMP_Text requiredExpText;

    [Header("Level Up Effect")]
    public ParticleSystem levelUpEffect;
    public float levelUpEffectDuration = 2f;

    private static bool _hasSavedLevel;
    private static int _savedLevel;
    private static float _savedExp;

    private AudioSource _hurtAudioSource;
    private float _nextHurtSoundTime;
    private Coroutine _levelUpEffectRoutine;

    private bool isDead;
    private float lastMaxHealth;
    private float lastCurrentHealth;
    private int lastMaxLevel;
    private int lastCurrentLevel;
    private float lastBaseExpRequired;
    private float lastExpIncreasePerLevel;
    private float lastCurrentExp;

    public float CurrentHealth => currentHealth;
    public int CurrentLevel => currentLevel;
    public int MaxLevel => maxLevel;
    public float CurrentExp => currentExp;
    public float ExpRequiredForNextLevel => GetExpRequiredForLevel(currentLevel);
    public bool IsMaxLevel => currentLevel >= maxLevel;
    public bool IsDead => isDead;

    public event Action OnPlayerDeath;
    public event Action<float, float> OnHealthChanged;
    public event Action<int> OnLevelUp;
    public event Action<float, float> OnExpChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticOnPlay()
    {
        ResetSavedLevel();
    }

    // Call this when a NEW game starts (e.g. the Start button in the main menu)
    public static void ResetSavedLevel()
    {
        _hasSavedLevel = false;
        _savedLevel = 1;
        _savedExp = 0f;
    }

    private void Awake()
    {
        Instance = this;

        if (_hasSavedLevel)
        {
            currentLevel = _savedLevel;
            currentExp = _savedExp;
        }

        _hurtAudioSource = gameObject.AddComponent<AudioSource>();
        _hurtAudioSource.playOnAwake = false;
        _hurtAudioSource.spatialBlend = 0f;
        _hurtAudioSource.outputAudioMixerGroup = sfxGroup;

        maxHealth = Mathf.Max(1f, maxHealth);
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
        isDead = currentHealth <= 0f;

        maxLevel = Mathf.Max(1, maxLevel);
        currentLevel = Mathf.Clamp(currentLevel, 1, maxLevel);
        baseExpRequired = Mathf.Max(1f, baseExpRequired);
        expIncreasePerLevel = Mathf.Max(0f, expIncreasePerLevel);

        if (levelUpEffect != null)
        {
            levelUpEffect.gameObject.SetActive(false);
        }

        ProcessLevelProgression(false);
        CacheInspectorValues();
        UpdateUI();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Update()
    {
        CheckInspectorChanges();
    }

    private void CheckInspectorChanges()
    {
        bool healthDirty = false;
        bool levelDirty = false;

        if (!Mathf.Approximately(maxHealth, lastMaxHealth))
        {
            maxHealth = Mathf.Max(1f, maxHealth);
            currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
            healthDirty = true;
        }

        if (!Mathf.Approximately(currentHealth, lastCurrentHealth))
        {
            float clampedHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
            if (clampedHealth < lastCurrentHealth && !isDead)
            {
                PlayHurtSound();
            }
            currentHealth = clampedHealth;
            healthDirty = true;
        }

        if (maxLevel != lastMaxLevel)
        {
            maxLevel = Mathf.Max(1, maxLevel);
            currentLevel = Mathf.Clamp(currentLevel, 1, maxLevel);
            levelDirty = true;
        }

        if (currentLevel != lastCurrentLevel)
        {
            currentLevel = Mathf.Clamp(currentLevel, 1, maxLevel);
            levelDirty = true;
        }

        if (!Mathf.Approximately(baseExpRequired, lastBaseExpRequired))
        {
            baseExpRequired = Mathf.Max(1f, baseExpRequired);
            levelDirty = true;
        }

        if (!Mathf.Approximately(expIncreasePerLevel, lastExpIncreasePerLevel))
        {
            expIncreasePerLevel = Mathf.Max(0f, expIncreasePerLevel);
            levelDirty = true;
        }

        if (!Mathf.Approximately(currentExp, lastCurrentExp))
        {
            currentExp = Mathf.Max(0f, currentExp);
            levelDirty = true;
        }

        if (healthDirty)
        {
            if (currentHealth <= 0f && !isDead)
            {
                Die();
            }
            else if (currentHealth > 0f && isDead)
            {
                isDead = false;
            }

            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        if (levelDirty)
        {
            ProcessLevelProgression(true);
            OnExpChanged?.Invoke(currentExp, ExpRequiredForNextLevel);
        }

        if (healthDirty || levelDirty)
        {
            CacheInspectorValues();
            UpdateUI();
        }
    }

    private void CacheInspectorValues()
    {
        lastMaxHealth = maxHealth;
        lastCurrentHealth = currentHealth;
        lastMaxLevel = maxLevel;
        lastCurrentLevel = currentLevel;
        lastBaseExpRequired = baseExpRequired;
        lastExpIncreasePerLevel = expIncreasePerLevel;
        lastCurrentExp = currentExp;

        _savedLevel = currentLevel;
        _savedExp = currentExp;
        _hasSavedLevel = true;
    }

    public float GetExpRequiredForLevel(int level)
    {
        int clampedLevel = Mathf.Clamp(level, 1, maxLevel);
        return baseExpRequired + (clampedLevel - 1) * expIncreasePerLevel;
    }

    public void AddExp(float amount)
    {
        if (isDead || amount <= 0f || IsMaxLevel) return;

        currentExp += amount;
        ProcessLevelProgression(true);
        CacheInspectorValues();
        UpdateUI();
        OnExpChanged?.Invoke(currentExp, ExpRequiredForNextLevel);
    }

    public void SetMaxLevelBottleneck(int newMaxLevel)
    {
        maxLevel = Mathf.Max(1, newMaxLevel);
        currentLevel = Mathf.Clamp(currentLevel, 1, maxLevel);
        ProcessLevelProgression(true);
        CacheInspectorValues();
        UpdateUI();
    }

    private void ProcessLevelProgression(bool triggerEvents)
    {
        if (currentLevel >= maxLevel)
        {
            currentLevel = maxLevel;
            currentExp = 0f;
            return;
        }

        bool leveledUp = false;

        while (currentLevel < maxLevel)
        {
            float required = GetExpRequiredForLevel(currentLevel);
            if (currentExp >= required)
            {
                currentExp -= required;
                currentLevel++;
                leveledUp = true;
                if (triggerEvents)
                {
                    // Award skill points for every level gained, including multiple levels at once.
                    if (SkillManagerScript.Instance != null && skillPointsPerLevel > 0)
                    {
                        SkillManagerScript.Instance.AddPoints(skillPointsPerLevel);
                    }

                    OnLevelUp?.Invoke(currentLevel);
                }
            }
            else
            {
                break;
            }
        }

        if (currentLevel >= maxLevel)
        {
            currentLevel = maxLevel;
            currentExp = 0f;
        }

        if (leveledUp && triggerEvents)
        {
            PlayLevelUpEffect();
        }
    }

    private void PlayLevelUpEffect()
    {
        if (levelUpEffect == null) return;

        if (_levelUpEffectRoutine != null)
        {
            StopCoroutine(_levelUpEffectRoutine);
        }
        _levelUpEffectRoutine = StartCoroutine(LevelUpEffectRoutine());
    }

    private IEnumerator LevelUpEffectRoutine()
    {
        levelUpEffect.gameObject.SetActive(false);
        levelUpEffect.gameObject.SetActive(true);

        yield return new WaitForSeconds(levelUpEffectDuration);

        levelUpEffect.gameObject.SetActive(false);
        _levelUpEffectRoutine = null;
    }

    public void TakeDamage(float amount)
    {
        if (isDead) return;
        if (CheatModeScript.IsActive) return;

        float previousHealth = currentHealth;
        currentHealth = Mathf.Clamp(currentHealth - amount, 0f, maxHealth);

        if (currentHealth < previousHealth)
        {
            PlayHurtSound();
        }

        CacheInspectorValues();
        UpdateUI();
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    public void Heal(float amount)
    {
        if (isDead) return;

        currentHealth = Mathf.Clamp(currentHealth + amount, 0f, maxHealth);
        CacheInspectorValues();
        UpdateUI();
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    private void PlayHurtSound()
    {
        if (Time.time < _nextHurtSoundTime) return;

        AudioClip clipToPlay = GetHurtClip();
        if (clipToPlay == null) return;

        if (_hurtAudioSource == null)
        {
            _hurtAudioSource = gameObject.AddComponent<AudioSource>();
            _hurtAudioSource.playOnAwake = false;
            _hurtAudioSource.spatialBlend = 0f;
        }

        _hurtAudioSource.outputAudioMixerGroup = sfxGroup;
        _hurtAudioSource.pitch = 1f + UnityEngine.Random.Range(-hurtPitchVariation, hurtPitchVariation);
        _hurtAudioSource.PlayOneShot(clipToPlay, hurtVolume);

        _nextHurtSoundTime = Time.time + Mathf.Max(0f, hurtSoundCooldown);
    }

    private AudioClip GetHurtClip()
    {
        if (hurtSounds != null && hurtSounds.Length > 0)
        {
            int startIndex = UnityEngine.Random.Range(0, hurtSounds.Length);
            for (int i = 0; i < hurtSounds.Length; i++)
            {
                AudioClip candidate = hurtSounds[(startIndex + i) % hurtSounds.Length];
                if (candidate != null) return candidate;
            }
        }

        return hurtSound;
    }

    private void Die()
    {
        isDead = true;
        OnPlayerDeath?.Invoke();
    }

    private void UpdateUI()
    {
        if (healthFillImage != null)
        {
            healthFillImage.fillAmount = maxHealth > 0f ? currentHealth / maxHealth : 0f;
        }

        float requiredExp = ExpRequiredForNextLevel;

        if (expFillImage != null)
        {
            expFillImage.fillAmount = IsMaxLevel ? 1f : (requiredExp > 0f ? currentExp / requiredExp : 0f);
        }

        if (currentLevelText != null)
        {
            currentLevelText.text = currentLevel.ToString();
        }

        if (currentExpText != null)
        {
            currentExpText.text = Mathf.FloorToInt(currentExp).ToString();
        }

        if (requiredExpText != null)
        {
            requiredExpText.text = IsMaxLevel ? "0" : Mathf.CeilToInt(requiredExp).ToString();
        }
    }
}