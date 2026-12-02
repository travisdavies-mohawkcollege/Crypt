using UnityEngine;
using System;
using System.Collections.Generic;

[Serializable]
public struct GearArmorRating
{
    public int upgradeLevel;
    public Rarity rarity;
    public int baseArmor;
}

[CreateAssetMenu(menuName = "Armor Scaling")]
public class GearScalingConfig : ScriptableObject
{
    [SerializeField] private List<GearArmorRating> gearArmorRatings = new();

    public int GetBaseArmor(int itemUpgradeLevel, Rarity itemRarity)
    {
        foreach(GearArmorRating armor in gearArmorRatings)
        {
            if(armor.upgradeLevel == itemUpgradeLevel && itemRarity == armor.rarity)
            {
                return armor.baseArmor;
            }
        }

        Debug.Log("Armor scaling lookup failed");
        return 0;
    }
}
