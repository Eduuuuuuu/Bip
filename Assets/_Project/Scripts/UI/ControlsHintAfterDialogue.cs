using UnityEngine;

public class ControlsHintAfterDialogue : MonoBehaviour
{
    [Header("Referências")]
    public Canvas hintCanvas;
    public DialogueData requiredDialogue;

    void Awake()
    {
        if (hintCanvas == null)
            hintCanvas = GetComponent<Canvas>();

        if (hintCanvas == null)
        {
            Debug.LogError("ControlsHintAfterDialogue precisa de um Canvas.", this);
            enabled = false;
            return;
        }

        hintCanvas.enabled = false;
    }

    void OnEnable()
    {
        DialogueUI.DialogueCompleted -= RevealAfterDialogue;
        DialogueUI.DialogueCompleted += RevealAfterDialogue;
    }

    void OnDisable()
    {
        DialogueUI.DialogueCompleted -= RevealAfterDialogue;
    }

    void RevealAfterDialogue(DialogueData completedDialogue)
    {
        if (hintCanvas != null && completedDialogue == requiredDialogue)
            hintCanvas.enabled = true;
    }
}
