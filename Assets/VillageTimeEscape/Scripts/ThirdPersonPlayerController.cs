
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class SmoothPlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 2.5f;
    public float runSpeed = 5.5f;
    public float acceleration = 10f;
    public float deceleration = 14f;
    public float rotationSmoothTime = 0.12f;

    [Header("Jump and Gravity")]
    public float jumpHeight = 1.3f;
    public float gravity = -20f;
    public float groundedForce = -2f;

    [Header("Camera")]
    public Transform cameraTransform;

    [Header("Animator")]
    public Animator animator;
    public string speedParameter = "Speed";
    public string jumpParameter = "Jump";
    public string groundedParameter = "Grounded";

    [Header("Input")]
    public KeyCode runKey = KeyCode.LeftShift;
    public KeyCode jumpKey = KeyCode.Space;

    private CharacterController controller;
    private Vector3 horizontalVelocity;
    private float verticalVelocity;
    private float rotationVelocity;

    private bool hasSpeed;
    private bool hasJump;
    private bool hasGrounded;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (animator != null)
        {
            foreach (AnimatorControllerParameter p in animator.parameters)
            {
                if (p.name == speedParameter &&
                    p.type == AnimatorControllerParameterType.Float)
                    hasSpeed = true;

                if (p.name == jumpParameter &&
                    p.type == AnimatorControllerParameterType.Trigger)
                    hasJump = true;

                if (p.name == groundedParameter &&
                    p.type == AnimatorControllerParameterType.Bool)
                    hasGrounded = true;
            }
        }
    }

    private void Update()
    {
        // While an Escape Puzzle Kit panel is open (code pad, inventory,
        // note, pause menu) the player stands still.
        if (HeyHeyThere.EscapePuzzleKitFree.Interactor.Paused)
        {
            horizontalVelocity = Vector3.zero;
            UpdateAnimation();
            return;
        }

        HandleMovement();
    }

    private void HandleMovement()
    {
        bool grounded = controller.isGrounded;

        if (grounded && verticalVelocity < 0f)
            verticalVelocity = groundedForce;

        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        Vector2 input = Vector2.ClampMagnitude(
            new Vector2(horizontal, vertical), 1f
        );

        bool running = Input.GetKey(runKey);
        float targetSpeed = running ? runSpeed : walkSpeed;

        Vector3 moveDirection = Vector3.zero;

        if (cameraTransform != null)
        {
            Vector3 forward = cameraTransform.forward;
            Vector3 right = cameraTransform.right;

            forward.y = 0f;
            right.y = 0f;

            forward.Normalize();
            right.Normalize();

            moveDirection =
                forward * input.y +
                right * input.x;
        }
        else
        {
            moveDirection =
                transform.forward * input.y +
                transform.right * input.x;
        }

        moveDirection = Vector3.ClampMagnitude(
            moveDirection, 1f
        );

        Vector3 targetVelocity =
            moveDirection * targetSpeed;

        float smoothRate =
            input.sqrMagnitude > 0.01f
            ? acceleration
            : deceleration;

        horizontalVelocity = Vector3.MoveTowards(
            horizontalVelocity,
            targetVelocity,
            smoothRate * Time.deltaTime
        );

        // Rotate player, not camera.
        if (moveDirection.sqrMagnitude > 0.01f)
        {
            float targetAngle = Mathf.Atan2(
                moveDirection.x,
                moveDirection.z
            ) * Mathf.Rad2Deg;

            float smoothAngle = Mathf.SmoothDampAngle(
                transform.eulerAngles.y,
                targetAngle,
                ref rotationVelocity,
                rotationSmoothTime
            );

            transform.rotation =
                Quaternion.Euler(0f, smoothAngle, 0f);
        }

        if (grounded && Input.GetKeyDown(jumpKey))
        {
            verticalVelocity = Mathf.Sqrt(
                jumpHeight * -2f * gravity
            );

            if (animator != null && hasJump)
                animator.SetTrigger(jumpParameter);
        }

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 finalVelocity =
            horizontalVelocity +
            Vector3.up * verticalVelocity;

        controller.Move(finalVelocity * Time.deltaTime);

        UpdateAnimation();
    }

    private void UpdateAnimation()
    {
        if (animator == null)
            return;

        float speed = new Vector3(
            controller.velocity.x,
            0f,
            controller.velocity.z
        ).magnitude;

        float normalizedSpeed = Mathf.Clamp01(
            speed / Mathf.Max(runSpeed, 0.01f)
        );

        if (hasSpeed)
        {
            animator.SetFloat(
                speedParameter,
                normalizedSpeed,
                0.12f,
                Time.deltaTime
            );
        }

        if (hasGrounded)
            animator.SetBool(
                groundedParameter,
                controller.isGrounded
            );
    }
}
