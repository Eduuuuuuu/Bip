using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class Interactable : MonoBehaviour
{
    [Header("Interação")]
    public TMP_Text promptText;
    public DialogueData dialogue;

    readonly HashSet<Collider> playersInRange = new HashSet<Collider>();
    InputAction interactAction;

    void Awake()
    {
        SetPromptVisible(false);
    }

    void OnEnable()
    {
        InputActionAsset actions = InputSystem.actions;
        if (actions == null)
        {
            Debug.LogError("Configure as ações globais do Input System para usar Interactable.", this);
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

        interactAction.Enable();
    }

    void Start()
    {
        if (DialogueUI.Instance == null)
            Debug.LogError("Crie a caixa de diálogo da Aula 2 antes de usar este Interactable.", this);
    }

    void Update()
    {
        playersInRange.RemoveWhere(col =>
            col == null || !col.enabled || !col.gameObject.activeInHierarchy);

        DialogueUI dialogueUI = DialogueUI.Instance;
        bool canInteract = playersInRange.Count > 0
            && dialogueUI != null
            && !dialogueUI.Busy;
        SetPromptVisible(canInteract);

        if (!canInteract || interactAction == null || !interactAction.WasPressedThisFrame())
            return;

        if (dialogue == null || dialogue.lines == null || dialogue.lines.Count == 0)
        {
            Debug.LogError("Atribua um DialogueData com pelo menos uma fala ao Interactable.", this);
            return;
        }

        SetPromptVisible(false);
        dialogueUI.Open(dialogue);
    }

    void OnTriggerEnter(Collider other)
    {
        if (IsPlayer(other))
            playersInRange.Add(other);
    }

    void OnTriggerExit(Collider other)
    {
        if (IsPlayer(other))
            playersInRange.Remove(other);
    }

    void OnDisable()
    {
        playersInRange.Clear();
        SetPromptVisible(false);
    }

    bool IsPlayer(Collider other)
    {
        Transform current = other.transform;
        while (current != null)
        {
            if (current.CompareTag("Player"))
                return true;
            current = current.parent;
        }

        return false;
    }

    void SetPromptVisible(bool visible)
    {
        if (promptText != null && promptText.gameObject.activeSelf != visible)
            promptText.gameObject.SetActive(visible);
    }
}
