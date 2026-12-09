using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Handles selling gathered Wood and Stone resources at a shop counter when the player
/// is in range and presses E, updating SQLite persistence and refreshing the UI.
/// </summary>
public class MerchantCounter : MonoBehaviour
{
    [Header("Settings")]
    public float woodValue = 5f;
    public float stoneValue = 10f;

    [Header("UI")]
    public GameObject interactPrompt;

    // True while a Player tagged collider overlaps this merchant trigger.
    private bool playerInRange = false;

    /// <summary>
    /// Polls for the E key press while the player is in range to trigger resource sales.
    /// </summary>
    void Update()
    {
        if (playerInRange && Keyboard.current.eKey.wasPressedThisFrame)
        {
            SellItems();
        }
    }
    /// <summary>
    /// Calculates total gold for available Wood and Stone, clears sold items in SQLite,
	/// adds earned gold, and refreshes the player UI.
    /// </summary>
    private void SellItems()
    {
        // Get current counts from Database
        int woodCount = DatabaseManager.Instance.GetItemCount("Wood");
        int stoneCount = DatabaseManager.Instance.GetItemCount("Stone");

        if (woodCount <= 0 && stoneCount <= 0)
        {
            Debug.Log("You have nothing to sell!");
            return;
        }

        // Calculate Total Gold
        float totalEarned = (woodCount * woodValue) + (stoneCount * stoneValue);

        // Update Database
        DatabaseManager.Instance.ProcessSale(0);

        // Save the gold to the persistent PlayerStats table
        DatabaseManager.Instance.AddGold(totalEarned);

        // Refresh UI
        // Clears the x0 icons and updates the inventory view
        PlayerUIController.Instance.RefreshUI("");

        Debug.Log($"Sold everything for {totalEarned} gold! Current Total: {DatabaseManager.Instance.GetTotalGold()}");
    }

    /// <summary>
    /// Marks the player as in range and displays the interaction prompt if assigned.
    /// </summary>
    /// <param name="other">Collider entering the merchant counter trigger</param>
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = true;
            if (interactPrompt != null) interactPrompt.SetActive(true);
        }
    }

    /// <summary>
    /// Marks the player as out of range and hides the interaction prompt if assigned.
    /// </summary>
    /// <param name="other">Collider exiting the merchant counter trigger</param>
    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;
            if (interactPrompt != null) interactPrompt.SetActive(false);
        }
    }
}