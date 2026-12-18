using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PlayerGameOver : MonoBehaviour
{
    Health health;
    GameObject uiRoot;
    GameObject gameOverPanel;
    Button restartButton;
    Button mainMenuButton;
    bool gameOver;

    public bool IsGameOver => gameOver;

    void Awake()
    {
        EnemyDeath enemyDeath = GetComponent<EnemyDeath>();
        if (enemyDeath != null)
            enemyDeath.enabled = false;

        health = GetComponent<Health>();
        if (health == null)
            health = GetComponentInChildren<Health>(true);
        if (health == null)
            health = GetComponentInParent<Health>();

        if (health == null)
        {
            Debug.LogError("PlayerGameOver precisa encontrar Health no Player.", this);
            enabled = false;
            return;
        }

        CriarInterface();
        gameOverPanel.SetActive(false);
    }

    void OnEnable()
    {
        if (health == null)
            return;

        health.OnDeath.RemoveListener(MostrarGameOver);
        health.OnDeath.AddListener(MostrarGameOver);
    }

    void OnDisable()
    {
        if (health != null)
            health.OnDeath.RemoveListener(MostrarGameOver);
    }

    void MostrarGameOver()
    {
        if (gameOver)
            return;

        gameOver = true;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        PlayerMovement movement = GetComponent<PlayerMovement>();
        if (movement != null)
            movement.enabled = false;

        CharacterController controller = GetComponent<CharacterController>();
        if (controller != null)
            controller.enabled = false;

        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
            renderers[i].enabled = false;

        Collider[] colliders = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
            colliders[i].enabled = false;

        PlayerCameraFollow[] cameraFollows =
            Object.FindObjectsByType<PlayerCameraFollow>(FindObjectsInactive.Include);
        for (int i = 0; i < cameraFollows.Length; i++)
        {
            Transform cameraTarget = cameraFollows[i].target;
            if (cameraTarget == transform ||
                (cameraTarget != null && cameraTarget.IsChildOf(transform)))
                cameraFollows[i].enabled = false;
        }

        gameOverPanel.SetActive(true);
        GarantirEventSystem();
        restartButton.Select();
    }

    void ReiniciarJogo()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid() || !activeScene.isLoaded || activeScene.buildIndex < 0)
        {
            Debug.LogError("A cena atual precisa estar incluída no Build Settings para reiniciar.");
            return;
        }

        Time.timeScale = 1f;
        QuestFlags.HasLightPulse = false;
        QuestFlags.BossDefeated = false;
        QuestFlags.CoreCollected = false;
        SceneManager.LoadScene(activeScene.buildIndex);
    }

    void CriarInterface()
    {
        uiRoot = new GameObject(
            "PlayerGameOverUI",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));

        Canvas canvas = uiRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;

        CanvasScaler scaler = uiRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        RectTransform canvasRect = uiRoot.transform as RectTransform;
        gameOverPanel = CriarPainel(
            canvasRect,
            "GameOverPanel",
            Vector2.zero,
            Vector2.one,
            Vector2.zero,
            Vector2.zero,
            new Color(0.015f, 0.008f, 0.012f, 0.88f));

        CriarTexto(
            gameOverPanel.transform,
            "DeathMessage",
            "VOCÊ MORREU",
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, 95f),
            new Vector2(900f, 120f),
            72f);

        GameObject buttonObject = CriarPainel(
            gameOverPanel.transform,
            "RestartButton",
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, -70f),
            new Vector2(360f, 88f),
            new Color(0.55f, 0.035f, 0.045f, 1f));
        restartButton = buttonObject.AddComponent<Button>();
        restartButton.targetGraphic = buttonObject.GetComponent<Image>();
        restartButton.onClick.AddListener(ReiniciarJogo);

        CriarTexto(
            buttonObject.transform,
            "RestartLabel",
            "REINICIAR",
            Vector2.zero,
            Vector2.one,
            Vector2.zero,
            Vector2.zero,
            34f);

        GameObject menuButtonObject = CriarPainel(
            gameOverPanel.transform,
            "MainMenuButton",
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, -170f),
            new Vector2(360f, 88f),
            new Color(0.28f, 0.025f, 0.035f, 1f));
        mainMenuButton = menuButtonObject.AddComponent<Button>();
        mainMenuButton.targetGraphic = menuButtonObject.GetComponent<Image>();
        mainMenuButton.onClick.AddListener(MainMenuController.LoadMainMenu);

        CriarTexto(
            menuButtonObject.transform,
            "MainMenuLabel",
            "MENU INICIAL",
            Vector2.zero,
            Vector2.one,
            Vector2.zero,
            Vector2.zero,
            30f);
    }

    GameObject CriarPainel(
        Transform parent,
        string objectName,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 position,
        Vector2 size,
        Color color)
    {
        GameObject panel = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        panel.transform.SetParent(parent, false);

        RectTransform rect = panel.transform as RectTransform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image image = panel.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = true;
        return panel;
    }

    void CriarTexto(
        Transform parent,
        string objectName,
        string value,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 position,
        Vector2 size,
        float fontSize)
    {
        GameObject textObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);

        RectTransform rect = textObject.transform as RectTransform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        if (text.font == null)
            Debug.LogError("Importe os recursos essenciais do TextMeshPro para exibir o game over.", this);
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
    }

    void GarantirEventSystem()
    {
        EventSystem eventSystem = Object.FindAnyObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem));
            eventSystem = eventSystemObject.GetComponent<EventSystem>();
        }
        eventSystem.enabled = true;

        StandaloneInputModule legacyModule =
            eventSystem.GetComponent<StandaloneInputModule>();
        if (legacyModule != null)
            legacyModule.enabled = false;

        InputSystemUIInputModule inputModule =
            eventSystem.GetComponent<InputSystemUIInputModule>();
        if (inputModule == null)
            inputModule = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
        inputModule.enabled = true;
    }
}
