using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [Header("Botões")]
    public Button startButton;
    public Button optionsButton;
    public Button exitButton;
    public Button creditsButton;
    public CreditsPanel creditsPanel;

    [Header("Cena do jogo")]
    public string gameSceneName = "SampleScene";

    void Awake()
    {
        if (startButton == null || optionsButton == null || exitButton == null)
        {
            Debug.LogError("MainMenuController precisa dos três botões do menu.", this);
            enabled = false;
            return;
        }

        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        startButton.onClick.AddListener(IniciarJogo);
        exitButton.onClick.AddListener(Sair);
        if (creditsButton != null)
            creditsButton.onClick.AddListener(AbrirCreditos);
    }

    void Start()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem != null && startButton != null)
            eventSystem.SetSelectedGameObject(startButton.gameObject);
    }

    void OnDestroy()
    {
        if (startButton != null)
            startButton.onClick.RemoveListener(IniciarJogo);
        if (exitButton != null)
            exitButton.onClick.RemoveListener(Sair);
        if (creditsButton != null)
            creditsButton.onClick.RemoveListener(AbrirCreditos);
    }

    void IniciarJogo()
    {
        if (!Application.CanStreamedLevelBeLoaded(gameSceneName))
        {
            Debug.LogError(
                $"A cena '{gameSceneName}' não está incluída nas cenas do Build Settings.",
                this);
            return;
        }

        ResetQuestProgress();
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameSceneName, LoadSceneMode.Single);
    }

    void Sair()
    {
        QuitGame();
    }

    public static void LoadMainMenu()
    {
        const string mainMenuSceneName = "MainMenu";
        if (!Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            Debug.LogError(
                $"A cena '{mainMenuSceneName}' não está incluída nas cenas do Build Settings.");
            return;
        }

        ResetQuestProgress();
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(mainMenuSceneName, LoadSceneMode.Single);
    }

    static void ResetQuestProgress()
    {
        QuestFlags.HasLightPulse = false;
        QuestFlags.BossDefeated = false;
        QuestFlags.CoreCollected = false;
    }

    public static void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void AbrirCreditos()
    {
        if (creditsPanel == null)
        {
            Debug.LogError("O botão Créditos não está ligado ao CreditsPanel.", this);
            return;
        }

        creditsPanel.Mostrar();
    }
}
