using startechplus.ble;
using strange.extensions.command.impl;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace startechplus.ble.examples
{
    public class SpodBleClient : MonoBehaviour
    {
        // ======= CONFIG FROM FIRMWARE =======
        // Constants here mirror UUIDs and protocol values defined in the sPOD firmware.
        // They are used to identify the BLE service and characteristics exposed by the device
        // and must match the firmware values for communication to work.
        private const string DEVICE_NAME_PREFIX = "sPOD"; // e.g. "sPOD Link #00123456"
        // sPOD main service
        private const string SPOD_SERVICE_UUID = "7e3af9ec-8c0d-447b-8404-e99f6056685b";
        // Characteristics inside sPOD service
        private const string COMM_CHARACTERISTIC = "b9064764-4c00-4c6f-a65b-ec02646fc6f4";
        //private const string PASSKEY_CHARACTERISTIC = "03267486-73ee-8e28-b745-5cf1fb529e1b";
        private const string PASSKEY_CHARACTERISTIC = "1b9e52fb-f15c-45b7-8e28-73ee03267486";
        private const string OTACTRL_CHARACTERISTIC = "df8993a5-fe93-439e-a6e6-60978e741675"; // OTA control (firmware update)
        private const string PROMODE_CHARACTERISTIC = "024125c1-9baf-43a4-bfd9-7722ccc9b8cb"; // pro mode / temp comm
        private const string UNSECURED_CHARACTERISTIC = "a0ba57d9-7b58-4536-82e8-cca1cbfd6cde"; // unsecured channel
        private const string OTADATA_CHARACTERISTIC = "f94782a9-feae-4c58-9069-5c1928e0a355"; // OTA data
        private const string PKTDATA_CHARACTERISTIC = "53243b0b-76a4-4866-a35c-a91fbca14aa7"; // custom packet data

        // ======= UI REFERENCES =======
        // Public fields assigned in Unity editor. These fields hold references to UI elements
        // used to display logs, status, device list, and telemetry (voltage/current).
        [Header("Log UI (optional)")]
        public TMP_Text logText;
        public ScrollRect scrollRect;
        [Header("Status / Passkey UI")]
        public TMP_Text statusText; // shows: Scanning, Connected, etc.
        public TMP_Text passkeyText; // shows: PASSKEY: 123456
        public GameObject scanPanel;
        public TMP_Text voltageText;
        public TMP_Text currentText;
        [Header("Device List UI")]
        public GameObject deviceButtonPrefab; // prefab with Button + Text
        public GameObject deviceButtonPanel; // prefab with Button + Text
        public Transform deviceListParent; // ScrollView Content etc.

        // ======= BLE STATE =======
        // Runtime state for BLE operations and discovered devices
        private IBleBridge bleBridge; // platform-specific bridge implementation
        private string connectedDeviceId; // currently connected device identifier (eg MAC)
        private bool isConnected;
        private bool isScanning;
        // peripheralId -> name cache used to avoid duplicate UI entries
        private readonly Dictionary<string, string> discoveredDevices = new Dictionary<string, string>();

        // ======= SWITCH CURRENT STATE =======
        // Stores the latest current reading (in amps) for each switch, keyed by switch index (0-63)
        private readonly Dictionary<int, float> switchCurrentAmps = new Dictionary<int, float>();

        // ======= Native passkey poll state (ADDED) =======
        // Coroutine and last seen native passkey to support Android native SMP passkey retrieval
        private Coroutine passkeyPollCoroutine = null;
        private int lastNativePasskey = -1;

        public static SpodBleClient Instance;
        // =====================================================================
        // UNITY LIFECYCLE
        // Methods called by Unity engine for lifecycle management (Start, OnDestroy, etc.)
        // =====================================================================

        void Start()
        {
            // Initialize UI and the platform-specific BLE bridge
            if (logText != null)
                logText.text = "";
            // BLE bridge init (jo BlueRx jaisa hai)
            switch (Application.platform)
            {
                case RuntimePlatform.Android:
                    bleBridge = new AndroidBleBridge();
                    StartAndroidPairingListener();   // start helper to listen for native pairing events on Android
                    break;
                case RuntimePlatform.IPhonePlayer:
                    bleBridge = new iOSBleBridge();
                    break;
                default:
                    bleBridge = new DummyBleBridge();
                    bleBridge.SetScanPeriod(10);
                    break;
            }
            // Enable native debug logging forwarded into updateLog
            bleBridge.EnableDebug(true, (log) => { updateLog("[BLE-NATIVE] " + log); });
            // Startup the bridge and provide callbacks
            bleBridge.Startup(true, this.StartupAction, this.ErrorAction,
                              this.StateUpdateAction, this.DidUpdateRssiAction);
            bleBridge.StopScanning();
            SetStatus("BLE Initializing...");

            // START polling native AAR for passkey (Option A)
            StartPasskeyPoll();
        }

        // Start helper on Android to report native pairing / SMP events into Unity via a Java helper class
        private void StartAndroidPairingListener()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                using (var helper = new AndroidJavaClass("com.spod.pairing.SpodPairingHelper"))
                {
                    helper.CallStatic("start", activity);
                }
            }
            updateLog("Application: Android pairing listener started.");
        }
        catch (Exception e)
        {
            updateLog("Application: Failed to start pairing listener: " + e.Message);
        }
#endif
        }

        private void OnDestroy()
        {
            // STOP polling for native passkey
            StopPasskeyPoll();

#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var helper = new AndroidJavaClass("com.spod.pairing.SpodPairingHelper"))
            {
                // NOTE: some helper implementations expect an Activity parameter for stop().
                // If your Java stop signature requires activity, update this call accordingly.
                try { helper.CallStatic("stop"); } catch { /* ignore if stop() signature different */ }
            }
        }
        catch { }
#endif
            // If connected, request a graceful disconnect via the bridge
            if (bleBridge != null && !string.IsNullOrEmpty(connectedDeviceId))
            {
                bleBridge.DisconnectFromPeripheralWithIdentifier(
                    connectedDeviceId, this.DisconnectedPeripheralAction);
            }
        }

        // This method is called by Java helper (Android) when native pairing produces a passkey
        public void OnNativePairingPasskey(string passkeyStr)
        {
            updateLog("Application: Native pairing passkey from Android = " + passkeyStr);
            Debug.Log("Application: Native pairing passkey from Android = " + passkeyStr);
            if (int.TryParse(passkeyStr, out int pk))
            {
                string six = pk.ToString("D6");
                updateLog("Application: PASSKEY (from SMP) = " + six);
                Debug.Log("Application: PASSKEY (from SMP) = " + six);
                if (passkeyText != null)
                    passkeyText.text = "PASSKEY: " + six;
            }
            else
            {
                updateLog("Application: Failed to parse native passkey: " + passkeyStr);
                Debug.Log("Application: Failed to parse native passkey: " + passkeyStr);
            }
        }

        // =====================================================================
        // PUBLIC UI BUTTON HOOKS
        // Methods meant to be bound to UI buttons in Unity (Scan, Disconnect, etc.)
        // =====================================================================
        /// <summary>
        /// Scan button se connect karo
        /// </summary>
        public void Scan()
        {
            scanPanel.SetActive(true);
            if (bleBridge == null)
            {
                updateLog("Application: BLE bridge not initialized.");
                Debug.Log("Application: BLE bridge not initialized.");
                return;
            }
            updateLog("Application: Scanning for BLE devices...");
            Debug.Log("Application: Scanning for BLE devices...");
            ClearDeviceList();
            isScanning = true;
            SetStatus("Scanning...");
            // Advertised services filter: null -> all devices, we filter by name
            bleBridge.ScanForPeripheralsWithServiceUUIDs(
                null,
                this.DiscoveredPeripheralAction
            );
        }
        /// <summary>
        /// Disconnect button
        /// </summary>
        public void Disconnect()
        {
            updateLog("Application: Disconnect requested. deviceId=" + connectedDeviceId);
            if (bleBridge != null && connectedDeviceId != null)
            {
                bleBridge.DisconnectFromPeripheralWithIdentifier(
                    connectedDeviceId,
                    this.DisconnectedPeripheralAction
                );
            }
            else
            {
                updateLog("Application: No device to disconnect.");
                Debug.Log("Application: No device to disconnect.");
            }
        }

        // =====================================================================
        // INTERNAL: CONNECT FLOW
        // Helpers for initiating a connection and handling discovery callbacks
        // =====================================================================
        private void ConnectToDevice(string peripheralId, string name)
        {
            if (bleBridge == null)
            {
                updateLog("Application: BLE bridge not initialized.");
                return;
            }
            updateLog("Application: Connecting to " + name + " (" + peripheralId + ")");
            Debug.Log("Application: Connecting to " + name + " (" + peripheralId + ")");
            SetStatus("Connecting to " + name + "...");
            connectedDeviceId = peripheralId;
            bleBridge.ConnectToPeripheralWithIdentifier(
                peripheralId,
                this.ConnectedPeripheralAction,
                this.DiscoveredServiceAction,
                this.DiscoveredCharacteristicAction,
                this.DiscoveredDescriptorAction,
                this.DisconnectedPeripheralAction
            );
        }

        // =====================================================================
        // UI LOG + STATUS HELPERS
        // Utility methods for updating the on-screen log and status label.
        // =====================================================================
        private void updateLog(string newline)
        {
            Debug.Log(newline);
            if (logText != null)
            {
                logText.text += newline + "\n\n";
                if (scrollRect != null)
                {
                    if (logText.preferredHeight > scrollRect.gameObject.GetComponent<RectTransform>().rect.height)
                    {
                        var fitter = logText.gameObject.GetComponent<ContentSizeFitter>();
                        if (fitter != null)
                            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                        scrollRect.verticalNormalizedPosition = 0;
                    }
                }
            }
        }
        private void SetStatus(string msg)
        {
            if (statusText != null)
                statusText.text = msg;
            updateLog("STATUS: " + msg);
        }
        private void ClearDeviceList()
        {
            discoveredDevices.Clear();
            if (deviceListParent == null) return;
            for (int i = deviceListParent.childCount - 1; i >= 0; i--)
            {
                Destroy(deviceListParent.GetChild(i).gameObject);
            }
        }
        private void CreateDeviceButton(string peripheralId, string name)
        {
            if (deviceButtonPrefab == null || deviceListParent == null)
            {
                updateLog("Application: Device list UI not set (prefab/parent missing).);");
                return;
            }
            GameObject go = Instantiate(deviceButtonPrefab, deviceListParent);
            go.name = "DeviceButton_" + name;
            TMP_Text label = go.GetComponentInChildren<TMP_Text>();
            if (label != null)
                label.text = name;
            Button btn = go.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.AddListener(() =>
                {
                    // Stop scanning when user selects a device
                    if (isScanning)
                    {
                        isScanning = false;
                        bleBridge.StopScanning();
                    }
                    ConnectToDevice(peripheralId, name);
                });
            }
            updateLog("Application: Created button for " + name + " (" + peripheralId + ")");
        }

        /// <summary>
        /// Create for test the data command to pCB by application
        /// (This sends raw packet bytes into the device PKTDATA characteristic.)
        /// </summary>
        /// <param name="state"></param>

        public void SendDebugCommandToESP32(string command)
        {
            if (isConnected && connectedDeviceId != null)
            {
                byte[] commandBytes = Encoding.UTF8.GetBytes(command);
                bleBridge.WriteCharacteristicWithIdentifiers(
                    connectedDeviceId,
                    SPOD_SERVICE_UUID,
                    PKTDATA_CHARACTERISTIC,   // characteristic used for custom packets
                    commandBytes,
                    commandBytes.Length,
                    false,
                    this.DidWriteCharacteristicAction
                );
            }
        }



        void OnWriteConfirmed(string device, string service, string characteristic)
        {
            // Update UI or trigger next command in a sequence
            Debug.Log($"[Unity Debug]: Command '' sent successfully.");
            updateLog($"[Unity Debug]: Sent CMD: {""}");
        }




        // =====================================================================
        // BLE CALLBACKS (similar style to BlueRx)
        // Callbacks invoked by the IBleBridge implementation when BLE events happen.
        // =====================================================================
        private void StateUpdateAction(string state)
        {
            updateLog("Adapter: State Update = " + state);
            SetStatus("Adapter: " + state);
        }
        private void StartupAction()
        {
            updateLog("Bridge: Startup complete");
            SetStatus("BLE Ready");
        }
        private void ShutdownAction()
        {
            updateLog("Bridge: Shutdown");
            SetStatus("BLE Shutdown");
        }
        private void ErrorAction(string error)
        {
            updateLog("Error: " + error);
            SetStatus("Error: " + error);
        }
        private void DiscoveredPeripheralAction(string peripheralId, string name)
        {
            // Called during scanning whenever a peripheral is discovered. Filters by name prefix
            updateLog("Bridge: Discovered Device = " + name + ", " + peripheralId);
            Debug.Log("Bridge: Discovered Device = " + name + ", " + peripheralId);
            if (string.IsNullOrEmpty(name))
                return;
            // Sirf sPOD related devices dikhayenge
            if (!name.Contains(DEVICE_NAME_PREFIX))
                return;
            updateLog("Bridge: Found sPOD device = " + name + ", " + peripheralId);
            Debug.Log("Bridge: Found sPOD device = " + name + ", " + peripheralId);
            // Duplicate avoid
            if (discoveredDevices.ContainsKey(peripheralId))
                return;
            discoveredDevices[peripheralId] = name;
            CreateDeviceButton(peripheralId, name);
        }
        private void RetrievedConnectedPeripheralAction(string peripheralId, string name)
        {
            updateLog("Bridge: Retrieved Device = " + name + ", " + peripheralId);
        }
        private void ConnectedPeripheralAction(string peripheralId, string name)
        {
            // Called when the bridge confirms a connection to a peripheral
            updateLog("Bridge: Connected to Device = " + name + ", " + peripheralId);
            Debug.Log("Bridge: Connected to Device = " + name + ", " + peripheralId);
            isConnected = true;
            connectedDeviceId = peripheralId;
            SetStatus("Connected: " + name);
            updateLog("Application: Waiting for POWER packets (voltage/current)...");
            Debug.Log("Application: Waiting for POWER packets (voltage/current)...");
            SubscribePktData();

        }
        private void DisconnectedPeripheralAction(string peripheralId, string name)
        {
            updateLog("Bridge: Disconnected from Device = " + name + ", " + peripheralId);
            isConnected = false;
            if (connectedDeviceId == peripheralId)
                connectedDeviceId = null;
            SetStatus("Disconnected");

        }
        private void DiscoveredServiceAction(string peripheralId, string service)
        {
            updateLog("Bridge: Discovered Service = " + service + ", " + peripheralId);
        }
        private void DiscoveredCharacteristicAction(string peripheralId, string service, string characteristic)
        {
            updateLog("Bridge: Discovered Characteristic = " + characteristic + ", " + service + ", " + peripheralId);

            if (peripheralId != connectedDeviceId)
                return;

            // PASSKEY
            if (service.Equals(SPOD_SERVICE_UUID, StringComparison.OrdinalIgnoreCase) &&
                characteristic.Equals(PASSKEY_CHARACTERISTIC, StringComparison.OrdinalIgnoreCase))
            {
                updateLog("Application: PASSKEY characteristic found, subscribing...");
                SubscribePasskey();
            }

            // COMM
            if (service.Equals(SPOD_SERVICE_UUID, StringComparison.OrdinalIgnoreCase) &&
                characteristic.Equals(COMM_CHARACTERISTIC, StringComparison.OrdinalIgnoreCase))
            {
                updateLog("Application: COMM characteristic found, subscribing...");
                SubscribeComm();
            }

            // 🔥 PKT DATA (ADD THIS)
            if (service.Equals(SPOD_SERVICE_UUID, StringComparison.OrdinalIgnoreCase) &&
                characteristic.Equals(PKTDATA_CHARACTERISTIC, StringComparison.OrdinalIgnoreCase))
            {
                updateLog("Application: PKT DATA characteristic found, subscribing...");
                SubscribePktData();
            }
        }
        private void DiscoveredDescriptorAction(string peripheralId, string service, string characteristic, string descriptor)
        {
            updateLog("Bridge: Discovered Descriptor = " + descriptor + ", " + characteristic + ", " + peripheralId);
        }
        private void DidWriteCharacteristicAction(string peripheralId, string service, string characteristic)
        {
            updateLog("Bridge: Did Write Characteristic = " + characteristic + ", " + service + ", " + peripheralId);
        }
        private void DidWriteDescriptorAction(string peripheralId, string characteristic, string descriptor)
        {
            updateLog("Bridge: Did Write Descriptor = " + descriptor + ", " + characteristic + ", " + peripheralId);
        }
        private void DidReadDescriptorAction(string peripheralId, string characteristic, string descriptor, byte[] data)
        {
            updateLog("Bridge: Did Read Descriptor = " + descriptor + ", " + characteristic + ", " + peripheralId);
        }
        private void DidUpdateRssiAction(string peripheralId, string rssi)
        {
            updateLog("Bridge: RSSI Update = " + rssi + ", " + peripheralId);
        }
        // =====================================================================
        // PASSKEY HANDLING
        // Logic for subscribing to passkey characteristic and parsing incoming passkey values
        // =====================================================================
        private void SubscribePasskey()
        {
            if (!isConnected || string.IsNullOrEmpty(connectedDeviceId) || bleBridge == null)
                return;
            updateLog("Application: Subscribing to PASSKEY characteristic...");
            Debug.Log("Application: Subscribing to PASSKEY characteristic...");
            // Subscribe (Indication recommended for critical values)
            bleBridge.SubscribeToCharacteristicWithIdentifiers(
                connectedDeviceId,
                SPOD_SERVICE_UUID,
                PASSKEY_CHARACTERISTIC,
                notificationAction: (id, service, characteristic) =>
                {
                    updateLog("Bridge: PASSKEY notification state updated = " + characteristic);
                    Debug.Log("Bridge: PASSKEY notification state updated = " + characteristic);
                },
                action: (id, service, characteristic, data) =>
                {
                    HandlePasskeyData(data);
                },
                isIndication: true
            );
            // Optional initial read
            bleBridge.ReadCharacteristicWithIdentifiers(
                connectedDeviceId,
                SPOD_SERVICE_UUID,
                PASSKEY_CHARACTERISTIC,
                (id, service, characteristic, data) =>
                {
                    updateLog("Bridge: PASSKEY initial read.");
                    Debug.Log("Bridge: PASSKEY initial read.");
                    Debug.Log("PASSKEY READ RAW = " + (data == null ? "<null>" : BitConverter.ToString(data)));
                    updateLog("PASSKEY READ RAW = " + (data == null ? "<null>" : BitConverter.ToString(data)));
                    HandlePasskeyData(data);
                }
            );
        }
        private void HandlePasskeyData(byte[] data)
        {
            if (data == null || data.Length == 0) return;
            string ascii = Encoding.ASCII.GetString(data).Trim('\0', '\r', '\n', ' ');
            updateLog("PASSKEY raw = " + BitConverter.ToString(data));

            // try ascii hex first
            if (TryParseAsciiHex(ascii, out int parsed))
            {
                string six = parsed.ToString("D6", CultureInfo.InvariantCulture);
                updateLog("PASSKEY parsed HEX -> " + six);
                if (passkeyText != null) passkeyText.text = "PASSKEY: " + six;
                return;
            }

            // fallback: LE uint32 -> 6-digit. Only show if non-zero (avoid showing 000000 for empty/invalid)
            int pk = ParseUInt32LittleEndian(data);
            if (pk > 0)
            {
                string six2 = pk.ToString("D6", CultureInfo.InvariantCulture);
                updateLog("PASSKEY parsed LE -> " + six2);
                if (passkeyText != null) passkeyText.text = "PASSKEY: " + six2;
            }
            else
            {
                updateLog("PASSKEY parse yielded 0/invalid, ignoring.");
            }
        }
        private bool TryParseAsciiHex(string hex, out int value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(hex))
                return false;
            hex = hex.Replace("0x", "").Replace(" ", "").Trim();
            if (hex.Length == 0)
                return false;
            if (hex.Length > 8)
                hex = hex.Substring(hex.Length - 8);
            bool ok = int.TryParse(
                hex,
                NumberStyles.HexNumber,
                CultureInfo.InvariantCulture,
                out value
            );
            if (!ok)
            {
                updateLog("Application: Failed to parse HEX passkey: '" + hex + "'");
                Debug.Log("Application: Failed to parse HEX passkey: '" + hex + "'");
            }
            return ok;
        }
        private int ParseUInt32LittleEndian(byte[] data)
        {
            uint v = 0;
            int len = Mathf.Min(4, data.Length);
            for (int i = 0; i < len; i++)
            {
                v |= (uint)data[i] << (8 * i);
            }
            int result = (int)(v % 1_000_000);
            updateLog("Application: Parsed LE uint32 passkey raw=" + v + " -> " + result);
            Debug.Log("Application: Parsed LE uint32 passkey raw=" + v + " -> " + result);
            return result;
        }
        private void ShowPasskey(string passkey)
        {
            string sixDigit = passkey;
            updateLog("Application: PASSKEY (decimal) = " + sixDigit);
            Debug.Log("Application: PASSKEY (decimal) = " + sixDigit);
            if (passkeyText != null)
                passkeyText.text = "PASSKEY: " + sixDigit;
        }

        // =================== NEW: Native passkey polling coroutine ===================
        // Periodically asks Android helper for the last passkey. Useful when native OS handles pairing dialogs
        private void StartPasskeyPoll()
        {
            if (passkeyPollCoroutine == null)
                passkeyPollCoroutine = StartCoroutine(PasskeyPollLoop());
        }

        private void StopPasskeyPoll()
        {
            if (passkeyPollCoroutine != null)
            {
                StopCoroutine(passkeyPollCoroutine);
                passkeyPollCoroutine = null;
            }
        }

        private IEnumerator PasskeyPollLoop()
        {
            while (true)
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                    try
                    {
                        using (var helper = new AndroidJavaClass("com.spod.pairing.SpodPairingHelper"))
                        {
                            int pk = helper.CallStatic<int>("getLastPasskey");
                            if (pk > 0 && pk != lastNativePasskey)
                            {
                                lastNativePasskey = pk;
                                string six = pk.ToString("D6", CultureInfo.InvariantCulture);
                                updateLog("Application: Native PASSKEY detected (poll): " + six);
                                if (passkeyText != null) passkeyText.text = "PASSKEY: " + six;
                            }
                        }
                    }
                    catch (Exception)
                    {
                        // ignore, helper might not exist on non-android / if aar not present
                    }
#endif
                yield return new WaitForSeconds(0.5f);
            }
        }
        // =====================================================================

        // =====================================================================
        // COMM CHARACTERISTIC (sPOD packet communication)
        // Subscribe to COMM characteristic to receive structured sPOD packets
        // =====================================================================
        private void SubscribePktData()
        {
            // Guard: ensure we're connected and bridge is available
            if (!isConnected || string.IsNullOrEmpty(connectedDeviceId) || bleBridge == null)
            {
                updateLog("SubscribePktData: not ready (connected/ids/bridge missing), skipping subscription.");
                return;
            }

            updateLog("Application: Subscribing to PKT DATA characteristic");
            deviceButtonPanel.gameObject.SetActive(false);
            bleBridge.SubscribeToCharacteristicWithIdentifiers(
                connectedDeviceId,
                SPOD_SERVICE_UUID,
                PKTDATA_CHARACTERISTIC,
                // notification state
                (id, service, characteristic) =>
                {
                    updateLog("PKT DATA notification ENABLED");
                    Debug.Log("PKT DATA notification ENABLED");
                },

                // 🔥 YAHI SE DATA AAYEGA
                (id, service, characteristic, data) =>
                {
                    Debug.Log("PKT DATA RX = " + BitConverter.ToString(data));
                    HandlePktData(data);
                },

                false
            );
        }
        void HandlePktData(byte[] data)
        {
            if (data == null || data.Length < 10)
                return;

            Debug.Log("PKT RX = " + BitConverter.ToString(data));

            // Check STX & ETX
            if (data[0] != 0x02 || data[data.Length - 1] != 0x03)
            {
                Debug.Log("Invalid packet");
                return;
            }

            byte type = data[2];
            byte pktType = (byte)(type & 0x0F);

            // 🔥 PCM STATUS
            if (pktType == 0x04)
            {
                ParsePcmStatus(data);
            }
            // 🔥 SWITCH STATUS — check full type byte (not nibble) since 0xB6 uniquely identifies this packet
            else if (type == TYPE_SWITCH_STATUS) // 0xB6
            {
                ParseSwitchStatus(data);
            }
        }


        private void SubscribeComm()
        {
            if (!isConnected || string.IsNullOrEmpty(connectedDeviceId) || bleBridge == null)
                return;

            updateLog("Application: Subscribing to COMM characteristic (Notify)");

            bleBridge.SubscribeToCharacteristicWithIdentifiers(
                connectedDeviceId,
                SPOD_SERVICE_UUID,
                COMM_CHARACTERISTIC,

                (id, service, characteristic) =>
                {
                    updateLog("COMM notification ENABLED");
                },

                (id, service, characteristic, data) =>
                {
                    Debug.Log("COMM RX = " + BitConverter.ToString(data));
                    updateLog("COMM RX = " + BitConverter.ToString(data));
                    //HandlePktData(data);
                },

                false
            );
        }// <summary> 
        /// Ye function use karke tu SPOD ko koi bhi raw packet bhej sakta hai...
        /// (Baad me hum iske andar packet builder dal sakte hain.)
        /// </summary>
        public void SendComm(byte[] payload, bool withResponse = false)
        {
            if (!isConnected || string.IsNullOrEmpty(connectedDeviceId) || bleBridge == null)
            {
                updateLog("Application: Cannot send COMM, not connected.");
                Debug.Log("Application: Cannot send COMM, not connected.");
                return;
            }
            if (payload == null || payload.Length == 0)
            {
                updateLog("Application: COMM payload empty.");
                Debug.Log("Application: COMM payload empty.");
                return;
            }
            updateLog("Application: COMM TX = " + BitConverter.ToString(payload));
            Debug.Log("Application: COMM TX = " + BitConverter.ToString(payload));
            bleBridge.WriteCharacteristicWithIdentifiers(
                connectedDeviceId,
                SPOD_SERVICE_UUID,
                COMM_CHARACTERISTIC,
                payload,
                payload.Length,
                withResponse,
                this.DidWriteCharacteristicAction
            );
        }

        // ===================== SWITCH PACKET HELPERS (added) =====================
        // Helpers to build and send the sPOD "switch status" packets (used to toggle remote switches)
        // These construct the protocol frame, compute CRC16 and write to the PKTDATA characteristic.
        // APP identifier (3 bytes)
        private byte[] mySrcMac = new byte[] { 0xAA, 0xBB, 0xCC };
        private const byte STX = 0x02;
        private const byte ETX = 0x03;
        private const byte TYPE_SWITCH_STATUS = 0xB6;
        private const byte PAYLOAD_LEN = 0x0B;

        private const byte TOGGLE_INPUT = 0x01;
        private const byte TURNOFF_INPUT = 0x10;

        private const uint OFF_COLOR = 0x000000;
        private const uint RED_COLOR = 0xFF0000;
        private const uint GREEN_COLOR = 0x00FF00;

        private byte seqCounter = 0x00; // packet sequence counter, increments per packet

        private static readonly ushort[] crc16_table = new ushort[]
        {
            0x0000,0x1021,0x2042,0x3063,0x4084,0x50a5,0x60c6,0x70e7,
            0x8108,0x9129,0xa14a,0xb16b,0xc18c,0xd1ad,0xe1ce,0xf1ef,
            0x1231,0x0210,0x3273,0x2252,0x52b5,0x4294,0x72f7,0x62d6,
            0x9339,0x8318,0xb37b,0xa35a,0xd3bd,0xc39c,0xf3ff,0xe3de,
            0x2462,0x3443,0x0420,0x1401,0x64e6,0x74c7,0x44a4,0x5485,
            0xa56a,0xb54b,0x8528,0x9509,0xe5ee,0xf5cf,0xc5ac,0xd58d,
            0x3653,0x2672,0x1611,0x0630,0x76d7,0x66f6,0x5695,0x46b4,
            0xb75b,0xa77a,0x9719,0x8738,0xf7df,0xe7fe,0xd79d,0xc7bc,
            0x48c4,0x58e5,0x6886,0x78a7,0x0840,0x1861,0x2802,0x3823,
            0xc9cc,0xd9ed,0xe98e,0xf9af,0x8948,0x9969,0xa90a,0xb92b,
            0x5af5,0x4ad4,0x7ab7,0x6a96,0x1a71,0x0a50,0x3a33,0x2a12,
            0xdbfd,0xcbdc,0xfbbf,0xeb9e,0x9b79,0x8b58,0xbb3b,0xab1a,
            0x6ca6,0x7c87,0x4ce4,0x5cc5,0x2c22,0x3c03,0x0c60,0x1c41,
            0xedae,0xfd8f,0xcdec,0xddcd,0xad2a,0xbd0b,0x8d68,0x9d49,
            0x7e97,0x6eb6,0x5ed5,0x4ef4,0x3e13,0x2e32,0x1e51,0x0e70,
            0xff9f,0xefbe,0xdfdd,0xcffc,0xbf1b,0xaf3a,0x9f59,0x8f78,
            0x9188,0x81a9,0xb1ca,0xa1eb,0xd10c,0xc12d,0xf14e,0xe16f,
            0x1080,0x00a1,0x30c2,0x20e3,0x5004,0x4025,0x7046,0x6067,
            0x83b9,0x9398,0xa3fb,0xb3da,0xc33d,0xd31c,0xe37f,0xf35e,
            0x02b1,0x1290,0x22f3,0x32d2,0x4235,0x5214,0x6277,0x7256,
            0xb5ea,0xa5cb,0x95a8,0x8589,0xf56e,0xe54f,0xd52c,0xc50d,
            0x34e2,0x24c3,0x14a0,0x0481,0x7466,0x6447,0x5424,0x4405,
            0xa7db,0xb7fa,0x8799,0x97b8,0xe75f,0xf77e,0xc71d,0xd73c,
            0x26d3,0x36f2,0x0691,0x16b0,0x6657,0x7676,0x4615,0x5634,
            0xd94c,0xc96d,0xf90e,0xe92f,0x99c8,0x89e9,0xb98a,0xa9ab,
            0x5844,0x4865,0x7806,0x6827,0x18c0,0x08e1,0x3882,0x28a3,
            0xcb7d,0xdb5c,0xeb3f,0xfb1e,0x8bf9,0x9bd8,0xabbb,0xbb9a,
            0x4a75,0x5a54,0x6a37,0x7a16,0x0af1,0x1ad0,0x2ab3,0x3a92,
            0xfd2e,0xed0f,0xdd6c,0xcd4d,0xbdaa,0xad8b,0x9de8,0x8dc9,
            0x7c26,0x6c07,0x5c64,0x4c45,0x3ca2,0x2c83,0x1ce0,0x0cc1,
            0xef1f,0xff3e,0xcf5d,0xdf7c,0xaf9b,0xbfba,0x8fd9,0x9ff8,
            0x6e17,0x7e36,0x4e55,0x5e74,0x2e93,0x3eb2,0x0ed1,0x1ef0
        };

        void SendSwitchOn(byte switchIndex, byte ownerAddr, byte[] dstMac, byte[] srcMac, uint color = GREEN_COLOR)
        {
            Debug.Log("Sending Pkt to On");
            // packet layout: STX, SEQ, TYPE, DST(3), LENG, ~LENG, SRC(3), payload(8), CRC(2), ETX
            int packetLen = 1 + 1 + 1 + 3 + 1 + 1 + 3 + 8 + 2 + 1;
            byte[] packet = new byte[packetLen];
            int i = 0;

            packet[i++] = STX;
            packet[i++] = seqCounter++;
            packet[i++] = TYPE_SWITCH_STATUS;

            Array.Copy(dstMac, 0, packet, i, 3);
            i += 3;

            packet[i++] = PAYLOAD_LEN;
            packet[i++] = (byte)(PAYLOAD_LEN ^ 0xFF);

            Array.Copy(srcMac, 0, packet, i, 3);
            i += 3;

            // ---- switch_status_t payload ----
            packet[i++] = switchIndex;         // index
            packet[i++] = TOGGLE_INPUT;        // activation
            packet[i++] = ownerAddr;           // owner
            packet[i++] = 0x00;                // icon_id

            // color (little-endian)
            packet[i++] = (byte)(color & 0xFF);
            packet[i++] = (byte)((color >> 8) & 0xFF);
            packet[i++] = (byte)((color >> 16) & 0xFF);
            packet[i++] = (byte)((color >> 24) & 0xFF);

            // CRC16 over packet[0..i-1]
            ushort crc = Crc16_Ccitt(packet, 0, i);
            packet[i++] = (byte)(crc >> 8);
            packet[i++] = (byte)(crc & 0xFF);

            packet[i++] = ETX;

            SendBlePacket(packet);
        }

        void SendSwitchOff(byte switchIndex, byte ownerAddr, byte[] dstMac, byte[] srcMac)
        {
            Debug.Log("Sending Pkt to Off");
            int packetLen = 1 + 1 + 1 + 3 + 1 + 1 + 3 + 8 + 2 + 1;
            byte[] packet = new byte[packetLen];
            int i = 0;

            packet[i++] = STX;
            packet[i++] = seqCounter++;
            packet[i++] = TYPE_SWITCH_STATUS;

            Array.Copy(dstMac, 0, packet, i, 3);
            i += 3;

            packet[i++] = PAYLOAD_LEN;
            packet[i++] = (byte)(PAYLOAD_LEN ^ 0xFF);

            Array.Copy(srcMac, 0, packet, i, 3);
            i += 3;

            // ---- switch_status_t payload ----
            packet[i++] = switchIndex;         // index
            packet[i++] = TURNOFF_INPUT;       // activation
            packet[i++] = ownerAddr;           // owner
            packet[i++] = 0x00;                // icon_id

            // OFF color (4 bytes)
            packet[i++] = 0x00;
            packet[i++] = 0x00;
            packet[i++] = 0x00;
            packet[i++] = 0x00;

            ushort crc = Crc16_Ccitt(packet, 0, i);
            packet[i++] = (byte)(crc >> 8);
            packet[i++] = (byte)(crc & 0xFF);

            packet[i++] = ETX;

            SendBlePacket(packet);
        }

        public void TurnOnOffSwitch(bool turnOn, int index)
        {
            // Public helper called from UI: simply forwards request to ToggleSwitch after validating connection
            if (string.IsNullOrEmpty(connectedDeviceId) || bleBridge == null)
            {
                updateLog("Application: Not connected, cannot toggle switch.");
                Debug.Log("Application: Not connected, cannot toggle switch.");
                return;
            }

            // Forward request to ToggleSwitch which builds and sends the packet
            ToggleSwitch(turnOn, index);
        }

        // Public toggle method
        public void ToggleSwitch(bool turnOn, int index)
        {
            // Ensure we're connected before attempting to send packet
            if (string.IsNullOrEmpty(connectedDeviceId) || bleBridge == null)
            {
                updateLog("Application: Not connected, cannot toggle switch.");
                return;
            }

            byte[] dst = DestinationMac();
            byte owner = 0x01; // default owner address, can be made configurable if needed

            // Use the provided index when constructing the packet
            byte switchIdx = (byte)index;
            if (turnOn)
                SendSwitchOn(switchIdx, owner, dst, mySrcMac, GREEN_COLOR);
            else
                SendSwitchOff(switchIdx, owner, dst, mySrcMac);
        }

        byte[] DestinationMac()
        {
            // Convert the string peripheral id into 3 byte destination mac used by protocol
            if (string.IsNullOrEmpty(connectedDeviceId))
                return new byte[3] { 0xFF, 0xFF, 0xFF };

            string[] parts = connectedDeviceId.Split(':');
            if (parts.Length < 6)
                return new byte[3] { 0xFF, 0xFF, 0xFF };

            byte[] dstMac = new byte[3];
            try
            {
                dstMac[0] = Convert.ToByte(parts[3], 16);
                dstMac[1] = Convert.ToByte(parts[4], 16);
                dstMac[2] = Convert.ToByte(parts[5], 16);
            }
            catch
            {
                dstMac = new byte[3] { 0xFF, 0xFF, 0xFF };
            }
            return dstMac;
        }

        void SendBlePacket(byte[] dataPkt)
        {
            // Generic writer that sends a prepared packet to the PKTDATA characteristic
            if (bleBridge == null || string.IsNullOrEmpty(connectedDeviceId))
            {
                updateLog("Application: Cannot send packet, not connected.");
                return;
            }
            bleBridge.WriteCharacteristicWithIdentifiers(connectedDeviceId, SPOD_SERVICE_UUID, PKTDATA_CHARACTERISTIC, dataPkt, dataPkt.Length, true, this.DidWriteCharacteristicAction);
        }

        public static ushort Crc16_Ccitt(byte[] data, int offset, int length)
        {
            // Compute CRC16-CCITT using the lookup table above. Used by firmware packet format.
            if (data == null)
                throw new ArgumentNullException(nameof(data));
            if (offset < 0 || length < 0 || offset + length > data.Length)
                throw new ArgumentOutOfRangeException($"Invalid CRC range offset={offset}, length={length}, dataLen={data.Length}");

            ushort crc = 0x0000; // EXACT match to C code used in firmware
            for (int i = 0; i < length; i++)
            {
                byte index = (byte)(((crc >> 8) ^ data[offset + i]) & 0xFF);
                crc = (ushort)((crc << 8) ^ crc16_table[index]);
            }
            return crc;
        }

        private void RequestBluetoothPermissions()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            // Android 12+ and legacy permissions required for BLE operations.
            string[] perms = new string[] {
                "android.permission.ACCESS_FINE_LOCATION",
                "android.permission.BLUETOOTH_ADMIN",
                "android.permission.BLUETOOTH_ADVERTISE",
                "android.permission.ACCESS_COARSE_LOCATION",
                "android.permission.BLUETOOTH_SCAN",
                "android.permission.BLUETOOTH_CONNECT"
            };

            // Check which permissions are already granted
            bool[] results = AndroidRuntimePermissions.CheckPermissions(perms);
            var toRequest = new List<string>();
            for (int i = 0; i < perms.Length; i++)
            {
                if (!results[i])
                    toRequest.Add(perms[i]);
            }

            // Request any missing permissions asynchronously
            if (toRequest.Count > 0)
            {
                AndroidRuntimePermissions.RequestPermissionsAsync(toRequest.ToArray(), (AndroidRuntimePermissions.Permission[] callbackResults) =>
                {
                    for (int i = 0; i < callbackResults.Length; i++)
                    {
                        updateLog($"Permission {toRequest[i]} result = {callbackResults[i]}");
                    }
                });
            }
#else
            // No-op on non-Android platforms
            updateLog("RequestBluetoothPermissions: not Android platform, skipping.");
#endif
        }
        private void Awake()
        {
            // Ensure permissions are requested early
            RequestBluetoothPermissions();
            Instance = this;
        }
        void ParsePcmStatus(byte[] data)
        {
            updateLog("ParsePcmStatus RAW: " + BitConverter.ToString(data));

            // Frame sanity
            if (data == null || data.Length < 19)
            {
                updateLog($"ParsePcmStatus: too short ({data?.Length ?? 0}), need 19");
                Debug.Log($"ParsePcmStatus: too short ({data?.Length ?? 0}), need 19");
                return;
            }
            if (data[0] != 0x02 || data[^1] != 0x03)
            {
                updateLog("ParsePcmStatus: bad framing (STX/ETX)");
                Debug.Log("ParsePcmStatus: bad framing (STX/ETX)");
                return;
            }

            // Header indices based on firmware table
            byte len = data[6];
            byte nlen = data[7];
            if (((byte)(len ^ 0xFF)) != nlen)
            {
                updateLog($"ParsePcmStatus: LEN mismatch len=0x{len:X2} ~len=0x{nlen:X2}");
                Debug.Log($"ParsePcmStatus: LEN mismatch len=0x{len:X2} ~len=0x{nlen:X2}");
                return;
            }
            if (len != 0x08)
            {
                updateLog($"ParsePcmStatus: unexpected payload len={len}, expected 8");
                Debug.Log($"ParsePcmStatus: unexpected payload len={len}, expected 8");
                return;
            }

            int payloadStart = 8; // <-- FIXED (was 7)

            // pcm_status_t layout
            byte flags = data[payloadStart + 0];
            byte inputs = data[payloadStart + 1];
            byte changed = data[payloadStart + 2];
            byte triggers = data[payloadStart + 3];

            ushort rawVolt = (ushort)(data[payloadStart + 4] | (data[payloadStart + 5] << 8));
            ushort rawTemp = (ushort)(data[payloadStart + 6] | (data[payloadStart + 7] << 8));

            float voltage = rawVolt / 10f;
            float temperature = rawTemp / 10f;

            Debug.Log($"PCM flags=0x{flags:X2} inputs=0x{inputs:X2} changed=0x{changed:X2} triggers=0x{triggers:X2}");
            updateLog($"POWER → {voltage:F1}V | {temperature:F1}C");
            Debug.Log($"POWER → {voltage:F1}V | {temperature:F1}C");

            if (voltageText != null) voltageText.text = $"{voltage:F1} V";
            if (currentText != null) currentText.text = $"{temperature:F1} °C";
        }

        void ParseSwitchStatus(byte[] data)
        {
            updateLog("ParseSwitchStatus RAW: " + BitConverter.ToString(data));

            // Frame sanity: STX+SEQ+TYPE+DSTMAC(3)+LEN+~LEN+SRCMAC(3)+PAYLOAD(8)+CRC(2)+ETX = 22 bytes minimum
            if (data == null || data.Length < 22)
            {
                updateLog($"ParseSwitchStatus: too short ({data?.Length ?? 0}), need 22");
                Debug.Log($"ParseSwitchStatus: too short ({data?.Length ?? 0}), need 22");
                return;
            }
            if (data[0] != 0x02 || data[^1] != 0x03)
            {
                updateLog("ParseSwitchStatus: bad framing (STX/ETX)");
                Debug.Log("ParseSwitchStatus: bad framing (STX/ETX)");
                return;
            }

            byte len = data[6];
            byte nlen = data[7];
            if (((byte)(len ^ 0xFF)) != nlen)
            {
                updateLog($"ParseSwitchStatus: LEN mismatch len=0x{len:X2} ~len=0x{nlen:X2}");
                Debug.Log($"ParseSwitchStatus: LEN mismatch len=0x{len:X2} ~len=0x{nlen:X2}");
                return;
            }

            // Packet layout: header(8) + SRCMAC(3) + payload(8) + CRC(2) + ETX
            // SRCMAC at [8..10], payload starts at [11]
            int payloadStart = 11;

            // switch_status_t payload layout:
            // [0] switch index (0-63)
            // [1] activation type
            // [2] owner address
            // [3] icon_id
            // [4-5] current (little-endian uint16, in milliamps)
            // [6-7] additional color/data bytes
            byte switchIndex = data[payloadStart + 0];

            // Extract current: little-endian uint16 at payload[4..5], value in milliamps → convert to amps
            ushort rawCurrent = (ushort)(data[payloadStart + 4] | (data[payloadStart + 5] << 8));
            float amps = rawCurrent / 1000f;

            Debug.Log($"SWITCH_STATUS idx={switchIndex} current={amps:F3}A");
            updateLog($"SWITCH[{switchIndex}] → {amps:F3} A");

            // Store the current value for this switch
            switchCurrentAmps[switchIndex] = amps;

            // Update the switch button's current text in the UI (uses SwitchNumber2 text element)
            if (SPODSwitchPanel.sPODSwitchPanelRef != null)
            {
                SPODSwitchPanel.sPODSwitchPanelRef.SetSwitchCurrentText(switchIndex, $"{amps:F2} A");
            }
        }

        // Config packet (0x02) command constants
        private const byte TYPE_CONFIG = 0xA2;               // from doc image2
        private const byte CONFIG_FACTORY_DEFAULTS_CMD = 0x05; // from doc image3
        public void ResetBoardToFactoryDefaults()
        {
            if (string.IsNullOrEmpty(connectedDeviceId) || bleBridge == null)
            {
                updateLog("ResetBoardToFactoryDefaults: Not connected.");
                return;
            }

            // Destination MAC per your protocol helper (last 3 bytes of connectedDeviceId)
            // If firmware expects broadcast, replace with new byte[]{0xFF,0xFF,0xFF}
            byte[] dst = DestinationMac();

            // Payload for short config commands is 1 byte: the CMD
            byte[] payload = new byte[] { CONFIG_FACTORY_DEFAULTS_CMD };

            updateLog("Sending CONFIG_FACTORY_DEFAULTS_CMD (5) ...");

            // Build + send using your existing framing rules
            SendCommandPacket(TYPE_CONFIG, payload, dst);
        }

        private const byte CONFIG_APPLY_CMD = 0x00;

        public IEnumerator ResetBoardToFactoryDefaultsAndApply(float delaySeconds = 0.2f)
        {
            ResetBoardToFactoryDefaults();
            yield return new WaitForSeconds(delaySeconds);

            // Apply
            if (!string.IsNullOrEmpty(connectedDeviceId) && bleBridge != null)
            {
                byte[] dst = DestinationMac();
                SendCommandPacket(TYPE_CONFIG, new byte[] { CONFIG_APPLY_CMD }, dst);
                updateLog("Sent CONFIG_APPLY_CMD (0)");
            }
        }
        // Builds a generic framed packet: STX SEQ TYPE DST(3) LEN ~LEN SRC(3) PAYLOAD CRC16 ETX
        private void SendCommandPacket(byte type, byte[] payload, byte[] dstMac = null)
        {
            if (payload == null) payload = Array.Empty<byte>();
            if (dstMac == null) dstMac = new byte[] { 0xFF, 0xFF, 0xFF }; // broadcast by default

            byte len = (byte)payload.Length;
            byte nlen = (byte)(len ^ 0xFF);

            int packetLen = 1 + 1 + 1 + 3 + 1 + 1 + 3 + payload.Length + 2 + 1;
            byte[] packet = new byte[packetLen];
            int i = 0;

            packet[i++] = STX;
            packet[i++] = seqCounter++;
            packet[i++] = type;

            Array.Copy(dstMac, 0, packet, i, 3); i += 3;

            packet[i++] = len;
            packet[i++] = nlen;

            Array.Copy(mySrcMac, 0, packet, i, 3); i += 3;

            Array.Copy(payload, 0, packet, i, payload.Length); i += payload.Length;

            ushort crc = Crc16_Ccitt(packet, 0, i);
            packet[i++] = (byte)(crc >> 8);
            packet[i++] = (byte)(crc & 0xFF);

            packet[i++] = ETX;

            SendBlePacket(packet);
        }
        public void OnResetDefaultsButtonClicked()
        {
            StartCoroutine(ResetBoardToFactoryDefaultsAndApply());
        }

    }
}
