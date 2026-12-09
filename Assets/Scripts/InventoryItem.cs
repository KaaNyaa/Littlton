using System;

/// <summary>
/// Serializable data model representing a single item entry in the players inventory.
/// </summary>
[Serializable]
public class InventoryItem
{
    public int Id; // Primary Key
    public string ItemName;
    public int Quantity;
    public string Category;
    public string IconPath;
}
