//using UnityEngine;
//using System.Text;
//using startechplus.ble; // Replace with actual plugin namespace



//public class CheckMessageCommunicateinESP : MonoBehaviour
//{
//    // Assign this component in the Inspector or find it in your code
//    public IBleBridge bleBridge;

//    // --- MUST MATCH UUIDs from ESP32 code above ---
//    private string ServiceUUID = "4fafc201-1fb5-459e-8fcc-cdecfc678eaf";
//    private string CharacteristicTX = "beb5483e-36e1-4688-b7f5-ea07361b26a8"; // Notify
//    private string CharacteristicRX = "ace1e1b4-4b5f-40ac-a2e3-d73181827443"; // Write

//    private string connectedDeviceAddress;

//    void Start()
//    {
//        // 1. Request runtime permissions for Android 12+
//        RequestBluetoothPermissions();
//    }

//    private void RequestBluetoothPermissions()
//    {
//#if UNITY_ANDROID
//        if (!AndroidPermissionsManager.IsPermissionGranted("android.permission.BLUETOOTH_CONNECT") ||
//            !AndroidPermissionsManager.IsPermissionGranted("android.permission.BLUETOOTH_SCAN") ||
//            !AndroidPermissionsManager.IsPermissionGranted("android.permission.ACCESS_FINE_LOCATION"))
//        {
//            AndroidPermissionsManager.RequestPermission("android.permission.BLUETOOTH_CONNECT",
//                                                        "android.permission.BLUETOOTH_SCAN",
//                                                        "android.permission.ACCESS_FINE_LOCATION");
//        }
//#endif
//    }

//    public void StartScanForESP32()
//    {
//        Debug.Log("Starting Scan...");
//        // Filter by the specific service UUID to find only our ESP32-C3
//        bleBridge.ScanForPeripheralsWithServiceUUIDs(
//            new string[] { ServiceUUID },
//            DiscoveredPeripheralAction
//        );
//    }

//    private void DiscoveredPeripheralAction(string deviceName, string deviceAddress)
//    {
//        Debug.Log($"Found: {deviceName} @ {deviceAddress}");
//        if (deviceName == "ESP32C3-DEBUG")
//        {
//            connectedDeviceAddress = deviceAddress;
//            bleBridge.StopScan();
//            ConnectToDevice();
//        }
//    }

//    private void ConnectToDevice()
//    {
//        Debug.Log("Connecting to ESP32C3-DEBUG...");
//        bleBridge.ConnectToPeripheral(connectedDeviceAddress, OnConnectionComplete, null, OnDisconnectionComplete);
//    }

//    private void OnConnectionComplete(string deviceAddress)
//    {
//        Debug.Log("Connected! Starting Service Discovery...");
//        // 2. Discover GATT services once connected
//        bleBridge.DiscoverServicesAndCharacteristics(deviceAddress, OnServiceDiscoveryComplete);
//    }

//    private void OnServiceDiscoveryComplete(string deviceAddress)
//    {
//        Debug.Log("Discovery Complete. Subscribing to notifications (callback)...");
//        // 3. Subscribe to the TX characteristic for callbacks FROM ESP32
//        bleBridge.SubscribeCharacteristic(deviceAddress, ServiceUUID, CharacteristicTX, OnDebugMessageReceived, true);
//        Debug.Log("Ready to send commands to RX characteristic.");
//    }

//    // This is the "Callback by ESP32-C3" method
//    private void OnDebugMessageReceived(string deviceAddress, byte[] messageBytes)
//    {
//        string message = Encoding.UTF8.GetString(messageBytes);
//        Debug.Log($"ESP32 Debug Message: {message}");
//        // Update your UI text element with the debug message here
//    }

//    public void SendCommandToESP32(string command)
//    {
//        if (connectedDeviceAddress != null)
//        {
//            byte[] commandBytes = Encoding.UTF8.GetBytes(command);
//            // 4. Write to the RX characteristic to send a message TO ESP32
//            bleBridge.WriteCharacteristic(
//                connectedDeviceAddress,
//                ServiceUUID,
//                CharacteristicRX,
//                commandBytes,
//                (isSuccess) => {
//                    Debug.Log($"Command '{command}' sent successfully: {isSuccess}");
//                });
//        }
//    }

//    private void OnDisconnectionComplete(string deviceAddress)
//    {
//        Debug.Log("Disconnected from " + deviceAddress);
//        connectedDeviceAddress = null;
//    }
//}

