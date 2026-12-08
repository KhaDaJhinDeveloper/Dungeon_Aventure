using UnityEngine;

[System.Serializable]
public class DialogLine 
{
    [TextArea] public string dialogText;

    [Header("Branching")]
    public bool hasChoice = false;
    public DialogChoice[] choices;
    public int nextDialogIndex = -1;

    [Header("Conditions")]
    public DialogFlagSO flag_Required;
    public DialogFlagSO flag_Set;


    [Header("Event")]
    public DialogEventSO lineEvent;
    public bool hasEvent ;
    public DialogEvent[] dialogEvents;
    public bool executeEventOnStart ;
}
