using UnityEngine;

[CreateAssetMenu(menuName = "Items/ItemDetailShop")]
public class ItemDetailsShop : ScriptableObject
{
    public string shopID;
    [Range(1, 6)] public int maxSlot;
    public ItemDetailsSO[] itemList;
}
