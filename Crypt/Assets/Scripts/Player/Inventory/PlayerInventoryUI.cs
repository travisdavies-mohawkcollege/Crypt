using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using UnityEngine.InputSystem;

// Renders one bound inventory and creates context actions for its selected entries.
public class PlayerInventoryUI : MonoBehaviour, IPlayerMenu
{
    [SerializeField] private ItemCatalog itemCatalog;
    [SerializeField] private InventoryRow rowPrefab;
    [SerializeField] private InventorySelectionPanel selectPrefab;
    [SerializeField] private GameObject bankButton;
    [SerializeField] private GameObject playerButton;
    [SerializeField] private InventoryTooltipUI itemTooltip;
    public RectTransform canvasRectTransform;
    private InventorySortMode currentSortMode = InventorySortMode.ItemType;
    public Transform content;
    private Inventory displayedInventory;
    private Inventory transferDestination;
    private PlayerUIController playerUI;
    private GearUpgradeVendor upgradeVendor;

    private List<InventoryRow> rows = new();

    private void Awake()
    {
        playerUI = FindAnyObjectByType<PlayerUIController>();
    }

    public void OpenMenu()
    {
        gameObject.SetActive(true);
        playerUI.RegisterMenu(this);
    }

    public void CloseMenu()
    {
        EndUpgradeMode();
        playerUI.UnregisterMenu(this);
        gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        EndUpgradeMode();

        if (playerUI != null) playerUI.UnregisterMenu(this);

        itemTooltip?.Hide();

        if (displayedInventory != null)
        {
            displayedInventory.Changed -= Refresh;
        }

        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance.PlayerEquipment.Changed -= Refresh;
        }
    }

    public void BindInventory(Inventory inventory, Inventory destination = null)
    {
        // Unsubscribe before rebinding so inactive inventories cannot continue refreshing this view.
        if (displayedInventory != null) displayedInventory.Changed -= Refresh;
        if (PlayerManager.Instance != null) PlayerManager.Instance.PlayerEquipment.Changed -= Refresh;

        displayedInventory = inventory;
        transferDestination = destination;

        if (displayedInventory != null) displayedInventory.Changed += Refresh;
        if (PlayerManager.Instance != null && displayedInventory == PlayerManager.Instance.PlayerInventory) PlayerManager.Instance.PlayerEquipment.Changed += Refresh;

        bool bankIsOpen = PlayerManager.Instance != null && (displayedInventory == PlayerManager.Instance.BankInventory || transferDestination == PlayerManager.Instance.BankInventory);

        if (bankButton != null) bankButton.SetActive(bankIsOpen);
        if (playerButton != null) playerButton.SetActive(bankIsOpen);

        Refresh();
    }

    public void BeginUpgradeMode(GearUpgradeVendor vendor)
    {
        upgradeVendor = vendor;
    }

    public void EndUpgradeMode()
    {
        upgradeVendor = null;
    }

    public void CloseInventory()
    {
        CloseMenu();
    }

    public void Refresh()
    {
        // Rows are views only; rebuilding them never changes the underlying inventory entries.
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i] == null) continue;
            rows[i].gameObject.SetActive(false);
            Destroy(rows[i].gameObject);
        }

        rows.Clear();

        if (displayedInventory == null) return;
        if (itemCatalog == null || rowPrefab == null || content == null) return;

        List<InventoryEntry> sortedEntries = GetSortedEntries(currentSortMode);

        foreach (InventoryEntry entry in sortedEntries)
        {
            if (!itemCatalog.TryGetItemDefinition(entry.item.definitionID, out ItemDefinition definition)) continue;
            if (upgradeVendor != null && definition.ItemType != ItemType.Armor && definition.ItemType != ItemType.Weapon) continue;

            InventoryRow row = Instantiate(rowPrefab, content);
            row.Initialize(entry, definition, HandleEntrySelected, itemTooltip);
            rows.Add(row);
        }
    }

    private void HandleEntrySelected(InventoryEntry entry)
    {
        // Convert the pointer into canvas-local coordinates before positioning the context panel.
        if (entry?.item == null || Mouse.current == null) return;
        if (selectPrefab == null || canvasRectTransform == null || itemCatalog == null) return;
        if (!itemCatalog.TryGetItemDefinition(entry.item.definitionID, out ItemDefinition definition)) return;

        InventorySelectionPanel newPanel = Instantiate(selectPrefab, canvasRectTransform);

        RectTransform panelRectTransform = newPanel.GetComponent<RectTransform>();

        Canvas canvas = canvasRectTransform.GetComponentInParent<Canvas>();

        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRectTransform, Mouse.current.position.ReadValue(), uiCamera, out Vector2 localPoint);

        newPanel.InitializeSelectPanel(entry, displayedInventory, transferDestination, this, definition, upgradeVendor);

        panelRectTransform.anchoredPosition = localPoint;
    }

    private ItemDefinition GetDefinition(InventoryEntry entry)
    {
        if (entry?.item == null) return null;
        itemCatalog.TryGetItemDefinition(entry.item.definitionID, out ItemDefinition definition);
        return definition;
    }

    private List<InventoryEntry> GetSortedEntries(InventorySortMode sortMode)
    {
        // Sort a copy so changing presentation order never reorders authoritative inventory data.
        List<InventoryEntry> sortedEntries = displayedInventory.inventoryEntries
            .Where(entry => entry?.item != null)
            .ToList();

        switch (sortMode)
        {
            case InventorySortMode.Name:
                return sortedEntries
                    .OrderBy(entry => GetDefinition(entry)?.ItemName ?? "")
                    .ToList();

            case InventorySortMode.Rarity:
                return sortedEntries
                    .OrderByDescending(entry => GetDefinition(entry)?.ItemRarity ?? Rarity.Common)
                    .ThenBy(entry => GetDefinition(entry)?.ItemName ?? "")
                    .ToList();

            case InventorySortMode.ItemType:
                return sortedEntries
                    .OrderBy(entry => GetDefinition(entry)?.ItemType)
                    .ThenByDescending(entry => GetDefinition(entry)?.ItemRarity ?? Rarity.Common)
                    .ThenBy(entry => GetDefinition(entry)?.ItemName ?? "")
                    .ToList();

            case InventorySortMode.Quantity:
                return sortedEntries
                    .OrderByDescending(entry => entry.quantity)
                    .ThenBy(entry => GetDefinition(entry)?.ItemName ?? "")
                    .ToList();

            case InventorySortMode.BonusCount:
                return sortedEntries
                    .OrderByDescending(entry => entry.item.bonusStats?.Count ?? 0)
                    .ThenByDescending(entry => GetDefinition(entry)?.ItemRarity ?? Rarity.Common)
                    .ToList();

            default:
                return sortedEntries;
        }
    }

    public void SetSortMode(InventorySortMode sortMode)
    {
        currentSortMode = sortMode;
        Refresh();
    }


}
