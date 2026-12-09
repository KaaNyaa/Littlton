using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Detects when the player enters a trigger zone in 2D or 3D, toggles a prompt indicator
/// and opens the cheat terminal UI when Z is pressed while in range.
/// </summary>
public class SecretTerminalTrigger : MonoBehaviour
{
    [Header("Interaction")]
    public string playerTag = "Player";
    public GameObject promptIndicator;
    public CheatTerminalUI cheatTerminalUI;

    // True while a collider matching playerTag is inside the trigger area.
    private bool _playerInRange = false;

    /// <summary>
    /// Ensures the prompt indicator starts hidden whenever the trigger component is enabled.
    /// </summary>
    private void OnEnable()
    {
        if (promptIndicator != null)
        {
            promptIndicator.SetActive(false);
        }
    }

    /// <summary>
    /// Listens for the Z key while the player is in range to open the cheat terminal.
    /// </summary>
    private void Update()
    {
        if (!_playerInRange || Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.zKey.wasPressedThisFrame && cheatTerminalUI != null)
        {
            cheatTerminalUI.OpenTerminal();
        }
    }

    /// <summary>
    /// Marks the player as in range and shows the prompt indicator when entering a 2D trigger.
    /// </summary>
    /// <param name="other">2D collider entering the trigger volume</param>
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag(playerTag))
        {
            _playerInRange = true;
            if (promptIndicator != null)
            {
                promptIndicator.SetActive(true);
            }
        }
    }

    /// <summary>
    /// Marks the player as out of range and hides the prompt indicator when exiting a 2D trigger.
    /// </summary>
    /// <param name="other">2D collider exiting the trigger volume</param>
    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag(playerTag))
        {
            _playerInRange = false;
            if (promptIndicator != null)
            {
                promptIndicator.SetActive(false);
            }
        }
    }

    /// <summary>
    /// Marks the player as in range and shows the prompt indicator when entering a 3D trigger.
    /// </summary>
    /// <param name="other">3D collider entering the trigger volume</param>
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(playerTag))
        {
            _playerInRange = true;
            if (promptIndicator != null)
            {
                promptIndicator.SetActive(true);
            }
        }
    }

    /// <summary>
    /// Marks the player as out of range and hides the prompt indicator when exiting a 3D trigger.
    /// </summary>
    /// <param name="other">3D collider exiting the trigger volume</param>
    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag(playerTag))
        {
            _playerInRange = false;
            if (promptIndicator != null)
            {
                promptIndicator.SetActive(false);
            }
        }
    }
}