using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

/// <summary>
/// Serializable data entry defining an item or tool assigned to a toolbar slot.
/// </summary>
[System.Serializable]
public struct ToolbarItem
{
    public string itemName;
    public ToolType toolType;
    public Sprite iconSprite;
}

/// <summary>
/// Manages hotbar slot selection via mouse scroll wheel or number keys (1-9),
/// updates slot visuals and synchronizes the active equipped tool with InventoryManager.
/// </summary>
public class ToolbarController : MonoBehaviour
{
    [Header("Toolbar Configuration")]
    public List<ToolbarItem> toolbarItems = new List<ToolbarItem>();
    public List<ToolbarSlot> uiSlots = new List<ToolbarSlot>();

    // Zero based index of the currently selected toolbar slot.
    private int selectedIndex = 0;

    /// <summary>
    /// Initializes toolbar slot visuals and syncs the default selected tool on start.
    /// </summary>
    void Start()
    {
        UpdateToolbarUI();
    }

    /// <summary>
    /// Polls mouse wheel scrolling and number keys when unpaused to cycle or select toolbar slots.
    /// </summary>
    void Update()
    {
        if (PauseMenu.isPaused) return;

        // Mouse Scroll Wheel Input
        Vector2 scrollValue = Mouse.current.scroll.ReadValue();
        if (scrollValue.y > 0f)
        {
            selectedIndex = (selectedIndex - 1 + uiSlots.Count) % uiSlots.Count;
            UpdateToolbarUI();
        }
        else if (scrollValue.y < 0f)
        {
            selectedIndex = (selectedIndex + 1) % uiSlots.Count;
            UpdateToolbarUI();
        }

        // Number Key Inputs (1, 2, 3...)
        for (int i = 0; i < uiSlots.Count; i++)
        {
            if (i < 9 && Keyboard.current[Key.Digit1 + i].wasPressedThisFrame)
            {
                selectedIndex = i;
                UpdateToolbarUI();
                break;
            }
        }
    }

    /// <summary>
    /// Updates each UI slot's icon and selection state, then syncs the active tool to InventoryManager.
    /// </summary>
    void UpdateToolbarUI()
    {
        for (int i = 0; i < uiSlots.Count; i++)
        {
            bool isSelected = (i == selectedIndex);

            // If this slot has an item configured, show its icon.
            Sprite iconToDisplay = (i < toolbarItems.Count) ? toolbarItems[i].iconSprite : null;

            uiSlots[i].SetSlot(iconToDisplay, isSelected);
        }

        // Sync active tool to InventoryManager
        if (selectedIndex < toolbarItems.Count && InventoryManager.Instance != null)
        {
            InventoryManager.Instance.currentEquippedTool = toolbarItems[selectedIndex].toolType;
            Debug.Log($"Equipped Tool: {toolbarItems[selectedIndex].itemName} ({toolbarItems[selectedIndex].toolType})");
        }
        else if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.currentEquippedTool = ToolType.None;
            Debug.Log("Equipped Tool: None (Empty Slot)");
        }
    }
}