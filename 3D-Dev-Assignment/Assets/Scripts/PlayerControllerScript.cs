using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public float walkSpeed = 2f;
    public float runSpeed = 5f;
    public float gravity = -20f;

    CharacterController cc;
    Animator anim;
    InputAction moveAction;
    InputAction sprintAction;
    float verticalVelocity;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        anim = GetComponentInChildren<Animator>();
        moveAction = InputSystem.actions.FindAction("Player/Move");
        sprintAction = InputSystem.actions.FindAction("Player/Sprint");
    }

    void Update()
    {
        Vector2 input = moveAction.ReadValue<Vector2>();
        bool walking = input.sqrMagnitude > 0.01f;
        bool running = walking && sprintAction.IsPressed();

        // Horizontal movement
        Vector3 dir = transform.right * input.x + transform.forward * input.y;
        float speed = running ? runSpeed : walkSpeed;
        Vector3 horizontal = walking ? dir.normalized * speed : Vector3.zero;

        // Gravity
        if (cc.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;

        cc.Move((horizontal + Vector3.up * verticalVelocity) * Time.deltaTime);

        // Animation
        anim.SetBool("walking", walking);
        anim.SetBool("running", running);
    }
}