using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerStateScript : MonoBehaviour
{
    public static PlayerStateScript Instance { get; private set; }

    [Header("Health Settings")]
    public float maxHealth = 100f;
    public float currentHealth = 100f;
    public Image healthFillImage;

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

    private void Awake()
    {
        Instance = this;

        maxHealth = Mathf.Max(1f, maxHealth);
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
        isDead = currentHealth <= 0f;

        maxLevel = Mathf.Max(1, maxLevel);
        currentLevel = Mathf.Clamp(currentLevel, 1, maxLevel);
        baseExpRequired = Mathf.Max(1f, baseExpRequired);
        expIncreasePerLevel = Mathf.Max(0f, expIncreasePerLevel);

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
            currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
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

        while (currentLevel < maxLevel)
        {
            float required = GetExpRequiredForLevel(currentLevel);
            if (currentExp >= required)
            {
                currentExp -= required;
                currentLevel++;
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
    }

    public void TakeDamage(float amount)
    {
        if (isDead) return;

        currentHealth = Mathf.Clamp(currentHealth - amount, 0f, maxHealth);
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