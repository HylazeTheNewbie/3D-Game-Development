using System;
using BloodyHell.Interface;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerHealthAdapter : MonoBehaviour, IHealthDisplaySource
{
    [SerializeField] private HealthComponent healthSource;
    [SerializeField] private PlayerStateScript legacySource;
    private bool deathForwarded;

    public float CurrentHealth => healthSource ? healthSource.CurrentHealth : legacySource ? legacySource.CurrentHealth : 0f;
    public float MaxHealth => healthSource ? healthSource.MaxHealth : legacySource ? legacySource.maxHealth : 0f;
    public event Action<float, float> OnHealthChanged;
    public event Action OnKilled;

    private void OnEnable()
    {
        if (!healthSource) healthSource = GetComponent<HealthComponent>();
        if (!legacySource) legacySource = GetComponent<PlayerStateScript>();

        if (healthSource)
        {
            healthSource.OnHealthChanged += HandleHealthChanged;
            healthSource.OnKilled += HandleKilled;
        }
        else if (legacySource)
        {
            legacySource.OnHealthChanged += HandleLegacyHealthChanged;
            legacySource.OnPlayerDeath += HandleLegacyKilled;
        }
    }

    private void Start()
    {
        if (healthSource) SyncLegacyHealth(healthSource.CurrentHealth, healthSource.MaxHealth);
        OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
    }

    private void OnDisable()
    {
        if (healthSource)
        {
            healthSource.OnHealthChanged -= HandleHealthChanged;
            healthSource.OnKilled -= HandleKilled;
        }
        else if (legacySource)
        {
            legacySource.OnHealthChanged -= HandleLegacyHealthChanged;
            legacySource.OnPlayerDeath -= HandleLegacyKilled;
        }
    }

    private void HandleHealthChanged(float current, float maximum)
    {
        SyncLegacyHealth(current, maximum);
        OnHealthChanged?.Invoke(current, maximum);
    }

    private void SyncLegacyHealth(float current, float maximum)
    {
        if (!legacySource) return;

        legacySource.maxHealth = maximum;
        float difference = legacySource.currentHealth - current;
        if (difference > 0f) legacySource.TakeDamage(difference);
        else if (difference < 0f) legacySource.Heal(-difference);
    }

    private void HandleKilled(DamageInfo info)
    {
        if (deathForwarded) return;
        deathForwarded = true;
        OnKilled?.Invoke();
    }

    private void HandleLegacyHealthChanged(float current, float maximum) =>
        OnHealthChanged?.Invoke(current, maximum);

    private void HandleLegacyKilled()
    {
        if (deathForwarded) return;
        deathForwarded = true;
        OnKilled?.Invoke();
    }
}