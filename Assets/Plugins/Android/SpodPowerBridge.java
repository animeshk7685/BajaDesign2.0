package com.spod.ble;
import android.util.Log;
import com.unity3d.player.UnityPlayer;
public class SpodPowerBridge {
    private static final String UNITY_OBJ = "SpodBleClient";
    // BLE notify se call karo
    public static void onPowerNotify(byte[] data) {
        if (data == null || data.length < 7) return;
        int voltageMv = (data[4] & 0xFF) << 8 | (data[3] & 0xFF);
        int currentMa = (data[6] & 0xFF) << 8 | (data[5] & 0xFF);
        String payload = voltageMv + "," + currentMa;
        Log.d("SPOD", "POWER: " + payload);
        UnityPlayer.UnitySendMessage(
                UNITY_OBJ,
                "OnPowerPacket",
                payload
        );
    }
}
