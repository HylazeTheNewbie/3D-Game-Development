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

    [Header("Debug Test Toggles")]
    public bool debugLevelStarted = true;
    public bool debugTalkedToStarterNpc;
    public bool debugTalkedToHelpNpc;
    public bool debugRescuedAllRedCells;
    public bool debugFinishQuest1;
    public bool debugHasGateKey;
    public bool debugOpenedFinalGate;

    [Header("Quest 1 - 3 NPCs, Rescue & Return")]
    public GameObject starterNpcObject;
    public GameObject helpNpcObject;
    public GameObject returnReportNpcObject;
    public List<GameObject> starterWalls = new List<GameObject>();
    public List<GameObject> quest1ExitWalls = new List<GameObject>();
    public List<GameObject> redBloodCells = new List<GameObject>();

    [Header("Quest 2 - Key, Gate & Portal")]
    public GameObject gateKeyObject;
    public Transform keySpawnPoint;
    public GameObject finalGateInstance;
    public string gateOpenTriggerName = "Open";
    public string gateCloseTriggerName = "Close";
    public GameObject level2PortalTrigger;

    bool lastDebugLevelStarted;
    bool lastDebugStarter;
    bool lastDebugHelp;
    bool lastDebugRescued;
    bool lastDebugFinishQ1;
    bool lastDebugHasKey;
    bool lastDebugOpenedGate;

    bool appliedLevelStartedState;
    bool appliedStarterState;
    bool appliedRescuedState;
    bool appliedFinishQ1State;
    bool appliedHasKeyState;
    bool appliedOpenedGateState;

    void Awake()
    {
        levelStarted = debugLevelStarted;
        talkedToStarterNpc = false;
        talkedToHelpNpc = false;
        rescuedAllRedCells = false;
        finishQuest1 = false;
        hasGateKey = false;
        openedFinalGate = false;

        debugTalkedToStarterNpc = false;
        debugTalkedToHelpNpc = false;
        debugRescuedAllRedCells = false;
        debugFinishQuest1 = false;
        debugHasGateKey = false;
        debugOpenedFinalGate = false;

        lastDebugLevelStarted = debugLevelStarted;
        lastDebugStarter = false;
        lastDebugHelp = false;
        lastDebugRescued = false;
        lastDebugFinishQ1 = false;
        lastDebugHasKey = false;
        lastDebugOpenedGate = false;

        appliedLevelStartedState = !debugLevelStarted;
        appliedStarterState = false;
        appliedRescuedState = false;
        appliedFinishQ1State = false;
        appliedHasKeyState = false;
        appliedOpenedGateState = false;
    }

    void Start()
    {
        InitializeSceneState();
    }

    void InitializeSceneState()
    {
        if (starterNpcObject != null) starterNpcObject.SetActive(true);
        if (helpNpcObject != null) helpNpcObject.SetActive(true);
        if (returnReportNpcObject != null) returnReportNpcObject.SetActive(false);

        SetObjectsActive(starterWalls, true);
        SetObjectsActive(quest1ExitWalls, true);
        SetObjectsActive(redBloodCells, true);

        if (level2PortalTrigger != null) level2PortalTrigger.SetActive(false);

        if (gateKeyObject != null)
        {
            if (keySpawnPoint != null)
            {
                gateKeyObject.transform.position = keySpawnPoint.position;
                gateKeyObject.transform.rotation = keySpawnPoint.rotation;
            }
            gateKeyObject.SetActive(true);
        }
    }

    void Update()
    {
        SyncToggle(ref debugLevelStarted, ref lastDebugLevelStarted, ref levelStarted);

        if (levelStarted != appliedLevelStartedState)
        {
            appliedLevelStartedState = levelStarted;
            ApplyLevelStartedState(levelStarted);
        }

        if (!levelStarted) return;

        SyncToggle(ref debugTalkedToStarterNpc, ref lastDebugStarter, ref talkedToStarterNpc);
        SyncToggle(ref debugTalkedToHelpNpc, ref lastDebugHelp, ref talkedToHelpNpc);

        if (!rescuedAllRedCells && !debugRescuedAllRedCells && redBloodCells.Count > 0 && AreAllRedCellsRescued())
        {
            rescuedAllRedCells = true;
        }
        SyncToggle(ref debugRescuedAllRedCells, ref lastDebugRescued, ref rescuedAllRedCells);

        SyncToggle(ref debugFinishQuest1, ref lastDebugFinishQ1, ref finishQuest1);
        SyncToggle(ref debugHasGateKey, ref lastDebugHasKey, ref hasGateKey);
        SyncToggle(ref debugOpenedFinalGate, ref lastDebugOpenedGate, ref openedFinalGate);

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

    void SyncToggle(ref bool debugBool, ref bool lastDebugBool, ref bool staticBool)
    {
        if (debugBool != lastDebugBool)
        {
            staticBool = debugBool;
            lastDebugBool = debugBool;
        }
        else if (staticBool != debugBool)
        {
            debugBool = staticBool;
            lastDebugBool = staticBool;
        }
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

    public void SetOpenedFinalGate(bool value)
    {
        if (!levelStarted) return;
        openedFinalGate = value;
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
            talkedToStarterNpc = false;
            talkedToHelpNpc = false;
            rescuedAllRedCells = false;
            finishQuest1 = false;
            hasGateKey = false;
            openedFinalGate = false;

            debugTalkedToStarterNpc = false;
            debugTalkedToHelpNpc = false;
            debugRescuedAllRedCells = false;
            debugFinishQuest1 = false;
            debugHasGateKey = false;
            debugOpenedFinalGate = false;

            lastDebugStarter = false;
            lastDebugHelp = false;
            lastDebugRescued = false;
            lastDebugFinishQ1 = false;
            lastDebugHasKey = false;
            lastDebugOpenedGate = false;

            appliedStarterState = false;
            appliedRescuedState = false;
            appliedFinishQ1State = false;
            appliedHasKeyState = false;
            appliedOpenedGateState = false;

            InitializeSceneState();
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
    }

    void ApplyFinishQuest1State(bool finished)
    {
        SetObjectsActive(quest1ExitWalls, !finished);
    }

    void ApplyHasKeyState(bool hasKey)
    {
        if (gateKeyObject != null)
        {
            gateKeyObject.SetActive(!hasKey);
        }
    }

    void ApplyOpenedGateState(bool opened)
    {
        if (level2PortalTrigger != null)
        {
            level2PortalTrigger.SetActive(opened);
        }

        if (finalGateInstance != null)
        {
            Animator gateAnim = finalGateInstance.GetComponentInChildren<Animator>();
            if (gateAnim != null)
            {
                string triggerName = opened ? gateOpenTriggerName : gateCloseTriggerName;
                if (!string.IsNullOrEmpty(triggerName))
                {
                    gateAnim.SetTrigger(triggerName);
                }
            }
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