using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    Animator anim;
    InputAction moveAction;
    InputAction sprintAction;

    void Awake()
    {
        anim = GetComponentInChildren<Animator>();
        moveAction = InputSystem.actions.FindAction("Player/Move");
        sprintAction = InputSystem.actions.FindAction("Player/Sprint");
    }

    void Update()
    {
        bool isMoving = moveAction.IsPressed();
        bool isSprinting = sprintAction.IsPressed();

        // 0 = standing, 1 = walking, 2 = running
        int state = 0;
        if (isMoving && isSprinting)
        {
            state = 2;
        }
        else if (isMoving)
        {
            state = 1;
        }

        switch (state)
        {
            case 0:
                anim.SetBool("standing", true);
                anim.SetBool("walking", false);
                anim.SetBool("running", false);
                break;

            case 1:
                anim.SetBool("standing", false);
                anim.SetBool("walking", true);
                anim.SetBool("running", false);
                break;

            case 2:
                anim.SetBool("standing", false);
                anim.SetBool("walking", false);
                anim.SetBool("running", true);
                break;
        }
    }
}