using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class DialogueNodeData
{
    public string nodeGuid;
    public string speakerName;
    public Sprite characterSprite;
    [TextArea(2, 6)] public string dialogueText;
    public Vector2 position;
    public bool isEntryNode;
    public bool endDialogueHere;

    [Header("Flags")]
    public DialogFlagSO requiredFlag;
    public DialogFlagSO setFlag;

    [Header("Events")]
    public DialogEventSO lineEvent;

    [Header("Branching")]
    // If linear node (no choices), this holds the target node Guid connected to Output port
    public string nextNodeGuid;
    // Target node when requiredFlag is NOT met
    public string fallbackNodeGuid;
    // If choice node, holds the list of choices
    public List<DialogueChoiceData> choices = new List<DialogueChoiceData>();

    public DialogueNodeData()
    {
        nodeGuid = Guid.NewGuid().ToString();
        speakerName = "NPC";
        characterSprite = null;
        dialogueText = "Hello!";
        isEntryNode = false;
        endDialogueHere = false;
        requiredFlag = null;
        setFlag = null;
        lineEvent = null;
        nextNodeGuid = string.Empty;
        fallbackNodeGuid = string.Empty;
        choices = new List<DialogueChoiceData>();
    }
}
