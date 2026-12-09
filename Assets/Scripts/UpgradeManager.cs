using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Handles tool tier upgrades at a station when the player is in range and presses E, 
/// validating equipped tool type, max tier and SQLite gold balance.
/// </summary>
public class UpgradeManager : MonoBehaviour
{
    [Header("Building Configuration")]
    [SerializeField] private ToolType targetToolType; // e.g., Axe for Sawmill, Pickaxe for Forge

    [Header("Upgrade Settings")]
    [SerializeField] private int upgradeCost = 100;     // Cost in gold
    [SerializeField] private int maxToolTier = 5;       // Maximum allowable upgrade level

    [Header("UI")]
    public GameObject interactPrompt; // A simple "Press E to Upgrade" text object

    private bool playerInRange = false;

    /// <summary>
    /// Listens for the E key while the player is in range to attempt a tool upgrade.
    /// </summary>
    void Update()
    {
        if (playerInRange && Keyboard.current.eKey.wasPressedThisFrame)
        {
            TryUpgradeTool();
        }
    }

    /// <summary>
    /// Validates manager availability, equipped tool match, tier cap and gold balance,
	/// then deducts gold in SQLite and increments the equipped tool tier.
    /// </summary>
    private void TryUpgradeTool()
    {
        if (InventoryManager.Instance == null)
        {
            Debug.LogWarning("InventoryManager instance not found in the scene.");
            return;
        }

        if (DatabaseManager.Instance == null)
        {
            Debug.LogWarning("DatabaseManager instance not found in the scene.");
            return;
        }

        // Check if the correct tool type is equipped for this building
        if (InventoryManager.Instance.currentEquippedTool != targetToolType)
        {
            Debug.Log($"Cannot upgrade here! This station only upgrades {targetToolType}s, but you have a {InventoryManager.Instance.currentEquippedTool} equipped.");
            return;
        }

        // Check if the tool is already maxed out
        if (InventoryManager.Instance.currentToolTier >= maxToolTier)
        {
            Debug.Log($"Your {targetToolType} is already at maximum tier!");
            return;
        }

        // Check current gold from the SQLite database
        float currentGold = DatabaseManager.Instance.GetTotalGold();

        if (currentGold >= upgradeCost)
        {
            // Deduct gold from SQLite
            bool success = DatabaseManager.Instance.DeductGold(upgradeCost);

            if (success)
            {
                // Increment the tool tier in InventoryManager
                InventoryManager.Instance.currentToolTier++;
                Debug.Log($"{targetToolType} Upgraded Successfully! New Tier: {InventoryManager.Instance.currentToolTier}. Remaining Gold: {DatabaseManager.Instance.GetTotalGold()}");
            }
        }
        else
        {
            Debug.Log($"Not enough gold! You have {currentGold} gold, but need {upgradeCost} gold.");
        }
    }

    /// <summary>
    /// Marks the player as in range and shows the upgrade prompt if assigned.
    /// </summary>
    /// <param name="other">Collider entering the upgrade trigger</param>
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = true;
            if (interactPrompt != null) interactPrompt.SetActive(true);
        }
    }

    /// <summary>
    /// Marks the player as out of range and hides the upgrade prompt if assigned.
    /// </summary>
    /// <param name="other">Collider exiting the upgrade trigger</param>
    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;
            if (interactPrompt != null) interactPrompt.SetActive(false);
        }
    }
}