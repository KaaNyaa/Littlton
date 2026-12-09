using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Persists, restores and formats InputAction binding overrides for Littlton using PlayerPrefs.
/// </summary>
public static class KeybindRebindService
{
    // PlayerPrefs key storing serialized InputAction binding overrides across sessions.
    public const string PlayerPrefsKey = "Littlton_InputBindingOverrides";

    /// <summary>
    /// Raised after binding overrides are saved or reset so dependent UI and listeners can refresh.
    /// </summary>
    public static event Action OnBindingsChanged;

    /// <summary>
    /// Loads saved JSON binding overrides from PlayerPrefs into the given InputActionAsset.
    /// </summary>
    /// <param name="asset">Target InputActionAsset receiving saved overrides</param>
    public static void LoadOverrides(InputActionAsset asset)
    {
        if (asset == null)
        {
            return;
        }

        string json = PlayerPrefs.GetString(PlayerPrefsKey, string.Empty);
        if (!string.IsNullOrEmpty(json))
        {
            asset.LoadBindingOverridesFromJson(json);
        }
    }

    /// <summary>
    /// Serializes active binding overrides to PlayerPrefs, flushes to disk, and notifies listeners.
    /// </summary>
    /// <param name="asset">InputActionAsset whose overrides will be persisted</param>
    public static void SaveOverrides(InputActionAsset asset)
    {
        if (asset == null)
        {
            return;
        }

        string json = asset.SaveBindingOverridesAsJson();
        PlayerPrefs.SetString(PlayerPrefsKey, json);
        PlayerPrefs.Save();
        OnBindingsChanged?.Invoke();
    }

    /// <summary>
    /// Clears all saved binding overrides, reapplies default keyboard bindings, and notifies listeners.
    /// </summary>
    /// <param name="asset">Target InputActionAsset to reset</param>
    public static void ResetAllOverrides(InputActionAsset asset)
    {
        if (asset == null)
        {
            return;
        }

        asset.RemoveAllBindingOverrides();
        PlayerPrefs.DeleteKey(PlayerPrefsKey);
        PlayerPrefs.Save();

        ApplyDefaultKeyboardBindings(asset);
        OnBindingsChanged?.Invoke();
    }

    /// <summary>
    /// Applies the default WASD movement, E interact, and Left Shift dash keyboard bindings.
    /// </summary>
    /// <param name="asset">Target InputActionAsset receiving default bindings</param>
    public static void ApplyDefaultKeyboardBindings(InputActionAsset asset)
    {
        if (asset == null)
        {
            return;
        }

        ApplyBindingPath(asset, "Move", 2, "<Keyboard>/w");
        ApplyBindingPath(asset, "Move", 4, "<Keyboard>/s");
        ApplyBindingPath(asset, "Move", 6, "<Keyboard>/a");
        ApplyBindingPath(asset, "Move", 8, "<Keyboard>/d");
        ApplyBindingPath(asset, "Interact", 0, "<Keyboard>/e");
        ApplyBindingPath(asset, "Dash", 0, "<Keyboard>/leftShift");
    }

    /// <summary>
    /// Sets a binding override for a specific action and binding index, or removes any override
	/// when the target path already matches the asset's default binding path.
    /// </summary>
    private static void ApplyBindingPath(InputActionAsset asset, string actionName, int bindingIndex, string controlPath)
    {
        InputAction action = asset.FindAction(actionName, throwIfNotFound: false);
        if (action == null || bindingIndex < 0 || bindingIndex >= action.bindings.Count)
        {
            return;
        }

        string assetDefaultPath = action.bindings[bindingIndex].path;
        if (string.Equals(assetDefaultPath, controlPath, StringComparison.OrdinalIgnoreCase))
        {
            action.RemoveBindingOverride(bindingIndex);
        }
        else
        {
            action.ApplyBindingOverride(bindingIndex, controlPath);
        }
    }

    /// <summary>
    /// Returns a cleaned, human-readable display string for a binding, or "Unbound" if unavailable.
    /// </summary>
    /// <param name="asset">InputActionAsset containing the target action</param>
    /// <param name="actionName">Name of the InputAction to inspect</param>
    /// <param name="bindingIndex">Index of the binding within the action</param>
    /// <returns>Formatted binding label without device / group suffixes</returns>
    public static string GetBindingDisplayString(InputActionAsset asset, string actionName, int bindingIndex)
    {
        if (asset == null || string.IsNullOrWhiteSpace(actionName))
        {
            return "Unbound";
        }

        InputAction action = asset.FindAction(actionName, throwIfNotFound: false);
        if (action == null || bindingIndex < 0 || bindingIndex >= action.bindings.Count)
        {
            return "Unbound";
        }

        string display = action.GetBindingDisplayString(
            bindingIndex,
            InputBinding.DisplayStringOptions.DontIncludeInteractions);

        if (string.IsNullOrWhiteSpace(display))
        {
            return "Unbound";
        }

        int bracketIndex = display.IndexOf(" [", StringComparison.Ordinal);
        if (bracketIndex >= 0)
        {
            display = display.Substring(0, bracketIndex);
        }

        return display.Trim();
    }
}