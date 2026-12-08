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

        moveAction = InputSystem.actions.FindAction("Player/Move");
        lookAction = InputSystem.actions.FindAction("Player/Look");
        sprintAction = InputSystem.actions.FindAction("Player/Sprint");
        jumpAction = InputSystem.actions.FindAction("Player/Jump");
        fireAction = InputSystem.actions.FindAction("Player/Attack");
        aimAction = new InputAction("Aim", InputActionType.Button, "<Mouse>/rightButton");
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
        if (moveAction != null) moveAction.Enable();
        if (lookAction != null) lookAction.Enable();

        if (aimAction != null)
        {
            aimAction.Enable();
            aimAction.performed += OnAim;
            aimAction.canceled += OnAim;
        }

        if (sprintAction != null)
        {
            sprintAction.Enable();
            sprintAction.performed += OnSprint;
            sprintAction.canceled += OnSprint;
        }

        if (jumpAction != null)
        {
            jumpAction.Enable();
            jumpAction.performed += OnJump;
        }

        if (fireAction != null)
        {
            fireAction.Enable();
            fireAction.performed += OnFirePerformed;
            fireAction.canceled += OnFireCanceled;
        }
    }

    void OnDisable()
    {
        if (moveAction != null) moveAction.Disable();
        if (lookAction != null) lookAction.Disable();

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
            sprintAction.Disable();
        }

        if (jumpAction != null)
        {
            jumpAction.performed -= OnJump;
            jumpAction.Disable();
        }

        if (fireAction != null)
        {
            fireAction.performed -= OnFirePerformed;
            fireAction.canceled -= OnFireCanceled;
            fireAction.Disable();
        }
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