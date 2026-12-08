using UnityEngine;
[CreateAssetMenu(menuName = "Dialogue/Event/StartLevel")]
public class StartLevel : DialogEventSO
{
    public override void Execute()
    {
        GameControl.Instance.NewGame();
    }
}
