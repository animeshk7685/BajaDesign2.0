using System;
using UnityEngine;
using UnityEngine.UI;

public class ConfigToggle : MonoBehaviour
{
    private Toggle toggle;
    private Text toggleText;
    // The Action now accepts a string (label) and a bool (isOn state)
    public event Action<string, bool> OnToggleValueChanged;

    void Awake()
    {
        toggle = GetComponent<Toggle>();
        // Assuming the Text component is a child of the Toggle, likely under the Label GameObject
        toggleText = GetComponentInChildren<Text>();
        // Use AddListener to subscribe to the built-in OnValueChanged event
        toggle.onValueChanged.AddListener(HandleToggleChange);
    }

    public void Setup(string text, bool defaultState, Action<string, bool> valueChangeAction)
    {
        toggleText.text = text;
        // Temporarily remove listener to prevent it from firing when we set the initial value
        toggle.onValueChanged.RemoveListener(HandleToggleChange);
        toggle.isOn = defaultState; // Set the initial state
        toggle.onValueChanged.AddListener(HandleToggleChange); // Re-add listener

        OnToggleValueChanged = valueChangeAction;
    }

    private void HandleToggleChange(bool isOn)
    {
        // Invoke the event with the label and the new state
        OnToggleValueChanged?.Invoke(toggleText.text, isOn);
    }
}
