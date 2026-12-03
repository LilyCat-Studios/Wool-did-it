using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class RebindingSettings : MonoBehaviour
{
    private const string _prefsKey = "InputBindings";

    [Header("Input")]
    [SerializeField] private InputActionAsset _inputActions;
    [SerializeField] private string[] _actionNames = { "Move", "Look", "SelectorWheel", "Sprint",
        "Interact", "Hold", "Jump", "OpenNotebook", "OpenMap", "OpenMenu" };

    [Header("UI")]
    [SerializeField] private Transform _bindingContainer;
    [SerializeField] private RebindRow _rowPrefab;
    [SerializeField] private Button _resetButton;
    [SerializeField] private TMP_Text _statusText;

    private class Entry
    {
        public InputAction Action;
        public int BindingIndex;
        public RebindRow Row;
    }

    private readonly List<Entry> _entries = new();
    private InputActionRebindingExtensions.RebindingOperation _currentOperation;

    private void Awake()
    {
        LoadOverrides(_inputActions);
        BuildUI();

        if (_resetButton != null)
            _resetButton.onClick.AddListener(ResetAll);
        foreach (InputAction a in _inputActions)
        {
            Debug.Log($"Action: {a.name}");
            for (int i = 0; i < a.bindings.Count; i++)
            {
                InputBinding b = a.bindings[i];
                Debug.Log(
                    $"   [{i}] name='{b.name}' path='{b.path}' composite={b.isComposite} part={b.isPartOfComposite}");
            }
        }
    }

    private void OnDisable()
    {
        _currentOperation?.Cancel();
    }
    

    public static void LoadOverrides(InputActionAsset asset)
    {
        string json = PlayerPrefs.GetString(_prefsKey, string.Empty);
        if (!string.IsNullOrEmpty(json))
            asset.LoadBindingOverridesFromJson(json);
    }

    private static void SaveOverrides(InputActionAsset asset)
    {
        PlayerPrefs.SetString(_prefsKey, asset.SaveBindingOverridesAsJson());
        PlayerPrefs.Save();
    }
    

    private void BuildUI()
    {
        foreach (string actionName in _actionNames)
        {
            InputAction action = _inputActions.FindAction(actionName);
            if (action == null)
            {
                Debug.LogWarning("No action with name: " + actionName);
                continue;
            }

            for (int i = 0; i < action.bindings.Count; i++)
            {
                InputBinding binding = action.bindings[i];

                
                if (binding.isComposite) continue;

                
                if (!binding.path.StartsWith("<Keyboard>")) continue;

                CreateRow(action, i);
            }
        }
    }

    private void CreateRow(InputAction action, int bindingIndex)
    {
        InputBinding binding = action.bindings[bindingIndex];

        RebindRow row = Instantiate(_rowPrefab, _bindingContainer);

        string label = binding.isPartOfComposite
            ? $"{action.name} - {Capitalize(binding.name)}"
            : action.name;

        row.SetLabel(label);

        Entry entry = new Entry { Action = action, BindingIndex = bindingIndex, Row = row };
        _entries.Add(entry);

        RefreshRow(entry);
        row.Button.onClick.AddListener(() => StartRebinding(entry));
    }

    private void RefreshRow(Entry entry)
    {
        entry.Row.SetKey(entry.Action.GetBindingDisplayString(entry.BindingIndex));
    }

    private void RefreshAll()
    {
        foreach (Entry entry in _entries)
            RefreshRow(entry);
    }
    

    private void StartRebinding(Entry entry)
    {
        _currentOperation?.Cancel();

        InputAction action = entry.Action;
        bool wasEnabled = action.enabled;
        action.Disable();

        entry.Row.SetKey("Press a button");
        SetStatus("Escape = cancel");

        _currentOperation = action.PerformInteractiveRebinding(entry.BindingIndex)
            .WithControlsHavingToMatchPath("<Keyboard>")
            .WithControlsExcluding("<Mouse>")
            .WithCancelingThrough("<Keyboard>/escape")
            .OnMatchWaitForAnother(0.1f)
            .OnComplete(op =>
            {
                if (IsDuplicate(entry))
                {
                    action.RemoveBindingOverride(entry.BindingIndex);
                    SaveOverrides(_inputActions);
                    SetStatus("Key is in use");
                }
                else
                {
                    SaveOverrides(_inputActions);
                    SetStatus("");
                }

                FinishRebinding(entry, wasEnabled, op);
            })
            .OnCancel(op =>
            {
                SetStatus("");
                FinishRebinding(entry, wasEnabled, op);
            })
            .Start();
    }

    private void FinishRebinding(Entry entry, bool wasEnabled,
        InputActionRebindingExtensions.RebindingOperation op)
    {
        op.Dispose();
        if (_currentOperation == op) _currentOperation = null;

        if (wasEnabled) entry.Action.Enable();
        RefreshRow(entry);
    }

    private bool IsDuplicate(Entry entry)
    {
        InputBinding newBinding = entry.Action.bindings[entry.BindingIndex];

        foreach (InputBinding other in entry.Action.actionMap.bindings)
        {
            if (other.id == newBinding.id) continue;      
            if (other.isComposite) continue;
            if (!other.path.StartsWith("<Keyboard>")) continue;

            if (other.effectivePath == newBinding.effectivePath)
                return true;
        }
        return false;
    }
    

    private void ResetAll()
    {
        _currentOperation?.Cancel();
        _inputActions.RemoveAllBindingOverrides();
        PlayerPrefs.DeleteKey(_prefsKey);
        PlayerPrefs.Save();
        RefreshAll();
        SetStatus("Default settings recovered");
    }
    

    private void SetStatus(string message)
    {
        if (_statusText != null) _statusText.text = message;
    }

    private static string Capitalize(string s) =>
        string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);
   
    
}
