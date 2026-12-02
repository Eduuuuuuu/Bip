using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCameraFollow : MonoBehaviour
{
    [Header("Acompanhamento")]
    public Transform target;
    public float distanceMultiplier = 1.5f;
    public float minDistance = 2f;
    public float shoulderOffset = 0.18f;
    public float verticalOffset = 0.35f;
    public float focusHeightRatio = 0.56f;

    [Header("Controle da câmera")]
    public float initialPitch = 6f;
    public float mouseSensitivity = 0.15f;
    public float gamepadLookSpeed = 120f;
    public float minPitch = -35f;
    public float maxPitch = 65f;

    [Header("Colisão")]
    public bool avoidObstacles = true;
    public float collisionRadius = 0.18f;
    public float collisionPadding = 0.05f;
    public LayerMask collisionMask = ~0;

    readonly RaycastHit[] collisionHits = new RaycastHit[16];
    Renderer[] targetRenderers;
    Vector3 focusLocalPoint;
    float characterHeight;
    InputAction lookAction;
    InputAction toggleAimAction;
    float yaw;
    float pitch;

    public bool AimLocked { get; private set; }
    public float AimYaw => yaw;

    void Awake()
    {
        if (target == null)
        {
            Debug.LogError("PlayerCameraFollow precisa de um alvo. Configure o Bip pelo menu do projeto.", this);
            enabled = false;
            return;
        }

        targetRenderers = target.GetComponentsInChildren<Renderer>(true);
        InitializeFraming();

        yaw = target.eulerAngles.y;
        pitch = Mathf.Clamp(initialPitch, minPitch, maxPitch);

        InputActionAsset actions = InputSystem.actions;
        if (actions == null)
        {
            Debug.LogError("Configure as ações globais do Input System para controlar a câmera.", this);
        }
        else
        {
            lookAction = actions.FindAction("Look", false);
            if (lookAction == null)
                Debug.LogError("A ação Look precisa existir nas ações globais do Input System.", this);
            else
                lookAction.Enable();

            toggleAimAction = actions.FindAction("ToggleAim", false);
            if (toggleAimAction == null)
                Debug.LogError("A ação ToggleAim precisa existir nas ações globais do Input System.", this);
            else
                toggleAimAction.Enable();
        }
    }

    void Start()
    {
        SetCursorLocked(true);
    }

    void OnDisable()
    {
        SetCursorLocked(false);
        AimLocked = false;
    }

    void Update()
    {
        if (toggleAimAction != null &&
            toggleAimAction.WasPressedThisFrame() &&
            QuestFlags.HasLightPulse)
        {
            AimLocked = !AimLocked;
            if (AimLocked)
                yaw = target.eulerAngles.y;
        }

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            SetCursorLocked(false);

        if (Cursor.lockState != CursorLockMode.Locked
            && Mouse.current != null
            && Mouse.current.leftButton.wasPressedThisFrame)
        {
            SetCursorLocked(true);
        }

        if (lookAction == null)
            return;

        Vector2 lookInput = lookAction.ReadValue<Vector2>();
        bool usingMouse = lookAction.activeControl != null
            && lookAction.activeControl.device is Mouse;
        if (usingMouse)
        {
            if (Cursor.lockState != CursorLockMode.Locked)
                return;

            yaw += lookInput.x * mouseSensitivity;
            pitch -= lookInput.y * mouseSensitivity;
        }
        else
        {
            yaw += lookInput.x * gamepadLookSpeed * Time.unscaledDeltaTime;
            pitch -= lookInput.y * gamepadLookSpeed * Time.unscaledDeltaTime;
        }

        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
    }

    void LateUpdate()
    {
        Quaternion orbitRotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 focusPoint = target.TransformPoint(new Vector3(0f, focusLocalPoint.y, 0f));
        float distance = Mathf.Max(minDistance, characterHeight * distanceMultiplier);
        Vector3 desiredPosition = focusPoint
            + orbitRotation * Vector3.right * (characterHeight * shoulderOffset)
            + Vector3.up * (characterHeight * verticalOffset)
            + orbitRotation * Vector3.back * distance;
        if (avoidObstacles)
            desiredPosition = AvoidObstacles(focusPoint, desiredPosition);

        transform.position = desiredPosition;
        transform.rotation = orbitRotation;
    }

    static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    void InitializeFraming()
    {
        Bounds bounds = default;
        bool foundBounds = false;
        for (int i = 0; i < targetRenderers.Length; i++)
        {
            Renderer renderer = targetRenderers[i];
            if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
                continue;

            if (!foundBounds)
            {
                bounds = renderer.bounds;
                foundBounds = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        if (!foundBounds)
        {
            CharacterController controller = target.GetComponent<CharacterController>();
            if (controller != null)
            {
                bounds = controller.bounds;
                foundBounds = bounds.size.y > 0.05f;
            }
        }

        if (!foundBounds)
        {
            characterHeight = 1.8f * Mathf.Max(0.01f, Mathf.Abs(target.lossyScale.y));
            bounds = new Bounds(
                target.position + Vector3.up * characterHeight * 0.5f,
                Vector3.up * characterHeight);
        }
        else
        {
            characterHeight = bounds.size.y;
        }

        characterHeight = Mathf.Max(0.05f, characterHeight);
        float focusRatio = Mathf.Clamp(focusHeightRatio, 0.1f, 0.9f);
        Vector3 focusWorldPoint = new Vector3(
            bounds.center.x,
            bounds.min.y + characterHeight * focusRatio,
            bounds.center.z);
        focusLocalPoint = target.InverseTransformPoint(focusWorldPoint);
    }

    Vector3 AvoidObstacles(Vector3 focusPoint, Vector3 desiredPosition)
    {
        Vector3 direction = desiredPosition - focusPoint;
        float distance = direction.magnitude;
        if (distance <= 0.001f)
            return desiredPosition;

        direction /= distance;
        int hitCount = Physics.SphereCastNonAlloc(
            focusPoint,
            Mathf.Max(0.01f, collisionRadius),
            direction,
            collisionHits,
            distance,
            collisionMask,
            QueryTriggerInteraction.Ignore);

        float safeDistance = distance;
        for (int i = 0; i < hitCount; i++)
        {
            Transform hitTransform = collisionHits[i].transform;
            if (hitTransform == target || hitTransform.IsChildOf(target))
                continue;

            safeDistance = Mathf.Min(safeDistance, collisionHits[i].distance - collisionPadding);
        }

        if (safeDistance >= distance)
            return desiredPosition;

        return focusPoint + direction * Mathf.Max(0.05f, safeDistance);
    }
}
