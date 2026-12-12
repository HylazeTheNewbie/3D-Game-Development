using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Connects the platelets and the wound to the TaskPanelScript WITHOUT changing it. Two separate tasks:
///
/// COLLECT PLATELETS  shows how many platelets follow the player: "Collect platelets (2/5)".
///                    Its Target Count is set to the number of platelets in the scene when the game starts.
/// HEAL THE WOUND     becomes the shown task when the player walks into the wound with enough platelets,
///                    and is finished when the wound is healed.
///
/// If the player walks into the wound with TOO FEW platelets, the panel shows the collect task again (and pops up).
/// Once they have enough, it switches to the heal task.
///
/// Put this on any object that is always active (e.g. an empty object called PlateletTask).
/// </summary>
public class PlateletTaskScript : MonoBehaviour
{
    [Header("Task Panel (positions in its Tasks list, the first task is 0)")]
    public int collectTaskIndex = 0;
    public int healTaskIndex = 1;
    [Tooltip("ON: the collect task's Target Count is set to the number of platelets in the scene, so you never type it.")]
    public bool autoSetTarget = true;

    [Header("References")]
    [Tooltip("Leave empty to find the object tagged Player.")]
    public Transform player;
    [Tooltip("The wound whose healing finishes the heal task. Leave empty to use the first one in the scene.")]
    public WoundProgressScript wound;

    // TaskPanelScript keeps its current task in private fields. We only READ them, so that script stays untouched.
    static readonly FieldInfo indexField =
        typeof(TaskPanelScript).GetField("_currentTaskIndex", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo progressField =
        typeof(TaskPanelScript).GetField("_currentProgress", BindingFlags.NonPublic | BindingFlags.Instance);

    TaskPanelScript panel;
    bool warning;                 // true after the player entered the wound with too few platelets
    int neededToResolve;
    bool healedHandled;
    readonly HashSet<WoundZoneScript> insideZones = new HashSet<WoundZoneScript>();

    int CurrentIndex => (int)indexField.GetValue(panel);
    int CurrentProgress => (int)progressField.GetValue(panel);

    void Awake()
    {
        if (indexField == null || progressField == null)
        {
            Debug.LogError("[PlateletTask] Could not find the private fields of TaskPanelScript. Were they renamed?", this);
            enabled = false;
            return;
        }

        if (wound == null) wound = FindAnyObjectByType<WoundProgressScript>();

        if (!autoSetTarget) return;

        // Awake runs before every Start, so the panel shows the right target from the beginning
        TaskPanelScript taskPanel = FindAnyObjectByType<TaskPanelScript>();
        int plateletCount = FindObjectsByType<PlateletScript>(FindObjectsSortMode.None).Length;

        if (taskPanel == null || collectTaskIndex < 0 || collectTaskIndex >= taskPanel.tasks.Count)
        {
            Debug.LogWarning("[PlateletTask] Collect Task Index does not point to a task in the Task Panel.", this);
            return;
        }

        if (plateletCount > 0) taskPanel.tasks[collectTaskIndex].targetCount = plateletCount;
    }

    void FindPlayer()
    {
        if (player != null) return;

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) player = playerObj.transform;
    }

    bool ValidIndex(int index)
    {
        return index >= 0 && index < panel.tasks.Count;
    }

    void Update()
    {
        panel = TaskPanelScript.Instance;
        if (panel == null || !ValidIndex(collectTaskIndex) || !ValidIndex(healTaskIndex)) return;

        FindPlayer();
        if (player != null) CheckWoundAreas();

        SyncCollectProgress();
        CheckWarningResolved();
        CheckWoundHealed();
    }

    // ---------------------------------------------------------------- Collect platelets

    // Makes the collect task show how many platelets follow the player
    void SyncCollectProgress()
    {
        if (CurrentIndex != collectTaskIndex) return;

        int target = Mathf.Max(1, panel.tasks[collectTaskIndex].targetCount);
        int wanted = Mathf.Min(PlateletScript.RecruitedCount, target);

        // UpdateTask() adds 1 each call, and moves on to the next task by itself when the target is reached
        while (CurrentIndex == collectTaskIndex && CurrentProgress < wanted)
        {
            panel.UpdateTask();
        }
    }

    // ---------------------------------------------------------------- Walking into the wound

    // Detects the moment the player walks INTO a wound area
    void CheckWoundAreas()
    {
        insideZones.RemoveWhere(zone => zone == null || !WoundZoneScript.All.Contains(zone));

        foreach (WoundZoneScript zone in WoundZoneScript.All)
        {
            bool inside = zone.Contains(player.position);
            bool wasInside = insideZones.Contains(zone);

            if (inside && !wasInside)
            {
                insideZones.Add(zone);
                OnEnterWound(zone);
            }
            else if (!inside && wasInside)
            {
                insideZones.Remove(zone);
            }
        }
    }

    void OnEnterWound(WoundZoneScript zone)
    {
        if (CurrentIndex > healTaskIndex) return;   // the heal task is already done

        int needed = zone.requiredWorkers;

        if (PlateletScript.RecruitedCount >= needed)
        {
            // Enough platelets: the job now is to heal the wound
            warning = false;
            if (CurrentIndex != healTaskIndex) panel.SetTaskIndex(healTaskIndex);
            return;
        }

        // Too few platelets: show the collect task again (it pops up with the current count)
        warning = true;
        neededToResolve = needed;
        panel.SetTaskIndex(collectTaskIndex);
    }

    // After the warning: as soon as the player has enough platelets, switch to the heal task
    void CheckWarningResolved()
    {
        if (!warning) return;

        // The collect task finished on its own (every platelet collected), so there is nothing to resolve
        if (CurrentIndex != collectTaskIndex)
        {
            warning = false;
            return;
        }

        if (PlateletScript.RecruitedCount >= neededToResolve)
        {
            warning = false;
            panel.SetTaskIndex(healTaskIndex);
        }
    }

    // ---------------------------------------------------------------- Healed

    void CheckWoundHealed()
    {
        if (healedHandled || wound == null || !wound.IsHealed) return;
        healedHandled = true;

        // The heal task is done. This also works if the collect task was never finished.
        if (CurrentIndex <= healTaskIndex) panel.SetTaskIndex(healTaskIndex + 1);
    }
}