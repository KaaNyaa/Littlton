using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Handles 2D doorway transistions either automatically (edge of screen) 
/// or manually when pressing E
/// </summary>
public class DoorTrigger : MonoBehaviour
{
    public string targetScene;
    [Tooltip("If checked, walking into the trigger will teleport immediately.")]
    public bool isAutomatic = false;

    // Tracks whether the player collider is currently within range of this door trigger
    private bool canEnter = false;

    /// <summary>
    /// Checks for the E interact key press when the door is manual and the player is in zone.
    /// </summary>
    private void Update()
    {
        // Only listen for 'E' if it's NOT an automatic door
        if (!isAutomatic && canEnter && Keyboard.current.eKey.wasPressedThisFrame)
        {
            EnterDoor();
        }
    }

    /// <summary>
    /// Enables entry when the player enters the trigger, immediately transitioning.
    /// </summary>
    /// <param name="other"></param>
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            canEnter = true;

            // Trigger immediate scene transition for automatic doors without waiting for a key press.
            if (isAutomatic)
            {
                EnterDoor();
            }
        }
    }

    /// <summary>
    /// Revokes entry eligibility when the player leaves the door trigger.
    /// </summary>
    /// <param name="other">Collider exiting the doorway trigger</param>
    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player")) canEnter = false;
    }

    /// <summary>
    /// Transitions to the configured targetScene using SceneChanger.
    /// </summary>
    private void EnterDoor()
    {
        SceneChanger.Instance.MoveToScene(targetScene);
    }
}