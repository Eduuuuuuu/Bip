using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ArcanoControlsHintSetup
{
    const string MenuPath = "Bip_project/Aula 2/Criar Controles do Jogo no Lumen";
    const string ArcanoName = "Arcano Lumen";
    const string CanvasName = "ArcanoControlsHint";
    const string BackgroundName = "Background";
    const string TextName = "ControlsText";
    const string ControlsText =
        "Controles: W, A, S, D\n" +
        "Atirar: Botão esquerdo do mouse\n" +
        "Laser: Botão direito do mouse\n" +
        "Travar câmera: Ctrl esquerdo";
    const float WorldScale = 0.003f;

    [MenuItem(MenuPath)]
    static void CriarControlesDoJogo()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Abra uma cena antes de criar os controles do Arcano Lumen.");
            return;
        }

        GameObject arcano = EncontrarNaCena(scene, ArcanoName);
        if (arcano == null)
        {
            Debug.LogError("Não foi encontrado um objeto chamado Arcano Lumen na cena aberta.");
            return;
        }

        TMP_FontAsset font = ObterFonteTMP();
        if (font == null)
            return;

        Interactable interactable = arcano.GetComponent<Interactable>();
        if (interactable == null)
            interactable = arcano.GetComponentInChildren<Interactable>(true);
        if (interactable == null || interactable.dialogue == null)
        {
            Debug.LogError("Configure o Interactable e o diálogo do Arcano Lumen antes de criar o aviso.", arcano);
            return;
        }

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Criar controles do Arcano Lumen");

        GameObject canvasObject = EncontrarNaCena(scene, CanvasName);
        if (canvasObject == null)
        {
            canvasObject = new GameObject(CanvasName, typeof(RectTransform), typeof(Canvas));
            Undo.RegisterCreatedObjectUndo(canvasObject, "Criar aviso de controles");
        }
        else if (canvasObject.transform.parent != null)
        {
            Undo.SetTransformParent(
                canvasObject.transform,
                null,
                "Separar aviso da escala do Arcano Lumen");
        }

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        if (canvas == null)
            canvas = Undo.AddComponent<Canvas>(canvasObject);
        Undo.RecordObject(canvas, "Configurar canvas dos controles");
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 30;
        canvas.worldCamera = Camera.main;
        canvas.enabled = false;

        RectTransform canvasRect = canvasObject.transform as RectTransform;
        Undo.RecordObject(canvasRect, "Posicionar aviso sobre o Arcano Lumen");
        Vector3 canvasPosition = ObterPosicaoAcima(arcano);
        canvasRect.sizeDelta = new Vector2(130f, 42f);
        canvasRect.localScale = Vector3.one * WorldScale;
        canvasRect.position = canvasPosition;

        WorldSpaceBillboard billboard = canvasObject.GetComponent<WorldSpaceBillboard>();
        if (billboard == null)
            billboard = Undo.AddComponent<WorldSpaceBillboard>(canvasObject);
        Undo.RecordObject(billboard, "Ligar aviso à posição do Arcano Lumen");
        billboard.followTarget = arcano.transform;
        billboard.followOffset = arcano.transform.InverseTransformPoint(canvasPosition);
        billboard.enabled = true;
        EditorUtility.SetDirty(billboard);

        ControlsHintAfterDialogue hint = canvasObject.GetComponent<ControlsHintAfterDialogue>();
        if (hint == null)
            hint = Undo.AddComponent<ControlsHintAfterDialogue>(canvasObject);
        Undo.RecordObject(hint, "Mostrar controles após o diálogo do Arcano Lumen");
        hint.hintCanvas = canvas;
        hint.requiredDialogue = interactable.dialogue;
        EditorUtility.SetDirty(hint);

        Image background = ObterOuCriarImagem(canvasObject.transform);
        Undo.RecordObject(background, "Configurar fundo do aviso de controles");
        background.color = new Color(0.015f, 0.02f, 0.04f, 0.78f);
        background.raycastTarget = false;
        ConfigurarRetangulo(background.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        TextMeshProUGUI text = ObterOuCriarTexto(canvasObject.transform);
        Undo.RecordObject(text, "Configurar texto dos controles");
        text.font = font;
        text.text = ControlsText;
        text.fontSize = 6.5f;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        ConfigurarRetangulo(
            text.rectTransform,
            Vector2.zero,
            Vector2.one,
            new Vector2(1f, 1f),
            new Vector2(-1f, -1f));

        EditorUtility.SetDirty(canvas);
        EditorUtility.SetDirty(canvasRect);
        EditorUtility.SetDirty(background);
        EditorUtility.SetDirty(text);
        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = arcano;
        Debug.Log("Controles do jogo exibidos acima do Arcano Lumen.", arcano);
    }

    static Image ObterOuCriarImagem(Transform parent)
    {
        Transform existing = parent.Find(BackgroundName);
        GameObject imageObject;
        if (existing == null)
        {
            imageObject = new GameObject(
                BackgroundName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            Undo.RegisterCreatedObjectUndo(imageObject, "Criar fundo do aviso");
            Undo.SetTransformParent(imageObject.transform, parent, "Vincular fundo do aviso");
        }
        else
        {
            imageObject = existing.gameObject;
        }

        Image image = imageObject.GetComponent<Image>();
        if (image == null)
            image = Undo.AddComponent<Image>(imageObject);
        return image;
    }

    static TextMeshProUGUI ObterOuCriarTexto(Transform parent)
    {
        Transform existing = parent.Find(TextName);
        GameObject textObject;
        if (existing == null)
        {
            textObject = new GameObject(
                TextName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            Undo.RegisterCreatedObjectUndo(textObject, "Criar texto dos controles");
            Undo.SetTransformParent(textObject.transform, parent, "Vincular texto dos controles");
        }
        else
        {
            textObject = existing.gameObject;
        }

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        if (text == null)
            text = Undo.AddComponent<TextMeshProUGUI>(textObject);
        return text;
    }

    static void ConfigurarRetangulo(
        RectTransform rect,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 offsetMin,
        Vector2 offsetMax)
    {
        Undo.RecordObject(rect, "Configurar layout dos controles");
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    static Vector3 ObterPosicaoAcima(GameObject target)
    {
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
        float highestPoint = target.transform.position.y + 2.2f;
        bool foundRenderer = false;
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null || !renderers[i].enabled)
                continue;

            highestPoint = foundRenderer
                ? Mathf.Max(highestPoint, renderers[i].bounds.max.y)
                : renderers[i].bounds.max.y;
            foundRenderer = true;
        }

        return new Vector3(
            target.transform.position.x,
            highestPoint + 0.7f,
            target.transform.position.z);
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
}
