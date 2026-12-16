using UnityEngine;
using UnityEngine.InputSystem;

public enum PlayerState
{
    Ground,
    Airborne,
    Hanging,
    Climbing,
    PickingUp,
    Ragdoll,
    GettingUp
}

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("InputActions")]
    [SerializeField] private InputActionReference actionMove;
    [SerializeField] private InputActionReference actionJump;
    [SerializeField] private InputActionReference actionRun;

    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private Transform cameraTransform;

    [Header("Movement")]
    [SerializeField] private float walkSpeed = 1.8f;
    [SerializeField] private float runSpeed = 5f;

    [Header("Jump")]
    [SerializeField] private float jumpForce = 5.5f;
    [SerializeField] private float maxHoldJump = 0.3f;
    [Range(0f, 1f)]
    [SerializeField] private float holdGravityMultiplier = 0.35f;

    [Header("Ragdoll")]
    [SerializeField] private RagdollController ragdoll;
    [SerializeField] private float fallTimeRagdoll = 1f;

    [Header("World options")]
    [SerializeField] private float gravity = -20f;
    [SerializeField] private float groundGraceTime = 0.1f;

    public PlayerState state = PlayerState.Ground;
   
    CharacterController characterController;

    //Utils
    Vector3 direction;
    float moveSpeed;
    float verticalSpeed;
    float timeJumpPressed;
    float timeWithoutGround;
    float fallTimer;

    void Start()
    {
        characterController = GetComponent<CharacterController>();

        actionRun.action.Enable();
        actionJump.action.Enable();
        actionMove.action.Enable();
    }

    void Update()
    {
        //Si no esta en el suelo o en el aire no tiene que moverse 
        if (state != PlayerState.Ground && state != PlayerState.Airborne) return;

        ReadMovement();

        if (state == PlayerState.Ground && actionJump.action.WasPressedThisFrame())
        {
            Jump();
        }

        ApplyGravity();

        Move();

        CheckGround();

        UpdateAnimator();
    }


    private void ReadMovement()
    {
        Vector2 input = actionMove.action.ReadValue<Vector2>();

        Vector3 forward = cameraTransform.forward; 
        forward.y = 0;

        Vector3 right = cameraTransform.right; 
        right.y = 0;

        direction = forward.normalized * input.y + right.normalized * input.x;

        if (actionRun.action.IsPressed())
        {
            moveSpeed = runSpeed;
        }
        else
        {
            moveSpeed = walkSpeed;
        }

        if (direction.magnitude > 0.1f) transform.forward = direction;
    }

    private void Jump()
    {
        verticalSpeed = jumpForce;
        timeJumpPressed = 0;
        state = PlayerState.Airborne;
        animator.SetTrigger("Jump");
    }

    private void ApplyGravity()
    {
        float g = gravity;

        if (actionJump.action.IsPressed() && verticalSpeed > 0 && timeJumpPressed < maxHoldJump)
        {
            g *= holdGravityMultiplier;
            timeJumpPressed += Time.deltaTime;
        }

        verticalSpeed += g * Time.deltaTime;
    }

    private void Move()
    {
        Vector3 movement = direction * moveSpeed + Vector3.up * verticalSpeed;
        characterController.Move(movement * Time.deltaTime);
    }

    private void CheckGround()
    {
        if (characterController.isGrounded)
        {
            timeWithoutGround = 0;

            state = PlayerState.Ground;
            verticalSpeed = -2f;
        }
        else
        {
            timeWithoutGround += Time.deltaTime;

            if (state == PlayerState.Ground && timeWithoutGround > groundGraceTime)
            {
                state = PlayerState.Airborne;
            }
        }

        //RAGDOLL
        if (state == PlayerState.Airborne && verticalSpeed < -2)
        {
            fallTimer += Time.deltaTime;
            if (fallTimer > fallTimeRagdoll)
            {
                fallTimer = 0;
                ragdoll.Activate(direction * moveSpeed + Vector3.up * verticalSpeed);
            }
        }
        else
        {
            fallTimer = 0;
        }
    }

    private void UpdateAnimator()
    {
        Vector3 animVel = characterController.velocity; 
        animVel.y = 0;

        float realSpeed = animVel.magnitude;
        float speed;

        if (realSpeed <= walkSpeed)
        {
            speed = realSpeed / walkSpeed;
        }
        else
        {
            speed = 1 + (realSpeed - walkSpeed) / (runSpeed - walkSpeed);
        }

        animator.SetFloat("Speed", speed, 0.1f, Time.deltaTime);
        animator.SetBool("Grounded", state == PlayerState.Ground);
        animator.SetFloat("VerticalSpeed", verticalSpeed);
    }

    //Ajusto los parametros para volver al estado necesario para Ground
    public void ResumeGround()
    {
        characterController.enabled = true;
        Physics.SyncTransforms();
        state = PlayerState.Ground;
        verticalSpeed = -2f;
        fallTimer = 0;
        timeWithoutGround = 0;
        timeJumpPressed = maxHoldJump;
    }

    //Ajusto los parametros para el estado Hanging
    public void StartHanging()
    {
        characterController.enabled = false;
        state = PlayerState.Hanging;
        verticalSpeed = 0;
        fallTimer = 0;
    }

    //Ajusto los parametros para volver al estado necesario para Airbone
    public void ResumeAir()
    {
        characterController.enabled = true;
        Physics.SyncTransforms();
        state = PlayerState.Airborne;
        verticalSpeed = 0;
        fallTimer = 0;
        timeWithoutGround = 0;
    }
}
