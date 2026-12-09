using System;
using UnityEngine;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Data.Sqlite;
using System.Data;

/// <summary>
/// Manages the persistent SQLite save database across scenes, including schema setup,
/// inventory queries / updates, player gold tracking and admin PIN verification.
/// </summary>
public class DatabaseManager : MonoBehaviour
{
    // Singleton instance preserved across scene transitions.
    public static DatabaseManager Instance;

    // Flags whether respawnable world resources should refresh on the next cycle.
    public bool needsRespawn = false;

    // SQLite connection string pointing to the active save slot database file.
    private string _dbPath;

    /// <summary>
    /// Gets the active SQLite connection for the currently loaded save slot.
    /// </summary>
    public string DbPath => _dbPath;

    /// <summary>
    /// Enforces a single presistent DatabaseManager instance across scenes.
    /// </summary>
    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    /// <summary>
    /// Creates the SQLite database path for a save slot, optionally wiping prior save data
    /// and ensures required tables are created
    /// </summary>
    /// <param name="slotNumber">Save slot index used to name the database file</param>
    /// <param name="isNewGame">When true, deletes any existing save file for this slot</param>
    public void Initialize(int slotNumber, bool isNewGame)
    {
        string dbName = $"SaveSlot_{slotNumber}.db";
        string path = Path.Combine(Application.persistentDataPath, dbName);

        // Use URI=file: for consistency with modern SQLite wrappers
        _dbPath = "URI=file:" + path;

        if (isNewGame && File.Exists(path))
        {
            File.Delete(path);
            Debug.Log($"Wiped old save for Slot {slotNumber}");
        }

        CreateSchema();
        Debug.Log($"Database initialized for Slot {slotNumber}. Path: {_dbPath}");
    }

    /// <summary>
    /// Creates required Inventory and PlayerStats tables, seeds starting gold
    /// and ensures default admin PIN credentials exist.
    /// </summary>
    public void CreateSchema()
    {
        using (var connection = new SqliteConnection(_dbPath))
        {
            connection.Open();
            using (var command = connection.CreateCommand())
            {
                // Create Inventory table.
                command.CommandText = "CREATE TABLE IF NOT EXISTS Inventory (" +
                                      "id INTEGER PRIMARY KEY AUTOINCREMENT, " +
                                      "name TEXT UNIQUE, " +
                                      "quantity INTEGER, " +
                                      "category TEXT);";
                command.ExecuteNonQuery();

                // Create PlayerStats table to store persistent player state.
                command.CommandText = "CREATE TABLE IF NOT EXISTS PlayerStats (" +
                                      "id INTEGER PRIMARY KEY, " +
                                      "gold REAL);";
                command.ExecuteNonQuery();

                // Seed defualt starting gold at 500 if row 1 does not exist.
                command.CommandText = "INSERT OR IGNORE INTO PlayerStats (id, gold) VALUES (1, 500);";
                command.ExecuteNonQuery();
            }
        }
        // Ensure admin security table and defualt PIN hash are initialized alongside game tables.
        AdminSecurityService.EnsureDefaultPinConfigured(_dbPath);
        Debug.Log("Database initialized and Tables created!");
    }

    /// <summary>
    /// Verifies a candidate admin PIN against the salted hash stored in the active database.
    /// </summary>
    /// <param name="pin">Candidate PIN entered by the user</param>
    /// <returns>Ture if PIN matches, otherwise False</returns>
    public bool VerifyAdminPin(string pin)
    {
        return AdminSecurityService.VerifyPinAgainstDatabase(_dbPath, pin);
    }

    /// <summary>
    /// Inserts an inventory item if missing and increments its quantity by the given amount.
    /// </summary>
    /// <param name="itemName">Unique name of the inventory item</param>
    /// <param name="amount">Quantity to add</param>
    /// <param name="cat">Item category label</param>
    public void AddOrUpdateItem(string itemName, int amount, string cat)
    {
        using (var connection = new SqliteConnection(_dbPath))
        {
            connection.Open();
            using (var command = connection.CreateCommand())
            {
                // Ensure the item row exists first, the increment quantity in SQLite.
                command.CommandText = "INSERT OR IGNORE INTO Inventory (name, quantity, category) VALUES (@name, 0, @cat); " +
                                      "UPDATE Inventory SET quantity = quantity + @qty WHERE name = @name;";

                command.Parameters.Add(new SqliteParameter("@name", itemName));
                command.Parameters.Add(new SqliteParameter("@qty", amount));
                command.Parameters.Add(new SqliteParameter("@cat", cat));

                command.ExecuteNonQuery();
            }
        }
        Debug.Log($"Successfully saved {amount} {itemName} to SQL!");
    }

    /// <summary>
    /// Inserts an inventory item if missing and sets its quantity to a positive value
    /// </summary>
    /// <param name="itemName">Unique name of inventory item</param>
    /// <param name="quantity">Target quantity (clamped to zero or higher)</param>
    /// <param name="category">Item category label</param>
    public void SetItemQuantity(string itemName, int quantity, string category = "Resource")
    {
        // Clamp quantity so negative values cannot be written to inventory
        int clampedQuantity = Mathf.Max(0, quantity);
        using (var connection = new SqliteConnection(_dbPath))
        {
            connection.Open();
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "INSERT OR IGNORE INTO Inventory (name, quantity, category) VALUES (@name, 0, @cat); " +
                                      "UPDATE Inventory SET quantity = @qty WHERE name = @name;";

                command.Parameters.Add(new SqliteParameter("@name", itemName));
                command.Parameters.Add(new SqliteParameter("@qty", clampedQuantity));
                command.Parameters.Add(new SqliteParameter("@cat", category));

                command.ExecuteNonQuery();
            }
        }
        Debug.Log($"Set {itemName} quantity to {clampedQuantity} in SQL!");
    }

    /// <summary>
    /// Retrieves inventory items from SQLite with optional seach filtering and quantity / alphabetical sorting.
    /// </summary>
    /// <param name="searchFilter">Optional substring filter applied via InventoryQuery</param>
    /// <param name="sortByQuantity">When true, orders items by descending quantity instead of name</param>
    /// <param name="sortOrder">Alphabetical sort direction used when not sorting by quantity</param>
    /// <returns>Filtered and ordered list of inventory items</returns>
    public List<InventoryItem> GetInventoryItems(
        string searchFilter = "",
        bool sortByQuantity = false,
        InventorySortOrder sortOrder = InventorySortOrder.AlphabeticalAscending)
    {
        List<InventoryItem> items = new List<InventoryItem>();

        using (var connection = new SqliteConnection(_dbPath))
        {
            connection.Open();
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "SELECT name, quantity, category FROM Inventory;";
                using (IDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        items.Add(new InventoryItem
                        {
                            ItemName = reader.GetString(0),
                            Quantity = reader.GetInt32(1),
                            Category = reader.GetString(2)
                        });
                    }
                }
            }
        }

        // Apply search filtering in memory after reading rows from SQLite.
        if (!string.IsNullOrWhiteSpace(searchFilter))
        {
            items = items.Where(i => InventoryQuery.MatchesSearch(i, searchFilter)).ToList();
        }

        if (sortByQuantity)
        {
            return items.OrderByDescending(i => i.Quantity).ToList();
        }

        return InventoryQuery.SortAlphabetically(items, sortOrder);
    }

    /// <summary>
    /// Returns the stored quantity for a single inventory item by name, or 0 if not present.
    /// </summary>
    /// <param name="name">Exact item name to query</param>
    /// <returns>Current item quantity in inventory</returns>
    public int GetItemCount(string name)
    {
        int count = 0;
        using (var connection = new SqliteConnection(_dbPath))
        {
            connection.Open();
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "SELECT Quantity FROM Inventory WHERE name = @name";
                command.Parameters.AddWithValue("@name", name);

                var result = command.ExecuteScalar();
                if (result != null)
                {
                    count = System.Convert.ToInt32(result);
                }
            }
        }
        return count;
    }

    /// <summary>
    /// Clears sold resource quantities (wood and stone) in the Inventory table after selling.
    /// </summary>
    /// <param name="goldAmount">Gold value from selling passed by caller</param>
    public void ProcessSale(float goldAmount)
    {
        using (var connection = new SqliteConnection(_dbPath))
        {
            connection.Open();
            using (var command = connection.CreateCommand())
            {
                // Reset Wood and Stone quantities to 0
                command.CommandText = "UPDATE Inventory SET Quantity = 0 WHERE name IN ('Wood', 'Stone')";
                command.ExecuteNonQuery();

                Debug.Log("Database updated: Resources cleared.");
            }
        }
    }

    /// <summary>
    /// Adds a gold delta to the players persistent gold balance.
    /// </summary>
    /// <param name="amount">Amount of gold to add</param>
    public void AddGold(float amount)
    {
        using (var connection = new SqliteConnection(_dbPath))
        {
            connection.Open();
            using (var command = connection.CreateCommand())
            {
                // Updates the single row in the PlayerStats table
                command.CommandText = "UPDATE PlayerStats SET gold = gold + @amount WHERE id = 1;";
                command.Parameters.Add(new SqliteParameter("@amount", amount));
                command.ExecuteNonQuery();
            }
        }
        Debug.Log($"Added {amount} gold to persistence!");
    }

    /// <summary>
    /// Sets the players persistent gold balance to a non negative amount.
    /// </summary>
    /// <param name="amount">Target gold total (clamped to 0 or above)</param>
    public void SetGold(float amount)
    {
        float clampedGold = Mathf.Max(0f, amount);
        using (var connection = new SqliteConnection(_dbPath))
        {
            connection.Open();
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "UPDATE PlayerStats SET gold = @amount WHERE id = 1;";
                command.Parameters.Add(new SqliteParameter("@amount", clampedGold));
                command.ExecuteNonQuery();
            }
        }
        Debug.Log($"Set gold to {clampedGold} in persistence!");
    }

    /// <summary>
    /// Reads and returns the players current gold balance from PlayerStats.
    /// </summary>
    /// <returns>Current gold total, or 0 if no row is found</returns>
    public float GetTotalGold()
    {
        float currentGold = 0;
        using (var connection = new SqliteConnection(_dbPath))
        {
            connection.Open();
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "SELECT gold FROM PlayerStats WHERE id = 1;";
                var result = command.ExecuteScalar();

                if (result != null)
                {
                    currentGold = System.Convert.ToSingle(result);
                }
            }
        }
        return currentGold;
    }

    /// <summary>
    /// Attempts to deduct gold if the player has sufficient funds and persists the updated balance.
    /// </summary>
    /// <param name="amount">Gold cost to deduct</param>
    /// <returns>True if the deduction succeeded, False if current gold ius insufficiant</returns>
    public bool DeductGold(float amount)
    {
        float currentGold = GetTotalGold();
        if (currentGold >= amount)
        {
            using (var connection = new SqliteConnection(_dbPath))
            {
                connection.Open();
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = "UPDATE PlayerStats SET gold = gold - @amount WHERE id = 1;";
                    command.Parameters.Add(new SqliteParameter("@amount", amount));
                    command.ExecuteNonQuery();
                }
            }
            Debug.Log($"Deducted {amount} gold from persistence!");
            return true;
        }
        Debug.Log("Not enough gold in database!");
        return false;
    }
}