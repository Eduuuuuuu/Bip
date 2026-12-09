using UnityEngine;
using UnityEngine.UI;

public static class HealthBarFactory
{
    const float WorldScale = 0.01f;
    const float VisibleDistance = 12f;

    public static HealthBar CreateWorldSpace(
        Transform target,
        Health health,
        Transform playerTarget)
    {
        if (target == null)
        {
            Debug.LogError("HealthBarFactory precisa de um alvo.");
            return null;
        }

        if (health == null)
        {
            Debug.LogError("HealthBarFactory precisa de um componente Health.", target);
            return null;
        }

        if (playerTarget == null)
        {
            Debug.LogError("HealthBarFactory precisa de uma referência ao Player.", target);
            return null;
        }

        HealthBar existing = target.GetComponentInChildren<HealthBar>(true);
        if (existing != null)
        {
            ConfigurarHealthBar(existing, target, health, playerTarget);
            return existing;
        }

        GameObject canvasObject = new GameObject(
            target.name + "_WorldHealthBar",
            typeof(RectTransform),
            typeof(Canvas));
        canvasObject.transform.SetParent(target, false);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 20;
        canvas.worldCamera = Camera.main;

        Vector3 targetScale = target.lossyScale;
        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(120f, 14f);
        canvasRect.localScale = new Vector3(
            WorldScale / Mathf.Max(0.01f, Mathf.Abs(targetScale.x)),
            WorldScale / Mathf.Max(0.01f, Mathf.Abs(targetScale.y)),
            WorldScale / Mathf.Max(0.01f, Mathf.Abs(targetScale.z)));

        GameObject sliderObject = new GameObject(
            "HealthBar_Slider",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Slider),
            typeof(CanvasGroup));
        sliderObject.transform.SetParent(canvasRect, false);

        RectTransform sliderRect = sliderObject.GetComponent<RectTransform>();
        sliderRect.anchorMin = new Vector2(0.5f, 0.5f);
        sliderRect.anchorMax = new Vector2(0.5f, 0.5f);
        sliderRect.pivot = new Vector2(0.5f, 0.5f);
        sliderRect.sizeDelta = new Vector2(120f, 14f);

        Image background = sliderObject.GetComponent<Image>();
        background.color = new Color(0.04f, 0.04f, 0.04f, 0.9f);
        background.raycastTarget = false;

        GameObject fillObject = new GameObject(
            "Fill",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        fillObject.transform.SetParent(sliderRect, false);

        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(2f, 2f);
        fillRect.offsetMax = new Vector2(-2f, -2f);

        Image fill = fillObject.GetComponent<Image>();
        fill.color = Color.red;
        fill.raycastTarget = false;

        Slider slider = sliderObject.GetComponent<Slider>();
        slider.transition = Selectable.Transition.None;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        slider.direction = Slider.Direction.LeftToRight;
        slider.fillRect = fillRect;
        slider.handleRect = null;
        slider.targetGraphic = background;

        HealthBar healthBar = sliderObject.AddComponent<HealthBar>();
        ConfigurarHealthBar(healthBar, target, health, playerTarget);
        return healthBar;
    }

    static void ConfigurarHealthBar(
        HealthBar healthBar,
        Transform target,
        Health health,
        Transform playerTarget)
    {
        healthBar.slider = healthBar.GetComponentInChildren<Slider>(true);
        healthBar.faceCamera = true;
        healthBar.followTarget = target;
        healthBar.followRoot = healthBar.transform as RectTransform;
        healthBar.followOffset = ObterOffset(target);
        healthBar.playerTarget = playerTarget;
        healthBar.visibleDistance = VisibleDistance;
        healthBar.visibilityGroup = healthBar.GetComponent<CanvasGroup>();
        healthBar.SetHealth(health);
    }

    static Vector3 ObterOffset(Transform target)
    {
        Collider targetCollider = target.GetComponent<Collider>();
        if (targetCollider == null)
            targetCollider = target.GetComponentInChildren<Collider>();

        float height = targetCollider != null
            ? targetCollider.bounds.max.y - target.position.y + 0.15f
            : 1.5f;
        return Vector3.up * Mathf.Max(0.5f, height);
    }
}
