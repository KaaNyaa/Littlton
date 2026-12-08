using System.Collections;
using UnityEngine;

/// <summary>
/// Drives an automated movement and dash sequence against a PlayerMovement component
/// to verify direction/diagonal travel, dash cooldowns, and state resets.
/// </summary>
public class AutomatedMovementTester : MonoBehaviour
{
    [Header("References")]
    public PlayerMovement playerMovement;
    // Cached Rigidbody2D on the player used to capture and restore the starting position.
    private Rigidbody2D rb;

    [Header("Test Settings")]
    public bool isTesting = true;
    public float moveDuration = 2.0f;
    public float pauseDuration = 0.5f;

    [Header("Reset Settings")]
    // Initial world/physics position recorded at startup before automated movement begins.
    private Vector2 startPosition;

    /// <summary>
    /// Resolves references, records the initial position, and starts the automated test.
    /// </summary>
    void Start()
    {
        // Fall back to a PlayerMovement component to this GameObject if none was assigned.
        if (playerMovement == null)
        {
            playerMovement = GetComponent<PlayerMovement>();
        }

        if (playerMovement != null)
        {
            rb = playerMovement.GetComponent<Rigidbody2D>();
            startPosition = rb.position; // Capture initial placement in the scene
        }

        // Capture initial placement in the scene so each test cycle can reset properly.
        if (isTesting && playerMovement != null)
        {
            StartCoroutine(RunInfiniteMovementLoop());
        }
    }

    /// <summary>
    /// Repeatedly cycles through movement directions, dashes, cooldown checks, and state resets.
    /// </summary>
    IEnumerator RunInfiniteMovementLoop()
    {
        while (isTesting)
        {
            // Reset state before each run
            ResetPlayerState();
            yield return new WaitForSeconds(0.5f); // pause at start

            Debug.Log(" Starting Test Cycle. . . ");

            // Test moving right.
            SetMovement(new Vector2(1, 0));
            yield return new WaitForSeconds(moveDuration);

            // Test dashing right immediately after movement starts.
            TriggerDash();
            yield return new WaitForSeconds(0.5f);

            // Attempt a second dash while cooldown is active (No dash happens)
            Debug.Log("Testing: Dash on Cooldown (Is blocked)");
            TriggerDash();
            yield return new WaitForSeconds(1.0f);

            // Test diagonal movement up and right.
            SetMovement(new Vector2(1, 1).normalized);
            yield return new WaitForSeconds(moveDuration);

            // Test moving left.
            SetMovement(new Vector2(-1, 0));
            yield return new WaitForSeconds(moveDuration);

            // Stop movement before testing no input dash.
            SetMovement(Vector2.zero);
            yield return new WaitForSeconds(pauseDuration);

            // Attempt a dash with no movement inputs (No dash)
            TriggerDash();
            yield return new WaitForSeconds(1.0f);

            Debug.Log("Test Cycle Complete. Resetting position. . . ");
        }
    }

    /// <summary>
    /// Forwards a movement direction vector to the player controller.
    /// </summary>
    /// <param name="dir">Desired movement direction.</param>
    void SetMovement(Vector2 dir)
    {
        playerMovement.SetAutomatedMovement(dir);
    }

    /// <summary>
    /// Triggers an automated dash on the player controller.
    /// </summary>
    void TriggerDash()
    {
        playerMovement.TriggerAutomatedDash();
    }

    /// <summary>
    /// Clears active movement input, resets velocity, and returns the rigidbody to startPosition.
    /// </summary>
    void ResetPlayerState()
    {
        // Stop all automated movement inputs
        SetMovement(Vector2.zero);

        // Instantly teleport back to starting point
        if (rb != null)
        {
            rb.position = startPosition;

            // Clear momentum to avoid drifting
            rb.linearVelocity = Vector2.zero; 
        }
    }
}