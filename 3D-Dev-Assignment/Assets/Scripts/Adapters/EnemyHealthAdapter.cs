using System;
using BloodyHell.Interface;
using UnityEngine;
public sealed class EnemyHealthAdapter : MonoBehaviour, IHealthDisplaySource {
 [SerializeField] private EnemyScript source;
 private float currentHealth; private float maxHealth;
 public float CurrentHealth => source != null ? source.CurrentHealth : currentHealth;
 public float MaxHealth => source != null ? source.maxHealth : maxHealth;
 public event Action<float,float> OnHealthChanged;
 private void OnEnable(){if(source==null){source=GetComponent<EnemyScript>();if(source==null)source=GetComponentInChildren<EnemyScript>(true);if(source==null)source=GetComponentInParent<EnemyScript>();}if(source!=null){currentHealth=source.CurrentHealth;maxHealth=source.maxHealth;}}
 private void LateUpdate(){if(source==null)return;float current=source.CurrentHealth;float maximum=source.maxHealth;if(Mathf.Approximately(current,currentHealth)&&Mathf.Approximately(maximum,maxHealth))return;currentHealth=current;maxHealth=maximum;OnHealthChanged?.Invoke(currentHealth,maxHealth);}
}
