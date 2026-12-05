using System;
using BloodyHell.Interface;
using UnityEngine;
public sealed class PlayerHealthAdapter : MonoBehaviour, IHealthDisplaySource {
 [SerializeField] private PlayerStateScript source;
 private float currentHealth; private float maxHealth; private bool hasStarted;
 public float CurrentHealth => source != null ? source.CurrentHealth : currentHealth;
 public float MaxHealth => source != null ? source.maxHealth : maxHealth;
 public event Action<float,float> OnHealthChanged;
 private void OnEnable(){if(source==null){source=GetComponent<PlayerStateScript>();if(source==null)source=GetComponentInChildren<PlayerStateScript>(true);if(source==null)source=GetComponentInParent<PlayerStateScript>();}if(source!=null)source.OnHealthChanged+=HandleHealthChanged;if(hasStarted)Refresh(true);}
 private void Start(){hasStarted=true;Refresh(true);}
 private void OnDisable(){if(source!=null)source.OnHealthChanged-=HandleHealthChanged;}
 private void HandleHealthChanged(float current,float maximum){currentHealth=current;maxHealth=maximum;OnHealthChanged?.Invoke(currentHealth,maxHealth);}
 private void Refresh(bool notify){if(source==null)return;currentHealth=source.CurrentHealth;maxHealth=source.maxHealth;if(notify)OnHealthChanged?.Invoke(currentHealth,maxHealth);}
}
