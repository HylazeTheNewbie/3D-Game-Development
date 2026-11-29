using System;
using UnityEngine;
using UnityEngine.UI;

public class PlayerStateScript : MonoBehaviour
{
    [Header("Health Settings")]
    public float maxHealth = 100f;
    public Image healthFillImage;

    [Header("Stamina Settings")]
    public float maxStamina = 100f;
    public float staminaDrainRate = 20f;
    public float staminaRegenRate = 15f;
    public Image staminaFillImage;

    float currentHealth;
    float currentStamina;
    bool isDead;

    public float CurrentHealth => currentHealth;
    public float CurrentStamina => currentStamina;
    public bool IsDead => isDead;
    public bool CanSprint => !isDead && currentStamina > 5f;

    public event Action OnPlayerDeath;
    public event Action<float, float> OnHealthChanged;

    void Awake()
    {
        currentHealth = maxHealth;
        currentStamina = maxStamina;
        isDead = false;
        UpdateUI();
    }

    public void ConsumeStamina()
    {
        if (isDead) return;

        currentStamina = Mathf.Clamp(currentStamina - staminaDrainRate * Time.deltaTime, 0f, maxStamina);
        UpdateUI();
    }

    public void RecoverStamina()
    {
        if (isDead) return;

        currentStamina = Mathf.Clamp(currentStamina + staminaRegenRate * Time.deltaTime, 0f, maxStamina);
        UpdateUI();
    }

    public void TakeDamage(float amount)
    {
        if (isDead) return;

        currentHealth = Mathf.Clamp(currentHealth - amount, 0f, maxHealth);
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
        UpdateUI();
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void RestoreStamina(float amount)
    {
        if (isDead) return;

        currentStamina = Mathf.Clamp(currentStamina + amount, 0f, maxStamina);
        UpdateUI();
    }

    void Die()
    {
        isDead = true;
        OnPlayerDeath?.Invoke();
    }

    void UpdateUI()
    {
        if (healthFillImage != null)
        {
            healthFillImage.fillAmount = currentHealth / maxHealth;
        }

        if (staminaFillImage != null)
        {
            staminaFillImage.fillAmount = currentStamina / maxStamina;
        }
    }
}