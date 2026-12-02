using UnityEngine;

// World representation of one generated item stack that can be picked up by the player.
public class DroppedItem : MonoBehaviour, IInteractable
{
    [SerializeField] private ItemCatalog itemCatalog;

    private string interactText = "Pickup Item";
    public string InteractText => interactText;

    private GeneratedItem associatedItem;
    private int quantity;
    private ItemDefinition itemDefinition;
    [SerializeField] private ParticleSystem lootBeam;
    [SerializeField] private AudioSource lootAuraSource;

    [Header("Rarity Beam Gradients")]
    [SerializeField] private Gradient commonGradient = new();
    [SerializeField] private Gradient uncommonGradient = new();
    [SerializeField] private Gradient rareGradient = new();
    [SerializeField] private Gradient epicGradient = new();
    [SerializeField] private Gradient legendaryGradient = new();
    [SerializeField] private Gradient mythicGradient = new();
    [SerializeField] private Gradient secretGradient = new();

    [SerializeField] private Vector3 lootBeamWorldRotation = new Vector3(-90f, 0f, 0f);

    private void LateUpdate()
    {
        // Keep the rarity beam upright even while the dropped model tumbles.
        if (lootBeam == null) return;
        lootBeam.transform.rotation = Quaternion.Euler(lootBeamWorldRotation);
    }
    public bool AssignItem(GeneratedItem item, int quantity)
    {
        // Resolve immutable display data while preserving the generated instance itself.
        if (item == null)
        {
            Debug.LogWarning("Cannot assign a null item to DroppedItem.");
            return false;
        }

        if (quantity <= 0)
        {
            Debug.LogWarning("Dropped item quantity must be greater than 0.");
            return false;
        }

        if (itemCatalog == null)
        {
            Debug.LogError("DroppedItem does not have an ItemCatalog assigned.");
            return false;
        }

        if (!itemCatalog.TryGetItemDefinition(item.definitionID, out ItemDefinition definition))
        {
            Debug.LogWarning($"Could not find item definition '{item.definitionID}'.");
            return false;
        }

        associatedItem = item;
        itemDefinition = definition;
        this.quantity = quantity;

        interactText = $"Pick up {itemDefinition.ItemName}";

        SetLootBeamColour(itemDefinition.ItemRarity);
        StartLootAura();

        return true;
    }

    public void Interact(PlayerController player)
    {
        // Destroy the world object only after the entire quantity enters the inventory.
        if (player == null)
        {
            Debug.LogWarning("Cannot pick up an item without a player.");
            return;
        }

        if (associatedItem == null)
        {
            Debug.LogWarning("DroppedItem has not been assigned an item.");
            return;
        }

        if (quantity <= 0)
        {
            Debug.LogWarning("DroppedItem has an invalid quantity.");
            return;
        }

        if (!player.TryGetComponent(out InventoryComponent inventoryComponent))
        {
            Debug.LogWarning("Player has no InventoryComponent.");
            return;
        }

        if (inventoryComponent.TryAdd(associatedItem, quantity))
        {
            Debug.Log($"Picked up {quantity} {itemDefinition.ItemName}.");
            if (lootAuraSource != null) lootAuraSource.Stop();
            lootBeam.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            lootBeam.Clear();
            Destroy(gameObject);
        }
    }

    private void StartLootAura()
    {
        if (lootAuraSource == null || lootAuraSource.clip == null) return;

        lootAuraSource.loop = true;
        lootAuraSource.time = Random.Range(0f, lootAuraSource.clip.length);
        lootAuraSource.Play();
    }

    private void SetLootBeamColour(Rarity rarity)
    {
        // Use gradients so each rarity can author a complete colour-over-lifetime effect.
        if (lootBeam == null) return;

        Gradient selectedGradient = rarity switch
        {
            Rarity.Common => commonGradient,
            Rarity.Uncommon => uncommonGradient,
            Rarity.Rare => rareGradient,
            Rarity.Epic => epicGradient,
            Rarity.Legendary => legendaryGradient,
            Rarity.Mythic => mythicGradient,
            Rarity.Secret => secretGradient,
            _ => commonGradient
        };

        ParticleSystem.MainModule main = lootBeam.main;
        main.startColor = Color.white;

        ParticleSystem.ColorOverLifetimeModule colourOverLifetime = lootBeam.colorOverLifetime;
        colourOverLifetime.enabled = true;
        colourOverLifetime.color = new ParticleSystem.MinMaxGradient(selectedGradient);
    }
}
