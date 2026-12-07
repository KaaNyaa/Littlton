using UnityEngine;
using UnityEngine.InputSystem;

public class PauseMenu : MonoBehaviour
{
    public GameObject pauseMenuUI; // Drag Pause Menu Panel here
    public GameObject keybindMenuUI; // Drag Keybindings Sub-Panel here
    public static bool isPaused = false;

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

    public void QuitGame()
    {
        Debug.Log("Quitting game...");
        Application.Quit(); // Only works in the actual .exe build
    }
}