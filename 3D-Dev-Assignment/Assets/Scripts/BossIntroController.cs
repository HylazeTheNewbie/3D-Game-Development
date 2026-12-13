using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

// Holds the boss fight until the player has talked to the boss.
// Before the talk: the boss stands still, does not attack, cannot be damaged,
// and no enemy waves spawn. After the last dialogue line, the fight starts.
//
// Setup: put this on the BossMutant together with an Interactable and a DialogueLines.
// The InteractionSystem prefab (PromptUI + MessageBox) must be in the scene.
[DefaultExecutionOrder(-100)]
public sealed class BossIntroController : MonoBehaviour
{
    [Header("Boss (found on this object if left empty)")]
    [SerializeField] private BossCombatAI bossAI;
    [SerializeField] private BossNavMeshPursuit bossPursuit;
    [SerializeField] private NavMeshAgent bossAgent;
    [SerializeField] private HealthComponent bossHealth;

    [Header("Enemy waves (found in the scene if left empty)")]
    [SerializeField] private BossSceneWaveDirector waveDirector;

    [Header("Talk")]
    [SerializeField] private Interactable interactable;
    [SerializeField] private DialogueLines dialogue;
    [SerializeField] private Key talkKey = Key.F;
    [SerializeField] private string talkLabel = "Talk";
    [SerializeField, Min(1f)] private float talkRange = 8f;
    [SerializeField] private bool facePlayerWhileTalking = true;

    private HealthComponent spawnerHealth;
    private Transform player;
    private bool talking;
    private bool fightStarted;

    private void Awake()
    {
        if (!bossAI) bossAI = GetComponent<BossCombatAI>();
        if (!bossPursuit) bossPursuit = GetComponent<BossNavMeshPursuit>();
        if (!bossAgent) bossAgent = GetComponent<NavMeshAgent>();
        if (!bossHealth) bossHealth = GetComponent<HealthComponent>();
        if (!waveDirector) waveDirector = FindAnyObjectByType<BossSceneWaveDirector>(FindObjectsInactive.Include);
        if (waveDirector) spawnerHealth = waveDirector.GetComponent<HealthComponent>();
        if (!interactable) interactable = GetComponent<Interactable>();
        if (!dialogue) dialogue = GetComponent<DialogueLines>();

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p) player = p.transform;

        SetupTalkOption();
        HoldFight();
    }

    private void SetupTalkOption()
    {
        if (!interactable)
        {
            Debug.LogWarning("[BossIntroController] No Interactable on the boss, so the player cannot talk. Starting the fight now.", this);
            return;
        }

        if (interactable.options == null || interactable.options.Length == 0)
            interactable.options = new[] { new InteractOption { key = talkKey, label = talkLabel, onPress = new UnityEngine.Events.UnityEvent() } };

        interactable.range = talkRange;
        interactable.canInteract = true;
        if (interactable.options[0].onPress == null)
            interactable.options[0].onPress = new UnityEngine.Events.UnityEvent();
        interactable.options[0].onPress.AddListener(StartTalk);
    }

    private void Start()
    {
        // Nothing to talk with: do not leave the player stuck with a frozen boss.
        if (!interactable) StartFight();
    }

    private void HoldFight()
    {
        if (bossAI) bossAI.enabled = false;
        if (bossPursuit) bossPursuit.enabled = false;
        if (bossAgent && bossAgent.enabled && bossAgent.isOnNavMesh)
        {
            bossAgent.isStopped = true;
            bossAgent.ResetPath();
        }
        if (waveDirector) waveDirector.enabled = false;
        if (bossHealth) bossHealth.IsInvulnerable = true;
        if (spawnerHealth) spawnerHealth.IsInvulnerable = true;
    }

    private void Update()
    {
        if (fightStarted || !talking || !facePlayerWhileTalking || !player) return;

        Vector3 look = player.position - transform.position;
        look.y = 0f;
        if (look.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), 5f * Time.deltaTime);
    }

    // Called by the Interactable's Talk option
    public void StartTalk()
    {
        if (talking || fightStarted) return;
        talking = true;
        if (interactable) interactable.SetInteractable(false);

        if (dialogue && MessageBox.Instance && dialogue.lines != null && dialogue.lines.Length > 0)
        {
            MessageBox.Instance.OnDialogueFinished += HandleDialogueFinished;
            dialogue.Play();
        }
        else
        {
            Debug.LogWarning("[BossIntroController] No DialogueLines or MessageBox found, starting the fight without dialogue.", this);
            StartFight();
        }
    }

    private void HandleDialogueFinished()
    {
        if (MessageBox.Instance) MessageBox.Instance.OnDialogueFinished -= HandleDialogueFinished;
        StartFight();
    }

    // Public so you can also start the fight from another script or a UnityEvent
    public void StartFight()
    {
        if (fightStarted) return;
        fightStarted = true;
        talking = false;

        if (interactable) interactable.SetInteractable(false);
        if (bossHealth) bossHealth.IsInvulnerable = false;
        if (spawnerHealth) spawnerHealth.IsInvulnerable = false;
        if (bossAgent && bossAgent.enabled && bossAgent.isOnNavMesh) bossAgent.isStopped = false;
        if (bossPursuit) bossPursuit.enabled = true;
        if (bossAI) bossAI.enabled = true;
        if (waveDirector) waveDirector.enabled = true;
    }

    private void OnDestroy()
    {
        if (MessageBox.Instance) MessageBox.Instance.OnDialogueFinished -= HandleDialogueFinished;
    }
}
