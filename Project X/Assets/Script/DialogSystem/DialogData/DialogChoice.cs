[System.Serializable]
public class DialogChoice 
{
    public string choiceText;
    public DialogFlagSO flag_Required;
    public DialogFlagSO flag_Set;
    public DialogEventSO choiceEvent;
    public int nextDialogIndex;
}
