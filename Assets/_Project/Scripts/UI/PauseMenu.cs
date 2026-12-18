using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PauseMenu : MonoBehaviour
{
    [Header("Interface")]
    public GameObject pausePanel;
    public Button continueButton;
    public Button mainMenuButton;
    public Button quitButton;

    [Header("Jogador")]
    public PlayerMovement playerMovement;
    public PlayerCombat playerAimCombat;

    InputAction pauseAction;
    bool isPaused;
    bool enabledPauseAction;
    bool movementWasEnabled;
    bool combatWasEnabled;

    void Awake()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (playerMovement == null && player != null)
            playerMovement = player.GetComponent<PlayerMovement>();
        if (playerAimCombat == null && player != null)
            playerAimCombat = player.GetComponentInChildren<PlayerCombat>(true);

        if (pausePanel == null || continueButton == null ||
            mainMenuButton == null || quitButton == null ||
            playerMovement == null || playerAimCombat == null)
        {
            Debug.LogError(
                "PauseMenu precisa do painel, dos três botões, PlayerMovement e PlayerCombat.",
                this);
            enabled = false;
            return;
        }

        continueButton.onClick.AddListener(Continuar);
        mainMenuButton.onClick.AddListener(IrParaMenuInicial);
        quitButton.onClick.AddListener(Sair);
        pausePanel.SetActive(false);
        ConfigurarAcaoDePausa();
    }

    void Update()
    {
        if (pauseAction == null || !pauseAction.WasPressedThisFrame())
            return;

        if (isPaused)
            Continuar();
        else if (PodePausar())
            Pausar();
    }

    void OnDisable()
    {
        if (isPaused)
            Continuar();

        if (enabledPauseAction && pauseAction != null)
            pauseAction.Disable();
        enabledPauseAction = false;
    }

    void OnEnable()
    {
        if (pauseAction != null && !pauseAction.enabled)
        {
            pauseAction.Enable();
            enabledPauseAction = true;
        }
    }

    void OnDestroy()
    {
        if (continueButton != null)
            continueButton.onClick.RemoveListener(Continuar);
        if (mainMenuButton != null)
            mainMenuButton.onClick.RemoveListener(IrParaMenuInicial);
        if (quitButton != null)
            quitButton.onClick.RemoveListener(Sair);
    }

    void ConfigurarAcaoDePausa()
    {
        InputActionAsset actions = InputSystem.actions;
        if (actions == null)
        {
            Debug.LogError("Configure as ações globais do Input System para usar a pausa.", this);
            enabled = false;
            return;
        }

        pauseAction = actions.FindAction("Cancel", false);
        if (pauseAction == null)
        {
            Debug.LogError("A ação Cancel precisa existir nas ações globais do Input System.", this);
            enabled = false;
            return;
        }

        enabledPauseAction = !pauseAction.enabled;
        if (enabledPauseAction)
            pauseAction.Enable();
    }

    bool PodePausar()
    {
        if (Time.timeScale <= 0f || !playerMovement.enabled)
            return false;

        DialogueUI dialogue = DialogueUI.Instance;
        if (dialogue != null && dialogue.Busy)
            return false;

        PlayerGameOver gameOver = Object.FindAnyObjectByType<PlayerGameOver>();
        if (gameOver != null && gameOver.IsGameOver)
            return false;

        CoreInteraction[] cores =
            Object.FindObjectsByType<CoreInteraction>(FindObjectsInactive.Include);
        for (int i = 0; i < cores.Length; i++)
        {
            if (cores[i] != null && cores[i].GameEnded)
                return false;
        }

        return true;
    }

    void Pausar()
    {
        movementWasEnabled = playerMovement.enabled;
        combatWasEnabled = playerAimCombat.enabled;
        playerMovement.enabled = false;
        playerAimCombat.enabled = false;

        isPaused = true;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        pausePanel.SetActive(true);

        EventSystem eventSystem = EventSystem.current;
        if (eventSystem != null)
            eventSystem.SetSelectedGameObject(continueButton.gameObject);
    }

    public void Continuar()
    {
        if (!isPaused)
            return;

        isPaused = false;
        if (pausePanel != null)
            pausePanel.SetActive(false);
        Time.timeScale = 1f;
        if (playerMovement != null)
            playerMovement.enabled = movementWasEnabled;
        if (playerAimCombat != null)
            playerAimCombat.enabled = combatWasEnabled;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        EventSystem eventSystem = EventSystem.current;
        if (eventSystem != null)
            eventSystem.SetSelectedGameObject(null);
    }

    void IrParaMenuInicial()
    {
        Continuar();
        MainMenuController.LoadMainMenu();
    }

    void Sair()
    {
        Continuar();
        MainMenuController.QuitGame();
    }
}
