using System.Collections.Generic;
using UnityEngine;

public class Level1Script : MonoBehaviour
{
    public static bool levelStarted = false;
    public static bool talkedToStarterNpc = false;
    public static bool talkedToHelpNpc = false;
    public static bool rescuedAllRedCells = false;
    public static bool finishQuest1 = false;
    public static bool hasGateKey = false;
    public static bool openedFinalGate = false;
    public static bool level2Completed = false;
    public static bool talkedToPostLevel2Npc = false;

    [Header("Debug Test Toggles")]
    public bool debugLevelStarted = true;
    public bool debugTalkedToStarterNpc;
    public bool debugTalkedToHelpNpc;
    public bool debugRescuedAllRedCells;
    public bool debugFinishQuest1;
    public bool debugHasGateKey;
    public bool debugOpenedFinalGate;
    public bool debugLevel2Completed;
    public bool debugTalkedToPostLevel2Npc;

    [Header("Quest 1 - 3 NPCs, Rescue & Return")]
    public GameObject starterNpcObject;
    public GameObject helpNpcObject;
    public GameObject returnReportNpcObject;
    public int rescueTaskIndex = 2;
    public List<GameObject> starterWalls = new List<GameObject>();
    public List<GameObject> quest1ExitWalls = new List<GameObject>();
    public List<GameObject> redBloodCells = new List<GameObject>();

    [Header("Quest 2 - Key, Gate & Portal")]
    public GameObject gateKeyObject;
    public GameObject finalGateInstance;
    public string gateOpenTriggerName = "Open";
    public string gateCloseTriggerName = "Close";
    public GameObject level2PortalTrigger;

    [Header("Boss Unlock NPC (After Level 2)")]
    public GameObject postLevel2NpcObject;
    public List<GameObject> postLevel2HideObjects = new List<GameObject>();
    public List<GameObject> postLevel2ShowObjects = new List<GameObject>();
    public List<GameObject> level3BlockedWalls = new List<GameObject>();
    public GameObject level3PortalTrigger;

    bool lastDebugLevelStarted;
    bool lastDebugStarter;
    bool lastDebugHelp;
    bool lastDebugRescued;
    bool lastDebugFinishQ1;
    bool lastDebugHasKey;
    bool lastDebugOpenedGate;
    bool lastDebugLevel2Completed;
    bool lastDebugPostLevel2Npc;

    bool appliedLevelStartedState;
    bool appliedStarterState;
    bool appliedRescuedState;
    bool appliedFinishQ1State;
    bool appliedHasKeyState;
    bool appliedOpenedGateState;
    bool appliedLevel2CompletedState;
    bool appliedPostLevel2NpcState;
    bool pendingInitialTaskSync;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void OnPlayModeStart()
    {
        ResetAllProgress();
    }

    void Awake()
    {
        if (!level2Completed)
        {
            levelStarted = debugLevelStarted;
            if (levelStarted)
            {
                talkedToStarterNpc = debugTalkedToStarterNpc;
                talkedToHelpNpc = debugTalkedToHelpNpc;
                rescuedAllRedCells = debugRescuedAllRedCells;
                finishQuest1 = debugFinishQuest1;
                hasGateKey = debugHasGateKey;
                openedFinalGate = debugOpenedFinalGate;
                level2Completed = debugLevel2Completed;
                talkedToPostLevel2Npc = debugTalkedToPostLevel2Npc;
            }
            else
            {
                ResetAllProgress();
            }
        }
        else
        {
            levelStarted = true;
            debugLevelStarted = true;
            debugLevel2Completed = true;
        }

        debugTalkedToStarterNpc = talkedToStarterNpc;
        debugTalkedToHelpNpc = talkedToHelpNpc;
        debugRescuedAllRedCells = rescuedAllRedCells;
        debugFinishQuest1 = finishQuest1;
        debugHasGateKey = hasGateKey;
        debugOpenedFinalGate = openedFinalGate;
        debugLevel2Completed = level2Completed;
        debugTalkedToPostLevel2Npc = talkedToPostLevel2Npc;

        lastDebugLevelStarted = debugLevelStarted;
        lastDebugStarter = debugTalkedToStarterNpc;
        lastDebugHelp = debugTalkedToHelpNpc;
        lastDebugRescued = debugRescuedAllRedCells;
        lastDebugFinishQ1 = debugFinishQuest1;
        lastDebugHasKey = debugHasGateKey;
        lastDebugOpenedGate = debugOpenedFinalGate;
        lastDebugLevel2Completed = debugLevel2Completed;
        lastDebugPostLevel2Npc = debugTalkedToPostLevel2Npc;

        appliedLevelStartedState = !debugLevelStarted;
        appliedStarterState = false;
        appliedRescuedState = false;
        appliedFinishQ1State = false;
        appliedHasKeyState = false;
        appliedOpenedGateState = false;
        appliedLevel2CompletedState = false;
        appliedPostLevel2NpcState = false;
        pendingInitialTaskSync = true;
    }

    void Start()
    {
        if (level2Completed)
        {
            ApplyPostLevel2HubState();
        }
        else
        {
            InitializeSceneState();
        }
    }

    void InitializeSceneState()
    {
        if (starterNpcObject != null) starterNpcObject.SetActive(true);
        if (helpNpcObject != null) helpNpcObject.SetActive(true);
        if (returnReportNpcObject != null) returnReportNpcObject.SetActive(false);
        if (postLevel2NpcObject != null) postLevel2NpcObject.SetActive(false);

        SetObjectsActive(starterWalls, true);
        SetObjectsActive(quest1ExitWalls, true);
        SetObjectsActive(redBloodCells, true);
        SetObjectsActive(postLevel2HideObjects, true);
        SetObjectsActive(postLevel2ShowObjects, false);
        SetObjectsActive(level3BlockedWalls, true);

        if (level2PortalTrigger != null) level2PortalTrigger.SetActive(false);
        if (level3PortalTrigger != null) level3PortalTrigger.SetActive(false);
        if (gateKeyObject != null) gateKeyObject.SetActive(false);

        SetGateCollidersEnabled(true);
    }

    void ApplyPostLevel2HubState()
    {
        if (starterNpcObject != null) starterNpcObject.SetActive(false);
        if (helpNpcObject != null) helpNpcObject.SetActive(false);
        if (returnReportNpcObject != null) returnReportNpcObject.SetActive(false);
        if (postLevel2NpcObject != null) postLevel2NpcObject.SetActive(true);

        SetObjectsActive(starterWalls, false);
        SetObjectsActive(quest1ExitWalls, false);
        SetObjectsActive(redBloodCells, false);
        SetObjectsActive(postLevel2HideObjects, false);
        SetObjectsActive(postLevel2ShowObjects, true);
        SetObjectsActive(level3BlockedWalls, !talkedToPostLevel2Npc);

        if (gateKeyObject != null) gateKeyObject.SetActive(false);
        if (level3PortalTrigger != null) level3PortalTrigger.SetActive(talkedToPostLevel2Npc);

        hasGateKey = true;
        debugHasGateKey = true;
        lastDebugHasKey = true;
        appliedHasKeyState = true;

        openedFinalGate = true;
        debugOpenedFinalGate = true;
        lastDebugOpenedGate = true;
        appliedOpenedGateState = true;
        ApplyOpenedGateState(true);

        if (level2PortalTrigger != null) level2PortalTrigger.SetActive(false);

        appliedLevel2CompletedState = true;
        appliedPostLevel2NpcState = talkedToPostLevel2Npc;
        pendingInitialTaskSync = true;
    }

    void Update()
    {
        if (pendingInitialTaskSync && TaskPanelScript.Instance != null)
        {
            pendingInitialTaskSync = false;
            TaskPanelScript.Instance.SetTaskIndex(GetCurrentTaskIndex());
        }

        SyncToggle(ref debugLevelStarted, ref lastDebugLevelStarted, ref levelStarted);

        if (levelStarted != appliedLevelStartedState)
        {
            appliedLevelStartedState = levelStarted;
            ApplyLevelStartedState(levelStarted);
        }

        if (!levelStarted) return;

        SyncToggle(ref debugTalkedToStarterNpc, ref lastDebugStarter, ref talkedToStarterNpc, 1);
        SyncToggle(ref debugTalkedToHelpNpc, ref lastDebugHelp, ref talkedToHelpNpc, 2);

        if (!rescuedAllRedCells && !debugRescuedAllRedCells && redBloodCells.Count > 0 && AreAllRedCellsRescued())
        {
            rescuedAllRedCells = true;
        }
        SyncToggle(ref debugRescuedAllRedCells, ref lastDebugRescued, ref rescuedAllRedCells, 3);

        SyncToggle(ref debugFinishQuest1, ref lastDebugFinishQ1, ref finishQuest1, 4);
        SyncToggle(ref debugHasGateKey, ref lastDebugHasKey, ref hasGateKey);
        SyncToggle(ref debugOpenedFinalGate, ref lastDebugOpenedGate, ref openedFinalGate, 5);
        SyncToggle(ref debugLevel2Completed, ref lastDebugLevel2Completed, ref level2Completed, 6);
        SyncToggle(ref debugTalkedToPostLevel2Npc, ref lastDebugPostLevel2Npc, ref talkedToPostLevel2Npc, 7);

        if (level2Completed != appliedLevel2CompletedState)
        {
            appliedLevel2CompletedState = level2Completed;
            if (level2Completed)
            {
                ApplyPostLevel2HubState();
                return;
            }
            else
            {
                InitializeSceneState();
            }
        }

        if (level2Completed)
        {
            if (openedFinalGate != appliedOpenedGateState)
            {
                appliedOpenedGateState = openedFinalGate;
                ApplyOpenedGateState(openedFinalGate);
                if (level2PortalTrigger != null) level2PortalTrigger.SetActive(false);
            }

            if (talkedToPostLevel2Npc != appliedPostLevel2NpcState)
            {
                appliedPostLevel2NpcState = talkedToPostLevel2Npc;
                ApplyPostLevel2TalkedState(talkedToPostLevel2Npc);
            }
            return;
        }

        if (talkedToStarterNpc != appliedStarterState)
        {
            appliedStarterState = talkedToStarterNpc;
            ApplyStarterTalkedState(talkedToStarterNpc);
        }

        if (rescuedAllRedCells != appliedRescuedState)
        {
            appliedRescuedState = rescuedAllRedCells;
            ApplyRescuedState(rescuedAllRedCells);
        }

        if (finishQuest1 != appliedFinishQ1State)
        {
            appliedFinishQ1State = finishQuest1;
            ApplyFinishQuest1State(finishQuest1);
        }

        if (hasGateKey != appliedHasKeyState)
        {
            appliedHasKeyState = hasGateKey;
            ApplyHasKeyState(hasGateKey);
        }

        if (openedFinalGate != appliedOpenedGateState)
        {
            appliedOpenedGateState = openedFinalGate;
            ApplyOpenedGateState(openedFinalGate);
        }
    }

    int GetCurrentTaskIndex()
    {
        if (talkedToPostLevel2Npc) return 7;
        if (level2Completed) return 6;
        if (openedFinalGate) return 5;
        if (finishQuest1) return 4;
        if (rescuedAllRedCells) return 3;
        if (talkedToHelpNpc) return 2;
        if (talkedToStarterNpc) return 1;
        return 0;
    }

    void SyncToggle(ref bool debugBool, ref bool lastDebugBool, ref bool staticBool, int nextTaskIndex = -1)
    {
        if (debugBool != lastDebugBool)
        {
            staticBool = debugBool;
            lastDebugBool = debugBool;
            if (debugBool && nextTaskIndex >= 0 && TaskPanelScript.Instance != null)
            {
                TaskPanelScript.Instance.SetTaskIndex(nextTaskIndex);
            }
        }
        else if (staticBool != debugBool)
        {
            debugBool = staticBool;
            lastDebugBool = staticBool;
        }
    }

    public static void MarkLevel2Completed()
    {
        level2Completed = true;
    }

    public void SetLevelStarted()
    {
        levelStarted = true;
    }

    public void SetTalkedToStarterNpc()
    {
        if (!levelStarted) return;
        talkedToStarterNpc = true;
    }

    public void SetTalkedToHelpNpc()
    {
        if (!levelStarted) return;
        talkedToHelpNpc = true;
    }

    public void SetFinishQuest1()
    {
        if (!levelStarted) return;
        finishQuest1 = true;
    }

    public void SetHasGateKey()
    {
        if (!levelStarted) return;
        hasGateKey = true;
    }

    public void SetOpenedFinalGate()
    {
        if (!levelStarted || !hasGateKey) return;
        openedFinalGate = true;
    }

    public void SetClosedFinalGate()
    {
        if (!levelStarted) return;
        openedFinalGate = false;
    }

    public void ToggleFinalGate()
    {
        if (!levelStarted || !hasGateKey) return;
        openedFinalGate = !openedFinalGate;
    }

    public void SetOpenedFinalGate(bool value)
    {
        if (!levelStarted) return;
        openedFinalGate = value;
    }

    public void SetTalkedToPostLevel2Npc()
    {
        if (!levelStarted || !level2Completed) return;
        talkedToPostLevel2Npc = true;
    }

    public void SetTalkedToBossNpc()
    {
        SetTalkedToPostLevel2Npc();
    }

    public static void ResetAllProgress()
    {
        levelStarted = false;
        talkedToStarterNpc = false;
        talkedToHelpNpc = false;
        rescuedAllRedCells = false;
        finishQuest1 = false;
        hasGateKey = false;
        openedFinalGate = false;
        level2Completed = false;
        talkedToPostLevel2Npc = false;
    }

    bool AreAllRedCellsRescued()
    {
        for (int i = 0; i < redBloodCells.Count; i++)
        {
            if (redBloodCells[i] != null && redBloodCells[i].activeInHierarchy)
            {
                return false;
            }
        }
        return true;
    }

    void ApplyLevelStartedState(bool started)
    {
        if (!started)
        {
            ResetAllProgress();

            debugTalkedToStarterNpc = false;
            debugTalkedToHelpNpc = false;
            debugRescuedAllRedCells = false;
            debugFinishQuest1 = false;
            debugHasGateKey = false;
            debugOpenedFinalGate = false;
            debugLevel2Completed = false;
            debugTalkedToPostLevel2Npc = false;

            lastDebugStarter = false;
            lastDebugHelp = false;
            lastDebugRescued = false;
            lastDebugFinishQ1 = false;
            lastDebugHasKey = false;
            lastDebugOpenedGate = false;
            lastDebugLevel2Completed = false;
            lastDebugPostLevel2Npc = false;

            appliedStarterState = false;
            appliedRescuedState = false;
            appliedFinishQ1State = false;
            appliedHasKeyState = false;
            appliedOpenedGateState = false;
            appliedLevel2CompletedState = false;
            appliedPostLevel2NpcState = false;

            InitializeSceneState();

            if (TaskPanelScript.Instance != null)
            {
                TaskPanelScript.Instance.SetTaskIndex(0);
            }
        }
    }

    void ApplyStarterTalkedState(bool talked)
    {
        SetObjectsActive(starterWalls, !talked);
    }

    void ApplyRescuedState(bool rescued)
    {
        SetObjectsActive(redBloodCells, !rescued);

        if (starterNpcObject != null) starterNpcObject.SetActive(!rescued);
        if (helpNpcObject != null) helpNpcObject.SetActive(!rescued);
        if (returnReportNpcObject != null) returnReportNpcObject.SetActive(rescued);

        if (rescued && rescueTaskIndex >= 0 && TaskPanelScript.Instance != null)
        {
            TaskPanelScript.Instance.CompleteTask(rescueTaskIndex);
        }
    }

    void ApplyFinishQuest1State(bool finished)
    {
        SetObjectsActive(quest1ExitWalls, !finished);

        if (gateKeyObject != null)
        {
            gateKeyObject.SetActive(finished && !hasGateKey);
        }
    }

    void ApplyHasKeyState(bool hasKey)
    {
        if (gateKeyObject != null)
        {
            gateKeyObject.SetActive(finishQuest1 && !hasKey);
        }
    }

    void ApplyOpenedGateState(bool opened)
    {
        if (level2PortalTrigger != null)
        {
            level2PortalTrigger.SetActive(opened);
        }

        SetGateCollidersEnabled(!opened);

        if (finalGateInstance != null)
        {
            Animator gateAnim = finalGateInstance.GetComponentInChildren<Animator>();
            if (gateAnim != null)
            {
                if (!string.IsNullOrEmpty(gateOpenTriggerName)) gateAnim.ResetTrigger(gateOpenTriggerName);
                if (!string.IsNullOrEmpty(gateCloseTriggerName)) gateAnim.ResetTrigger(gateCloseTriggerName);

                string triggerName = opened ? gateOpenTriggerName : gateCloseTriggerName;
                if (!string.IsNullOrEmpty(triggerName))
                {
                    gateAnim.SetTrigger(triggerName);
                }
            }
        }
    }

    void SetGateCollidersEnabled(bool enabledState)
    {
        if (finalGateInstance == null) return;

        BoxCollider[] gateColliders = finalGateInstance.GetComponentsInChildren<BoxCollider>(true);
        for (int i = 0; i < gateColliders.Length; i++)
        {
            if (gateColliders[i] != null)
            {
                gateColliders[i].enabled = enabledState;
            }
        }
    }

    void ApplyPostLevel2TalkedState(bool talked)
    {
        SetObjectsActive(level3BlockedWalls, !talked);

        if (level3PortalTrigger != null)
        {
            level3PortalTrigger.SetActive(talked);
        }
    }

    void SetObjectsActive(List<GameObject> objects, bool active)
    {
        for (int i = 0; i < objects.Count; i++)
        {
            if (objects[i] != null)
            {
                objects[i].SetActive(active);
            }
        }
    }
}