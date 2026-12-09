using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Cycles between Axe and Pickaxe tools on mouse scroll when unpaused, updates the
/// HUD tool icon and synchronizes the active tool with InventoryManager.
/// </summary>
public class ToolController : MonoBehaviour
{
    public ToolType currentTool = ToolType.Axe;

    [Header("UI References")]
    public Image toolIconDisplay; // 'Icon' child Image component
    public Sprite axeSprite;      // Axe artwork
    public Sprite pickaxeSprite;  // Pickaxe artwork

    /// <summary>
    /// Synchronizes the initial equipped tool with InventoryManager and refreshes the HUD icon.
    /// </summary>
    void Start()
    {
        SyncWithInventory();
        UpdateToolUI();
    }

    /// <summary>
    /// Listens for mouse scroll wheel input while unpaused to toggle between tools.
    /// </summary>
    void Update()
    {
        // Don't scroll through tools if the game is paused!
        if (PauseMenu.isPaused) return;

        // Get the scroll wheel vector from the New Input System
        Vector2 scrollValue = Mouse.current.scroll.ReadValue();

        if (scrollValue.y != 0f)
        {
            // Scrolled Up or Down -> Switch Tool
            SwitchTool();
        }
    }

    /// <summary>
    /// Toggles currentTool between Axe and Pickaxe, updates InventoryManager and HUD and logs the change.
    /// </summary>
    void SwitchTool()
    {
        // Toggle between the two tools
        if (currentTool == ToolType.Axe)
        {
            currentTool = ToolType.Pickaxe;
        }
        else
        {
            currentTool = ToolType.Axe;
        }

        SyncWithInventory();
        UpdateToolUI();
        Debug.Log("Equipped Tool: " + currentTool);
    }

    /// <summary>
    /// Pushes the currently selected tool type into InventoryManager if available.
    /// </summary>
    void SyncWithInventory()
    {
        // Tell the global InventoryManager what tool is currently active
        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.currentEquippedTool = currentTool;
        }
    }

    /// <summary>
    /// Updates the HUD tool icon sprite to match currentTool.
    /// </summary>
    void UpdateToolUI()
    {
        if (toolIconDisplay == null) return;

        // Swap the sprite on HUD
        if (currentTool == ToolType.Axe)
        {
            toolIconDisplay.sprite = axeSprite;
        }
        else if (currentTool == ToolType.Pickaxe)
        {
            toolIconDisplay.sprite = pickaxeSprite;
        }
    }
}