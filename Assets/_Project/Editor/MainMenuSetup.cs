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
    const string ApplyBackgroundMenuItemPath = "Bip_project/Menu/Aplicar imagem de menu";
    const string MenuScenePath = "Assets/Scenes/MainMenu.unity";
    const string GameScenePath = "Assets/Scenes/SampleScene.unity";
    const string MenuBackgroundAssetPath = "Assets/_Project/Art/UI/Bip_imagem_menu.jpeg";
    const string CanvasName = "MainMenuCanvas";
    const float MenuButtonWidth = 320f;
    const float MenuButtonHeight = 44f;
    const float StartButtonY = -206f;
    const float OptionsButtonY = -254f;
    const float CreditsButtonY = -300f;
    const float ExitButtonY = -350f;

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

    [MenuItem(ApplyBackgroundMenuItemPath)]
    static void AplicarImagemDeMenu()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Saia do Play Mode antes de alterar o visual do menu.");
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuScenePath) == null)
        {
            Debug.LogError("A cena MainMenu não foi encontrada em " + MenuScenePath + ".");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        AssetDatabase.Refresh();
        TextureImporter importer =
            AssetImporter.GetAtPath(MenuBackgroundAssetPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError("A imagem do menu não foi encontrada em " + MenuBackgroundAssetPath + ".");
            return;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();

        Sprite backgroundSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MenuBackgroundAssetPath);
        if (backgroundSprite == null)
        {
            Debug.LogError("Não foi possível importar a imagem do menu como Sprite.");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
        Canvas canvas = EncontrarNaCena<Canvas>(scene, CanvasName);
        Transform backgroundTransform = canvas != null
            ? canvas.transform.Find("Background")
            : null;
        Transform menuPanel = canvas != null
            ? canvas.transform.Find("MenuPanel")
            : null;
        MainMenuController controller = canvas != null
            ? canvas.GetComponent<MainMenuController>()
            : null;

        if (backgroundTransform == null || menuPanel == null || controller == null)
        {
            Debug.LogError(
                "MainMenuCanvas, Background, MenuPanel ou MainMenuController não foi encontrado.",
                canvas);
            return;
        }

        if (controller.startButton == null || controller.optionsButton == null ||
            controller.creditsButton == null || controller.exitButton == null)
        {
            Debug.LogError("Os quatro botões do menu precisam estar ligados ao MainMenuController.", canvas);
            return;
        }

        Image backgroundImage = backgroundTransform.GetComponent<Image>();
        Image panelImage = menuPanel.GetComponent<Image>();
        if (backgroundImage == null || panelImage == null)
        {
            Debug.LogError("Background e MenuPanel precisam ter um componente Image.", canvas);
            return;
        }

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Aplicar imagem de fundo ao menu");

        Undo.RecordObject(backgroundImage, "Definir imagem de fundo do menu");
        backgroundImage.sprite = backgroundSprite;
        backgroundImage.color = Color.white;
        backgroundImage.type = Image.Type.Simple;
        backgroundImage.preserveAspect = false;
        backgroundImage.raycastTarget = false;
        EditorUtility.SetDirty(backgroundImage);

        Undo.RecordObject(backgroundTransform, "Enviar fundo para trás do menu");
        backgroundTransform.SetAsFirstSibling();

        Undo.RecordObject(panelImage, "Ocultar fundo antigo do menu");
        panelImage.enabled = false;
        EditorUtility.SetDirty(panelImage);

        RectTransform menuRect = menuPanel as RectTransform;
        Undo.RecordObject(menuRect, "Ajustar escala dos alvos do menu");
        menuRect.localScale = Vector3.one;

        TMP_Text[] menuTexts = menuPanel.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < menuTexts.Length; i++)
        {
            Undo.RecordObject(menuTexts[i], "Ocultar texto duplicado do menu");
            menuTexts[i].enabled = false;
            EditorUtility.SetDirty(menuTexts[i]);
        }

        ConfigurarBotaoSobreImagem(controller.startButton, StartButtonY);
        ConfigurarBotaoSobreImagem(controller.optionsButton, OptionsButtonY);
        ConfigurarBotaoSobreImagem(controller.creditsButton, CreditsButtonY);
        ConfigurarBotaoSobreImagem(controller.exitButton, ExitButtonY);

        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);

        if (!EditorSceneManager.SaveScene(scene, MenuScenePath))
        {
            Debug.LogError("Não foi possível salvar a imagem na cena MainMenu.");
            return;
        }

        Debug.Log("Imagem aplicada ao menu; os botões continuam interativos.", canvas);
    }

    static void ConfigurarBotaoSobreImagem(Button button, float anchoredY)
    {
        Undo.RecordObject(button, "Tornar botão invisível sobre a imagem");
        button.transition = Selectable.Transition.None;

        RectTransform rect = button.transform as RectTransform;
        Undo.RecordObject(rect, "Posicionar área clicável do menu");
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, anchoredY);
        rect.sizeDelta = new Vector2(MenuButtonWidth, MenuButtonHeight);
        EditorUtility.SetDirty(rect);

        Image buttonImage = button.targetGraphic as Image;
        if (buttonImage != null)
        {
            Undo.RecordObject(buttonImage, "Ocultar imagem do botão antigo");
            buttonImage.color = new Color(1f, 1f, 1f, 0f);
            buttonImage.raycastTarget = true;
            EditorUtility.SetDirty(buttonImage);
        }

        ConfigurarEfeitoHover(button);

        TMP_Text[] labels = button.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < labels.Length; i++)
        {
            Undo.RecordObject(labels[i], "Ocultar rótulo duplicado do botão");
            labels[i].enabled = false;
            EditorUtility.SetDirty(labels[i]);
        }

        EditorUtility.SetDirty(button);
    }

    static void ConfigurarEfeitoHover(Button button)
    {
        Transform existingGlow = button.transform.Find("HoverGlow");
        GameObject glowObject;
        if (existingGlow == null)
        {
            glowObject = new GameObject(
                "HoverGlow",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            Undo.RegisterCreatedObjectUndo(glowObject, "Criar brilho do botão");
            Undo.SetTransformParent(glowObject.transform, button.transform, "Vincular brilho do botão");
        }
        else
        {
            glowObject = existingGlow.gameObject;
        }

        Image glowImage = glowObject.GetComponent<Image>();
        if (glowImage == null)
            glowImage = Undo.AddComponent<Image>(glowObject);

        Undo.RecordObject(glowImage, "Configurar brilho do botão");
        glowImage.raycastTarget = false;
        glowImage.enabled = false;
        EditorUtility.SetDirty(glowImage);

        RectTransform glowRect = glowObject.transform as RectTransform;
        Undo.RecordObject(glowRect, "Posicionar brilho do botão");
        glowRect.anchorMin = new Vector2(0.5f, 0.5f);
        glowRect.anchorMax = new Vector2(0.5f, 0.5f);
        glowRect.pivot = new Vector2(0.5f, 0.5f);
        glowRect.anchoredPosition = Vector2.zero;
        glowRect.sizeDelta = new Vector2(360f, 52f);
        glowObject.transform.SetAsFirstSibling();
        EditorUtility.SetDirty(glowRect);

        MenuButtonHover hover = button.GetComponent<MenuButtonHover>();
        if (hover == null)
            hover = Undo.AddComponent<MenuButtonHover>(button.gameObject);

        Undo.RecordObject(hover, "Ligar efeito de hover");
        hover.glowImage = glowImage;
        EditorUtility.SetDirty(hover);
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

    static T EncontrarNaCena<T>(Scene scene, string objectName) where T : Component
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].name == objectName)
                return roots[i].GetComponent<T>();
        }

        return null;
    }
}
