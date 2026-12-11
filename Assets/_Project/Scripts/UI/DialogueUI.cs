using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class DialogueUI : MonoBehaviour
{
    public static DialogueUI Instance { get; private set; }
    public static event Action<DialogueData> DialogueCompleted;

    [Header("Referências")]
    public GameObject dialoguePanel;
    public TMP_Text nameText;
    public TMP_Text lineText;
    public PlayerMovement playerMovement;

    InputAction interactAction;
    DialogueData currentDialogue;
    int currentLine;
    int busyFrame = int.MinValue;
    bool showing;
    bool enabledInteractAction;

    public bool Busy =>
        (dialoguePanel != null && dialoguePanel.activeSelf) ||
        Time.frameCount == busyFrame;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("Já existe uma instância de DialogueUI ativa.", this);
            enabled = false;
            return;
        }

        Instance = this;
        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);
    }

    void OnEnable()
    {
        if (Instance != this)
            return;

        InputActionAsset actions = InputSystem.actions;
        if (actions == null)
        {
            Debug.LogError("Configure as ações globais do Input System antes de usar os diálogos.", this);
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
        if (showing && interactAction != null && interactAction.WasPressedThisFrame() && !BusyOnTransitionFrame())
            Avancar();
    }

    void OnDisable()
    {
        if (showing)
            Fechar(false);

        if (enabledInteractAction && interactAction != null)
            interactAction.Disable();

        interactAction = null;
        enabledInteractAction = false;

        if (Instance == this)
            Instance = null;
    }

    public void Open(DialogueData dialogue)
    {
        if (!enabled || !gameObject.activeInHierarchy)
        {
            Debug.LogError("DialogueUI precisa estar ativo para abrir um diálogo.", this);
            return;
        }

        if (dialogue == null || dialogue.lines == null || dialogue.lines.Count == 0)
        {
            Debug.LogError("O diálogo precisa conter pelo menos uma fala.", this);
            return;
        }

        if (dialoguePanel == null || nameText == null || lineText == null || playerMovement == null)
        {
            Debug.LogError("DialogueUI precisa ter painel, textos e PlayerMovement atribuídos.", this);
            return;
        }

        if (showing)
        {
            Debug.LogWarning("Já existe um diálogo aberto.", this);
            return;
        }

        currentDialogue = dialogue;
        currentLine = 0;
        showing = true;
        busyFrame = Time.frameCount;
        playerMovement.enabled = false;
        dialoguePanel.SetActive(true);
        ExibirFalaAtual();
    }

    bool BusyOnTransitionFrame()
    {
        return Time.frameCount == busyFrame;
    }

    void Avancar()
    {
        currentLine++;
        if (currentLine >= currentDialogue.lines.Count)
        {
            Fechar(true);
            return;
        }

        ExibirFalaAtual();
    }

    void ExibirFalaAtual()
    {
        nameText.text = currentDialogue.speakerName;
        lineText.text = currentDialogue.lines[currentLine];
    }

    void Fechar(bool dialogueCompleted)
    {
        DialogueData dialogue = currentDialogue;
        currentDialogue = null;
        showing = false;
        busyFrame = Time.frameCount;

        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);
        if (playerMovement != null)
            playerMovement.enabled = true;

        if (dialogueCompleted && dialogue != null)
        {
            if (dialogue.unlocksLightPulse)
                QuestFlags.HasLightPulse = true;

            DialogueCompleted?.Invoke(dialogue);
        }
    }
}
