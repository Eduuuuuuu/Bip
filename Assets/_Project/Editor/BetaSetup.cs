using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class BetaSetup
{
    const string MenuItemPath = "Bip_project/Beta/Configurar Créditos";
    const string MenuScenePath = "Assets/Scenes/MainMenu.unity";
    const string DataFolderPath = "Assets/_Project/Data";
    const string CreditsAssetPath = DataFolderPath + "/Credits.asset";
    const string CanvasName = "MainMenuCanvas";
    const string MenuPanelName = "MenuPanel";
    const string CreditsPanelName = "CreditsPanel";
    const string PauseCanvasName = "PauseMenuCanvas";
    const string PausePanelName = "PausePanel";

    [MenuItem(MenuItemPath)]
    static void ConfigurarCreditos()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Saia do Play Mode antes de configurar os créditos.");
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuScenePath) == null)
        {
            Debug.LogError("A cena MainMenu não foi encontrada em " + MenuScenePath + ".");
            return;
        }

        TMP_FontAsset font = ObterFonteTMP();
        if (font == null || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Scene scene = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
        Canvas canvas = EncontrarNaCena<Canvas>(scene, CanvasName);
        if (canvas == null)
        {
            Debug.LogError("MainMenuCanvas não foi encontrado na cena MainMenu.");
            return;
        }

        Transform menuPanel = canvas.transform.Find(MenuPanelName);
        MainMenuController menuController = canvas.GetComponent<MainMenuController>();
        if (menuPanel == null || menuController == null)
        {
            Debug.LogError("MenuPanel ou MainMenuController não foi encontrado na cena MainMenu.", canvas);
            return;
        }

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Configurar créditos do menu");

        CreditsData data = CriarOuAtualizarDados();
        if (data == null)
            return;

        Button creditsButton = CriarOuAtualizarBotao(menuPanel, font);
        GameObject creditsRoot = CriarOuAtualizarPainel(canvas.transform, font, data, menuPanel.gameObject, creditsButton);
        CreditsPanel creditsPanel = creditsRoot.GetComponent<CreditsPanel>();
        if (creditsPanel == null)
            creditsPanel = Undo.AddComponent<CreditsPanel>(creditsRoot);

        Undo.RecordObject(creditsPanel, "Ligar dados e controles dos créditos");
        creditsPanel.data = data;
        creditsPanel.creditsText = creditsRoot.transform.Find("CreditsViewport/CreditsContent/CreditsText")
            .GetComponent<TMP_Text>();
        creditsPanel.scrollRect = creditsRoot.transform.Find("CreditsViewport").GetComponent<ScrollRect>();
        creditsPanel.backButton = creditsRoot.transform.Find("BackButton").GetComponent<Button>();
        creditsPanel.menuPanel = menuPanel.gameObject;
        creditsPanel.menuSelectionButton = creditsButton;
        creditsPanel.scrollSpeed = 34f;
        EditorUtility.SetDirty(creditsPanel);

        Undo.RecordObject(menuController, "Ligar botão Créditos");
        menuController.creditsButton = creditsButton;
        menuController.creditsPanel = creditsPanel;
        EditorUtility.SetDirty(menuController);

        Undo.RecordObject(creditsRoot, "Desativar painel de créditos no início");
        creditsRoot.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);

        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene, MenuScenePath))
        {
            Debug.LogError("Não foi possível salvar o painel de créditos na cena MainMenu.");
            return;
        }

        Debug.Log("Créditos criados e ligados ao botão Créditos do menu.", creditsPanel);
    }

    [MenuItem("Bip_project/Beta/Criar Menu de Pausa")]
    static void CriarMenuDePausa()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Saia do Play Mode antes de criar o menu de pausa.");
            return;
        }

        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Abra uma cena válida antes de criar o menu de pausa.");
            return;
        }

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        PlayerMovement movement = player != null ? player.GetComponent<PlayerMovement>() : null;
        PlayerCombat combat = player != null
            ? player.GetComponentInChildren<PlayerCombat>(true)
            : null;
        if (movement == null || combat == null)
        {
            Debug.LogError(
                "A cena precisa ter um Player com PlayerMovement e PlayerCombat para criar o menu de pausa.");
            return;
        }

        TMP_FontAsset font = ObterFonteTMP();
        if (font == null)
            return;

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Criar menu de pausa");

        Canvas canvas = EncontrarCanvasDePausa(scene);
        if (canvas == null)
        {
            GameObject canvasObject = new GameObject(
                PauseCanvasName,
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            Undo.RegisterCreatedObjectUndo(canvasObject, "Criar Canvas do menu de pausa");
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler newScaler = canvasObject.GetComponent<CanvasScaler>();
            newScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            newScaler.referenceResolution = new Vector2(1920f, 1080f);
        }
        else
        {
            if (canvas.GetComponent<CanvasScaler>() == null)
            {
                CanvasScaler scaler = Undo.AddComponent<CanvasScaler>(canvas.gameObject);
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
            }

            if (canvas.GetComponent<GraphicRaycaster>() == null)
                Undo.AddComponent<GraphicRaycaster>(canvas.gameObject);
        }

        Undo.RecordObject(canvas, "Trazer menu de pausa para frente");
        canvas.sortingOrder = Mathf.Max(canvas.sortingOrder, 300);
        EditorUtility.SetDirty(canvas);

        GarantirEventSystemDaCena(scene);

        GameObject panel = EncontrarOuCriarImagem(
            canvas.transform,
            PausePanelName,
            new Color(0.015f, 0.01f, 0.018f, 0.88f),
            true);
        ConfigurarRetangulo(
            panel.transform as RectTransform,
            Vector2.zero,
            Vector2.one,
            Vector2.zero,
            Vector2.zero);

        TMP_Text title = CriarOuAtualizarTexto(panel.transform, "PauseTitle", font);
        ConfigurarRetangulo(
            title.rectTransform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, 230f),
            new Vector2(700f, 100f));
        ConfigurarTexto(title, "PAUSADO", font, 64f, Color.white);

        Button continueButton = CriarOuAtualizarBotaoPausa(
            panel.transform, "ContinueButton", "CONTINUAR", new Vector2(0f, 75f), font);
        Button mainMenuButton = CriarOuAtualizarBotaoPausa(
            panel.transform, "MainMenuButton", "MENU INICIAL", new Vector2(0f, -25f), font);
        Button quitButton = CriarOuAtualizarBotaoPausa(
            panel.transform, "QuitButton", "SAIR", new Vector2(0f, -125f), font);

        PauseMenu pauseMenu = canvas.GetComponent<PauseMenu>();
        if (pauseMenu == null)
            pauseMenu = Undo.AddComponent<PauseMenu>(canvas.gameObject);
        Undo.RecordObject(pauseMenu, "Ligar controles do menu de pausa");
        pauseMenu.pausePanel = panel;
        pauseMenu.continueButton = continueButton;
        pauseMenu.mainMenuButton = mainMenuButton;
        pauseMenu.quitButton = quitButton;
        pauseMenu.playerMovement = movement;
        pauseMenu.playerAimCombat = combat;
        pauseMenu.enabled = true;
        EditorUtility.SetDirty(pauseMenu);

        Undo.RecordObject(panel, "Desativar painel de pausa no início");
        panel.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);

        Debug.Log("Menu de pausa criado e ligado à cena aberta.", pauseMenu);
    }

    static Canvas EncontrarCanvasDePausa(Scene scene)
    {
        Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include);
        for (int i = 0; i < canvases.Length; i++)
        {
            Canvas canvas = canvases[i];
            if (canvas.gameObject.scene == scene &&
                canvas.isRootCanvas &&
                canvas.renderMode != RenderMode.WorldSpace)
                return canvas;
        }

        return null;
    }

    static Button CriarOuAtualizarBotaoPausa(
        Transform parent,
        string objectName,
        string label,
        Vector2 position,
        TMP_FontAsset font)
    {
        GameObject buttonObject = EncontrarOuCriarImagem(
            parent,
            objectName,
            new Color(0.38f, 0.035f, 0.055f, 1f),
            true);
        ConfigurarRetangulo(
            buttonObject.transform as RectTransform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            position,
            new Vector2(440f, 78f));

        Button button = ObterOuAdicionar<Button>(buttonObject);
        Undo.RecordObject(button, "Estilizar botão " + label);
        button.targetGraphic = buttonObject.GetComponent<Image>();
        button.transition = Selectable.Transition.ColorTint;
        button.colors = ObterCoresDoBotao();
        EditorUtility.SetDirty(button);

        TMP_Text buttonLabel = CriarOuAtualizarTexto(
            buttonObject.transform, objectName + "Label", font);
        ConfigurarRetangulo(
            buttonLabel.rectTransform,
            Vector2.zero,
            Vector2.one,
            Vector2.zero,
            Vector2.zero);
        ConfigurarTexto(buttonLabel, label, font, 30f, Color.white);
        return button;
    }

    static void GarantirEventSystemDaCena(Scene scene)
    {
        EventSystem[] eventSystems =
            Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include);
        EventSystem eventSystem = null;
        for (int i = 0; i < eventSystems.Length; i++)
        {
            if (eventSystems[i].gameObject.scene == scene)
            {
                eventSystem = eventSystems[i];
                break;
            }
        }

        if (eventSystem == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem));
            Undo.RegisterCreatedObjectUndo(eventSystemObject, "Criar EventSystem");
            eventSystem = eventSystemObject.GetComponent<EventSystem>();
        }

        Undo.RecordObject(eventSystem, "Configurar EventSystem");
        eventSystem.enabled = true;
        StandaloneInputModule legacyModule =
            eventSystem.GetComponent<StandaloneInputModule>();
        if (legacyModule != null)
        {
            Undo.RecordObject(legacyModule, "Desativar módulo de entrada antigo");
            legacyModule.enabled = false;
        }

        InputSystemUIInputModule inputModule =
            eventSystem.GetComponent<InputSystemUIInputModule>();
        if (inputModule == null)
            inputModule = Undo.AddComponent<InputSystemUIInputModule>(eventSystem.gameObject);
        inputModule.enabled = true;
        EditorUtility.SetDirty(eventSystem);
    }

    static CreditsData CriarOuAtualizarDados()
    {
        if (!AssetDatabase.IsValidFolder(DataFolderPath))
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project"))
                AssetDatabase.CreateFolder("Assets", "_Project");
            AssetDatabase.CreateFolder("Assets/_Project", "Data");
        }

        UnityEngine.Object existingAsset =
            AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(CreditsAssetPath);
        CreditsData data = existingAsset as CreditsData;
        if (data == null && existingAsset != null)
        {
            Debug.LogError("Já existe um asset incompatível em " + CreditsAssetPath + ".", existingAsset);
            return null;
        }

        bool isNewAsset = data == null;
        if (isNewAsset)
            data = ScriptableObject.CreateInstance<CreditsData>();

        Undo.RecordObject(data, "Definir dados dos créditos");
        data.sections = new List<CreditsData.Section>
        {
            CriarSecao("Direção e game design", "Eduardo Seiji"),
            CriarSecao("Programação", "Eduardo Vilas Boas"),
            CriarSecao("Arte e personagens", "Eduardo Seiji"),
            CriarSecao("Música e sons", "Eduardo Vilas Boas"),
            CriarSecao("Ferramentas", "Unity 6, VS Code, Claude, Gemini e ChatGPT"),
            CriarSecao(
                "Agradecimentos",
                "Valeu ai todo mundo que acreditou que esse jogo iria dar certo")
        };

        if (isNewAsset)
            AssetDatabase.CreateAsset(data, CreditsAssetPath);

        EditorUtility.SetDirty(data);
        return data;
    }

    static CreditsData.Section CriarSecao(string title, string line)
    {
        return new CreditsData.Section
        {
            title = title,
            lines = new List<string> { line }
        };
    }

    static Button CriarOuAtualizarBotao(Transform menuPanel, TMP_FontAsset font)
    {
        GameObject buttonObject = EncontrarOuCriarImagem(
            menuPanel,
            "CreditsButton",
            new Color(0.38f, 0.035f, 0.055f, 1f),
            true);
        RectTransform rect = buttonObject.transform as RectTransform;
        Undo.RecordObject(rect, "Posicionar botão Créditos");
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, -295f);
        rect.sizeDelta = new Vector2(460f, 82f);

        Button button = buttonObject.GetComponent<Button>();
        if (button == null)
            button = Undo.AddComponent<Button>(buttonObject);
        Undo.RecordObject(button, "Estilizar botão Créditos");
        button.targetGraphic = buttonObject.GetComponent<Image>();
        button.transition = Selectable.Transition.ColorTint;
        button.colors = ObterCoresDoBotao();
        EditorUtility.SetDirty(button);

        TMP_Text label = CriarOuAtualizarTexto(buttonObject.transform, "CreditsButtonLabel", font);
        ConfigurarRetangulo(
            label.rectTransform,
            Vector2.zero,
            Vector2.one,
            Vector2.zero,
            Vector2.zero);
        ConfigurarTexto(label, "CRÉDITOS", font, 30f, Color.white);
        return button;
    }

    static GameObject CriarOuAtualizarPainel(
        Transform canvas,
        TMP_FontAsset font,
        CreditsData data,
        GameObject menuPanel,
        Button creditsButton)
    {
        GameObject panel = EncontrarOuCriarImagem(
            canvas,
            CreditsPanelName,
            new Color(0.025f, 0.018f, 0.025f, 0.98f),
            true);
        ConfigurarRetangulo(
            panel.transform as RectTransform,
            Vector2.zero,
            Vector2.one,
            Vector2.zero,
            Vector2.zero);

        TMP_Text title = CriarOuAtualizarTexto(panel.transform, "CreditsTitle", font);
        ConfigurarRetangulo(
            title.rectTransform,
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -105f),
            new Vector2(800f, 80f));
        ConfigurarTexto(title, "CRÉDITOS", font, 54f, Color.white);

        GameObject viewportObject = EncontrarOuCriarObjeto(panel.transform, "CreditsViewport");
        ConfigurarRetangulo(
            viewportObject.transform as RectTransform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, -20f),
            new Vector2(1280f, 600f));
        Image viewportImage = ObterOuAdicionar<Image>(viewportObject);
        viewportImage.color = new Color(0.01f, 0.01f, 0.015f, 0.28f);
        viewportImage.raycastTarget = true;
        ObterOuAdicionar<RectMask2D>(viewportObject);

        GameObject contentObject = EncontrarOuCriarObjeto(viewportObject.transform, "CreditsContent");
        RectTransform contentRect = contentObject.transform as RectTransform;
        ConfigurarRetangulo(
            contentRect,
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            Vector2.zero,
            new Vector2(0f, 0f));
        ConfigurarPivoSuperior(contentRect);

        TMP_Text creditsText = CriarOuAtualizarTexto(contentObject.transform, "CreditsText", font);
        ConfigurarRetangulo(
            creditsText.rectTransform,
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(0f, -24f),
            new Vector2(-64f, 0f));
        ConfigurarPivoSuperior(creditsText.rectTransform);
        ConfigurarTexto(creditsText, string.Empty, font, 34f, Color.white);

        ScrollRect scrollRect = ObterOuAdicionar<ScrollRect>(viewportObject);
        Undo.RecordObject(scrollRect, "Configurar rolagem dos créditos");
        scrollRect.content = contentRect;
        scrollRect.viewport = viewportObject.transform as RectTransform;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.inertia = false;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 24f;
        EditorUtility.SetDirty(scrollRect);

        Button backButton = CriarOuAtualizarBotaoVoltar(panel.transform, font);
        CreditsPanel creditsPanel = ObterOuAdicionar<CreditsPanel>(panel);
        Undo.RecordObject(creditsPanel, "Ligar conteúdo e controles dos créditos");
        creditsPanel.data = data;
        creditsPanel.creditsText = creditsText;
        creditsPanel.scrollRect = scrollRect;
        creditsPanel.backButton = backButton;
        creditsPanel.menuPanel = menuPanel;
        creditsPanel.menuSelectionButton = creditsButton;
        EditorUtility.SetDirty(creditsPanel);

        return panel;
    }

    static Button CriarOuAtualizarBotaoVoltar(Transform parent, TMP_FontAsset font)
    {
        GameObject buttonObject = EncontrarOuCriarImagem(
            parent,
            "BackButton",
            new Color(0.38f, 0.035f, 0.055f, 1f),
            true);
        ConfigurarRetangulo(
            buttonObject.transform as RectTransform,
            new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f),
            new Vector2(0f, 76f),
            new Vector2(360f, 72f));

        Button button = ObterOuAdicionar<Button>(buttonObject);
        Undo.RecordObject(button, "Estilizar botão Voltar");
        button.targetGraphic = buttonObject.GetComponent<Image>();
        button.transition = Selectable.Transition.ColorTint;
        button.colors = ObterCoresDoBotao();
        EditorUtility.SetDirty(button);

        TMP_Text label = CriarOuAtualizarTexto(buttonObject.transform, "BackButtonLabel", font);
        ConfigurarRetangulo(
            label.rectTransform,
            Vector2.zero,
            Vector2.one,
            Vector2.zero,
            Vector2.zero);
        ConfigurarTexto(label, "VOLTAR", font, 28f, Color.white);
        return button;
    }

    static GameObject EncontrarOuCriarImagem(
        Transform parent,
        string objectName,
        Color color,
        bool raycastTarget)
    {
        GameObject gameObject = EncontrarOuCriarObjeto(parent, objectName);
        Image image = ObterOuAdicionar<Image>(gameObject);
        Undo.RecordObject(image, "Configurar imagem " + objectName);
        image.color = color;
        image.raycastTarget = raycastTarget;
        EditorUtility.SetDirty(image);
        return gameObject;
    }

    static GameObject EncontrarOuCriarObjeto(Transform parent, string objectName)
    {
        Transform existing = parent.Find(objectName);
        if (existing != null)
            return existing.gameObject;

        GameObject gameObject = new GameObject(objectName, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(gameObject, "Criar " + objectName);
        Undo.SetTransformParent(gameObject.transform, parent, "Vincular " + objectName);
        return gameObject;
    }

    static TMP_Text CriarOuAtualizarTexto(
        Transform parent,
        string objectName,
        TMP_FontAsset font)
    {
        GameObject textObject = EncontrarOuCriarObjeto(parent, objectName);
        TMP_Text text = textObject.GetComponent<TMP_Text>();
        if (text == null)
            text = Undo.AddComponent<TextMeshProUGUI>(textObject);
        text.font = font;
        text.raycastTarget = false;
        return text;
    }

    static void ConfigurarTexto(
        TMP_Text text,
        string value,
        TMP_FontAsset font,
        float fontSize,
        Color color)
    {
        Undo.RecordObject(text, "Configurar texto " + text.name);
        text.font = font;
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = color;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        EditorUtility.SetDirty(text);
    }

    static void ConfigurarRetangulo(
        RectTransform rect,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 position,
        Vector2 size)
    {
        Undo.RecordObject(rect, "Posicionar " + rect.name);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        EditorUtility.SetDirty(rect);
    }

    static void ConfigurarPivoSuperior(RectTransform rect)
    {
        Undo.RecordObject(rect, "Alinhar conteúdo pelo topo");
        rect.pivot = new Vector2(0.5f, 1f);
        EditorUtility.SetDirty(rect);
    }

    static ColorBlock ObterCoresDoBotao()
    {
        return new ColorBlock
        {
            normalColor = new Color(0.38f, 0.035f, 0.055f, 1f),
            highlightedColor = new Color(0.62f, 0.055f, 0.075f, 1f),
            pressedColor = new Color(0.24f, 0.02f, 0.035f, 1f),
            selectedColor = new Color(0.5f, 0.045f, 0.065f, 1f),
            disabledColor = new Color(0.2f, 0.2f, 0.2f, 0.5f),
            colorMultiplier = 1f,
            fadeDuration = 0.12f
        };
    }

    static T ObterOuAdicionar<T>(GameObject target) where T : Component
    {
        T component = target.GetComponent<T>();
        return component != null ? component : Undo.AddComponent<T>(target);
    }

    static T EncontrarNaCena<T>(Scene scene, string objectName) where T : Component
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].name != objectName)
                continue;

            return roots[i].GetComponent<T>();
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
