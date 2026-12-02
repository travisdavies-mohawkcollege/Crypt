using UnityEngine;

public class GearUpgradeVendor : MonoBehaviour, IInteractable
{
    [SerializeField] private GearUpgradeConfig upgradeConfig;
    [SerializeField] private ItemCatalog itemCatalog;

    public string InteractText => "Upgrade Gear";

    public void Interact(PlayerController player)
    {
        if (player == null) return;

        PlayerUIController playerUI = player.GetComponent<PlayerUIController>();
        if (playerUI == null) return;

        playerUI.OpenUpgradeInventory(this);
    }

    public bool CanUpgrade(GeneratedItem item, ItemDefinition definition)
    {
        if (item == null || definition == null || upgradeConfig == null) return false;

        bool isGear = definition.ItemType == ItemType.Armor || definition.ItemType == ItemType.Weapon;

        return isGear && upgradeConfig.TryGetStep(item.upgradeLevel, out _);
    }

    public string GetUpgradeButtonText(GeneratedItem item, ItemDefinition definition)
    {
        if (item == null || definition == null || upgradeConfig == null) return "Upgrade Unavailable";

        if (!upgradeConfig.TryGetStep(item.upgradeLevel, out GearUpgradeStep step))
        {
            return $"Maximum Level +{item.upgradeLevel}";
        }

        return $"Upgrade to +{item.upgradeLevel + 1}\n{step.cost} Gold | {step.successChance:P0}";
    }

    public bool TryUpgrade(Inventory inventory, GeneratedItem item, out string message)
    {
        message = "Upgrade unavailable";

        if (PlayerManager.Instance == null || inventory == null || item == null)
        {
            return false;
        }

        if (inventory != PlayerManager.Instance.PlayerInventory)
        {
            message = "Only player gear can be upgraded";
            return false;
        }

        if (!inventory.TryFindByInstanceID(item.instanceID, out InventoryEntry currentEntry) || currentEntry?.item == null)
        {
            message = "Item was not found";
            return false;
        }

        GeneratedItem currentItem = currentEntry.item;

        if (itemCatalog == null || !itemCatalog.TryGetItemDefinition(currentItem.definitionID, out ItemDefinition definition))
        {
            message = "Item definition was not found";
            return false;
        }

        if (!CanUpgrade(currentItem, definition))
        {
            message = $"Maximum Level +{currentItem.upgradeLevel}";
            return false;
        }

        if (!upgradeConfig.TryGetStep(currentItem.upgradeLevel, out GearUpgradeStep step))
        {
            return false;
        }

        if (!PlayerManager.Instance.TrySpendGold(step.cost))
        {
            message = $"Need {step.cost} Gold";
            return false;
        }

        if (Random.value > step.successChance)
        {
            message = $"Failed - remains +{currentItem.upgradeLevel}";
            return true;
        }

        int newLevel = currentItem.upgradeLevel + 1;

        if (!inventory.TrySetUpgradeLevel(currentItem.instanceID, newLevel))
        {
            message = "Upgrade could not be applied";
            return false;
        }

        PlayerManager.Instance.PlayerCombatStats?.RebuildStats();
        message = $"Success! Upgraded to +{newLevel}";
        return true;
    }
}
