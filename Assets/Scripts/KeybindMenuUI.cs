using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Manages the rebinding menu UI for remapping InputAction bindings interactively,
/// persisting overrides via KeybindRebindService, and restoring default controls.
/// </summary>
public class KeybindMenuUI : MonoBehaviour
{
    /// <summary>
    /// Pairs a UI rebind button and label with a target InputAction and binding index.
    /// </summary>
    [Serializable]
    public class RebindButtonEntry
    {
        public string label = "Interact";
        public string actionName = "Interact";
        public int bindingIndex = 0;
        public Button rebindButton;
        public TMP_Text buttonLabelText;
    }

    [Header("Input Asset")]
    public InputActionAsset inputActions;

    [Header("Rebind Entries")]
    public List<RebindButtonEntry> entries = new List<RebindButtonEntry>();

    [Header("Feedback & Reset")]
    public TMP_Text promptText;
    public Button resetDefaultsButton;

    private InputActionRebindingExtensions.RebindingOperation _activeRebind;

    /// <summary>
    /// Loads saved binding overrides, subscribes to binding updates, wire button listeners
    /// and refreshes displayed key labels when the menu becomes active.
    /// </summary>
    private void OnEnable()
    {
        KeybindRebindService.LoadOverrides(inputActions);
        KeybindRebindService.OnBindingsChanged += RefreshAllLabels;
        RegisterListeners();
        RefreshAllLabels();
        SetPrompt("Click a key binding button to remap.");
    }

    /// <summary>
    /// Unsubscribes from binding events, removes button listeners and disposes any active rebind.
    /// </summary>
    private void OnDisable()
    {
        KeybindRebindService.OnBindingsChanged -= RefreshAllLabels;
        UnregisterListeners();
        CancelActiveRebind();
    }

    /// <summary>
    /// Attaches click listeners to all configured rebind buttons and the reset buttons.
    /// </summary>
    private void RegisterListeners()
    {
        foreach (RebindButtonEntry entry in entries)
        {
            if (entry.rebindButton == null)
            {
                continue;
            }

            RebindButtonEntry captured = entry;
            entry.rebindButton.onClick.RemoveAllListeners();
            entry.rebindButton.onClick.AddListener(() => BeginRebind(captured));
        }

        if (resetDefaultsButton != null)
        {
            resetDefaultsButton.onClick.RemoveAllListeners();
            resetDefaultsButton.onClick.AddListener(ResetDefaults);
        }
    }

    /// <summary>
    /// Removes click listeners from all configured rebind buttons and the reset button.
    /// </summary>
    private void UnregisterListeners()
    {
        foreach (RebindButtonEntry entry in entries)
        {
            if (entry.rebindButton != null)
            {
                entry.rebindButton.onClick.RemoveAllListeners();
            }
        }

        if (resetDefaultsButton != null)
        {
            resetDefaultsButton.onClick.RemoveAllListeners();
        }
    }

    /// <summary>
    /// Starts an interactive keyboard for the specified entry while locking other UI controls.
    /// </summary>
    /// <param name="entry">Target rebind configuration entry</param>
    private void BeginRebind(RebindButtonEntry entry)
    {
        if (inputActions == null || entry == null)
        {
            return;
        }

        InputAction action = inputActions.FindAction(entry.actionName, throwIfNotFound: false);
        if (action == null || entry.bindingIndex < 0 || entry.bindingIndex >= action.bindings.Count)
        {
            SetPrompt($"Could not find binding '{entry.actionName}' [{entry.bindingIndex}].");
            return;
        }

        CancelActiveRebind();
        SetAllButtonsInteractable(false);

        if (entry.buttonLabelText != null)
        {
            entry.buttonLabelText.text = "...";
        }

        SetPrompt($"Press any key for {entry.label}...");

        // Unity's Input System requires disabling an action before starting interactive rebinding.
        action.Disable();

        _activeRebind = action.PerformInteractiveRebinding(entry.bindingIndex)
            .WithControlsExcluding("Mouse")
            .WithCancelingThrough("<Keyboard>/escape")
            .OnCancel(op =>
            {
                op.Dispose();
                _activeRebind = null;
                action.Enable();
                SetAllButtonsInteractable(true);
                RefreshAllLabels();
                SetPrompt("Rebind cancelled.");
            })
            .OnComplete(op =>
            {
                op.Dispose();
                _activeRebind = null;
                action.Enable();
                KeybindRebindService.SaveOverrides(inputActions);
                SetAllButtonsInteractable(true);
                RefreshAllLabels();
                string cleanKey = KeybindRebindService.GetBindingDisplayString(inputActions, entry.actionName, entry.bindingIndex);
                SetPrompt($"{entry.label} bound to {cleanKey}.");
            });

        _activeRebind.Start();
    }

    /// <summary>
    /// Cancels and disposes any inflight interactive rebinding operation.
    /// </summary>
    private void CancelActiveRebind()
    {
        if (_activeRebind != null)
        {
            _activeRebind.Dispose();
            _activeRebind = null;
        }
    }

    /// <summary>
    /// Cancels any active rebind, clears all saved binding overrides, and refreshes menu labels.
    /// </summary>
    public void ResetDefaults()
    {
        CancelActiveRebind();
        SetAllButtonsInteractable(true);
        KeybindRebindService.ResetAllOverrides(inputActions);
        RefreshAllLabels();
        SetPrompt("Reset keybindings to defaults (WASD, E, Left Shift).");
    }

    /// <summary>
    /// Updates every entry's button label text to reflect the current binding display string.
    /// </summary>
    private void RefreshAllLabels()
    {
        foreach (RebindButtonEntry entry in entries)
        {
            if (entry.buttonLabelText == null)
            {
                continue;
            }

            string display = KeybindRebindService.GetBindingDisplayString(
                inputActions,
                entry.actionName,
                entry.bindingIndex);

            entry.buttonLabelText.text = string.IsNullOrEmpty(display)
                ? $"{entry.label}: Unbound"
                : $"{entry.label}: {display}";
        }
    }

    /// <summary>
    /// Enables or disables all rebind buttons and the reset button during an active rebind.
    /// </summary>
    /// <param name="interactable">True to allow clicking controls; false to lock them</param>
    private void SetAllButtonsInteractable(bool interactable)
    {
        foreach (RebindButtonEntry entry in entries)
        {
            if (entry.rebindButton != null)
            {
                entry.rebindButton.interactable = interactable;
            }
        }

        if (resetDefaultsButton != null)
        {
            resetDefaultsButton.interactable = interactable;
        }
    }

    /// <summary>
    /// Updates the feedback prompt text if a TMPText reference is assigned.
    /// </summary>
    /// <param name="message">Prompt message to display</param>
    private void SetPrompt(string message)
    {
        if (promptText != null)
        {
            promptText.text = message;
        }
    }
}