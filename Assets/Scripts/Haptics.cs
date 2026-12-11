using UnityEngine;

// Short phone vibrations. Does nothing in the Editor or on other platforms.
public static class Haptics
{
    const string Key = "Vibration";
    public static bool Enabled
    {
        get => PlayerPrefs.GetInt(Key, 1) == 1;
        set { PlayerPrefs.SetInt(Key, value ? 1 : 0); PlayerPrefs.Save(); }
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    static AndroidJavaObject vibrator;
    static bool failed;
#endif

    // A short tick, in milliseconds.
    public static void Pulse(long milliseconds)
    {
        if (!Enabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        if (failed) return;
        try
        {
            if (vibrator == null)
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                }
            }
            vibrator?.Call("vibrate", milliseconds);
        }
        catch (System.Exception)
        {
            failed = true; // never retry a broken vibrator on every bounce
        }
#endif
    }

    // The long system vibration, for game over. Referencing Handheld.Vibrate also makes Unity
    // add the VIBRATE permission to the Android build.
    public static void Strong()
    {
        if (!Enabled) return;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        Handheld.Vibrate();
#endif
    }
}
