using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Aula4HealthBarSetup
{
    const string MenuPath = "Bip_project/Aula 4/Criar Barra de Vida do Boss";
    const string HealthBarSuffix = "_HealthBarCanvas";
    static readonly Vector2 BossBarSize = new Vector2(1000f, 22f);
    static readonly Vector2 BossBarPosition = new Vector2(0f, 42f);
    static readonly Vector2 BossLabelSize = new Vector2(1000f, 26f);

    [MenuItem(MenuPath, true)]
    static bool PodeCriarBarraDeVida()
    {
        GameObject selected = Selection.activeGameObject;
        return selected != null &&
            selected.GetComponent<BossController>() != null &&
            !EditorUtility.IsPersistent(selected) &&
            !EditorApplication.isPlaying;
    }

    [MenuItem(MenuPath)]
    static void CriarBarraDeVida()
    {
        Scene scene = SceneManager.GetActiveScene();
        GameObject boss = Selection.activeGameObject;
        if (!scene.IsValid() || !scene.isLoaded ||
            boss == null || boss.scene != scene ||
            EditorUtility.IsPersistent(boss) || EditorApplication.isPlaying)
        {
            Debug.LogError("Selecione o boss na Hierarchy e saia do Play Mode.");
            return;
        }

        BossController bossController = boss.GetComponent<BossController>();
        Health health = boss.GetComponent<Health>();
        if (bossController == null || health == null)
        {
            Debug.LogError("O boss precisa de BossController e Health. Execute primeiro Montar Boss.", boss);
            return;
        }

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Configurar HUD e dano do boss");

        Undo.RecordObject(bossController, "Configurar vida e dano do boss");
        bossController.health = health;
        bossController.shieldDamage = 25;
        bossController.chargeDamage = 40;
        EditorUtility.SetDirty(bossController);

        if (!ConfigurarBarraDeVida(boss, bossController, health, scene))
        {
            Undo.RevertAllDownToGroup(undoGroup);
            return;
        }

        Undo.CollapseUndoOperations(undoGroup);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Barra de vida do boss criada e ligada ao Health.", boss);
    }

    static bool ConfigurarBarraDeVida(
        GameObject boss,
        BossController bossController,
        Health health,
        Scene scene)
    {
        string canvasName = boss.name + HealthBarSuffix;
        HealthBar existingHealthBar = bossController.bossHealthBar;
        if (existingHealthBar == null)
            existingHealthBar = EncontrarHealthBarDoAlvo(scene, boss.transform);
        Canvas existingCanvas = existingHealthBar != null
            ? existingHealthBar.GetComponentInParent<Canvas>()
            : null;
        GameObject canvasObject = existingCanvas != null
            ? existingCanvas.gameObject
            : EncontrarNaCena(scene, canvasName);
        RectTransform existingSliderRect = existingHealthBar != null
            ? existingHealthBar.followRoot as RectTransform
            : null;
        if (existingSliderRect == null && existingHealthBar != null)
            existingSliderRect = existingHealthBar.transform as RectTransform;

        if (canvasObject == null)
        {
            canvasObject = new GameObject(canvasName, typeof(RectTransform), typeof(Canvas));
            Undo.RegisterCreatedObjectUndo(canvasObject, "Criar barra de vida do boss");
        }
        else if (canvasObject.transform.parent != null)
        {
            Undo.SetTransformParent(canvasObject.transform, null, "Separar canvas da escala do boss");
        }

        Undo.RecordObject(canvasObject, "Nomear canvas da barra do boss");
        canvasObject.name = canvasName;

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        if (canvas == null)
            canvas = Undo.AddComponent<Canvas>(canvasObject);
        Undo.RecordObject(canvas, "Configurar canvas da barra do boss");
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 30;
        canvas.enabled = true;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        if (scaler == null)
            scaler = Undo.AddComponent<CanvasScaler>(canvasObject);
        Undo.RecordObject(scaler, "Configurar escala da barra do boss");
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0f;

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        if (canvasRect == null)
        {
            Debug.LogError("O Canvas da barra do boss precisa ter um RectTransform.", canvasObject);
            return false;
        }

        Undo.RecordObject(canvasRect, "Ajustar canvas da barra do boss");
        canvasRect.anchorMin = Vector2.zero;
        canvasRect.anchorMax = Vector2.one;
        canvasRect.sizeDelta = Vector2.zero;
        canvasRect.offsetMin = Vector2.zero;
        canvasRect.offsetMax = Vector2.zero;
        canvasRect.localPosition = Vector3.zero;
        canvasRect.localRotation = Quaternion.identity;
        canvasRect.localScale = Vector3.one;

        RectTransform sliderRect = existingSliderRect != null
            ? existingSliderRect
            : ObterOuCriarRectFilho(canvasRect, "HealthBar_Slider");
        if (sliderRect == null)
            return false;

        Undo.RecordObject(sliderRect.gameObject, "Nomear barra do boss");
        sliderRect.gameObject.name = "HealthBar_Slider";
        Undo.RecordObject(sliderRect, "Ajustar tamanho da barra do boss");
        sliderRect.anchorMin = new Vector2(0.5f, 0f);
        sliderRect.anchorMax = new Vector2(0.5f, 0f);
        sliderRect.pivot = new Vector2(0.5f, 0f);
        sliderRect.sizeDelta = BossBarSize;
        sliderRect.anchoredPosition = BossBarPosition;
        sliderRect.localScale = Vector3.one;

        TMP_FontAsset font = ObterFonteTMP();
        if (font == null)
            return false;

        TextMeshProUGUI bossLabel = ObterOuCriarTexto(canvasRect, "BossNameLabel");
        if (bossLabel == null)
            return false;

        RectTransform labelRect = bossLabel.rectTransform;
        Undo.RecordObject(labelRect, "Posicionar nome do boss");
        labelRect.anchorMin = new Vector2(0.5f, 0f);
        labelRect.anchorMax = new Vector2(0.5f, 0f);
        labelRect.pivot = new Vector2(0.5f, 0f);
        labelRect.sizeDelta = BossLabelSize;
        labelRect.anchoredPosition = new Vector2(
            BossBarPosition.x,
            BossBarPosition.y + BossBarSize.y + 5f);
        labelRect.localScale = Vector3.one;

        Undo.RecordObject(bossLabel, "Estilizar nome do boss");
        bossLabel.font = font;
        bossLabel.fontSize = 23f;
        bossLabel.fontStyle = FontStyles.Bold;
        bossLabel.color = Color.white;
        bossLabel.alignment = TextAlignmentOptions.MidlineLeft;
        bossLabel.textWrappingMode = TextWrappingModes.NoWrap;
        bossLabel.overflowMode = TextOverflowModes.Ellipsis;
        bossLabel.text = boss.name;
        bossLabel.raycastTarget = false;
        Undo.RecordObject(bossLabel.gameObject, "Ocultar nome até o boss despertar");
        bossLabel.gameObject.SetActive(false);

        Image background = sliderRect.GetComponent<Image>();
        if (background == null)
            background = Undo.AddComponent<Image>(sliderRect.gameObject);
        Undo.RecordObject(background, "Estilizar fundo da barra do boss");
        background.color = new Color(0.015f, 0.012f, 0.012f, 1f);
        background.raycastTarget = false;

        RectTransform fillRect = sliderRect.Find("Fill") as RectTransform;
        if (fillRect == null)
            fillRect = sliderRect.Find("Fill Area/Fill") as RectTransform;
        if (fillRect == null)
            fillRect = ObterOuCriarRectFilho(sliderRect, "Fill");
        if (fillRect == null)
            return false;

        Undo.RecordObject(fillRect, "Ajustar preenchimento da barra do boss");
        if (fillRect.parent != sliderRect)
            Undo.SetTransformParent(fillRect, sliderRect, "Sobrepor preenchimento ao fundo");
        fillRect.anchorMin = new Vector2(0f, 0f);
        fillRect.anchorMax = Vector2.one;
        fillRect.pivot = new Vector2(0f, 0.5f);
        fillRect.anchoredPosition = Vector2.zero;
        fillRect.sizeDelta = Vector2.zero;
        fillRect.SetAsLastSibling();

        Image fill = fillRect.GetComponent<Image>();
        if (fill == null)
            fill = Undo.AddComponent<Image>(fillRect.gameObject);
        Undo.RecordObject(fill, "Estilizar preenchimento da barra do boss");
        fill.color = new Color(0.56f, 0.055f, 0.04f, 1f);
        fill.raycastTarget = false;

        Slider slider = sliderRect.GetComponent<Slider>();
        if (slider == null)
            slider = Undo.AddComponent<Slider>(sliderRect.gameObject);
        Undo.RecordObject(slider, "Ligar slider do boss");
        slider.transition = Selectable.Transition.None;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        slider.direction = Slider.Direction.LeftToRight;
        slider.fillRect = null;
        slider.handleRect = null;
        slider.targetGraphic = background;

        HealthBar healthBar = sliderRect.GetComponent<HealthBar>();
        if (healthBar == null)
            healthBar = Undo.AddComponent<HealthBar>(sliderRect.gameObject);
        Undo.RecordObject(healthBar, "Ligar barra ao Health do boss");
        healthBar.slider = slider;
        healthBar.fillRect = fillRect;
        healthBar.faceCamera = false;
        healthBar.followTarget = null;
        healthBar.followRoot = null;
        healthBar.followOffset = Vector3.zero;
        healthBar.playerTarget = null;
        healthBar.visibleDistance = 0f;
        healthBar.visibilityGroup = null;
        healthBar.hideWhenEmpty = true;
        healthBar.SetHealth(health);

        Undo.RecordObject(bossController, "Ligar barra de vida do boss");
        bossController.health = health;
        bossController.bossHealthBar = healthBar;
        bossController.bossNameLabel = bossLabel.gameObject;
        EditorUtility.SetDirty(bossController);

        Undo.RecordObject(sliderRect.gameObject, "Ocultar barra até o boss despertar");
        sliderRect.gameObject.SetActive(false);

        EditorUtility.SetDirty(canvas);
        EditorUtility.SetDirty(scaler);
        EditorUtility.SetDirty(slider);
        EditorUtility.SetDirty(healthBar);
        EditorUtility.SetDirty(bossLabel);
        return true;
    }

    static TextMeshProUGUI ObterOuCriarTexto(Transform parent, string objectName)
    {
        Transform child = parent.Find(objectName);
        GameObject textObject;
        if (child == null)
        {
            textObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer));
            Undo.RegisterCreatedObjectUndo(textObject, "Criar texto " + objectName);
            Undo.SetTransformParent(textObject.transform, parent, "Vincular texto " + objectName);
        }
        else
        {
            textObject = child.gameObject;
        }

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        if (text == null)
            text = Undo.AddComponent<TextMeshProUGUI>(textObject);
        return text;
    }

    static TMP_FontAsset ObterFonteTMP()
    {
        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        if (font != null)
            return font;

        TMP_PackageResourceImporter.ImportResources(true, false, false);
        AssetDatabase.Refresh();
        font = TMP_Settings.defaultFontAsset;
        if (font == null)
            Debug.LogError("Não foi possível importar os recursos essenciais do TextMeshPro.");

        return font;
    }

    static HealthBar EncontrarHealthBarDoAlvo(Scene scene, Transform target)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            HealthBar[] healthBars = roots[i].GetComponentsInChildren<HealthBar>(true);
            for (int j = 0; j < healthBars.Length; j++)
            {
                if (healthBars[j].followTarget == target)
                    return healthBars[j];
            }
        }

        return null;
    }

    static RectTransform ObterOuCriarRectFilho(Transform parent, string childName)
    {
        Transform child = parent.Find(childName);
        if (child == null)
        {
            GameObject childObject = new GameObject(
                childName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            Undo.RegisterCreatedObjectUndo(childObject, "Criar elemento da barra do boss");
            Undo.SetTransformParent(childObject.transform, parent, "Vincular elemento da barra do boss");
            child = childObject.transform;
        }

        RectTransform rect = child as RectTransform;
        if (rect == null)
        {
            Debug.LogError("O objeto " + childName + " da barra do boss precisa ter um RectTransform.", child);
            return null;
        }

        return rect;
    }

    static GameObject EncontrarNaCena(Scene scene, string objectName)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            Transform[] transforms = roots[i].GetComponentsInChildren<Transform>(true);
            for (int j = 0; j < transforms.Length; j++)
            {
                if (transforms[j].name == objectName)
                    return transforms[j].gameObject;
            }
        }

        return null;
    }

}
