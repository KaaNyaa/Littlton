using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Manages the PIN protected cheat terminal UI for pausing gameplay, verifying admin credentials,
/// and modifying player gold and resource quantities during testing.
/// </summary>
public class CheatTerminalUI : MonoBehaviour
{
    [Header("UI Panels & Inputs")]
    public GameObject terminalRootPanel;
    public GameObject pinEntrySection;
    public GameObject cheatButtonsSection;
    public TMP_InputField pinInputField;
    public TextMeshProUGUI statusText;

    [Header("Cheat Target Values")]
    public float targetGold = 9999f;
    public int targetWood = 99;
    public int targetStone = 99;

    // Tracks whether the terminal overlay is currently visible and active
    private bool _isOpen = false;

    // Tracks whether the admin PIN has been verified during the current session.
    private bool _isUnlocked = false;

    /// <summary>
    /// Ensures the terminal starts closed and locked on creation.
    /// </summary>
    private void Awake()
    {
        if (terminalRootPanel != null)
        {
            terminalRootPanel.SetActive(false);
        }
        SetUnlockedState(false);
    }

    /// <summary>
    /// Closes the cheat terminal when escape is pressed while the overlay is open.
    /// </summary>
    private void Update()
    {
        if (!_isOpen || Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            CloseTerminal();
        }
    }

    /// <summary>
    /// Opens the cheat terminal, pauses simulation time, unlocks the cursor and prepares the PIN view.
    /// </summary>
    public void OpenTerminal()
    {
        _isOpen = true;
        if (terminalRootPanel != null)
        {
            terminalRootPanel.SetActive(true);
        }

        // Free the cursor and pause gameplay time while interacting with the terminal.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 0f;

        if (pinInputField != null)
        {
            pinInputField.text = string.Empty;
            pinInputField.ActivateInputField();
        }

        // Show either the PIN gate or the cheat actions depending on current unlock status
        if (!_isUnlocked)
        {
            SetUnlockedState(false);
            SetStatus("Enter PIN to unlock cheat menu.");
        }
        else
        {
            SetUnlockedState(true);
            SetStatus("Cheat menu unlocked.");
        }
    }

    /// <summary>
    /// Closes and relocks the cheat terminal, restoring gameplay time and cursor state.
    /// </summary>
    public void CloseTerminal()
    {
        _isOpen = false;

        // Relock the menu on close so opening require fresh verification.
        SetUnlockedState(false);

        if (terminalRootPanel != null)
        {
            terminalRootPanel.SetActive(false);
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Time.timeScale = 1f;
    }

    /// <summary>
    /// Validates the entered PIN against DatabaseManager and toggles access to cheat controls.
    /// </summary>
    public void SubmitPin()
    {
        string enteredPin = pinInputField != null ? pinInputField.text.Trim() : string.Empty;

        if (DatabaseManager.Instance == null)
        {
            SetStatus("DatabaseManager not found.");
            return;
        }

        bool valid = DatabaseManager.Instance.VerifyAdminPin(enteredPin);
        if (valid)
        {
            _isUnlocked = true;
            SetUnlockedState(true);
            SetStatus("PIN accepted. Cheat buttons available.");
        }
        else
        {
            _isUnlocked = false;
            SetUnlockedState(false);
            SetStatus("Invalid PIN.");

            // Clear and refocus the input field so the user can retry.
            if (pinInputField != null)
            {
                pinInputField.text = string.Empty;
                pinInputField.ActivateInputField();
            }
        }
    }

    /// <summary>
    /// Sets the players gold balance to targetGold and refreshes active UI displays.
    /// </summary>
    public void SetGoldTo9999()
    {
        // Guard cheat actions behind PIN verification and an active DatabaseManager instance.
        if (!_isUnlocked || DatabaseManager.Instance == null)
        {
            return;
        }

        DatabaseManager.Instance.SetGold(targetGold);
        RefreshOpenUI();
        SetStatus($"Gold set to {targetGold:N0}.");
    }

    /// <summary>
    /// Sets the players wood resource count to targetWood and refreshes UI
    /// </summary>
    public void SetWoodTo99()
    {
        if (!_isUnlocked || DatabaseManager.Instance == null)
        {
            return;
        }

        DatabaseManager.Instance.SetItemQuantity("Wood", targetWood, "Resource");
        RefreshOpenUI();
        SetStatus($"Wood set to {targetWood}.");
    }

    /// <summary>
    /// Sets the players stone resource to targetStone and refreshes UI
    /// </summary>
    public void SetStoneTo99()
    {
        if (!_isUnlocked || DatabaseManager.Instance == null)
        {
            return;
        }

        DatabaseManager.Instance.SetItemQuantity("Stone", targetStone, "Resource");
        RefreshOpenUI();
        SetStatus($"Stone set to {targetStone}.");
    }

    /// <summary>
    /// Switches visibility between the PIN entry panel and the unlocked cheat controls.
    /// </summary>
    /// <param name="unlocked">True to show cheat buttons. False to show PIN entry</param>
    private void SetUnlockedState(bool unlocked)
    {
        if (pinEntrySection != null)
        {
            pinEntrySection.SetActive(!unlocked);
        }
        if (cheatButtonsSection != null)
        {
            cheatButtonsSection.SetActive(unlocked);
        }
    }

    /// <summary>
    /// Refreshes gold and inventory/search UI elements if PlayerUIController is active.
    /// </summary>
    private void RefreshOpenUI()
    {
        if (PlayerUIController.Instance != null)
        {
            PlayerUIController.Instance.RefreshGoldDisplay();
            string search = PlayerUIController.Instance.searchField != null
                ? PlayerUIController.Instance.searchField.text
                : string.Empty;
            PlayerUIController.Instance.RefreshUI(search);
        }
    }

    /// <summary>
    /// Updates the terminal status readout.
    /// </summary>
    /// <param name="message">Status text to display</param>
    private void SetStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
    }
}