using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System;
using Random = UnityEngine.Random;

/// <summary>
/// Handles player sleep interaction near a bed trigger, screen fades,
/// overnight gold generation, and world respawn state updates.
/// </summary>
public class BedTrigger : MonoBehaviour
{
    // Keeping the event for triggering sounds and events later
    public static event Action OnPlayerSlept;

    // Tracks whether the player collider is currently inside the bed's trigger box.
    private bool playerInRange = false;

    /// <summary>
    /// Listens for the interact key while the player is within range of the bed.
    /// </summary>
    private void Update()
    {
        // Only sleep if the player is near and presses 'E'
        if (playerInRange && Keyboard.current.eKey.wasPressedThisFrame)
        {
            StartCoroutine(SleepSequence());
        }
    }

    /// <summary>
    /// Fades out the screen, calculates overnight income, flags world respawns, notifies listeners, and fades back in.
    /// </summary>
    private IEnumerator SleepSequence()
    {
        // Fade screen to black.
        yield return StartCoroutine(SceneChanger.Instance.FadeOut());

        // Pause for the "Time Passing" feel
        yield return new WaitForSeconds(3f);

        // Overnight Income Calculation
        CalculateOvernightIncome();

        // Update the Master Switch in the Database
        if (DatabaseManager.Instance != null)
        {
            DatabaseManager.Instance.needsRespawn = true;
        }

        // Fire the event (kept incase of health/stamina regeneration. may scrap later)
        OnPlayerSlept?.Invoke();

        // Un-Black out the screen
        yield return StartCoroutine(SceneChanger.Instance.FadeIn());

        Debug.Log("Morning! The world has been reset.");
    }

    /// <summary>
    /// Computes overnight yield using G = x * (y + r) and deposits the gold into the database.
    /// </summary>
    private void CalculateOvernightIncome()
    {
        if (DatabaseManager.Instance == null) return;

        // Formula: G = x * (y + r)
        int x = 1;                              // Tool level (hardcoded for now)
        int y = 5;                              // Base resource yield (hardcoded for testing)
        int r = Random.Range(4, 9);             // Random number between 4 and 8 (inclusive)

        int gatheredResources = x * (y + r);

        // Convert gathered resources into gold (1 resource = 1 gold, adjust as needed)
        float earnedGold = gatheredResources;

        // Add gold to database using existing method
        DatabaseManager.Instance.AddGold(earnedGold);

        // Persist earned gold to the active save database.
        Debug.Log($"[Sleep Income] Gathered Resources (G): {gatheredResources} (x={x}, y={y}, r={r}). Added {earnedGold} Gold to inventory!");
    }

    /// <summary>
    /// Marks the player as eligible to interact when entering the 2D trigger.
    /// </summary>
    /// <param name="other">Collider entering the bed trigger.</param>
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player")) playerInRange = true;
    }

    /// <summary>
    /// Clears player interaction eligibility when leaving the 2D trigger.
    /// </summary>
    /// <param name="other">Collider exiting the bed trigger.</param>
    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player")) playerInRange = false;
    }
}