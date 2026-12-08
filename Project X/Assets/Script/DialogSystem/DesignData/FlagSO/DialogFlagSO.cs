using UnityEngine;
[CreateAssetMenu(menuName = "Dialogue/DialogFlag")]
public class DialogFlagSO : ScriptableObject
{
    public string flagName;
    [TextArea] public string description;
}
