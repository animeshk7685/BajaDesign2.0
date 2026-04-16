using UnityEngine;
using System;

public static class NativeDialog
{
    public static void ShowInputDialog(string title, Action<string> onResult)
    {
#if UNITY_ANDROID
        using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
        using (AndroidJavaObject builder = new AndroidJavaObject("android.app.AlertDialog$Builder", activity))
        using (AndroidJavaObject input = new AndroidJavaObject("android.widget.EditText", activity))
        {
            builder.Call<AndroidJavaObject>("setTitle", title);
            builder.Call<AndroidJavaObject>("setView", input);
            builder.Call<AndroidJavaObject>("setPositiveButton", "OK", new OnClickProxy((dialog, which) =>
            {
                string result = input.Call<string>("getText").ToString();
                onResult?.Invoke(result);
            }));
            builder.Call<AndroidJavaObject>("setNegativeButton", "Cancel", new OnClickProxy((dialog, which) =>
            {
                onResult?.Invoke(null);
            }));
            builder.Call<AndroidJavaObject>("show");
        }
#else
        Debug.LogWarning("Native dialog not supported on this platform");
        onResult?.Invoke(null);
#endif
    }

    private class OnClickProxy : AndroidJavaProxy
    {
        private readonly Action<AndroidJavaObject, int> callback;

        public OnClickProxy(Action<AndroidJavaObject, int> callback)
            : base("android.content.DialogInterface$OnClickListener")
        {
            this.callback = callback;
        }

        public void onClick(AndroidJavaObject dialog, int which)
        {
            callback?.Invoke(dialog, which);
        }
    }
}
