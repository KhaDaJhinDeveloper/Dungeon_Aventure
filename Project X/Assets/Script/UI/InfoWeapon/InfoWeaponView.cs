using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InfoWeaponView : MonoBehaviour
{
    [SerializeField] private GameObject infoUI;
    [SerializeField] private Image image_Weapon;
    [SerializeField] private TextMeshProUGUI text_NameWeapon;
    [SerializeField] private TextMeshProUGUI text_DamageType;
    [SerializeField] private TextMeshProUGUI text_Damage;
    [SerializeField] private TextMeshProUGUI text_Mana;
    [SerializeField] private TextMeshProUGUI text_Describe;
    public void Show(WeaponItem weapon)
    {
        this.infoUI.SetActive(true);
        LoadDataWeapon(weapon);
    }
    public void Hide()
    {
        this.infoUI.SetActive(false);
    }
    private void LoadDataWeapon(WeaponItem weapon)
    {
        this.image_Weapon.sprite = weapon.weaponData.weaponSprite;
        this.text_NameWeapon.text = weapon.weaponData.weaponName;
        this.text_DamageType.text = "Type : " +weapon.weaponData.weaponType.ToString();
        this.text_Damage.text = "Damage : " + weapon.weaponInstance.mainDamage.ToString();
        this.text_Mana.text = "Mana : " + weapon.weaponData.manaQty.ToString();
        this.text_Describe.text = weapon.weaponData.describeWeapon;
    }
}
