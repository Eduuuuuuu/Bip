using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movimento")]
    public float speed = 5f;
    public float jumpHeight = 1.2f;
    public float gravity = -20f;

    [Header("Character Controller")]
    public float stepOffset = 0.3f;
    public float skinWidth = 0.01f;

    [Header("Referências")]
    public Camera cam;
    public Animator animator;

    const float TurnSpeed = 720f;
    const float AnimationDampTime = 0.1f;
    const float DefaultStepOffset = 0.3f;

    CharacterController controller;
    PlayerCameraFollow cameraFollow;
    InputAction moveAction;
    InputAction jumpAction;
    float verticalVelocity;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (controller == null)
        {
            Debug.LogError("PlayerMovement precisa de um CharacterController no mesmo objeto.", this);
            enabled = false;
            return;
        }

        if (GetComponent<PlayerGameOver>() == null)
            gameObject.AddComponent<PlayerGameOver>();

        float configuredStepOffset = stepOffset > 0f ? stepOffset : DefaultStepOffset;
        controller.stepOffset = Mathf.Min(configuredStepOffset, Mathf.Max(0f, controller.height * 0.5f));
        controller.skinWidth = Mathf.Max(0.01f, skinWidth);

        cam = cam != null ? cam : Camera.main;
        cameraFollow = cam != null ? cam.GetComponent<PlayerCameraFollow>() : null;
        animator = animator != null ? animator : GetComponentInChildren<Animator>();

        InputActionAsset actions = InputSystem.actions;
        if (actions == null)
        {
            Debug.LogError("Configure as ações globais do Input System nas configurações do projeto.", this);
            enabled = false;
            return;
        }

        moveAction = actions.FindAction("Move", false);
        jumpAction = actions.FindAction("Jump", false);
        if (moveAction == null || jumpAction == null)
        {
            Debug.LogError("As ações Move e Jump precisam existir nas ações globais do Input System.", this);
            enabled = false;
            return;
        }

        moveAction.Enable();
        jumpAction.Enable();
    }

    void Update()
    {
        Vector2 input = moveAction.ReadValue<Vector2>();
        Vector3 direction = GetCameraRelativeDirection(input);
        if (direction.sqrMagnitude > 1f)
            direction.Normalize();

        if (cameraFollow != null && cameraFollow.AimLocked)
        {
            Quaternion aimRotation = Quaternion.Euler(0f, cameraFollow.AimYaw, 0f);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, aimRotation, TurnSpeed * Time.deltaTime);
        }
        else if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, targetRotation, TurnSpeed * Time.deltaTime);
        }

        bool groundedBeforeMove = controller.isGrounded;
        if (groundedBeforeMove && verticalVelocity < 0f)
            verticalVelocity = -2f;

        if (groundedBeforeMove && jumpAction.WasPressedThisFrame())
            verticalVelocity = Mathf.Sqrt(Mathf.Max(0f, jumpHeight * -2f * gravity));

        verticalVelocity += gravity * Time.deltaTime;
        Vector3 velocity = direction * speed + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime);

        if (animator != null)
            animator.SetFloat("Speed", Mathf.Clamp01(input.magnitude), AnimationDampTime, Time.deltaTime);
    }

    Vector3 GetCameraRelativeDirection(Vector2 input)
    {
        float yaw = cam != null ? cam.transform.eulerAngles.y : transform.eulerAngles.y;
        return Quaternion.Euler(0f, yaw, 0f) * new Vector3(input.x, 0f, input.y);
    }
}
