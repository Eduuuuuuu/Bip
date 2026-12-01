using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Bip_project/Dialogue", fileName = "NewDialogue")]
public class DialogueData : ScriptableObject
{
    [Header("Diálogo")]
    public string speakerName;

    [TextArea(2, 5)]
    public List<string> lines = new List<string>();

    public bool unlocksLightPulse;
}
