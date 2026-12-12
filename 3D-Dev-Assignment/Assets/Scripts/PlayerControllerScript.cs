using UnityEngine;
using UnityEngine.InputSystem;
using Kinemation.SightsAligner;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public float walkSpeed = 4f;
    public float sprintSpeed = 7f;
    public float jumpSpeed = 8f;
    public float mouseSensitivity = 0.15f;
    public Transform cameraTransform;
    public Transform spineBone;

    Animator anim;
    CharacterController controller;
    CoreAnimComponent coreAnim;

    InputAction moveAction;
    InputAction lookAction;
    InputAction sprintAction;
    InputAction jumpAction;
    InputAction fireAction;
    InputAction aimAction;
    bool actionsManagedByPlayerInput;
    bool ownsMoveAction;
    bool ownsLookAction;
    bool ownsSprintAction;
    bool ownsJumpAction;
    bool ownsFireAction;

    float runSpeed = 1f;
    float xRotation = 0f;
    float currentJump = 0f;

    void Awake()
    {
        anim = GetComponentInChildren<Animator>();
        controller = GetComponent<CharacterController>();
        coreAnim = GetComponent<CoreAnimComponent>();

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        PlayerInput playerInput = GetComponent<PlayerInput>();
        actionsManagedByPlayerInput = playerInput != null && playerInput.actions != null;
        // Use the scene's PlayerInput asset when present. Otherwise create local fallback
        // bindings instead of inheriting a global action asset from merged project settings.
        InputActionAsset actionAsset = actionsManagedByPlayerInput ? playerInput.actions : null;

        moveAction = actionAsset != null ? actionAsset.FindAction("Player/Move", false) : null;
        lookAction = actionAsset != null ? actionAsset.FindAction("Player/Look", false) : null;
        sprintAction = actionAsset != null ? actionAsset.FindAction("Player/Sprint", false) : null;
        jumpAction = actionAsset != null ? actionAsset.FindAction("Player/Jump", false) : null;
        fireAction = actionAsset != null ? actionAsset.FindAction("Player/Attack", false) : null;

        if (moveAction == null) { moveAction = CreateMoveFallback(); ownsMoveAction = true; }
        if (lookAction == null) { lookAction = CreateLookFallback(); ownsLookAction = true; }
        if (sprintAction == null) { sprintAction = CreateButtonFallback("Sprint", "<Keyboard>/leftShift", "<Gamepad>/leftStickPress"); ownsSprintAction = true; }
        if (jumpAction == null) { jumpAction = CreateButtonFallback("Jump", "<Keyboard>/space", "<Gamepad>/buttonSouth"); ownsJumpAction = true; }
        if (fireAction == null) { fireAction = CreateButtonFallback("Attack", "<Mouse>/leftButton", "<Gamepad>/rightTrigger"); ownsFireAction = true; }

        aimAction = new InputAction("Aim", InputActionType.Button, "<Mouse>/rightButton");
    }

    InputAction CreateMoveFallback()
    {
        InputAction action = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
        action.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");
        action.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow")
            .With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow")
            .With("Right", "<Keyboard>/rightArrow");
        action.AddBinding("<Gamepad>/leftStick");
        return action;
    }

    InputAction CreateLookFallback()
    {
        InputAction action = new InputAction("Look", InputActionType.Value, expectedControlType: "Vector2");
        action.AddBinding("<Mouse>/delta");
        action.AddBinding("<Gamepad>/rightStick");
        return action;
    }

    InputAction CreateButtonFallback(string actionName, string keyboardBinding, string gamepadBinding)
    {
        InputAction action = new InputAction(actionName, InputActionType.Button);
        action.AddBinding(keyboardBinding);
        action.AddBinding(gamepadBinding);
        return action;
    }

    void EnableAction(InputAction action, bool isFallback)
    {
        if (action != null && (isFallback || !actionsManagedByPlayerInput)) action.Enable();
    }

    void DisableAction(InputAction action, bool isFallback)
    {
        if (action != null && (isFallback || !actionsManagedByPlayerInput)) action.Disable();
    }

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (coreAnim != null)
        {
            coreAnim.Init(coreAnim.aimData, coreAnim.aimData.aimPoint);
        }
    }

    void OnEnable()
    {
        EnableAction(moveAction, ownsMoveAction);
        EnableAction(lookAction, ownsLookAction);

        if (aimAction != null)
        {
            aimAction.Enable();
            aimAction.performed += OnAim;
            aimAction.canceled += OnAim;
        }

        EnableAction(sprintAction, ownsSprintAction);
        if (sprintAction != null)
        {
            sprintAction.performed += OnSprint;
            sprintAction.canceled += OnSprint;
        }

        EnableAction(jumpAction, ownsJumpAction);
        if (jumpAction != null)
        {
            jumpAction.performed += OnJump;
        }

        EnableAction(fireAction, ownsFireAction);
        if (fireAction != null)
        {
            fireAction.performed += OnFirePerformed;
            fireAction.canceled += OnFireCanceled;
        }
    }

    void OnDisable()
    {
        DisableAction(moveAction, ownsMoveAction);
        DisableAction(lookAction, ownsLookAction);

        if (aimAction != null)
        {
            aimAction.performed -= OnAim;
            aimAction.canceled -= OnAim;
            aimAction.Disable();
        }

        if (sprintAction != null)
        {
            sprintAction.performed -= OnSprint;
            sprintAction.canceled -= OnSprint;
        }
        DisableAction(sprintAction, ownsSprintAction);

        if (jumpAction != null)
        {
            jumpAction.performed -= OnJump;
        }
        DisableAction(jumpAction, ownsJumpAction);

        if (fireAction != null)
        {
            fireAction.performed -= OnFirePerformed;
            fireAction.canceled -= OnFireCanceled;
        }
        DisableAction(fireAction, ownsFireAction);
    }

    void OnDestroy()
    {
        if (ownsMoveAction) moveAction?.Dispose();
        if (ownsLookAction) lookAction?.Dispose();
        if (ownsSprintAction) sprintAction?.Dispose();
        if (ownsJumpAction) jumpAction?.Dispose();
        if (ownsFireAction) fireAction?.Dispose();
        aimAction?.Dispose();
    }

    void Update()
    {
        if (Time.timeScale == 0f)//pause
        {
            return;
        }
        HandleLook();
        HandleMovement();
    }

    void LateUpdate()
    {
        if (Time.timeScale == 0f)//pause
        {
            return;
        }
        if (spineBone != null)
        {
            spineBone.Rotate(Vector3.right, xRotation, Space.Self);
        }
    }

    void HandleLook()
    {
        if (lookAction == null) return;

        Vector2 lookInput = lookAction.ReadValue<Vector2>();
        float mouseX = lookInput.x * mouseSensitivity;
        float mouseY = lookInput.y * mouseSensitivity;

        transform.Rotate(Vector3.up * mouseX);

        if (cameraTransform != null)
        {
            xRotation -= mouseY;
            xRotation = Mathf.Clamp(xRotation, -85f, 85f);
            cameraTransform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
        }
    }

    void HandleMovement()
    {
        if (moveAction == null) return;

        Vector2 moveInput = moveAction.ReadValue<Vector2>();

        if (anim != null)
        {
            anim.SetFloat("moveX", moveInput.x * runSpeed, 0.1f, Time.deltaTime);
            anim.SetFloat("moveY", moveInput.y * runSpeed, 0.1f, Time.deltaTime);
        }

        if (controller != null)
        {
            Vector3 moveDir = transform.right * moveInput.x + transform.forward * moveInput.y;
            if (moveDir.sqrMagnitude > 1f)
            {
                moveDir.Normalize();
            }

            float currentSpeed;
            if (runSpeed > 1f)
            {
                currentSpeed = sprintSpeed;
            }
            else
            {
                currentSpeed = walkSpeed;
            }

            controller.SimpleMove(moveDir * currentSpeed);

            if (currentJump > 0f)
            {
                controller.Move(Vector3.up * currentJump * Time.deltaTime);
                currentJump = Mathf.MoveTowards(currentJump, 0f, jumpSpeed * 3f * Time.deltaTime);
            }
        }
    }

    void OnJump(InputAction.CallbackContext context)
    {
        if (Time.timeScale == 0f)
        {
            return;
        }
        if (controller != null && controller.isGrounded)
        {
            currentJump = jumpSpeed;

            if (anim != null)
            {
                anim.SetTrigger("Jump");
            }
        }
    }

    void OnSprint(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            runSpeed = 2f;
        }
        else
        {
            runSpeed = 1f;
        }
    }

    void OnAim(InputAction.CallbackContext context)
    {
        if (coreAnim == null) return;

        if (context.performed)
        {
            coreAnim.aiming = true;
        }
        else
        {
            coreAnim.aiming = false;
        }
    }

    void OnFirePerformed(InputAction.CallbackContext context)
    {
        if (Time.timeScale == 0f)
        {
            return;
        }
        if (anim != null)
        {
            anim.SetBool("Fire", true);
        }
    }

    void OnFireCanceled(InputAction.CallbackContext context)
    {
        if (anim != null)
        {
            anim.SetBool("Fire", false);
        }
    }
}
