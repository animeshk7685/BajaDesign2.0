using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
[System.Serializable]
public class SwitchSettings
{
    public string switchName;
    public string switchName1;
    public string switchName2;
    public bool isDimmable;
    public bool isMomentary;
    public bool isStrob;
    public bool isFlash;
    public string imageData="";
    public float red, green, blue;
    public string imageBase64; // For storing image as base64 string
    public Color iconColor=Color.white;



}
// Wrapper to serialize Dictionary
[System.Serializable]
public class SwitchSettingsWrapper
{
    public List<int> keys = new List<int>();
    public List<SwitchSettings> values = new List<SwitchSettings>();
}
