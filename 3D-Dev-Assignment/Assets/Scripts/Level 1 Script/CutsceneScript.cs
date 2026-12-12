using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.InputSystem;
using UnityEngine.Playables;

public class CutsceneScript : MonoBehaviour
{
    [Header("Cutscene Settings")]
    public Camera cutsceneCamera;
    public AnimationClip cutsceneClip;
    public GameObject playerUI;
    public GameObject promptPanel;
    public float startDelay = 0f;
    public float endDelay = 0f;
    public bool playOnlyOnce = true;

    private static bool _isAnyCutscenePlaying;

    private bool _hasPlayed;
    private bool _isPlaying;
    private bool _wasPlayerUIActive = true;
    private bool _wasPromptPanelActive;
    private PlayableGraph _playableGraph;
    private PlayerInput _playerInput;
    private PlayerController _playerController;
    private ProceduralFPSWeaponScript _weaponScript;
    private readonly List<GameObject> _hiddenWeapons = new List<GameObject>();

    private void Awake()
    {
        _playerInput = FindFirstObjectByType<PlayerInput>();
        _playerController = FindFirstObjectByType<PlayerController>();
        _weaponScript = FindFirstObjectByType<ProceduralFPSWeaponScript>();

        if (playerUI == null)
        {
            playerUI = FindUIObjectByName("Player UI", "PlayerUI");
        }

        if (promptPanel == null)
        {
            promptPanel = FindUIObjectByName("PromptPanel", "Prompt Panel", "InteractUI", "Interact UI");
        }

        SetCutsceneCameraActive(false);
    }

    private void Start()
    {
        if (!_isAnyCutscenePlaying)
        {
            SetCutsceneCameraActive(false);
        }
    }

    private void LateUpdate()
    {
        if (!_isPlaying) return;

        if (playerUI != null && playerUI.activeSelf)
        {
            playerUI.SetActive(false);
        }

        if (promptPanel != null && promptPanel.activeSelf)
        {
            promptPanel.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (_playableGraph.IsValid())
        {
            _playableGraph.Destroy();
        }
    }

    public void PlayCutscene()
    {
        if (_isAnyCutscenePlaying) return;
        if (playOnlyOnce && _hasPlayed) return;
        if (cutsceneCamera == null || cutsceneClip == null) return;

        _hasPlayed = true;
        _isAnyCutscenePlaying = true;

        if (gameObject.activeInHierarchy)
        {
            StartCoroutine(CutsceneRoutine());
        }
    }

    private GameObject FindUIObjectByName(params string[] targetNames)
    {
        for (int i = 0; i < targetNames.Length; i++)
        {
            GameObject found = GameObject.Find(targetNames[i]);
            if (found != null) return found;
        }

        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int c = 0; c < canvases.Length; c++)
        {
            if (canvases[c] == null) continue;
            Transform[] children = canvases[c].GetComponentsInChildren<Transform>(true);
            for (int t = 0; t < children.Length; t++)
            {
                string objName = children[t].name;
                for (int n = 0; n < targetNames.Length; n++)
                {
                    if (objName.Equals(targetNames[n], StringComparison.OrdinalIgnoreCase))
                    {
                        return children[t].gameObject;
                    }
                }
            }
        }

        return null;
    }

    private void SetCutsceneCameraActive(bool active)
    {
        if (cutsceneCamera == null) return;

        if (active)
        {
            if (cutsceneCamera.transform.parent != null && !cutsceneCamera.transform.parent.gameObject.activeInHierarchy)
            {
                cutsceneCamera.transform.SetParent(null, true);
            }

            AudioListener extraListener = cutsceneCamera.GetComponent<AudioListener>();
            if (extraListener != null)
            {
                extraListener.enabled = false;
            }

            Camera mainCam = Camera.main;
            float targetDepth = (mainCam != null && mainCam != cutsceneCamera) ? mainCam.depth + 1f : 10f;
            cutsceneCamera.depth = Mathf.Max(10f, targetDepth);

            cutsceneCamera.gameObject.SetActive(true);
            cutsceneCamera.enabled = true;
        }
        else
        {
            cutsceneCamera.gameObject.SetActive(false);
        }
    }

    private IEnumerator CutsceneRoutine()
    {
        if (startDelay > 0f)
        {
            yield return new WaitForSeconds(startDelay);
        }

        _isPlaying = true;
        SetCutsceneCameraActive(true);
        SetPlayerActive(false);

        Animator anim = cutsceneCamera.GetComponent<Animator>();
        if (anim == null)
        {
            anim = cutsceneCamera.gameObject.AddComponent<Animator>();
        }
        anim.enabled = true;

        if (_playableGraph.IsValid())
        {
            _playableGraph.Destroy();
        }
        AnimationPlayableUtilities.PlayClip(anim, cutsceneClip, out _playableGraph);

        float duration = cutsceneClip.length > 0.05f ? cutsceneClip.length : 2f;
        yield return new WaitForSeconds(duration);

        if (endDelay > 0f)
        {
            yield return new WaitForSeconds(endDelay);
        }

        if (_playableGraph.IsValid())
        {
            _playableGraph.Destroy();
        }

        SetCutsceneCameraActive(false);
        _isPlaying = false;
        SetPlayerActive(true);

        _isAnyCutscenePlaying = false;
    }

    private void SetPlayerActive(bool active)
    {
        if (_playerInput == null)
        {
            _playerInput = FindFirstObjectByType<PlayerInput>();
        }
        if (_playerInput != null)
        {
            if (active) _playerInput.ActivateInput();
            else _playerInput.DeactivateInput();
        }

        if (_playerController == null)
        {
            _playerController = FindFirstObjectByType<PlayerController>();
        }
        if (_playerController != null)
        {
            _playerController.enabled = active;
        }

        if (_weaponScript == null)
        {
            _weaponScript = FindFirstObjectByType<ProceduralFPSWeaponScript>();
        }
        if (_weaponScript != null)
        {
            _weaponScript.enabled = active;
            if (!active)
            {
                _hiddenWeapons.Clear();
                if (_weaponScript.allWeapons != null)
                {
                    for (int i = 0; i < _weaponScript.allWeapons.Length; i++)
                    {
                        GameObject wObj = _weaponScript.allWeapons[i].weaponObject;
                        if (wObj != null && wObj.activeSelf && wObj != cutsceneCamera.gameObject)
                        {
                            _hiddenWeapons.Add(wObj);
                            wObj.SetActive(false);
                        }
                    }
                }
            }
            else
            {
                for (int i = 0; i < _hiddenWeapons.Count; i++)
                {
                    if (_hiddenWeapons[i] != null)
                    {
                        _hiddenWeapons[i].SetActive(true);
                    }
                }
                _hiddenWeapons.Clear();
            }
        }

        if (playerUI != null && playerUI != cutsceneCamera.gameObject)
        {
            if (!active)
            {
                _wasPlayerUIActive = playerUI.activeSelf;
                playerUI.SetActive(false);
            }
            else
            {
                playerUI.SetActive(_wasPlayerUIActive);
            }
        }

        if (promptPanel != null && promptPanel != cutsceneCamera.gameObject)
        {
            if (!active)
            {
                _wasPromptPanelActive = promptPanel.activeSelf;
                promptPanel.SetActive(false);
            }
            else
            {
                promptPanel.SetActive(_wasPromptPanelActive);
            }
        }
    }
}