using System.Collections.Generic;
public class DialogStateManager : Singleton<DialogStateManager>
{
    public HashSet<string> completedDialogs = new HashSet<string>();
    public Dictionary<string, bool> dialogFlags = new Dictionary<string, bool>();
    public Dictionary<string, int> dialogProgress = new Dictionary<string, int>();
    public void MarkDialogCompleted(string dialogID)
    {
        if(!string.IsNullOrEmpty(dialogID))
        {
            this.completedDialogs.Add(dialogID);
        }    
    }
    public bool IsDialogCompleted(string dialogID) =>this.completedDialogs.Contains(dialogID);
    public void UpdateProgress(string dialogId, int value)
    {
        this.dialogProgress[dialogId] = value;
    }    
    public void SetFlag(string flagName, bool value = true)
    {
        if(!string.IsNullOrEmpty(flagName))
        {
            this.dialogFlags[flagName] = value;
        }    
    }    
    public void SetFlag(DialogFlagSO flag, bool value = true)
    {
        if (flag != null)
        {
            string key = !string.IsNullOrEmpty(flag.flagName) ? flag.flagName : flag.name;
            SetFlag(key, value);
        }
    }
    public bool HasFlag(string flagName) => this.dialogFlags.ContainsKey(flagName) && this.dialogFlags[flagName];
    public bool HasFlag(DialogFlagSO flag)
    {
        if (flag == null) return true;
        string key = !string.IsNullOrEmpty(flag.flagName) ? flag.flagName : flag.name;
        return HasFlag(key);
    }
    public int GetCurrentLine(string dialogID)
    {
        if(this.dialogProgress.ContainsKey(dialogID))
        {
            return this.dialogProgress[dialogID];
        }
        return 0;
    }
    
}
