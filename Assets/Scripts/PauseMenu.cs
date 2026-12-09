using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Controls game pause state, time scaling, pause/keybind menu visibility and quitting.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    public GameObject pauseMenuUI; // Drag Pause Menu Panel here
    public GameObject keybindMenuUI; // Drag Keybindings Sub-Panel here
    public static bool isPaused = false;

    /// <summary>
    /// Toggles between paused and resumed states when Escape is pressed on the keyboard.
    /// </summary>
    void Update()
    {
        // Listen for the Escape key safely
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (isPaused)
                Resume();
            else
                Pause();
        }
    }

    /// <summary>
    /// Hides the pause and keybind panels, restores normal time scale and marks the game unpaused.
    /// </summary>
    public void Resume()
    {
        if (keybindMenuUI != null)
        {
            keybindMenuUI.SetActive(false);
        }

        pauseMenuUI.SetActive(false);
        Time.timeScale = 1f; // Resumes game physics/animations
        Debug.Log("I AM BEING CLICKED");
        isPaused = false;
    }

    /// <summary>
    /// Displays the pause panel, ensures the keybind sub-panel is closed, freezes time
	/// and marks the game as paused.
    /// </summary>
    public void Pause()
    {
        pauseMenuUI.SetActive(true);
        if (keybindMenuUI != null)
        {
            keybindMenuUI.SetActive(false);
        }

        Time.timeScale = 0f; // Freezes the game world
        isPaused = true;
    }

    /// <summary>
    /// Opens the keybind sub-panel and hides the main pause menu panel.
    /// </summary>
    public void OpenKeybindMenu()
    {
        if (keybindMenuUI != null)
        {
            keybindMenuUI.SetActive(true);
        }

        if (pauseMenuUI != null)
        {
            pauseMenuUI.SetActive(false);
        }
    }

    /// <summary>
    /// Closes the keybind sub-panel and returns to the main pause menu panel.
    /// </summary>
    public void CloseKeybindMenu()
    {
        if (keybindMenuUI != null)
        {
            keybindMenuUI.SetActive(false);
        }

        if (pauseMenuUI != null)
        {
            pauseMenuUI.SetActive(true);
        }
    }

    /// <summary>
    /// Logs a quit message and requests application exit (effective in built executables).
    /// </summary>
    public void QuitGame()
    {
        Debug.Log("Quitting game...");
        Application.Quit(); // Only works in the actual .exe build
    }
}