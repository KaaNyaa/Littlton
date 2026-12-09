using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Persistent singleton managing in memory resource counts and the currently equipped tool
/// and tier across scene transitions.
/// </summary>
public class InventoryManager : MonoBehaviour
{
    // Global singleton instance preserved across scene loads.
    public static InventoryManager Instance { get; private set; }

    [Header("Inventory Data")]
    public Dictionary<string, int> resources = new Dictionary<string, int>();

    [Header("Equipment")]
    public ToolType currentEquippedTool = ToolType.None; // Uses standalone ToolType.cs enum
    public int currentToolTier = 1;                       // Default tool tier (Tier 1)

    /// <summary>
    /// Enforces singleton uniqueness, presists across scenes and seeds starting resource entries
    /// </summary>
    private void Awake()
    {
        // Destroy duplicate instances so only one InventoryManager remains active.
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Initialize with starting values
        if (!resources.ContainsKey("Wood")) resources.Add("Wood", 0);
        if (!resources.ContainsKey("Stone")) resources.Add("Stone", 0);

        // Testing purposes
        if (!resources.ContainsKey("Gold")) resources.Add("Gold", 500);
    }

    /// <summary>
    /// Adds a quantity delta to a named resource entry, creating the entry if it does not exist.
    /// </summary>
    /// <param name="resourceName">Key name of the resource to update</param>
    /// <param name="amount">Quantity to add to the current count</param>
    public void AddResource(string resourceName, int amount)
    {
        if (resources.ContainsKey(resourceName))
        {
            resources[resourceName] += amount;
            Debug.Log($"Inventory Updated: {resourceName} = {resources[resourceName]}");
        }
        else
        {
            resources.Add(resourceName, amount);
        }
    }
}