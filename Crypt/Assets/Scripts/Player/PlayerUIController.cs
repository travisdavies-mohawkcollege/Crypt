using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerUIController : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI interactText;

    [Header("Inventory")]
    [SerializeField] private GameObject inventoryCanvas;
    [SerializeField] private PlayerInventoryUI inventoryUI;
    [SerializeField] private InputActionReference inventoryAction;
    [SerializeField] private InputActionReference pauseAction;
    [SerializeField] private GameObject pauseMenuCanvas;
    [SerializeField] private GameObject pauseMenu;
    [SerializeField] private GameObject settingsMenu;

    [Header("Rune Selection")]
    [SerializeField] private GameObject runeSelectionCanvas;
    [SerializeField] private Transform runeSelectionContent;

    private PlayerController player;
    private bool isPaused;
    private InventoryComponent inventoryComponent;

    public GameObject RuneSelectionCanvas => runeSelectionCanvas;
    private readonly List<IPlayerMenu> menuStack = new();
    public bool IsAnyMenuOpen => menuStack.Count > 0;

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        inventoryComponent = GetComponent<InventoryComponent>();
    }

    private void Start()
    {
        RefreshInputState();
    }

    private void OnEnable()
    {
        inventoryAction.action.Enable();
        pauseAction.action.Enable();
    }

    private void OnDisable()
    {
        inventoryAction.action.Disable();
        pauseAction.action.Disable();
    }

    private void Update()
    {
        HandleInventory();
        HandlePause();
    }

    private void HandleInventory()
    {
        if (!inventoryAction.action.WasPressedThisFrame()) return;

        if (inventoryCanvas.activeSelf)
        {
            inventoryUI.CloseMenu();
            return;
        }

        if (isPaused || IsAnyMenuOpen) return;

        if (inventoryComponent == null || !inventoryComponent.HasInventory)
        {
            Debug.LogError("Player does not have a bound inventory.");
            return;
        }

        inventoryUI.EndUpgradeMode();
        inventoryCanvas.SetActive(true);
        RegisterMenu(inventoryUI);
        inventoryUI.BindInventory(inventoryComponent.Inventory);
    }

    private void HandlePause()
    {
        if (!pauseAction.action.WasPressedThisFrame()) return;

        if (isPaused && settingsMenu.activeSelf)
        {
            OpenPauseMenu();
            return;
        }

        if (TryCloseTopMenu()) return;

        TogglePause();
    }

    public void OpenOtherInventory(InventoryComponent otherInventoryComponent)
    {
        if (otherInventoryComponent == null || !otherInventoryComponent.HasInventory)
        {
            return;
        }

        inventoryUI.EndUpgradeMode();
        inventoryCanvas.SetActive(true);
        RegisterMenu(inventoryUI);

        inventoryUI.BindInventory(otherInventoryComponent.Inventory, inventoryComponent.Inventory);
    }

    public void OpenUpgradeInventory(GearUpgradeVendor upgradeVendor)
    {
        if (upgradeVendor == null || isPaused || IsAnyMenuOpen) return;
        if (inventoryComponent == null || !inventoryComponent.HasInventory) return;

        inventoryUI.BeginUpgradeMode(upgradeVendor);
        inventoryCanvas.SetActive(true);
        RegisterMenu(inventoryUI);
        inventoryUI.BindInventory(inventoryComponent.Inventory);
    }

    public void OpenRuneSelection(
        Pedestal pedestal,
        int equippedRuneID)
    {
        runeSelectionCanvas.SetActive(true);

        RuneLibrary runeLibrary =
            FindAnyObjectByType<RuneLibrary>();

        runeLibrary.IntializeRuneSelection(
            runeSelectionContent,
            equippedRuneID,
            pedestal);
    }

    public void SetInteractionText(string text)
    {
        interactText.text = text;
    }

    public void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked
            ? CursorLockMode.Locked
            : CursorLockMode.None;

        Cursor.visible = !locked;
        player.SetGameplayEnabled(locked);
    }

    public void TogglePause()
    {
        isPaused = !isPaused;

        pauseMenuCanvas.SetActive(isPaused);

        if (isPaused)
        {
            OpenPauseMenu();
        }

        Time.timeScale = isPaused ? 0f : 1f;
        RefreshInputState();
    }

    public void Unpause()
    {
        isPaused = false;
        pauseMenuCanvas.SetActive(false);
        Time.timeScale = 1f;
        RefreshInputState();
    }
    public void OpenPauseMenu()
    {
        settingsMenu.SetActive(false);
        pauseMenu.SetActive(true);
    }

    public void OpenSettings()
    {
        pauseMenu.SetActive(false);
        settingsMenu.SetActive(true);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
    }

    //menu stack handling 
    public void RegisterMenu(IPlayerMenu menu)
    {
        if (menu == null) return;

        menuStack.Remove(menu);
        menuStack.Add(menu);

        if (menu is MonoBehaviour behaviour && behaviour != null)
        {
            behaviour.transform.SetAsLastSibling();
        }

        RefreshInputState();
    }

    public void UnregisterMenu(IPlayerMenu menu)
    {
        if (menu == null) return;

        menuStack.Remove(menu);
        RefreshInputState();
    }

    private bool TryCloseTopMenu()
    {
        while (menuStack.Count > 0)
        {
            int topIndex = menuStack.Count - 1;
            IPlayerMenu menu = menuStack[topIndex];

            menuStack.RemoveAt(topIndex);

            if (menu is MonoBehaviour behaviour && behaviour != null)
            {
                menu.CloseMenu();
                RefreshInputState();
                return true;
            }
        }

        return false;
    }

    private void RefreshInputState()
    {
        bool menuOpen = menuStack.Count > 0 || isPaused;
        SetCursorLocked(!menuOpen);
    }
}
