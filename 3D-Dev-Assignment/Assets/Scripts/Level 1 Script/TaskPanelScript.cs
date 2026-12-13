using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class TaskPanelScript : MonoBehaviour
{
    [Serializable]
    public class TaskItem
    {
        public string description;
        public int targetCount = 1;
    }

    public static TaskPanelScript Instance { get; private set; }

    [Header("UI References")]
    public GameObject taskPanel;
    public TMP_Text taskDescriptionText;

    [Header("Task List Settings")]
    public List<TaskItem> tasks = new List<TaskItem>();
    public string allCompletedText = "All tasks completed";
    public bool hideWhenAllCompleted = false;

    [Header("Panel Behavior")]
    public bool showOnStart = true;
    public bool autoShowOnTaskUpdate = true;

    private int _currentTaskIndex;
    private int _currentProgress;
    private string _lastDisplayedText = string.Empty;
    private bool _isStarted;
    private readonly HashSet<string> _usedKeys = new HashSet<string>();

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Start()
    {
        if (taskPanel != null)
        {
            taskPanel.SetActive(showOnStart);
        }

        _currentTaskIndex = 0;
        _currentProgress = 0;
        RefreshDisplay(false);
        _isStarted = true;
    }

    private void Update()
    {
        if (IsTabPressed() && taskPanel != null)
        {
            taskPanel.SetActive(!taskPanel.activeSelf);
        }
    }

    public void UpdateTask()
    {
        if (_currentTaskIndex < 0 || _currentTaskIndex >= tasks.Count) return;

        TaskItem current = tasks[_currentTaskIndex];
        int required = Mathf.Max(1, current.targetCount);
        _currentProgress++;

        if (_currentProgress >= required)
        {
            _currentTaskIndex++;
            _currentProgress = 0;
        }

        RefreshDisplay(true);
    }

    public void UpdateTaskOnce(string key)
    {
        if (!TryUseKey(key)) return;
        UpdateTask();
    }

    public void CompleteCurrentTaskOnce(string key)
    {
        if (!TryUseKey(key)) return;
        CompleteCurrentTask();
    }

    public void ResetOnceKey(string key)
    {
        if (string.IsNullOrEmpty(key)) return;
        _usedKeys.Remove(key);
    }

    private bool TryUseKey(string key)
    {
        if (string.IsNullOrEmpty(key)) return true;
        return _usedKeys.Add(key);
    }

    public void CompleteCurrentTask()
    {
        if (_currentTaskIndex < 0 || _currentTaskIndex >= tasks.Count) return;

        _currentTaskIndex++;
        _currentProgress = 0;
        RefreshDisplay(true);
    }

    public void CompleteTask(int taskIndex)
    {
        if (taskIndex < 0 || taskIndex >= tasks.Count) return;
        if (_currentTaskIndex != taskIndex) return;

        _currentTaskIndex++;
        _currentProgress = 0;
        RefreshDisplay(true);
    }

    public void SetTaskIndex(int index)
    {
        if (index < 0) return;

        _currentTaskIndex = index;
        _currentProgress = 0;
        RefreshDisplay(true);
    }

    private void RefreshDisplay(bool triggerPopup)
    {
        string textToShow;

        if (tasks == null || tasks.Count == 0)
        {
            textToShow = string.Empty;
        }
        else if (_currentTaskIndex >= tasks.Count)
        {
            textToShow = allCompletedText;
            if (hideWhenAllCompleted && taskPanel != null)
            {
                taskPanel.SetActive(false);
            }
        }
        else
        {
            TaskItem current = tasks[_currentTaskIndex];
            int required = Mathf.Max(1, current.targetCount);
            if (required > 1)
            {
                textToShow = $"{current.description} ({_currentProgress}/{required})";
            }
            else
            {
                textToShow = current.description;
            }
        }

        bool changed = _lastDisplayedText != textToShow;
        _lastDisplayedText = textToShow;

        if (taskDescriptionText != null)
        {
            taskDescriptionText.text = textToShow;
        }

        if (triggerPopup && changed && _isStarted && autoShowOnTaskUpdate && taskPanel != null && !string.IsNullOrEmpty(textToShow))
        {
            if (!(_currentTaskIndex >= tasks.Count && hideWhenAllCompleted))
            {
                taskPanel.SetActive(true);
            }
        }
    }

    private bool IsTabPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
        {
            return true;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            return true;
        }
#endif

        return false;
    }
}