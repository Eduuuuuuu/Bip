using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class CoreInteraction : MonoBehaviour
{
    [Header("Interação")]
    public float interactionDistance = 2.5f;

    InputAction interactAction;
    Transform player;
    GameObject uiRoot;
    GameObject promptPanel;
    GameObject victoryPanel;
    Button mainMenuButton;
    bool enabledInteractAction;
    bool gameEnded;
    bool warnedMissingPlayer;

    public bool GameEnded => gameEnded;

    void Awake()
    {
        Collider coreCollider = GetComponent<Collider>();
        if (coreCollider == null)
            Debug.LogError("O núcleo precisa de um Collider.", this);
        else
            coreCollider.isTrigger = true;

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
            player = playerObject.transform;

        CriarInterface();
    }

    void OnEnable()
    {
        InputActionAsset actions = InputSystem.actions;
        if (actions == null)
        {
            Debug.LogError("Configure as ações globais do Input System para coletar o núcleo.", this);
            enabled = false;
            return;
        }

        interactAction = actions.FindAction("Interact", false);
        if (interactAction == null)
        {
            Debug.LogError("A ação Interact não existe nas ações globais do Input System.", this);
            enabled = false;
            return;
        }

        enabledInteractAction = !interactAction.enabled;
        if (enabledInteractAction)
            interactAction.Enable();
    }

    void Update()
    {
        if (QuestFlags.CoreCollected)
            return;

        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
                player = playerObject.transform;
            else if (!warnedMissingPlayer)
            {
                Debug.LogError("Não foi encontrado um objeto com a tag Player para coletar o núcleo.", this);
                warnedMissingPlayer = true;
            }
        }

        bool nearCore = player != null &&
            (player.position - transform.position).sqrMagnitude <= interactionDistance * interactionDistance;
        bool dialogueBusy = DialogueUI.Instance != null && DialogueUI.Instance.Busy;
        bool canInteract = nearCore && !dialogueBusy;
        SetPromptVisible(canInteract);

        if (canInteract && interactAction != null && interactAction.WasPressedThisFrame())
            Coletar();
    }

    void OnDisable()
    {
        if (enabledInteractAction && interactAction != null)
            interactAction.Disable();

        enabledInteractAction = false;
        interactAction = null;
        SetPromptVisible(false);
    }

    void OnDestroy()
    {
        if (!gameEnded && uiRoot != null)
            Destroy(uiRoot);
    }

    void Coletar()
    {
        gameEnded = true;
        QuestFlags.CoreCollected = true;
        SetPromptVisible(false);
        if (victoryPanel != null)
            victoryPanel.SetActive(true);
        GarantirEventSystem();
        if (mainMenuButton != null)
            mainMenuButton.Select();

        if (player != null)
        {
            PlayerMovement movement = player.GetComponent<PlayerMovement>();
            if (movement != null)
                movement.enabled = false;

            PlayerCameraFollow[] cameraFollows =
                player.GetComponentsInChildren<PlayerCameraFollow>(true);
            for (int i = 0; i < cameraFollows.Length; i++)
                cameraFollows[i].enabled = false;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 0f;
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
            renderers[i].enabled = false;

        Collider[] colliders = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
            colliders[i].enabled = false;

    }

    void CriarInterface()
    {
        uiRoot = new GameObject(
            "CoreInteractionUI",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));

        Canvas canvas = uiRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = uiRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        RectTransform canvasRect = uiRoot.transform as RectTransform;
        promptPanel = CriarPainel(
            canvasRect,
            "CoreInteractionPrompt",
            new Vector2(540f, 82f),
            new Vector2(0.5f, 0f),
            new Vector2(0f, 145f),
            new Color(0.02f, 0.02f, 0.035f, 0.88f));
        CriarTexto(promptPanel.transform, "E - COLETAR NÚCLEO", 32f);

        victoryPanel = CriarPainel(
            canvasRect,
            "CoreVictoryPanel",
            new Vector2(760f, 340f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Color(0.02f, 0.02f, 0.035f, 0.94f));
        CriarTexto(victoryPanel.transform, "NÚCLEO COLETADO\nVITÓRIA!", 54f);
        RectTransform victoryTextRect =
            victoryPanel.transform.Find("Text").GetComponent<RectTransform>();
        victoryTextRect.offsetMin = new Vector2(16f, 90f);

        GameObject menuButtonObject = CriarPainel(
            victoryPanel.transform,
            "MainMenuButton",
            new Vector2(360f, 72f),
            new Vector2(0.5f, 0f),
            new Vector2(0f, 28f),
            new Color(0.55f, 0.035f, 0.045f, 1f));
        Image menuButtonImage = menuButtonObject.GetComponent<Image>();
        menuButtonImage.raycastTarget = true;
        mainMenuButton = menuButtonObject.AddComponent<Button>();
        mainMenuButton.targetGraphic = menuButtonImage;
        mainMenuButton.onClick.AddListener(MainMenuController.LoadMainMenu);
        CriarTexto(menuButtonObject.transform, "MENU INICIAL", 30f);

        victoryPanel.SetActive(false);
        promptPanel.SetActive(false);
    }

    GameObject CriarPainel(
        Transform parent,
        string objectName,
        Vector2 size,
        Vector2 anchor,
        Vector2 position,
        Color color)
    {
        GameObject panel = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        panel.transform.SetParent(parent, false);

        RectTransform rect = panel.transform as RectTransform;
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;

        Image image = panel.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return panel;
    }

    void CriarTexto(Transform parent, string value, float fontSize)
    {
        GameObject textObject = new GameObject(
            "Text",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);

        RectTransform rect = textObject.transform as RectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(16f, 8f);
        rect.offsetMax = new Vector2(-16f, -8f);

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        if (text.font == null)
            Debug.LogError("Importe os recursos essenciais do TextMeshPro para exibir a interação do núcleo.", this);
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
    }

    void GarantirEventSystem()
    {
        EventSystem eventSystem = EventSystem.current;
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

    void SetPromptVisible(bool visible)
    {
        if (promptPanel != null && promptPanel.activeSelf != visible)
            promptPanel.SetActive(visible);
    }
}
