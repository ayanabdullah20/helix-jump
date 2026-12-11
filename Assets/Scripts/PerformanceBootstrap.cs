using UnityEngine;

// Runs once at startup, before any scene loads. No scene setup needed.
public static class PerformanceBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        // Android and iOS default to 30 fps when this is not set, which makes the game feel laggy.
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
    }
}
