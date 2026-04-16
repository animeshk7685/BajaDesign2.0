using UnityEngine;
using TMPro;
using System;
using System.Text;
public class BlePowerManager : MonoBehaviour
{
    public static BlePowerManager Instance;
    [Header("UI")]
    public TMP_Text voltageText;
    public TMP_Text currentText;
    [Header("Debug")]
    public bool debugLogs = true;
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
        }
    }
    void Start()
    {
        voltageText.text = "--.- V";
        currentText.text = "--.- A";
    }
    // ======================================================
    // :large_blue_circle: ENTRY POINT (ANDROID + iOS BOTH)
    // Called from native side using UnitySendMessage
    // ======================================================
    public void OnBleDataReceived(string base64Data)
    {
        try
        {
            byte[] data = Convert.FromBase64String(base64Data);
            if (debugLogs)
                Debug.Log("[BLE] RAW → " + BitConverter.ToString(data));
            if (TryParseBinary(data, out float voltage, out float current))
            {
                UpdateUI(voltage, current);
                return;
            }
            string ascii = Encoding.ASCII.GetString(data);
            if (TryParseAscii(ascii, out voltage, out current))
            {
                UpdateUI(voltage, current);
                return;
            }
            Debug.LogWarning("[BLE] Unknown packet format"+ ascii);
        }
        catch (Exception e)
        {
            Debug.LogError("[BLE] Parse error: " + e);
        }
    }
    // ======================================================
    // :1234: Binary format
    // [0]=0x55, [2]=PACKET_TYPE
    // [3][4]=Voltage(mV), [5][6]=Current(mA)
    // ======================================================
    bool TryParseBinary(byte[] data, out float voltage, out float current)
    {
        voltage = 0;
        current = 0;
        if (data.Length < 7 || data[0] != 0x55)
            return false;
        const byte POWER_PACKET = 0x09; // adjust if firmware uses different
        if (data[2] != POWER_PACKET)
            return false;
        ushort mv = (ushort)(data[3] | (data[4] << 8));
        ushort ma = (ushort)(data[5] | (data[6] << 8));
        voltage = mv / 1000f;
        current = ma / 1000f;
        return true;
    }
    // ======================================================
    // :abc: ASCII format
    // "V=12.6,I=1.85"
    // ======================================================
    bool TryParseAscii(string text, out float voltage, out float current)
    {
        voltage = 0;
        current = 0;
        if (!text.Contains("V=") || !text.Contains("I="))
            return false;
        try
        {
            text = text.Replace("\0", "").Trim();
            string[] parts = text.Split(',');
            foreach (var p in parts)
            {
                if (p.StartsWith("V="))
                    float.TryParse(p.Substring(2), out voltage);
                else if (p.StartsWith("I="))
                    float.TryParse(p.Substring(2), out current);
            }
            return true;
        }
        catch
        {
            return false;
        }
    }
    void UpdateUI(float voltage, float current)
    {
        voltageText.text = $"{voltage:F2} V";
        currentText.text = $"{current:F2} A";
        if (debugLogs)
            Debug.Log($"[BLE] Power → {voltage:F2}V | {current:F2}A");
    }
}
