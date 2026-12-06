using UnityEngine;
using UnityEngine.InputSystem;
public sealed class HealthPlaytestControls : MonoBehaviour {
 [SerializeField] private HealthComponent bossHealth; [SerializeField] private HealthComponent spawnerHealth; [SerializeField,Min(1f)] private float testStep=10f;
 private void Update(){var keyboard=Keyboard.current;if(keyboard==null)return;if(keyboard.tabKey.wasPressedThisFrame)ToggleCursor();if(keyboard.f6Key.wasPressedThisFrame||keyboard.zKey.wasPressedThisFrame)DamageBoss();if(keyboard.f7Key.wasPressedThisFrame||keyboard.xKey.wasPressedThisFrame)HealBoss();if(keyboard.f8Key.wasPressedThisFrame||keyboard.cKey.wasPressedThisFrame)DamageSpawner();if(keyboard.f9Key.wasPressedThisFrame||keyboard.vKey.wasPressedThisFrame)HealSpawner();}
 private void OnGUI(){GUILayout.BeginArea(new Rect(16,16,290,245),"Health UI Playtest",GUI.skin.window);GUILayout.Label("Click Game view for keyboard input; Tab toggles cursor.");GUILayout.Label("Boss: "+Value(bossHealth));GUILayout.Label("Spawner: "+Value(spawnerHealth));if(GUILayout.Button("Damage boss (-10) [Z / F6]"))DamageBoss();if(GUILayout.Button("Heal boss (+10) [X / F7]"))HealBoss();if(GUILayout.Button("Damage spawner (-10) [C / F8]"))DamageSpawner();if(GUILayout.Button("Heal spawner (+10) [V / F9]"))HealSpawner();GUILayout.EndArea();}
 private static string Value(HealthComponent h)=>h==null?"missing":h.CurrentHealth.ToString("0")+" / "+h.MaxHealth.ToString("0");
 private void DamageBoss(){if(bossHealth!=null)bossHealth.TakeDamage(testStep);} private void HealBoss(){if(bossHealth!=null)bossHealth.Heal(testStep);} private void DamageSpawner(){if(spawnerHealth!=null)spawnerHealth.TakeDamage(testStep);} private void HealSpawner(){if(spawnerHealth!=null)spawnerHealth.Heal(testStep);}
 private static void ToggleCursor(){bool unlock=Cursor.lockState==CursorLockMode.Locked;Cursor.lockState=unlock?CursorLockMode.None:CursorLockMode.Locked;Cursor.visible=unlock;}
}
