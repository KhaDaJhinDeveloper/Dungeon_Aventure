using System;

[Serializable]
public class DialogueChoiceData
{
    public string portGuid;
    public string choiceText;
    public string targetNodeGuid;
    public string fallbackNodeGuid;
    public DialogFlagSO requiredFlag;
    public DialogFlagSO setFlag;
    public DialogEventSO choiceEvent;

    public DialogueChoiceData()
    {
        portGuid = Guid.NewGuid().ToString();
        choiceText = "New Choice";
        targetNodeGuid = string.Empty;
        fallbackNodeGuid = string.Empty;
        requiredFlag = null;
        setFlag = null;
        choiceEvent = null;
    }

    public DialogueChoiceData(string portGuid, string text, string targetGuid)
    {
        this.portGuid = portGuid;
        this.choiceText = text;
        this.targetNodeGuid = targetGuid;
        this.fallbackNodeGuid = string.Empty;
        this.requiredFlag = null;
        this.setFlag = null;
        this.choiceEvent = null;
    }
}
