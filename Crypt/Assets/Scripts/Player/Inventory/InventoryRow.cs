using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// Visualizes one InventoryEntry and forwards selection back to the owning inventory UI.


public class InventoryRow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler
{
    [SerializeField] private Image itemIcon;
    [SerializeField] private TextMeshProUGUI itemNameText;
    [SerializeField] private TextMeshProUGUI rarityText;
    [SerializeField] private TextMeshProUGUI quantityText;
    [SerializeField] private TextMeshProUGUI equippedText;
    [SerializeField] private Button selectButton;

    private ItemDefinition itemDefinition;
    private InventoryTooltipUI tooltip;

    private InventoryEntry inventoryEntry;
    private Action<InventoryEntry> selectedCallback;

    private void Awake()
    {
        selectButton.onClick.AddListener(HandleSelected);
    }

    public void Initialize(InventoryEntry entry, ItemDefinition definition, Action<InventoryEntry> onSelected, InventoryTooltipUI itemTooltip)
    {
        inventoryEntry = entry;
        itemDefinition = definition;
        selectedCallback = onSelected;
        tooltip = itemTooltip;

        itemIcon.sprite = definition.ItemSprite;
        itemNameText.text = definition.ItemName;
        rarityText.text = definition.ItemRarity.ToString();

        bool isEquipped = PlayerManager.Instance != null && inventoryEntry?.item != null && PlayerManager.Instance.PlayerEquipment.IsEquipped(inventoryEntry.item.instanceID);

        if (isEquipped) equippedText.text = "Equipped";
        else equippedText.text = "";

        quantityText.text = entry.quantity > 1 ? entry.quantity.ToString() : "";
    }

    private void HandleSelected()
    {
        selectedCallback?.Invoke(inventoryEntry);
    }

    private void OnDestroy()
    {
        selectButton.onClick.RemoveListener(HandleSelected);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        tooltip?.Show(inventoryEntry, itemDefinition, eventData.position);
    }

    public void OnPointerMove(PointerEventData eventData)
    {
        tooltip?.SetPosition(eventData.position);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        tooltip?.Hide();
    }

    private void OnDisable()
    {
        tooltip?.Hide();
    }
}
