
using System.Collections.Generic;
using UnityEngine;

public class DialogStateSaveLoad : Singleton<DialogStateSaveLoad>,IDataManager
{
    #region FILE_NAME_DATA
    public const string FILE_DIALOG_STATE = "DialogSate.json";
    #endregion
    private DialogSaveData dialogSaveData = new DialogSaveData();
    public void SaveData()
    {
        DialogStateManager stateData = FindFirstObjectByType<DialogStateManager>();
        if (stateData == null) return;

        List<DialogFlags> flagsList = new List<DialogFlags>();
        List<DialogProgress> progressList = new List<DialogProgress>();
        foreach (var cp in stateData.dialogFlags)
        {
            flagsList.Add(new DialogFlags(cp.Key, cp.Value));
        }
        foreach (var cx in stateData.dialogProgress)
        {
            progressList.Add(new DialogProgress(cx.Key, cx.Value));
        }
        this.dialogSaveData.completedDialogs = new List<string>(stateData.completedDialogs);
        this.dialogSaveData.dialogFlags = flagsList;
        this.dialogSaveData.dialogProgress = progressList;
        JsonFileUtility.SaveToJson(this.dialogSaveData, FILE_DIALOG_STATE);
    }
    public void LoadData()
    {
        DialogStateManager stateData = FindFirstObjectByType<DialogStateManager>();
        if (stateData == null) return;
        DialogSaveData saveData = JsonFileUtility.LoadFromJson<DialogSaveData>(FILE_DIALOG_STATE);
        if (saveData == null) return;
        if (saveData.completedDialogs != null)
            stateData.completedDialogs = new HashSet<string>(saveData.completedDialogs);
        else
            stateData.completedDialogs = new HashSet<string>();
        stateData.dialogFlags = new Dictionary<string, bool>();
        stateData.dialogProgress = new Dictionary<string, int>();
        if (saveData.dialogFlags != null)
        {
            foreach (DialogFlags flag in saveData.dialogFlags)
            {
                if (!string.IsNullOrEmpty(flag.key))
                {
                    stateData.dialogFlags[flag.key] = flag.value;
                }
            }
        }
        if (saveData.dialogProgress != null)
        {
            foreach (DialogProgress progress in saveData.dialogProgress)
            {
                if (!string.IsNullOrEmpty(progress.dialogID))
                {
                    stateData.dialogProgress[progress.dialogID] = progress.currentDialogIndex;
                }
            }
        }
        else DebugLogger.LogWarning("Data Null, Check Class DialogSaveData or method Load of save");
    }
    public void DeleteData()
    {
        JsonFileUtility.DeleteJsonFile(FILE_DIALOG_STATE);
        this.dialogSaveData = new DialogSaveData();
    }
    public bool HasData()
    {
        return JsonFileUtility.JsonFileExists(FILE_DIALOG_STATE);
    }
}
