using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[CreateAssetMenu(menuName = "Dialogue/Event/Open Shop")]
public class OpenShopEventSO : DialogEventSO
{
    public override void Execute()
    {
        Debug.Log("Event");
    }
}
