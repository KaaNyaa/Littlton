using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class KeybindMenuUI : MonoBehaviour
{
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

    private void OnEnable()
    {
        KeybindRebindService.LoadOverrides(inputActions);
        KeybindRebindService.OnBindingsChanged += RefreshAllLabels;
        RegisterListeners();
        RefreshAllLabels();
        SetPrompt("Click a key binding button to remap.");
    }

    private void OnDisable()
    {
        KeybindRebindService.OnBindingsChanged -= RefreshAllLabels;
        UnregisterListeners();
        CancelActiveRebind();
    }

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

    private void CancelActiveRebind()
    {
        if (_activeRebind != null)
        {
            _activeRebind.Dispose();
            _activeRebind = null;
        }
    }

    public void ResetDefaults()
    {
        CancelActiveRebind();
        SetAllButtonsInteractable(true);
        KeybindRebindService.ResetAllOverrides(inputActions);
        RefreshAllLabels();
        SetPrompt("Reset keybindings to defaults (WASD, E, Left Shift).");
    }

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

    private void SetPrompt(string message)
    {
        if (promptText != null)
        {
            promptText.text = message;
        }
    }
}