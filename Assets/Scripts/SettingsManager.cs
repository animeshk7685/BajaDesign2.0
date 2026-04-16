using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
public class SettingsManager : MonoBehaviour
{
   // public TMP_Dropdown languageDropdown;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI soundLabel;
    public Toggle soundToggle;
   // private Dictionary<string, Dictionary<string, string>> localizedText = new Dictionary<string, Dictionary<string, string>>();
    void Start()
    {
        titleText.text = "Setting";
        soundLabel.text = "Sound ON/Off";
    }
}