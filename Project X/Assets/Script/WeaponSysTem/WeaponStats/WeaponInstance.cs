using UnityEngine;

public class WeaponInstance 
{
    public WeaponData baseData;
    public int level;
    public string nameWeapon;
    public int physicDamage;
    public int magicDamage;
    public int trueDamage;
    public int mixDamage;
    public int mainDamage;
    public IDamageType damageType;
    public Sprite spriteWeapon;
    public KeyPool keyBullet;
    public bool isUsedMana;
    public int manaQty;
    public SoundID soundWeapon;
    [Range(0f, 1f)] public float rateMixDamage;
    public WeaponInstance(WeaponData data)
    {
        int levelOfDanger = GameControl.Instance.LevelOfDanger;
        this.level = levelOfDanger;
        float scaleStats = GameControl.Instance.ScaleDamage;
        float finalScale = levelOfDanger * scaleStats;

        this.spriteWeapon = data.weaponSprite;
        this.baseData = data;
        this.nameWeapon = data.weaponName + " " + (this.level >= 1 ? this.level.ToString() : "");
        this.physicDamage = data.physicDamage + Mathf.RoundToInt(data.physicDamage * scaleStats);
        this.magicDamage = data.magicDamage + Mathf.RoundToInt(data.magicDamage * scaleStats);
        this.trueDamage = data.trueDamage + Mathf.RoundToInt(data.trueDamage * scaleStats);
        this.mixDamage = data.mixDamage + Mathf.RoundToInt(data.mixDamage * scaleStats);
        this.rateMixDamage = data.rateMixDamage;
        this.damageType = data.GetOppositeDamageType();
        this.keyBullet = data.keyBullet;
        this.mainDamage = this.GetOppositeMainDamage();
        this.isUsedMana = data.isUsedMana;
        this.manaQty = data.manaQty;
        this.soundWeapon = data.soundWeapon;
    }
    //DropFormBox
    public void RandomDropStats()
    {
        float random = Random.value;
        int newTier = random.GetTier();
        UpgradeWeapon(newTier);
    }

    public void UpgradeWeapon(int tier)
    {
        this.level += tier;
        float scale = this.level * 0.25f;
        this.physicDamage += Mathf.RoundToInt(this.physicDamage * scale);
        this.magicDamage += Mathf.RoundToInt(this.magicDamage * scale);
        this.trueDamage += Mathf.RoundToInt(this.trueDamage * scale);
        this.mixDamage += Mathf.RoundToInt(this.mixDamage * scale);
        this.mainDamage = this.GetOppositeMainDamage();
    }
    #region Save&&Load
    //LoadData
    public WeaponInstance(WeaponData data, WeaponSaveData saveData )
    { 
        this.baseData = data;
        this.spriteWeapon = data.weaponSprite;
        this.mixDamage = saveData.mixDamage;
        this.rateMixDamage = data.rateMixDamage;
        this.damageType = data.GetOppositeDamageType();
        this.keyBullet = data.keyBullet;
        this.isUsedMana = data.isUsedMana;
        this.manaQty = data.manaQty;
        this.soundWeapon = data.soundWeapon;

        this.nameWeapon = saveData.weaponID;
        this.level = saveData.level;
        this.physicDamage = saveData.physicDamage;
        this.magicDamage = saveData.magicDamage;
        this.trueDamage = saveData.trueDamage;
        this.mainDamage = saveData.mainDamage;
    }
    public WeaponSaveData ToSaveData()
    {
        if(this.baseData == null) return null;
        return new WeaponSaveData(this.baseData.weaponName, this);
    }
    #endregion
}
