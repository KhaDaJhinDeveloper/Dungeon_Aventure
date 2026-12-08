
using UnityEngine;
[System.Serializable]
public class PlayerWeaponSlotData
{
    public WeaponSaveData weaponSlotLeft;
    public WeaponSaveData weaponSlotRight;
    public WeaponSaveData weaponReserve;
}


[System.Serializable]
public class WeaponSaveData
{
    public string weaponID;
    public string weaponName;
    public int mainDamage;
    public int physicDamage;
    public int magicDamage;
    public int trueDamage;
    public int mixDamage;
    public int level;
    public WeaponSaveData() { }
    public WeaponSaveData(string weaponID, WeaponInstance instanceData)
    {
        this.weaponID = weaponID;
        this.weaponName = instanceData.nameWeapon;
        this.level = instanceData.level;
        this.mainDamage = instanceData.mainDamage;
        this.physicDamage = instanceData.physicDamage;
        this.magicDamage = instanceData.magicDamage;
        this.trueDamage = instanceData.trueDamage;
        this.mixDamage = instanceData.mixDamage;
    }
}
