using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine.UI;
using startechplus.ble;
using TMPro;
public class NewMonoBehaviourScript : MonoBehaviour
{
    // ================== DEVICE CONFIG ==================//
            private const string DEVICE_NAME_PREFIX = "sPOD";

    private const string SPOD_SERVICE_UUID = "7e3af9ec-8c0d-447b-8404-e99f6056685b";
    private const string COMM_CHARACTERISTIC = "b9064764-4c00-4c6f-a65b-ec02646fc6f4";
    private const string PASSKEY_CHARACTERISTIC = "1b9e52fb-f15c-45b7-8e28-73ee03267486";

    // ================== UI ==================//
    [Header("Connection UI")]
    public TMP_Text statusText;
    public TMP_Text passkeyText;
    public GameObject scanPanel;

    [Header("Device List")]
    public GameObject deviceButtonPrefab;
    public Transform deviceListParent;

    [Header("Power UI")]
    public Slider batterySlider;          // 0–100
    public TMP_Text voltageText;          // "12.6 V"
    public TMP_Text currentText;          // "3.2 A"

    [Header("Log UI (Optional)")]
    public TMP_Text logText;
    public ScrollRect scrollRect;

    // ================== BLE ==================
    private IBleBridge bleBridge;
    private string connectedDeviceId;
    private bool isConnected;
    private bool isScanning;

    private Dictionary<string, string> discoveredDevices = new Dictionary<string, string>();

    // ================== PASSKEY (Android Native) ==================
    private Coroutine passkeyPollCoroutine;
    private int lastNativePasskey = -1;

    // ===============================================================
    #region Unity Lifecycle
    void Start()
    {
        logText.text = "";

        switch (Application.platform)
        {
            case RuntimePlatform.Android:
                bleBridge = new AndroidBleBridge();
                StartAndroidPairingListener();
                break;

            case RuntimePlatform.IPhonePlayer:
                bleBridge = new iOSBleBridge();
                break;

            default:
                bleBridge = new DummyBleBridge();
                break;
        }

        bleBridge.EnableDebug(true, s => Log("[BLE] " + s));
        bleBridge.Startup(true, OnStartup, OnError, OnStateUpdate, OnRssiUpdate);
        bleBridge.StopScanning();

        SetStatus("BLE Initializing...");
        StartPasskeyPoll();
    }

    void OnDestroy()
    {
        StopPasskeyPoll();

#if UNITY_ANDROID && !UNITY_EDITOR
                try
                {
                    using var helper = new AndroidJavaClass("com.spod.pairing.SpodPairingHelper");
                    helper.CallStatic("stop");
                }
                catch { }
#endif

        if (bleBridge != null && !string.IsNullOrEmpty(connectedDeviceId))
        {
            bleBridge.DisconnectFromPeripheralWithIdentifier(
                connectedDeviceId,
                OnDisconnected
            );
        }
    }
    #endregion

    // ===============================================================
    #region Scan & Connect
    public void Scan()
    {
        ClearDeviceList();
        scanPanel.SetActive(true);
        isScanning = true;

        SetStatus("Scanning...");
        bleBridge.ScanForPeripheralsWithServiceUUIDs(null, OnDeviceFound);
    }

    void Connect(string id, string name)
    {
        isScanning = false;
        bleBridge.StopScanning();

        connectedDeviceId = id;
        SetStatus("Connecting to " + name);

        bleBridge.ConnectToPeripheralWithIdentifier(
            id,
            OnConnected,
            OnServiceFound,
            OnCharacteristicFound,
            OnDescriptorFound,
            OnDisconnected
        );
    }
    #endregion

    // ===============================================================
    #region BLE Callbacks
    void OnStartup() => SetStatus("BLE Ready");

    void OnError(string err) => SetStatus("Error: " + err);

    void OnStateUpdate(string state) => Log("Adapter: " + state);

    void OnRssiUpdate(string id, string rssi) { }

    void OnDeviceFound(string id, string name)
    {
        if (string.IsNullOrEmpty(name) || !name.Contains(DEVICE_NAME_PREFIX))
            return;

        if (discoveredDevices.ContainsKey(id))
            return;

        discoveredDevices[id] = name;
        CreateDeviceButton(id, name);
    }

    void OnConnected(string id, string name)
    {
        isConnected = true;
        SetStatus("Connected: " + name);
    }

    void OnDisconnected(string id, string name)
    {
        isConnected = false;
        connectedDeviceId = null;
        SetStatus("Disconnected");
    }

    void OnServiceFound(string id, string service) { }

    void OnDescriptorFound(string id, string s, string c, string d) { }

    void OnCharacteristicFound(string id, string service, string characteristic)
    {
        if (service.Equals(SPOD_SERVICE_UUID, StringComparison.OrdinalIgnoreCase))
        {
            if (characteristic.Equals(PASSKEY_CHARACTERISTIC, StringComparison.OrdinalIgnoreCase))
                SubscribePasskey();

            if (characteristic.Equals(COMM_CHARACTERISTIC, StringComparison.OrdinalIgnoreCase))
                SubscribeComm();
        }
    }
    #endregion

    // ===============================================================
    #region PASSKEY
    void SubscribePasskey()
    {
        bleBridge.SubscribeToCharacteristicWithIdentifiers(
            connectedDeviceId,
            SPOD_SERVICE_UUID,
            PASSKEY_CHARACTERISTIC,
            null,
            (id, s, c, data) =>
            {
                string ascii = Encoding.ASCII.GetString(data).Trim();
                passkeyText.text = "PASSKEY: " + ascii;
            },
            true
        );
    }

    void StartAndroidPairingListener()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
                using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var helper = new AndroidJavaClass("com.spod.pairing.SpodPairingHelper");
                helper.CallStatic("start", unity.GetStatic<AndroidJavaObject>("currentActivity"));
#endif
    }

    void StartPasskeyPoll()
    {
        passkeyPollCoroutine = StartCoroutine(PasskeyPoll());
    }

    void StopPasskeyPoll()
    {
        if (passkeyPollCoroutine != null)
            StopCoroutine(passkeyPollCoroutine);
    }

    IEnumerator PasskeyPoll()
    {
        while (true)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
                    try
                    {
                        using var helper = new AndroidJavaClass("com.spod.pairing.SpodPairingHelper");
                        int pk = helper.CallStatic<int>("getLastPasskey");
                        if (pk > 0 && pk != lastNativePasskey)
                        {
                            lastNativePasskey = pk;
                            passkeyText.text = "PASSKEY: " + pk.ToString("D6");
                        }
                    }
                    catch { }
#endif
            yield return new WaitForSeconds(0.5f);
        }
    }
    #endregion

    // ===============================================================
    #region COMM + POWER PARSING
    void SubscribeComm()
    {
        bleBridge.SubscribeToCharacteristicWithIdentifiers(
            connectedDeviceId,
            SPOD_SERVICE_UUID,
            COMM_CHARACTERISTIC,
            null,
            (id, s, c, data) => HandleCommData(data),
            false
        );
    }

    void HandleCommData(byte[] data)
    {
        if (data == null || data.Length < 7 || data[0] != 0x55)
            return;

        // Example offsets (adjust if firmware differs)
        int voltageRaw = data[3] | (data[4] << 8);   // mV
        int currentRaw = data[5] | (data[6] << 8);   // mA

        float voltage = voltageRaw / 1000f;
        float current = currentRaw / 1000f;

        UpdatePowerUI(voltage, current);
    }

    void UpdatePowerUI(float voltage, float current)
    {
        voltageText.text = voltage.ToString("0.00") + " V";
        currentText.text = current.ToString("0.00") + " A";
        Debug.Log("voltage : " + voltage);
        Debug.Log("current : " + current);
        float percent = Mathf.InverseLerp(11.0f, 14.4f, voltage) * 100f;
        batterySlider.value = Mathf.Clamp(percent, 0, 100);
    }
    #endregion

    // ===============================================================
    #region UI Helpers
    void CreateDeviceButton(string id, string name)
    {
        var go = Instantiate(deviceButtonPrefab, deviceListParent);
        go.GetComponentInChildren<TMP_Text>().text = name;
        go.GetComponent<Button>().onClick.AddListener(() => Connect(id, name));
    }

    void ClearDeviceList()
    {
        discoveredDevices.Clear();
        foreach (Transform t in deviceListParent)
            Destroy(t.gameObject);
    }

    void SetStatus(string msg)
    {
        statusText.text = msg;
        Log("STATUS: " + msg);
    }

    void Log(string msg)
    {
        Debug.Log(msg);
        logText.text += msg + "\n";
        scrollRect.verticalNormalizedPosition = 0;
    }
    #endregion
}

