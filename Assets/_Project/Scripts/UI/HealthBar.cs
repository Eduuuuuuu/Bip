using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour
{
    [Header("Referências")]
    public Slider slider;
    public Health health;

    [Header("Visual")]
    public bool faceCamera;
    public Transform followTarget;
    public Transform followRoot;
    public Vector3 followOffset;

    Camera billboardCamera;
    Canvas followCanvas;

    void Awake()
    {
        if (slider == null)
            slider = GetComponentInChildren<Slider>(true);

        if (followRoot != null)
            followCanvas = followRoot.GetComponentInParent<Canvas>();
        if (faceCamera)
            billboardCamera = Camera.main;
    }

    void LateUpdate()
    {
        if (followTarget != null)
        {
            Transform root = followRoot != null ? followRoot : transform;
            if (followCanvas == null && followRoot != null)
                followCanvas = followRoot.GetComponentInParent<Canvas>();

            if (followCanvas != null && followCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                if (billboardCamera == null)
                    billboardCamera = Camera.main;
                if (billboardCamera != null)
                {
                    Vector3 screenPosition = billboardCamera.WorldToScreenPoint(
                        followTarget.position + followOffset);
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
        if (slider == null)
            return;

        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = maximum > 0 ? Mathf.Clamp01((float)current / maximum) : 0f;
    }
}
