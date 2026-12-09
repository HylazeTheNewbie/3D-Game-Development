using System;
using BloodyHell.Interface;
using UnityEngine;
using UnityEngine.UI;
using TMPro;


[DisallowMultipleComponent]
public sealed class PlayerCombatHealth : MonoBehaviour, IHealthDisplaySource
{
    [Header("Health")]
    [SerializeField, Min(1f)] private float maxHealth = 120f;
    [SerializeField, Min(0f)] private float currentHealth = 120f;
    [SerializeField] private bool invulnerable;
    [SerializeField] private Image healthFill;
    [SerializeField] private TMP_Text healthValueText;

    [SerializeField] private PlayerStateScript legacyHealth;

    private bool syncingLegacy;
    private bool dead;

    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public float HealthPercentage => maxHealth > 0f ? currentHealth / maxHealth : 0f;
    public bool IsAlive => !dead && currentHealth > 0f;
    public bool IsInvulnerable { get => invulnerable; set => invulnerable = value; }

    public event Action<float, float> OnHealthChanged;
    public event Action OnKilled;

    private void Awake()
    {
        maxHealth = Mathf.Max(1f, maxHealth);
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
        if (!legacyHealth) legacyHealth = GetComponent<PlayerStateScript>();
        if (!healthFill && legacyHealth) healthFill = legacyHealth.healthFillImage;
        if (!healthValueText) healthValueText = GetComponentInChildren<TMP_Text>(true);

        dead = currentHealth <= 0f;
        RefreshUI();
    }

    private void OnEnable()
    {
        if (!legacyHealth) legacyHealth = GetComponent<PlayerStateScript>();
        if (legacyHealth)
        {
            legacyHealth.OnHealthChanged += ReadLegacyHealth;
            legacyHealth.OnPlayerDeath += ReadLegacyDeath;
        }
    }

    private void Start()
    {
        PushHealthToLegacy();
        NotifyHealthChanged();
    }

    private void OnDisable()
    {
        if (!legacyHealth) return;
        legacyHealth.OnHealthChanged -= ReadLegacyHealth;
        legacyHealth.OnPlayerDeath -= ReadLegacyDeath;
    }

    public void TakeDamage(float amount)
    {
        if (!IsAlive || invulnerable || amount <= 0f) return;
        currentHealth = Mathf.Max(0f, currentHealth - amount);
        PushHealthToLegacy();
        RefreshUI();
        NotifyHealthChanged();
        if (currentHealth <= 0f) Die();
    }

    public void Heal(float amount)
    {
        if (!IsAlive || amount <= 0f) return;
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        PushHealthToLegacy();
        RefreshUI();
        NotifyHealthChanged();
    }

    public void SetMaxHealth(float value, bool refill = false)
    {
        maxHealth = Mathf.Max(1f, value);
        currentHealth = refill ? maxHealth : Mathf.Min(currentHealth, maxHealth);
        PushHealthToLegacy();
        RefreshUI();
        NotifyHealthChanged();
        if (currentHealth <= 0f) Die();
    }

    public void RestoreFullHealth()
    {
        if (dead) return;
        Heal(maxHealth - currentHealth);
    }

    private void ReadLegacyHealth(float value, float maximum)
    {
        if (syncingLegacy || maximum <= 0f) return;
        maxHealth = maximum;
        currentHealth = Mathf.Clamp(value, 0f, maxHealth);
        RefreshUI();
        NotifyHealthChanged();
        if (currentHealth <= 0f) Die();
    }

    private void ReadLegacyDeath()
    {
        if (syncingLegacy || dead) return;
        currentHealth = 0f;
        Die();
    }

    private void PushHealthToLegacy()
    {
        if (!legacyHealth) return;
        syncingLegacy = true;
        legacyHealth.maxHealth = maxHealth;

        float difference = legacyHealth.currentHealth - currentHealth;
        if (difference > 0f) legacyHealth.TakeDamage(difference);
        else if (difference < 0f && !legacyHealth.IsDead) legacyHealth.Heal(-difference);

        syncingLegacy = false;
    }

    private void Die()
    {
        if (dead) return;
        dead = true;
        OnKilled?.Invoke();
    }

    private void NotifyHealthChanged() => OnHealthChanged?.Invoke(currentHealth, maxHealth);

private void RefreshUI()
    {
        if (healthFill) healthFill.fillAmount = HealthPercentage;
        if (healthValueText) healthValueText.text = $"{Mathf.CeilToInt(currentHealth)} / {Mathf.CeilToInt(maxHealth)}";
    }
}