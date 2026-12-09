using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Persistent singleton UI controller managing the 24-slot inventory grid, search highlighting,
/// alphabetical sorting, gold display and cursor/time state while the inventory is open.
/// </summary>
public class PlayerUIController : MonoBehaviour
{
    private bool _isInventoryOpen = false;
    private InventorySortOrder _currentSortOrder = InventorySortOrder.AlphabeticalAscending;

    [Header("UI References")]
    public GameObject inventoryPanel;
    public Transform itemGrid;
    public GameObject itemSlotPrefab;
    public TMP_InputField searchField;
    public TextMeshProUGUI sortButtonLabel;

    [Header("Search Highlight Settings")]
    public Color normalSlotColor = new Color(0.32f, 0.32f, 0.32f, 1f);
    public Color matchHighlightColor = new Color(0.2f, 0.85f, 0.35f, 1f);

    [Header("Gold UI")]
    [Tooltip("Gold TextMeshPro UI element")]
    public TextMeshProUGUI goldText;

    public static PlayerUIController Instance;

    /// <summary>
    /// Enforces singleton uniqueness and keeps the UI Canvas persistent across scene transitions.
    /// </summary>
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            // This ensures the Canvas doesn't disappear when you go into the house
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            // If a second UI exists, kill it so we only have one
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Subscribes to search input changes and syncs the sort button label when enabled.
    /// </summary>
    private void OnEnable()
    {
        if (searchField != null)
        {
            searchField.onValueChanged.AddListener(OnSearchChanged);
        }
        UpdateSortButtonLabel();
    }

    /// <summary>
    /// Unsubscribes from search input events when disabled.
    /// </summary>
    private void OnDisable()
    {
        if (searchField != null)
        {
            searchField.onValueChanged.RemoveListener(OnSearchChanged);
        }
    }

    /// <summary>
    /// Maps an inventory item name to its UI sprite icon.
    /// </summary>
    [System.Serializable]
    public class ItemVisualData
    {
        public string itemName;
        public Sprite itemIcon;
    }

    public List<ItemVisualData> itemDatabase;

    /// <summary>
    /// Toggles the inventory panel when Tab or I is pressed on the keyboard.
    /// </summary>
    void Update()
    {
        bool tabPressed = Keyboard.current.tabKey.wasPressedThisFrame;
        bool iPressed = Keyboard.current.iKey.wasPressedThisFrame;

        if (tabPressed || iPressed)
        {
            ToggleInventory();
        }
    }

    /// <summary>
    /// Opens or closes the inventory panel, updates cursor visibility/lock state and time scale
	/// and refreshes displayed items when opened.
    /// </summary>
    public void ToggleInventory()
    {
        _isInventoryOpen = !_isInventoryOpen;
        if (inventoryPanel != null)
        {
            inventoryPanel.SetActive(_isInventoryOpen);
        }

        // Handle Mouse Cursor
        if (_isInventoryOpen)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 0f; // Pause game while looking at SQL data
            string currentSearch = searchField != null ? searchField.text : "";
            RefreshUI(currentSearch);
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            Time.timeScale = 1f;
        }
    }

    /// <summary>
    /// Refreshes the inventory grid whenever the search field text changes.
    /// </summary>
    /// <param name="input">Current search unput string</param>
    public void OnSearchChanged(string input)
    {
        RefreshUI(input);
    }

    /// <summary>
    /// Flips between ascending and descending alphabetical sorting, updates the button label
	/// and refreshes the inventory grid.
    /// </summary>
    public void ToggleSortOrder()
    {
        _currentSortOrder = _currentSortOrder == InventorySortOrder.AlphabeticalAscending
            ? InventorySortOrder.AlphabeticalDescending
            : InventorySortOrder.AlphabeticalAscending;

        UpdateSortButtonLabel();
        string currentSearch = searchField != null ? searchField.text : "";
        RefreshUI(currentSearch);
    }

    /// <summary>
    /// Updates the sort toggle label text to reflect the active sort direction.
    /// </summary>
    private void UpdateSortButtonLabel()
    {
        if (sortButtonLabel == null)
        {
            return;
        }

        sortButtonLabel.text = _currentSortOrder == InventorySortOrder.AlphabeticalAscending
            ? "A - Z"
            : "Z - A";
    }

    /// <summary>
    /// Rebuilds the 24-slot inventory grid from SQLite items, applies search highlights
	/// and updates the gold readout.
    /// </summary>
    /// <param name="search">Optional search query used to highlight matching item slots</param>
    public void RefreshUI(string search = "")
    {
        // Refresh the Gold Display from the Database
        RefreshGoldDisplay();

        // Clear everything out
        if (itemGrid != null)
        {
            foreach (Transform child in itemGrid) { Destroy(child.gameObject); }
        }

        // --- SAFETY CHECK FOR TESTING ---
        if (DatabaseManager.Instance == null || itemGrid == null || itemSlotPrefab == null) return;

        var items = DatabaseManager.Instance.GetInventoryItems("", false, _currentSortOrder)
            .Where(i => i.Quantity > 0)
            .ToList();

        HashSet<int> matchingIndices = InventoryQuery.GetMatchingSlotIndices(items, search);
        int totalSlots = 24;

        // This loop runs 24 times to fill the grid
        for (int i = 0; i < totalSlots; i++)
        {
            GameObject slot = Instantiate(itemSlotPrefab, itemGrid);

            // Find components safely
            Image slotBackground = slot.transform.Find("SlotBackground")?.GetComponent<Image>();
            Image iconImage = slot.transform.Find("ItemIcon")?.GetComponent<Image>();
            TextMeshProUGUI countText = slot.GetComponentInChildren<TextMeshProUGUI>();

            bool isMatch = matchingIndices.Contains(i);
            if (slotBackground != null)
            {
                slotBackground.color = isMatch ? matchHighlightColor : normalSlotColor;
            }

            // If we have an item for this index, show it
            if (i < items.Count && iconImage != null)
            {
                var item = items[i];
                Debug.Log("UI is drawing item: '" + item.ItemName + "'");
                ItemVisualData visualData = itemDatabase.Find(x => x.itemName == item.ItemName);

                if (visualData != null)
                {
                    iconImage.sprite = visualData.itemIcon;
                    iconImage.enabled = true;
                }
                if (countText != null) countText.text = "x" + item.Quantity;
            }
            else
            {
                // Creates the "empty" look for the other 23 slots
                if (iconImage != null) iconImage.enabled = false;
                if (countText != null) countText.text = "";
            }
        }
    }

    /// <summary>
    /// Updates the gold readout text from the persisted total gold value in DatabaseManager.
    /// </summary>
    public void RefreshGoldDisplay()
    {
        if (goldText != null && DatabaseManager.Instance != null)
        {
            float totalGold = DatabaseManager.Instance.GetTotalGold();
            goldText.text = $"Gold: {totalGold:N0}";
        }
    }
}