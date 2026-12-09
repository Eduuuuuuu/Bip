using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour
{
    [Header("Referências")]
    public Slider slider;
    public RectTransform fillRect;
    public Health health;

    [Header("Visual")]
    public bool faceCamera;
    public Transform followTarget;
    public Transform followRoot;
    public Vector3 followOffset;
    public bool hideWhenEmpty;

    [Header("Distância de exibição")]
    public Transform playerTarget;
    public float visibleDistance = 12f;
    public CanvasGroup visibilityGroup;

    Camera billboardCamera;
    Canvas followCanvas;
    bool warnedMissingPlayer;

    void Awake()
    {
        if (slider == null)
            slider = GetComponentInChildren<Slider>(true);

        if (hideWhenEmpty)
            PrepararPreenchimentoManual();

        if (followTarget != null)
        {
            if (visibilityGroup == null)
                visibilityGroup = GetComponent<CanvasGroup>();
            if (visibilityGroup == null)
                visibilityGroup = gameObject.AddComponent<CanvasGroup>();

            if (playerTarget == null)
            {
                GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
                if (playerObject != null)
                    playerTarget = playerObject.transform;
            }
        }

        if (followRoot != null)
            followCanvas = followRoot.GetComponentInParent<Canvas>();
        if (followTarget != null && followCanvas != null &&
            followCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
            CorrigirGeometriaOverlay();

        if (faceCamera)
            billboardCamera = Camera.main;
    }

    public void PrepararPreenchimentoManual()
    {
        if (slider == null)
            slider = GetComponentInChildren<Slider>(true);
        if (slider == null)
            return;

        if (fillRect == null)
        {
            fillRect = slider.fillRect;
            if (fillRect == null)
            {
                Transform fillTransform = slider.transform.Find("Fill Area/Fill");
                if (fillTransform == null)
                    fillTransform = slider.transform.Find("Fill");
                fillRect = fillTransform as RectTransform;
            }
        }

        if (fillRect == null)
            return;

        slider.fillRect = null;
        RectTransform sliderRect = slider.transform as RectTransform;
        if (sliderRect == null)
            return;

        if (fillRect.parent != sliderRect)
            fillRect.SetParent(sliderRect, false);

        fillRect.anchorMin = new Vector2(0f, 0f);
        fillRect.anchorMax = Vector2.one;
        fillRect.pivot = new Vector2(0f, 0.5f);
        fillRect.anchoredPosition = Vector2.zero;
        fillRect.sizeDelta = Vector2.zero;
        fillRect.SetAsLastSibling();
    }

    void LateUpdate()
    {
        if (followTarget != null)
        {
            if (!followTarget.gameObject.activeInHierarchy)
            {
                if (visibilityGroup != null)
                    visibilityGroup.alpha = 0f;
                return;
            }

            AtualizarVisibilidade();

            Transform root = followRoot != null ? followRoot : transform;
            if (followCanvas == null && followRoot != null)
                followCanvas = followRoot.GetComponentInParent<Canvas>();

            if (followCanvas != null && followCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                Vector3 worldAnchor = followTarget.position + followOffset;
                Collider targetCollider = followTarget.GetComponent<Collider>();
                if (targetCollider == null)
                    targetCollider = followTarget.GetComponentInChildren<Collider>();
                if (targetCollider != null)
                    worldAnchor.y = targetCollider.bounds.max.y + 0.15f;

                if (billboardCamera == null)
                    billboardCamera = Camera.main;
                if (billboardCamera != null)
                {
                    Vector3 screenPosition = billboardCamera.WorldToScreenPoint(worldAnchor);
                    RectTransform canvasRect = followCanvas.transform as RectTransform;
                    RectTransform followRect = root as RectTransform;
                    if (canvasRect != null && followRect != null)
                    {
                        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                            canvasRect,
                            screenPosition,
                            null,
                            out Vector2 localPosition))
                            followRect.anchoredPosition = localPosition;
                        else
                            followRect.position = screenPosition;

                        followCanvas.enabled = true;
                    }
                }
            }
            else
            {
                root.position = followTarget.position + followOffset;
            }
        }
        else if (visibilityGroup != null)
        {
            visibilityGroup.alpha = 0f;
        }

        if (!faceCamera)
            return;

        if (billboardCamera == null)
            billboardCamera = Camera.main;
        if (billboardCamera == null)
            return;

        Vector3 direction = billboardCamera.transform.position - transform.position;
        if (direction.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
    }

    void AtualizarVisibilidade()
    {
        if (visibilityGroup == null)
            return;

        if (playerTarget == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
                playerTarget = playerObject.transform;
        }

        if (playerTarget == null)
        {
            visibilityGroup.alpha = 0f;
            if (!warnedMissingPlayer)
            {
                Debug.LogError("HealthBar nao encontrou um objeto com a tag Player.", this);
                warnedMissingPlayer = true;
            }
            return;
        }

        float distance = Mathf.Max(0f, visibleDistance);
        bool inRange = (playerTarget.position - followTarget.position).sqrMagnitude <= distance * distance;
        visibilityGroup.alpha = inRange ? 1f : 0f;
        visibilityGroup.interactable = false;
        visibilityGroup.blocksRaycasts = false;
    }

    void CorrigirGeometriaOverlay()
    {
        RectTransform canvasRect = followCanvas.transform as RectTransform;
        if (canvasRect != null)
        {
            canvasRect.anchorMin = Vector2.zero;
            canvasRect.anchorMax = Vector2.one;
            canvasRect.sizeDelta = Vector2.zero;
            canvasRect.offsetMin = Vector2.zero;
            canvasRect.offsetMax = Vector2.zero;
            canvasRect.localScale = Vector3.one;
        }

        RectTransform barRect = followRoot as RectTransform;
        if (barRect == null)
            return;

        barRect.anchorMin = new Vector2(0.5f, 0.5f);
        barRect.anchorMax = new Vector2(0.5f, 0.5f);
        barRect.pivot = new Vector2(0.5f, 0.5f);
        barRect.sizeDelta = new Vector2(120f, 14f);
        barRect.localScale = Vector3.one;
        barRect.localRotation = Quaternion.identity;
    }

    void OnEnable()
    {
        if (health != null)
        {
            health.OnChanged.RemoveListener(UpdateBar);
            health.OnChanged.AddListener(UpdateBar);
            UpdateBar(health.Current, health.maxHealth);
        }
    }

    void OnDisable()
    {
        if (health != null)
            health.OnChanged.RemoveListener(UpdateBar);
    }

    public void SetHealth(Health newHealth)
    {
        if (health != null)
            health.OnChanged.RemoveListener(UpdateBar);

        health = newHealth;

        if (health != null)
        {
            health.OnChanged.AddListener(UpdateBar);
            UpdateBar(health.Current, health.maxHealth);
        }
    }

    void UpdateBar(int current, int maximum)
    {
        float normalizedHealth = maximum > 0
            ? Mathf.Clamp01((float)current / maximum)
            : 0f;
        if (slider != null)
        {
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = normalizedHealth;
        }

        if (fillRect != null)
        {
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(normalizedHealth, 1f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.anchoredPosition = Vector2.zero;
            fillRect.sizeDelta = Vector2.zero;
            fillRect.SetAsLastSibling();
        }

        if (hideWhenEmpty && current <= 0)
            gameObject.SetActive(false);
    }
}
