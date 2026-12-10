using UnityEngine;
[CreateAssetMenu(menuName = "Dialogue/Event/Open Shop")]
public class OpenShopEventSO : DialogEventSO
{
    [SerializeField] private ItemDetailsShop shopDetail;
    public override void Execute()
    {
        EventManager.Instance.TriggerEvent(NameEvent.Event_ShopSystem_GetItemDetails, this.shopDetail);
        EventManager.Instance.TriggerEvent(NameEvent.Event_OpenShopUI);
    }
}
