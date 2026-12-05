using System;
using BloodyHell.Interface;
using UnityEngine;
public sealed class HealthComponent : MonoBehaviour, IHealthComponent, IHealthDisplaySource {
 [SerializeField, Min(0.01f)] private float maxHealth=100f;
 [SerializeField] private bool isInvulnerable;
 [SerializeField,HideInInspector] private float currentHealth=100f;
 public float CurrentHealth=>currentHealth; public float MaxHealth=>maxHealth; public float HealthPercentage=>maxHealth>0f?currentHealth/maxHealth:0f; public bool IsAlive=>currentHealth>0f;
 public bool IsInvulnerable{get=>isInvulnerable;set=>isInvulnerable=value;}
 public event Action<float,float> OnHealthChanged; public event Action<DamageInfo> OnDamaged; public event Action<DamageInfo> OnKilled; public event Action<float> OnHealed;
 private void Awake(){maxHealth=SanitizeMaxHealth(maxHealth);currentHealth=maxHealth;}
 public void TakeDamage(float amount){TakeDamage(new DamageInfo(amount));}
 public void TakeDamage(DamageInfo info){if(!IsAlive||isInvulnerable||!IsFinitePositive(info.Amount))return;float before=currentHealth;currentHealth=Mathf.Clamp(currentHealth-info.Amount,0f,maxHealth);if(Mathf.Approximately(before,currentHealth))return;OnDamaged?.Invoke(info);RaiseHealthChanged();if(currentHealth<=0f)OnKilled?.Invoke(info);}
 public void Heal(float amount){if(!IsFinitePositive(amount)||currentHealth>=maxHealth)return;float before=currentHealth;currentHealth=Mathf.Clamp(currentHealth+amount,0f,maxHealth);float restored=currentHealth-before;if(restored<=0f)return;OnHealed?.Invoke(restored);RaiseHealthChanged();}
 public void RestoreFullHealth(){Heal(maxHealth-currentHealth);}
 public void SetMaxHealth(float value,bool healToNewMax=false){float next=SanitizeMaxHealth(value);bool changed=!Mathf.Approximately(maxHealth,next);maxHealth=next;float before=currentHealth;currentHealth=healToNewMax?maxHealth:Mathf.Clamp(currentHealth,0f,maxHealth);if(changed||!Mathf.Approximately(before,currentHealth))RaiseHealthChanged();}
 public void Kill(DamageInfo info=default){if(!IsAlive)return;currentHealth=0f;RaiseHealthChanged();OnKilled?.Invoke(info);}
 private void RaiseHealthChanged(){OnHealthChanged?.Invoke(currentHealth,maxHealth);}
 private static float SanitizeMaxHealth(float value){return IsFinitePositive(value)?value:0.01f;}
 private static bool IsFinitePositive(float value){return value>0f&&!float.IsNaN(value)&&!float.IsInfinity(value);}
}
