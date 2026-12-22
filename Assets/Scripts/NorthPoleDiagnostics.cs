using System;
using System.Diagnostics;
using UnityEngine;
using Object = UnityEngine.Object;

// Opt-in local evidence only; no gameplay changes and no network messages.
public sealed class NorthPoleDiagnostics : MonoBehaviour, INorthPoleLocalUI
{
    double began, lastFrame;
    int frames, previousSnapshots;
    double worstFrame;
    Transform pixie, wing;
    Vector3 previousPosition;
    Quaternion previousWing;
    float travelled, wingMotion;
    bool hasSample;
    static double Clock => (double)Stopwatch.GetTimestamp() / Stopwatch.Frequency;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-dtnp-diagnostics") < 0) return;
        var go = new GameObject("North Pole opt-in diagnostics");
        DontDestroyOnLoad(go);
        go.AddComponent<NorthPoleDiagnostics>();
    }
    void Awake()
    {
        began = lastFrame = Clock;
        UnityEngine.Debug.Log($"DTNP_DIAG_START build={Application.buildGUID} version={Application.version} gpu={SystemInfo.graphicsDeviceName} api={SystemInfo.graphicsDeviceType} cpu={SystemInfo.processorType} ramMB={SystemInfo.systemMemorySize}");
    }
    void OnApplicationFocus(bool focused) => UnityEngine.Debug.Log($"DTNP_DIAG_FOCUS focused={focused}");
    void Update()
    {
        double now = Clock;
        worstFrame = Math.Max(worstFrame, now - lastFrame); lastFrame = now; frames++;
        if (pixie != null && hasSample)
        {
            travelled += Vector3.Distance(previousPosition, pixie.position);
            if (wing != null) wingMotion += Quaternion.Angle(previousWing, wing.localRotation);
        }
        if (pixie != null)
        {
            previousPosition = pixie.position;
            if (wing != null) previousWing = wing.localRotation;
            hasSample = true;
        }
        double seconds = now - began;
        if (seconds < 5) return;
        int count = 0, enabledPresenters = 0;
        foreach (var flight in Object.FindObjectsByType<NorthPolePixieFlight>(FindObjectsSortMode.None))
        {
            if (flight.name != "Roaming Pixie") continue;
            count++; if (flight.enabled) enabledPresenters++;
            if (pixie == null) { pixie = flight.transform; wing = pixie.Find("Model/LeftWing"); hasSample = false; }
        }
        int snapshots = NorthPoleNetwork.WorldSnapshotsReceived;
        UnityEngine.Debug.Log(FormattableString.Invariant($"DTNP_DIAG fps={frames/seconds:F1} worstFrameMs={worstFrame*1000:F1} resolution={Screen.width}x{Screen.height} fullscreen={Screen.fullScreenMode} focused={Application.isFocused} timeScale={Time.timeScale:F2} network={NorthPoleNetwork.Active} client={NorthPoleNetwork.IsClient} inMatch={NorthPoleNetwork.InMatch} finished={NorthPoleMatch.Finished} snapshotsPerSec={Math.Max(0,snapshots-previousSnapshots)/seconds:F1} snapshotAgeSec={NorthPoleNetwork.SecondsSinceWorldSnapshot:F2} pixies={count} enabledPresenters={enabledPresenters} trackedPixieMeters={travelled:F2} trackedWingDegrees={wingMotion:F1} trackedActive={(pixie!=null && pixie.gameObject.activeInHierarchy)}"));
        previousSnapshots = snapshots; began = now; frames = 0; worstFrame = 0; travelled = wingMotion = 0;
    }
}
