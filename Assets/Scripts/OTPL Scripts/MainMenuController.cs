using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Controls main menu navigation, save slot validation, and game initialization flows.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    [Header("UI Groups")]
    [SerializeField] private GameObject pressAnyKeyGroup;
    [SerializeField] private GameObject menuButtonsGroup;
    [SerializeField] private GameObject newGameMenu;

    [Header("Load Menu Settings")]
    [SerializeField] private GameObject loadGameMenu;
    [SerializeField] private Button[] loadButtons;

    // Tracks whether the initial "Press Any Key" screen has been dismissed.
    private bool menuOpened = false;

    /// <summary>
    /// Listens for initial keyboard or mouse input while on the title prompt screen.
    /// </summary>
    void Update()
    {
        if (!menuOpened)
        {
            // Check if any key on the keyboard was pressed
            // OR if any mouse button was clicked
            if (Keyboard.current.anyKey.wasPressedThisFrame ||
                Mouse.current.leftButton.wasPressedThisFrame ||
                Mouse.current.rightButton.wasPressedThisFrame)
            {
                OpenMenu();
            }
        }
    }

    /// <summary>
    /// Transitions from the initial prompt screen to the main menu options.
    /// </summary>
    public void OpenMenu()
    {
        menuOpened = true;
        pressAnyKeyGroup.SetActive(false);
        menuButtonsGroup.SetActive(true);
        newGameMenu.SetActive(false);
    }

    /// <summary>
    /// Hides the primary menu buttons and display the new game save slot.
    /// </summary>
    public void OpenNewGameMenu()
    {
        menuButtonsGroup.SetActive(false);
        newGameMenu.SetActive(true);
    }

    /// <summary>
    /// Returns from the new game sub-menu back to the primary main menu buttons.
    /// </summary>
    public void BackToMain()
    {
        newGameMenu.SetActive(false);
        menuButtonsGroup.SetActive(true);
    }

    /// <summary>
    /// Logs a shutdown message and exits the application.
    /// </summary>
    public void QuitGame()
    {
        Debug.Log("Quitting Game...");
        Application.Quit();
    }

    /// <summary>
    /// Opens the load game panel and enables or disables each slot button based on save file existence.
    /// </summary>
    public void OpenLoadMenu()
    {
        menuButtonsGroup.SetActive(false);
        loadGameMenu.SetActive(true);

        // Check each slot to see if the file exists
        for (int i = 0; i < loadButtons.Length; i++)
        {
            int slotNum = i + 1;
            string path = Path.Combine(Application.persistentDataPath, $"SaveSlot_{slotNum}.db");

            if (File.Exists(path))
            {
                loadButtons[i].interactable = true;
            }
            else
            {
                loadButtons[i].interactable = false; // Grays out the button
            }
        }
    }

    /// <summary>
    /// Creates a new database in the chosen save slot and transitions scenes to the main world of game.
    /// </summary>
    /// <param name="slot">The 1 save slot index to overwrite and create</param>
    public void StartNewGame(int slot)
    {
        // Setup DB for selected slot and wipe any previous data (if true)
        DatabaseManager.Instance.Initialize(slot, true);

        // Change the scene.
        SceneChanger.Instance.MoveToScene("World");
    }

    /// <summary>
    /// Loads an existing database from the chosen save slot and transitions scenes to the main world of game.
    /// </summary>
    /// <param name="slot"></param>
    public void LoadExistingGame(int slot)
    {
        // Open the existing database for the selected slot without wiping data
        DatabaseManager.Instance.Initialize(slot, false);

        // Change the scene.
        SceneChanger.Instance.MoveToScene("World");
    }
}