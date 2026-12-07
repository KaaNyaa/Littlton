using System;
using UnityEngine;
using UnityEngine.InputSystem;

public static class KeybindRebindService
{
    public const string PlayerPrefsKey = "Littlton_InputBindingOverrides";

    public static event Action OnBindingsChanged;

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