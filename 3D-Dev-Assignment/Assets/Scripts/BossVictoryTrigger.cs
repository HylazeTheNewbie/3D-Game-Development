using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Put on the boss. When the boss is dead AND no spawned enemy is left alive,
// the game fades to the win scene (same way GameOverTrigger goes to Game Over).
public sealed class BossVictoryTrigger : MonoBehaviour
{
    [SerializeField] private HealthComponent bossHealth;
    [SerializeField] private string winSceneName = "WinScene";
    [SerializeField, Min(0f)] private float delayBeforeFade = 3f;   // time to watch the boss die
    [SerializeField, Min(0.1f)] private float checkInterval = 0.5f;

    private bool bossDead;
    private bool triggered;
    private float nextCheck;

    private void Awake()
    {
        if (!bossHealth) bossHealth = GetComponent<HealthComponent>();
    }

    private void OnEnable()
    {
        if (bossHealth) bossHealth.OnKilled += HandleBossKilled;
    }

    private void OnDisable()
    {
        if (bossHealth) bossHealth.OnKilled -= HandleBossKilled;
    }

    private void HandleBossKilled(BloodyHell.Interface.DamageInfo _) => bossDead = true;

    private void Update()
    {
        if (!bossDead || triggered || Time.time < nextCheck) return;
        nextCheck = Time.time + checkInterval;

        if (AnyEnemyAlive()) return;

        triggered = true;
        StartCoroutine(LoadWinScene());
    }

    private static bool AnyEnemyAlive()
    {
        foreach (EnemyScript enemy in FindObjectsByType<EnemyScript>(FindObjectsSortMode.None))
            if (enemy && enemy.gameObject.activeInHierarchy && !enemy.IsDead)
                return true;
        return false;
    }

    private IEnumerator LoadWinScene()
    {
        yield return new WaitForSeconds(delayBeforeFade);

        if (SceneFader.Instance != null)
            SceneFader.Instance.LoadSceneWithFade(winSceneName, null);
        else
            SceneManager.LoadScene(winSceneName);
    }
}
