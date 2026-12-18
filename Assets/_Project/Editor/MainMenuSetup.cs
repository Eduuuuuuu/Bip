using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class MainMenuSetup
{
    const string MenuItemPath = "Bip_project/Menu/Criar Cena de Menu";
    const string MenuScenePath = "Assets/Scenes/MainMenu.unity";
    const string GameScenePath = "Assets/Scenes/SampleScene.unity";
    const string CanvasName = "MainMenuCanvas";

    [MenuItem(MenuItemPath)]
    static void CriarCenaDeMenu()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Saia do Play Mode antes de configurar a cena de menu.");
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(GameScenePath) == null)
        {
            Debug.LogError("A cena do jogo não foi encontrada em " + GameScenePath + ".");
            return;
        }

        TMP_FontAsset font = ObterFonteTMP();
        if (font == null)
            return;

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuScenePath) != null)
        {
            Scene existingScene = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
            GarantirCamera(existingScene);
            EditorSceneManager.MarkSceneDirty(existingScene);
            if (!EditorSceneManager.SaveScene(existingScene, MenuScenePath))
            {
                Debug.LogError("Não foi possível salvar a câmera na cena de menu.");
                return;
            }

            ConfigurarBuildSettings();
            Debug.Log("Câmera configurada na cena de menu existente.");
            return;
        }

        Scene scene = EditorSceneManager.NewScene(
            NewSceneSetup.EmptyScene,
            NewSceneMode.Single);
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Criar cena de menu");

        EventSystem eventSystem = CriarObjeto<EventSystem>("EventSystem");
        Undo.AddComponent<InputSystemUIInputModule>(eventSystem.gameObject);
        GarantirCamera(scene);

        Canvas canvas = CriarObjeto<Canvas>(CanvasName);
        GameObject canvasObject = canvas.gameObject;
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 0;

        CanvasScaler scaler = Undo.AddComponent<CanvasScaler>(canvasObject);
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        Undo.AddComponent<GraphicRaycaster>(canvasObject);

        RectTransform canvasRect = canvasObject.transform as RectTransform;
        CriarImagem(
            canvasRect,
            "Background",
            Vector2.zero,
            Vector2.one,
            Vector2.zero,
            Vector2.zero,
            new Color(0.025f, 0.018f, 0.025f, 1f),
            false);

        GameObject panel = CriarImagem(
            canvasRect,
            "MenuPanel",
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(700f, 760f),
            new Color(0.055f, 0.035f, 0.045f, 0.96f),
            false);

        CriarTexto(
            panel.transform,
            "Title",
            "BIP",
            font,
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -135f),
            new Vector2(600f, 110f),
            92f,
            new Color(0.9f, 0.08f, 0.12f, 1f));

        CriarTexto(
            panel.transform,
            "Subtitle",
            "O IMPERADOR RUBRO",
            font,
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -225f),
            new Vector2(600f, 50f),
            28f,
            Color.white);

        Button startButton = CriarBotao(
            panel.transform,
            "StartButton",
            "INICIAR",
            font,
            new Vector2(0f, 35f));
        Button optionsButton = CriarBotao(
            panel.transform,
            "OptionsButton",
            "OPÇÕES",
            font,
            new Vector2(0f, -75f));
        Button exitButton = CriarBotao(
            panel.transform,
            "ExitButton",
            "SAIR",
            font,
            new Vector2(0f, -185f));

        MainMenuController controller = Undo.AddComponent<MainMenuController>(canvasObject);
        controller.startButton = startButton;
        controller.optionsButton = optionsButton;
        controller.exitButton = exitButton;
        controller.gameSceneName = "SampleScene";
        EditorUtility.SetDirty(controller);

        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        if (!EditorSceneManager.SaveScene(scene, MenuScenePath))
        {
            Debug.LogError("Não foi possível salvar a cena de menu em " + MenuScenePath + ".");
            return;
        }

        ConfigurarBuildSettings();
        Debug.Log("Cena de menu criada e definida como a primeira cena do Build Settings.", canvasObject);
    }

    static void GarantirCamera(Scene scene)
    {
        Camera camera = null;
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length && camera == null; i++)
        {
            Camera[] cameras = roots[i].GetComponentsInChildren<Camera>(true);
            for (int j = 0; j < cameras.Length; j++)
            {
                if (cameras[j].CompareTag("MainCamera"))
                {
                    camera = cameras[j];
                    break;
                }

                if (camera == null)
                    camera = cameras[j];
            }
        }

        if (camera == null)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            Undo.RegisterCreatedObjectUndo(cameraObject, "Criar câmera do menu");
            SceneManager.MoveGameObjectToScene(cameraObject, scene);
            camera = Undo.AddComponent<Camera>(cameraObject);
            Undo.AddComponent<AudioListener>(cameraObject);
        }

        Undo.RecordObject(camera, "Configurar câmera do menu");
        Undo.RecordObject(camera.transform, "Posicionar câmera do menu");
        camera.gameObject.tag = "MainCamera";
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.025f, 0.018f, 0.025f, 1f);
        camera.orthographic = true;
        camera.orthographicSize = 5f;
        camera.depth = -1f;
        camera.transform.position = new Vector3(0f, 0f, -10f);
        camera.transform.rotation = Quaternion.identity;
        EditorUtility.SetDirty(camera);
        EditorUtility.SetDirty(camera.transform);
    }

    static T CriarObjeto<T>(string objectName) where T : Component
    {
        GameObject gameObject = new GameObject(objectName, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(gameObject, "Criar " + objectName);
        return Undo.AddComponent<T>(gameObject);
    }

    static GameObject CriarImagem(
        Transform parent,
        string objectName,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 position,
        Vector2 size,
        Color color,
        bool raycastTarget)
    {
        GameObject gameObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        Undo.RegisterCreatedObjectUndo(gameObject, "Criar " + objectName);
        Undo.SetTransformParent(gameObject.transform, parent, "Vincular " + objectName);

        RectTransform rect = gameObject.transform as RectTransform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image image = gameObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = raycastTarget;
        return gameObject;
    }

    static Button CriarBotao(
        Transform parent,
        string objectName,
        string label,
        TMP_FontAsset font,
        Vector2 position)
    {
        GameObject buttonObject = CriarImagem(
            parent,
            objectName,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            position,
            new Vector2(460f, 82f),
            new Color(0.38f, 0.035f, 0.055f, 1f),
            true);

        Button button = Undo.AddComponent<Button>(buttonObject);
        button.targetGraphic = buttonObject.GetComponent<Image>();
        button.transition = Selectable.Transition.ColorTint;
        button.colors = new ColorBlock
        {
            normalColor = new Color(0.38f, 0.035f, 0.055f, 1f),
            highlightedColor = new Color(0.62f, 0.055f, 0.075f, 1f),
            pressedColor = new Color(0.24f, 0.02f, 0.035f, 1f),
            selectedColor = new Color(0.5f, 0.045f, 0.065f, 1f),
            disabledColor = new Color(0.2f, 0.2f, 0.2f, 0.5f),
            colorMultiplier = 1f,
            fadeDuration = 0.12f
        };

        CriarTexto(
            buttonObject.transform,
            objectName + "Label",
            label,
            font,
            Vector2.zero,
            Vector2.one,
            Vector2.zero,
            Vector2.zero,
            30f,
            Color.white);

        return button;
    }

    static TMP_Text CriarTexto(
        Transform parent,
        string objectName,
        string value,
        TMP_FontAsset font,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 position,
        Vector2 size,
        float fontSize,
        Color color)
    {
        GameObject textObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        Undo.RegisterCreatedObjectUndo(textObject, "Criar " + objectName);
        Undo.SetTransformParent(textObject.transform, parent, "Vincular " + objectName);

        RectTransform rect = textObject.transform as RectTransform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.font = font;
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = color;
        text.raycastTarget = false;
        EditorUtility.SetDirty(text);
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

    static void ConfigurarBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes =
            new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);

        int menuIndex = scenes.FindIndex(scene => scene.path == MenuScenePath);
        if (menuIndex >= 0)
            scenes.RemoveAt(menuIndex);
        scenes.Insert(0, new EditorBuildSettingsScene(MenuScenePath, true));

        int gameIndex = scenes.FindIndex(scene => scene.path == GameScenePath);
        if (gameIndex < 0)
            scenes.Insert(1, new EditorBuildSettingsScene(GameScenePath, true));
        else
            scenes[gameIndex] = new EditorBuildSettingsScene(GameScenePath, true);

        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
