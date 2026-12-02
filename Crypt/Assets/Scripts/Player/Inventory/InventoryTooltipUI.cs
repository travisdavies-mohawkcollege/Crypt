using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InventoryTooltipUI : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private RectTransform canvasRect;
    [SerializeField] private RectTransform tooltipRect;
    [SerializeField] private TMP_Text itemNameText;
    [SerializeField] private TMP_Text rarityText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text statsText;
    [SerializeField] private Vector2 pointerOffset = new Vector2(20f, -20f);

    [Header("Scaling")]
    [SerializeField] private WeaponDamage weaponDamage;
    [SerializeField] private GearScalingConfig gearScaling;
    [SerializeField] private StatScalingTable statScaling;

    private Canvas canvas;

    private void Awake()
    {
        canvas = GetComponentInParent<Canvas>();

        if (tooltipRect == null) tooltipRect = transform as RectTransform;
        if(weaponDamage == null) weaponDamage = FindAnyObjectByType<WeaponDamage>();

        if(statsText != null) statsText.richText = true;

        Hide();
    }

    public void Show(InventoryEntry entry, ItemDefinition definition, Vector2 screenPosition)
    {
        if (entry?.item == null || definition == null) return;

        GeneratedItem item = entry.item;

        itemNameText.text = definition.ItemName;
        itemNameText.color = definition.ItemElement == EElements.None ? Color.white : GetElementColor(definition.ItemElement);
        rarityText.text = $"{definition.ItemRarity}  +{item.upgradeLevel}";
        descriptionText.text = definition.ItemDescription;
        statsText.text = BuildStats(item, definition);

        gameObject.SetActive(true);
        tooltipRect.SetAsLastSibling();

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(tooltipRect);
        Canvas.ForceUpdateCanvases();

        SetPosition(screenPosition);
    }

    public void SetPosition(Vector2 screenPosition)
    {
        if (canvasRect == null || tooltipRect == null || canvas == null) return;

        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPosition, uiCamera, out Vector2 localPoint)) return;

        Vector2 position = localPoint + pointerOffset;
        Rect canvasBounds = canvasRect.rect;
        Vector2 tooltipSize = tooltipRect.rect.size;

        position.x = Mathf.Clamp(position.x, canvasBounds.xMin, canvasBounds.xMax - tooltipSize.x);
        position.y = Mathf.Clamp(position.y, canvasBounds.yMin + tooltipSize.y, canvasBounds.yMax);

        tooltipRect.anchoredPosition = position;
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private string BuildStats(GeneratedItem item, ItemDefinition definition)
    {
        StringBuilder text = new();

        if (definition.ItemElement != EElements.None)
        {
            text.AppendLine(Colorize($"Element: {definition.ItemElement}", definition.ItemElement));
        }

        if (definition.ItemType == ItemType.Weapon && weaponDamage != null)
        {
            AppendOrbDamage(text, item, definition);
        }

        if (definition.EquipSlot != null && definition.EquipSlot.Count > 0 && gearScaling != null)
        {
            int armor = gearScaling.GetBaseArmor(item.upgradeLevel, definition.ItemRarity);
            text.AppendLine($"Armor: {armor:N0}");
        }

        if (definition.baseStats != null)
        {
            foreach (StatValue stat in definition.baseStats)
            {
                if (stat == null || stat.statType == StatType.None) continue;
                if (stat.statType == StatType.Armor) continue;

                text.AppendLine(FormatBaseStat(stat, definition.ItemElement));
            }
        }

        if (item.bonusStats != null && item.bonusStats.Count > 0)
        {
            if (text.Length > 0) text.AppendLine();
            text.AppendLine("Augments:");

            foreach (GeneratedBonus bonus in item.bonusStats)
            {
                if (bonus == null || bonus.statType == StatType.None) continue;

                float value = statScaling != null
                    ? statScaling.GetBonusValue(bonus.statType, definition.ItemRarity)
                    : 0f;

                text.AppendLine(FormatAugment(bonus, value));
            }
        }

        return text.Length > 0 ? text.ToString().TrimEnd() : "No stats";
    }

    private string FormatBaseStat(StatValue stat, EElements itemElement)
    {
        switch (stat.statType)
        {
            case StatType.EAttack:
                return Colorize($"{itemElement} Damage: +{stat.value:0.##}%", itemElement);

            case StatType.EResist:
                return Colorize($"{itemElement} Resistance: +{stat.value:0.##}%", itemElement);

            case StatType.MoveSpeedPercent:
                return $"Movement Speed: +{stat.value:0.##}%";

            case StatType.CritChance:
                return $"Crit Chance: +{stat.value:0.##}%";

            case StatType.CritDamage:
                return $"Crit Damage: +{stat.value:0.##}%";

            case StatType.Luck:
                return $"Luck: +{stat.value:0.##}%";

            default:
                return $"{GetStatName(stat.statType)}: +{stat.value:0.##}";
        }
    }

    private string FormatAugment(GeneratedBonus bonus, float value)
    {
        switch (bonus.statType)
        {
            case StatType.Health:
                return $"Health: +{value:0.##}%";

            case StatType.EResist:
                return Colorize($"{bonus.element} Resistance: +{value:0.##}%", bonus.element);

            case StatType.EAttack:
                return Colorize($"{bonus.element} Damage: +{value:0.##}%", bonus.element);

            case StatType.MoveSpeedPercent:
                return $"Movement Speed: +{value:0.##}%";

            case StatType.CritChance:
                return $"Crit Chance: +{value:0.##}%";

            case StatType.CritDamage:
                return $"Crit Damage: +{value:0.##}%";

            case StatType.Luck:
                return $"Luck: +{value:0.##}%";

            case StatType.BonusStamina:
                return $"Bonus Stamina: +{value:0.##}";

            default:
                return $"{GetStatName(bonus.statType)}: +{value:0.##}";
        }
    }

    private string GetStatName(StatType statType)
    {
        return statType switch
        {
            StatType.Health => "Health",
            StatType.Armor => "Armor",
            StatType.EResist => "Elemental Resistance",
            StatType.EAttack => "Elemental Damage",
            StatType.MoveSpeed => "Movement Speed",
            StatType.MoveSpeedPercent => "Movement Speed",
            StatType.CritChance => "Crit Chance",
            StatType.CritDamage => "Crit Damage",
            StatType.Luck => "Luck",
            StatType.BonusStamina => "Bonus Stamina",
            _ => statType.ToString()
        };
    }

    private void AppendOrbDamage(StringBuilder text, GeneratedItem item, ItemDefinition definition)
    {
        switch(definition.ItemElement)
        {
            case EElements.Fire:
                AppendAttackDamage(text, item, definition, PlayerAttacks.Flamethrower, "Flamethrower");
                AppendAttackDamage(text, item, definition, PlayerAttacks.Flamesnap, "Flame Snap");
                break;

            case EElements.Ice:
                AppendAttackDamage(text, item, definition, PlayerAttacks.IceSniper, "Ice Sniper");
                AppendAttackDamage(text, item, definition, PlayerAttacks.IceShotgun, "Ice Shotgun");
                break;

            case EElements.Air:
                AppendAttackDamage(text, item, definition, PlayerAttacks.AirSlash, "Air Slash");
                text.AppendLine(Colorize("Air Buff: Utility", definition.ItemElement));
                break;

            case EElements.Lightning:
                AppendAttackDamage(text, item, definition, PlayerAttacks.ChainLightning, "Chain Lightning");
                AppendAttackDamage(text, item, definition, PlayerAttacks.ThunderDash, "Thunder Dash");
                break;
        }
    }

    private void AppendAttackDamage(StringBuilder text, GeneratedItem item, ItemDefinition definition, PlayerAttacks attack, string attackName)
    {
        if(!weaponDamage.TryGetPreviewDamage(item.upgradeLevel, definition.ItemRarity, attack, out float damage)) return;

        text.AppendLine(Colorize($"{attackName}: {damage:0.##}", definition.ItemElement));
    }

    private string Colorize(string text, EElements element)
    {
        string color = ColorUtility.ToHtmlStringRGB(GetElementColor(element));
        return $"<color=#{color}>{text}</color>";
    }

    private Color GetElementColor(EElements element)
    {
        return element switch
        {
            EElements.Fire => Color.red,
            EElements.Ice => Color.teal,
            EElements.Air => Color.limeGreen,
            EElements.Lightning => Color.yellow,
            EElements.Water => Color.cyan,
            EElements.Stone => new Color(0.65f, 0.42f, 0.2f),
            EElements.Nature => Color.green,
            EElements.Arcane => Color.magenta,
            EElements.Void => new Color(0.5f, 0.2f, 0.8f),
            EElements.Light => Color.white,
            _ => Color.white
        };
    }
}
