using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// Aggregates base values and equipped-item modifiers into the player's current combat state.
public class PlayerCombatStats : MonoBehaviour
{
    [Serializable]
    private class ElementalValue
    {
        public EElements element;
        public float value;
    }

    [Header("References")]
    [SerializeField] private ItemCatalog itemCatalog;
    [SerializeField] private StatScalingTable statScalingTable;

    [Header("Base Resources")]
    [SerializeField] private float baseMaxHealth = 100f;
    [SerializeField] private float baseMaxStamina = 300f;

    [Header("Base Stats")]
    [SerializeField] private List<StatValue> baseStats = new();
    [SerializeField] private List<ElementalValue> baseElementalAttack = new();
    [SerializeField] private List<ElementalValue> baseElementalResistance = new();

    private readonly Dictionary<StatType, float> stats = new();
    private readonly Dictionary<EElements, float> elementalAttack = new();
    private readonly Dictionary<EElements, float> elementalResistance = new();
    private bool initialized;

    public event Action Changed;
    public string CurrentStatsText => BuildStatsText();

    public float CurrentHealth { get; private set; }
    public float CurrentStamina { get; private set; }
    public float MaxHealth => GetStat(StatType.Health);
    public float MaxStamina => GetStat(StatType.BonusStamina);
    public bool IsDead => CurrentHealth <= 0f;

    private void OnEnable()
    {
        SubscribeToEquipmentChanges();
        SubscribeToPlayerLevel();
        RebuildStats();
    }

    private void Start()
    {
        SubscribeToEquipmentChanges();
        SubscribeToPlayerLevel();
        RebuildStats();
    }

    private void OnDisable()
    {
        if (PlayerManager.Instance != null) PlayerManager.Instance.PlayerEquipment.Changed -= HandleEquipmentChanged;
        if (PlayerManager.Instance != null) PlayerManager.Instance.LevelUp -= PlayerLevelUp;
    }

    private void SubscribeToEquipmentChanges()
    {
        if (PlayerManager.Instance == null) return;
        PlayerManager.Instance.PlayerEquipment.Changed -= HandleEquipmentChanged;
        PlayerManager.Instance.PlayerEquipment.Changed += HandleEquipmentChanged;
    }

    private void SubscribeToPlayerLevel()
    {
        if (PlayerManager.Instance == null) return;
        PlayerManager.Instance.LevelUp -= PlayerLevelUp;
        PlayerManager.Instance.LevelUp += PlayerLevelUp;
    }

    private void HandleEquipmentChanged()
    {
        // Equipment changes rebuild derived totals while preserving current resource amounts.
        RebuildStats();
        LogCurrentStats();
    }

    private void PlayerLevelUp()
    {
        RebuildStats();
        CurrentHealth = MaxHealth;
    }

    public void RebuildStats()
    {
        // Preserve current resources before clearing and reconstructing every derived dictionary.
        float previousHealth = CurrentHealth;
        float previousStamina = CurrentStamina;

        stats.Clear();
        elementalAttack.Clear();
        elementalResistance.Clear();

        baseMaxHealth = CalculatePlayerMaxHP(PlayerManager.Instance.playerLevel);

        AddStat(StatType.Health, baseMaxHealth);
        AddStat(StatType.BonusStamina, baseMaxStamina);

        foreach (StatValue stat in baseStats)
        {
            if (stat == null) continue;
            AddStat(stat.statType, stat.value);
        }

        foreach (ElementalValue value in baseElementalAttack)
        {
            if (value == null) continue;
            AddElementalAttack(value.element, value.value);
        }

        foreach (ElementalValue value in baseElementalResistance)
        {
            if (value == null) continue;
            AddElementalResistance(value.element, value.value);
        }

        AddEquipmentStats();

        if (!initialized)
        {
            // A newly spawned player begins with full resources.
            CurrentHealth = MaxHealth;
            CurrentStamina = MaxStamina;
            initialized = true;
        }
        else
        {
            // Re-equipping cannot heal resources beyond their newly calculated maxima.
            CurrentHealth = Mathf.Clamp(previousHealth, 0f, MaxHealth);
            CurrentStamina = Mathf.Clamp(previousStamina, 0f, MaxStamina);
        }

        Changed?.Invoke();
    }

    public int CalculatePlayerMaxHP(int level)
    {
        level = Mathf.Clamp(level, 1, 50);

        return Mathf.RoundToInt(100f * Mathf.Pow(1000f, (level - 1f) / 49f));
    }

    public void LogCurrentStats()
    {
        Debug.Log($"=== Gear Changed ===\n{CurrentStatsText}", this);
    }

    private string BuildStatsText()
    {
        StringBuilder text = new();
        text.AppendLine($"Health: {CurrentHealth:0.##} / {MaxHealth:0.##}");
        text.AppendLine($"Stamina: {CurrentStamina:0.##} / {MaxStamina:0.##}");
        text.AppendLine();
        text.AppendLine("General Stats:");

        foreach (StatType statType in Enum.GetValues(typeof(StatType)))
        {
            if (statType == StatType.None || statType == StatType.Health || statType == StatType.BonusStamina || statType == StatType.EAttack || statType == StatType.EResist) continue;
            text.AppendLine($"{statType}: {GetStat(statType):0.##}");
        }

        text.AppendLine();
        text.AppendLine("Elemental Stats:");

        bool hasElementalStats = false;

        foreach (EElements element in Enum.GetValues(typeof(EElements)))
        {
            if (element == EElements.None) continue;

            float attack = GetElementalAttack(element);
            float resistance = GetElementalResistance(element);

            if (Mathf.Approximately(attack, 0f) && Mathf.Approximately(resistance, 0f)) continue;

            text.AppendLine($"{element}: Attack {attack:0.##}, Resistance {resistance:0.##}");
            hasElementalStats = true;
        }

        if (!hasElementalStats) text.AppendLine("None");

        return text.ToString().TrimEnd();
    }

    private void AddEquipmentStats()
    {
        // Process each generated instance once even if invalid loadout data references it twice.
        if (PlayerManager.Instance == null || itemCatalog == null) return;

        HashSet<string> processedInstances = new();

        foreach (EquippedItem equippedItem in PlayerManager.Instance.PlayerEquipment.EquippedItems)
        {
            if (equippedItem == null || string.IsNullOrWhiteSpace(equippedItem.instanceID)) continue;
            if (!processedInstances.Add(equippedItem.instanceID)) continue;

            if (!PlayerManager.Instance.PlayerInventory.TryFindByInstanceID(equippedItem.instanceID, out InventoryEntry inventoryEntry))
            {
                Debug.LogWarning($"Equipped item '{equippedItem.instanceID}' was not found in the player inventory.", this);
                continue;
            }

            GeneratedItem generatedItem = inventoryEntry.item;

            if (!itemCatalog.TryGetItemDefinition(generatedItem.definitionID, out ItemDefinition definition))
            {
                Debug.LogWarning($"Could not find item definition '{generatedItem.definitionID}'.", this);
                continue;
            }

            AddItemBaseStats(definition);
            AddGeneratedBonuses(generatedItem, definition);
        }
    }

    private void AddItemBaseStats(ItemDefinition definition)
    {
        if (definition?.baseStats == null) return;

        foreach (StatValue stat in definition.baseStats)
        {
            if (stat == null) continue;
            AddStat(stat.statType, definition.ItemElement, stat.value);
        }
    }

    private void AddGeneratedBonuses(GeneratedItem generatedItem, ItemDefinition definition)
    {
        // Generated bonuses store identities; their numeric values come from rarity scaling.
        if (generatedItem?.bonusStats == null || statScalingTable == null) return;

        foreach (GeneratedBonus bonus in generatedItem.bonusStats)
        {
            if (bonus == null || bonus.statType == StatType.None) continue;

            float value = statScalingTable.GetBonusValue(bonus.statType, definition.ItemRarity);
            AddStat(bonus.statType, bonus.element, value);
        }
    }

    private void AddStat(StatType statType, EElements element, float value)
    {
        switch (statType)
        {
            case StatType.EAttack:
                AddElementalAttack(element, value);
                return;

            case StatType.EResist:
                AddElementalResistance(element, value);
                return;

            default:
                AddStat(statType, value);
                return;
        }
    }

    private void AddStat(StatType statType, float value)
    {
        if (statType == StatType.None) return;
        stats[statType] = GetStat(statType) + value;
    }

    private void AddElementalAttack(EElements element, float value)
    {
        if (element == EElements.None) return;
        elementalAttack[element] = GetElementalAttack(element) + value;
    }

    private void AddElementalResistance(EElements element, float value)
    {
        if (element == EElements.None) return;
        elementalResistance[element] = GetElementalResistance(element) + value;
    }

    public float GetStat(StatType statType)
    {
        return stats.TryGetValue(statType, out float value) ? value : 0f;
    }

    public float GetElementalAttack(EElements element)
    {
        return elementalAttack.TryGetValue(element, out float value) ? value : 0f;
    }

    public float GetElementalResistance(EElements element)
    {
        return elementalResistance.TryGetValue(element, out float value) ? value : 0f;
    }

    public float GetMoveSpeed(float defaultSpeed)
    {
        // Apply flat movement changes before percentage-based scaling.
        float flatSpeed = defaultSpeed + GetStat(StatType.MoveSpeed);
        return flatSpeed * (1f + GetStat(StatType.MoveSpeedPercent) / 100f);
    }

    public void TakeDamage(float damage)
    {
        if (damage <= 0f || IsDead) return;
        CurrentHealth = Mathf.Max(0f, CurrentHealth - damage);
        Changed?.Invoke();
    }

    public void TakeDamage(float rawDamage, EElements element)
    {
        if (rawDamage <= 0f || IsDead) return;

        float resistance = element == EElements.None ? 0f : GetElementalResistance(element);

        float finalDamage = CombatMath.CalculateDamageAfterResistance(rawDamage, resistance);

        CurrentHealth = Mathf.Max(0f, CurrentHealth - finalDamage);
        Changed?.Invoke();

        Debug.Log(
            $"{element} hit: {rawDamage:0.##} raw, " +
            $"{resistance:0.##}% resistance, " +
            $"{finalDamage:0.##} final.");
    }


    public void Heal(float amount)
    {
        if (amount <= 0f || IsDead) return;
        CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + amount);
        Changed?.Invoke();
    }

    public bool TrySpendStamina(float amount)
    {
        if (amount < 0f || CurrentStamina < amount) return false;
        CurrentStamina -= amount;
        Changed?.Invoke();
        return true;
    }

    public void RestoreStamina(float amount)
    {
        if (amount <= 0f) return;
        CurrentStamina = Mathf.Min(MaxStamina, CurrentStamina + amount);
        Changed?.Invoke();
    }
}
