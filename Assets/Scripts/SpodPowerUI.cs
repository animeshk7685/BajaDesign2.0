using UnityEngine;
using TMPro;
public class SpodPowerUI : MonoBehaviour
{
    public TMP_Text voltageText;
    public TMP_Text currentText;
    // Called from Android / iOS plugin
    public void OnPowerPacket(string data)
    {
        // data format: "12480,1850"
        string[] parts = data.Split(',');
        if (parts.Length != 2) return;
        int mv = int.Parse(parts[0]);
        int ma = int.Parse(parts[1]);
        float voltage = mv / 1000f;
        float current = ma / 1000f;
        voltageText.text = voltage.ToString("0.00") + " V";
        currentText.text = current.ToString("0.00") + " A";
    }
}