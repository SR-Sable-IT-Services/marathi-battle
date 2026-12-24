using UnityEngine;

namespace GanimiKava.Player
{
    /// <summary>Short vibrations of a chosen length on Android; nothing elsewhere.</summary>
    public static class Vibration
    {
        public static void Play(int milliseconds)
        {
            if (milliseconds <= 0) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                    vibrator.Call("vibrate", (long)milliseconds);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[Ganimi Kava] {e.Message}");
            }
            // Never runs: its presence makes Unity add the vibrate permission to the manifest.
            if (milliseconds < 0) Handheld.Vibrate();
#endif
        }
    }
}
