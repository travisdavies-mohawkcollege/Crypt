using UnityEngine;

// Owns the rune-selection window and restores gameplay cursor state when it closes.
public class RuneSelectionScrollMenu : MonoBehaviour, IPlayerMenu
{

    [SerializeField] private Transform content;
    private PlayerUIController playerUI;

    private void Awake()
    {
        playerUI = FindAnyObjectByType<PlayerUIController>();
    }

    private void OnEnable()
    {
        if (playerUI != null) playerUI.RegisterMenu(this);
    }

    public void CloseMenu()
    {
        if (playerUI != null) playerUI.UnregisterMenu(this);
        gameObject.SetActive(false);
    }

    public void CloseRuneMenu()
    {
        CloseMenu();
    }

    private void OnDisable()
    {
        if (playerUI != null) playerUI.UnregisterMenu(this);
    }
}
