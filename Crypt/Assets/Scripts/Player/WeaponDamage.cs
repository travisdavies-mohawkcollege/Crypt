using System;
using UnityEngine;

[Serializable]
public struct AttackCoefficient
{
    public PlayerAttacks attack;

    [Min(0f)]
    public float multiplier;
}

public class WeaponDamage : MonoBehaviour
{
    [SerializeField] private WeaponScalingConfig stats;
    [SerializeField] private AttackCoefficient[] coefficients;
    [SerializeField] private ItemCatalog catalog;
    [SerializeField] private PlayerCombatStats playerStats;

    public float GetDamage(EquippedItem weapon, PlayerAttacks attack)
    {
        if(weapon == null)
        {
            Debug.LogWarning("Cannot calculate damage without a weapon.");
            return 0f;
        }

        if(PlayerManager.Instance == null)
        {
            Debug.LogWarning("PlayerManager is missing.");
            return 0f;
        }

        if(!PlayerManager.Instance.PlayerInventory.TryFindByInstanceID(weapon.instanceID, out InventoryEntry entry))
        {
            Debug.LogWarning($"Weapon instance '{weapon.instanceID}' was not found.");
            return 0f;
        }

        GeneratedItem item = entry.item;

        if(!catalog.TryGetItemDefinition(item.definitionID, out ItemDefinition definition))
        {
            Debug.LogWarning($"Definition '{item.definitionID}' was not found.");
            return 0f;
        }

        float baseDamage = stats.GetBaseDamage(item.upgradeLevel, definition.ItemRarity);
        float elementalAttack = playerStats.GetElementalAttack(definition.ItemElement);
        float elementalMultiplier = 1f + elementalAttack / 100f;

        if(!FindAttackCoefficient(attack, out float coefficient))
        {
            Debug.LogWarning($"Coefficient lookup failed for {attack}; using 100%.");
            coefficient = 1f;
        }

        return baseDamage * coefficient * elementalMultiplier;
    }

    public bool FindAttackCoefficient(PlayerAttacks attack, out float coefficient)
    {
        foreach(AttackCoefficient entry in coefficients)
        {
            if(entry.attack != attack) continue;

            coefficient = entry.multiplier;
            return true;
        }

        coefficient = 0f;
        return false;
    }

    public bool TryGetPreviewDamage(int upgradeLevel, Rarity rarity, PlayerAttacks attack, out float damage)
    {
        damage = 0f;

        if(stats == null || !FindAttackCoefficient(attack, out float coefficient)) return false;

        float baseDamage = stats.GetBaseDamage(upgradeLevel, rarity);
        damage = baseDamage * coefficient;
        return true;
    }
}
