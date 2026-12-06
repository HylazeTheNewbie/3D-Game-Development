using System.Collections.Generic;
using UnityEngine;

public class Level1Script : MonoBehaviour
{
    public static bool talkedToStarterNpc = false;
    public static bool talkedToHelpNpc = false;
    public static bool rescuedAllRedCells = false;
    public static bool finishQuest1 = false;
    public static bool hasGateKey = false;
    public static bool openedFinalGate = false;

    [Header("Debug Test Toggles")]
    public bool debugTalkedToStarterNpc;
    public bool debugTalkedToHelpNpc;
    public bool debugRescuedAllRedCells;
    public bool debugFinishQuest1;
    public bool debugHasGateKey;
    public bool debugOpenedFinalGate;

    [Header("Quest 1 - Rescue & Return")]
    public List<GameObject> quest1ExitWalls = new List<GameObject>();
    public List<GameObject> redBloodCells = new List<GameObject>();

    [Header("Quest 2 - Key & Final Gate")]
    public GameObject gateKeyObject;
    public Transform keySpawnPoint;
    public GameObject finalGateInstance;
    public string gateOpenTriggerName = "Open";
    public List<GameObject> level2ExitWalls = new List<GameObject>();
    public GameObject level2PortalTrigger;

    bool rescueClearedHandled;
    bool quest2StartedHandled;
    bool gateOpenedHandled;

    void Awake()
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

        rescueClearedHandled = false;
        quest2StartedHandled = false;
        gateOpenedHandled = false;
    }

    void Start()
    {
        SetObjectsActive(quest1ExitWalls, true);
        SetObjectsActive(level2ExitWalls, true);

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
        SyncDebugToggles();

        if (!rescuedAllRedCells && redBloodCells.Count > 0 && AreAllRedCellsRescued())
        {
            rescuedAllRedCells = true;
            debugRescuedAllRedCells = true;
        }

        if (rescuedAllRedCells && !rescueClearedHandled)
        {
            rescueClearedHandled = true;
        }

        if (finishQuest1 && !quest2StartedHandled)
        {
            OnStartQuest2();
        }

        if (openedFinalGate && !gateOpenedHandled)
        {
            OnFinalGateOpened();
        }
    }

    void SyncDebugToggles()
    {
        if (debugTalkedToStarterNpc) talkedToStarterNpc = true;
        else if (talkedToStarterNpc) debugTalkedToStarterNpc = true;

        if (debugTalkedToHelpNpc) talkedToHelpNpc = true;
        else if (talkedToHelpNpc) debugTalkedToHelpNpc = true;

        if (debugRescuedAllRedCells) rescuedAllRedCells = true;
        else if (rescuedAllRedCells) debugRescuedAllRedCells = true;

        if (debugFinishQuest1) finishQuest1 = true;
        else if (finishQuest1) debugFinishQuest1 = true;

        if (debugHasGateKey) hasGateKey = true;
        else if (hasGateKey) debugHasGateKey = true;

        if (debugOpenedFinalGate) openedFinalGate = true;
        else if (openedFinalGate) debugOpenedFinalGate = true;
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

    void OnStartQuest2()
    {
        quest2StartedHandled = true;
        SetObjectsActive(quest1ExitWalls, false);
    }

    void OnFinalGateOpened()
    {
        gateOpenedHandled = true;

        if (finalGateInstance != null)
        {
            Animator gateAnim = finalGateInstance.GetComponentInChildren<Animator>();
            if (gateAnim != null && !string.IsNullOrEmpty(gateOpenTriggerName))
            {
                gateAnim.SetTrigger(gateOpenTriggerName);
            }
        }

        SetObjectsActive(level2ExitWalls, false);
        if (level2PortalTrigger != null) level2PortalTrigger.SetActive(true);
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