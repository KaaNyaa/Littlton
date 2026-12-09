using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Sort directions supported when ordering inventory items alphabetically
/// </summary>
public enum InventorySortOrder
{
    AlphabeticalAscending,
    AlphabeticalDescending
}

/// <summary>
/// Pure query helpers for sorting inventory items, matching searching terms
/// and resolving matching slot indices for UI highlighting or filtering.
/// </summary>
public static class InventoryQuery
{
    /// <summary>
    /// Returns a new list of non null inventory items ordered case insensitively by items name.
    /// </summary>
    /// <param name="items">Soruce sequance of inventory items to sort</param>
    /// <param name="sortOrder">Ascending or descending alphabetical sort direction.</param>
    /// <returns>Sorted list of valid items, or an empty list if <paramref name="items"/> is null</returns>
    public static List<InventoryItem> SortAlphabetically(
        IEnumerable<InventoryItem> items,
        InventorySortOrder sortOrder = InventorySortOrder.AlphabeticalAscending)
    {
        if (items == null)
        {
            return new List<InventoryItem>();
        }

        // Filter out null entries so null item references cannot cause downstream issues.
        IEnumerable<InventoryItem> validItems = items.Where(i => i != null);

        if (sortOrder == InventorySortOrder.AlphabeticalDescending)
        {
            return validItems
                .OrderByDescending(i => i.ItemName ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        return validItems
            .OrderBy(i => i.ItemName ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>
    /// Checks whether an items name contains the trimmed search query using a case insensitive match.
    /// </summary>
    /// <param name="item">Inventory item to evaluate</param>
    /// <param name="searchQuery">Search string entered by the user</param>
    /// <returns>True when both inputs are not empty and the item name matches. else False</returns>
    public static bool MatchesSearch(InventoryItem item, string searchQuery)
    {
        if (item == null || string.IsNullOrEmpty(item.ItemName))
        {
            return false;
        }

        // Treat whitespace only queries as non matching rather than matching everything.
        if (string.IsNullOrWhiteSpace(searchQuery))
        {
            return false;
        }

        string normalizedQuery = searchQuery.Trim();
        return item.ItemName.IndexOf(normalizedQuery, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    /// <summary>
    /// Collects the zero based indices of ordered inventory items that match <paramref name="searchQuery"/>.
    /// </summary>
    /// <param name="orderedItems">Ordered list of inventory slots to scan</param>
    /// <param name="searchQuery">Search string used to match item names</param>
    /// <returns>Set of matching slot indices, or an empty set if the list or query is empty</returns>
    public static HashSet<int> GetMatchingSlotIndices(
        IList<InventoryItem> orderedItems,
        string searchQuery)
    {
        HashSet<int> matchingIndices = new HashSet<int>();

        if (orderedItems == null || string.IsNullOrWhiteSpace(searchQuery))
        {
            return matchingIndices;
        }

        for (int i = 0; i < orderedItems.Count; i++)
        {
            if (MatchesSearch(orderedItems[i], searchQuery))
            {
                matchingIndices.Add(i);
            }
        }

        return matchingIndices;
    }
}