using System;
using UnityEngine;
using UnityEngine.Rendering;

// Apply each launch so a previously saved windowed session cannot override the default.
public static class NorthPoleDisplay
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Initialize()
    {
#if UNITY_STANDALONE && !UNITY_EDITOR
        if (Application.isBatchMode || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
        var args = Environment.GetCommandLineArgs();
        if (Array.Exists(args, a => a.Equals("-screen-fullscreen", StringComparison.OrdinalIgnoreCase)
            || a.Equals("-popupwindow", StringComparison.OrdinalIgnoreCase))) return;
        if (Array.Exists(args, a => a.Equals("-screen-width", StringComparison.OrdinalIgnoreCase)
            || a.Equals("-screen-height", StringComparison.OrdinalIgnoreCase)))
            Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
        else
        {
            var display = Display.main;
            Screen.SetResolution(display.systemWidth, display.systemHeight, FullScreenMode.FullScreenWindow);
        }
#endif
    }
}

