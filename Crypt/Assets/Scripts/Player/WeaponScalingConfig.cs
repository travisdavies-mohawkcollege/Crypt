using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct RawWeaponDamage
{
    public int upgradeLevel;
    public Rarity rarity;
    public int baseDamage;
}

[CreateAssetMenu(menuName = "Weapon Scaling")]
public class WeaponScalingConfig : ScriptableObject
{
    [SerializeField] private List<RawWeaponDamage> rawWeaponDamages = new();
    public int GetBaseDamage(int itemUpgradeLevel, Rarity itemRarity)
    {
        foreach(RawWeaponDamage damage in rawWeaponDamages)
        {
            if(damage.upgradeLevel == itemUpgradeLevel && itemRarity == damage.rarity)
            {
                return damage.baseDamage;
            }
        }

        Debug.Log("Weapon scaling lookup failed");
        return 0;
    }
}
