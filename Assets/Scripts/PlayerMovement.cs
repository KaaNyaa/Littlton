using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Handles 2D player movement, dashing, interaction range tracking, rebind override loading,
/// and hooks used by automated movement tests.
/// </summary>
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 5f;
    public Rigidbody2D rb;

    [Header("Dash Settings")]
    public float dashSpeed = 20f;
    public float dashDuration = 0.2f;
    public float dashCooldown = 3f;

    private Vector2 movement;
    private bool isDashing = false;
    private bool canDash = true;

    private Interactable currentInteractable;

    [Header("Input & Rebinding")]
    public PlayerInput playerInput;

    /// <summary>
    /// Caches the PlayerInput component reference if not already assigned in the Inspector.
    /// </summary>
    private void Awake()
    {
        if (playerInput == null)
        {
            playerInput = GetComponent<PlayerInput>();
        }
    }

    /// <summary>
    /// Loads persisted keybind overrides into the PlayerInput action asset when enabled.
    /// </summary>
    private void OnEnable()
    {
        if (playerInput != null && playerInput.actions != null)
        {
            KeybindRebindService.LoadOverrides(playerInput.actions);
        }
    }

    /// <summary>
    /// Receives directional movement input from Unity's Input System.
    /// </summary>
    /// <param name="value">Input value containing a 2D movement vector</param>
    public void OnMove(InputValue value)
    {
        movement = value.Get<Vector2>();
    }

    /// <summary>
    /// Starts a dash when the dash input is pressed, off cooldown, and a movement direction is held.
    /// </summary>
    /// <param name="value">Input value representing the dash button state</param>
    public void OnDash(InputValue value)
    {
        // Only trigger the dash if button is pressed and cooldown is over
        if (value.isPressed && canDash && !isDashing && movement != Vector2.zero)
        {
            StartCoroutine(Dash());
        }
    }

    /// <summary>
    /// Executes a timed dash burst followed by a cooldown period before dashing is available again.
    /// </summary>
    private IEnumerator Dash()
    {
        canDash = false;
        isDashing = true;

        float originalSpeed = moveSpeed;

        // Dash duration
        yield return new WaitForSeconds(dashDuration);

        isDashing = false;

        // Wait for cooldown
        yield return new WaitForSeconds(dashCooldown);
        canDash = true;
        Debug.Log("Dash Ready");
    }

    /// <summary>
    /// Advances the Rigidbody2D position during the fixed physics step using dash or normal speed.
    /// </summary>
    void FixedUpdate()
    {
        if (isDashing)
        {
            // Apply high velocity in the direction the player is currently moving
            rb.MovePosition(rb.position + movement.normalized * dashSpeed * Time.fixedDeltaTime);
        }
        else
        {
            // Normal movement
            rb.MovePosition(rb.position + movement * moveSpeed * Time.fixedDeltaTime);
        }
    }

    /// <summary>
    /// Tracks an Interactable object when the player enters its 2D trigger and logs its prompt.
    /// </summary>
    /// <param name="other">Collider entering the players trigger</param>
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent(out Interactable interactable))
        {
            currentInteractable = interactable;
            Debug.Log(currentInteractable.interactMessage);
        }
    }

    /// <summary>
    /// Clears the tracked Interactable when exiting its 2D trigger.
    /// </summary>
    /// <param name="other">Collider exiting the players trigger</param>
    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.TryGetComponent(out Interactable interactable))
        {
            if (currentInteractable == interactable)
            {
                currentInteractable = null;
            }
        }
    }

    /// <summary>
    /// Triggers interaction on the current Interactable when the interact input is pressed.
    /// </summary>
    /// <param name="value">Input value representing the interact button state</param>
    public void OnInteract(InputValue value)
    {
        if (value.isPressed && currentInteractable != null)
        {
            currentInteractable.Interact();
        }
    }

    [Header("Testing Override")]
    [Tooltip("Check this if you want to bypass standard Input System components for automated testing.")]
    public bool useAutomation = false;
    private Vector2 automatedMovement;
    private bool automatedDashRequested;

    /// <summary>
    /// Sets the active movement vector directly from automated test scripts.
    /// </summary>
    /// <param name="newMovement">Simulated 2D movement direction vector</param>
    public void SetAutomatedMovement(Vector2 newMovement)
    {
        movement = newMovement;
    }

    /// <summary>
    /// Triggers a dash from automated test scripts if dash is ready and movement is non-zero.
    /// </summary>
    public void TriggerAutomatedDash()
    {
        // Copies the logic inside OnDash
        if (canDash && !isDashing && movement != Vector2.zero)
        {
            StartCoroutine(Dash());
        }
        else
        {
            Debug.Log("Automated Dash ignored: Cooldown active or zero movement vector.");
        }
    }
}
