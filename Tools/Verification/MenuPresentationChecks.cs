// Copy to scratch Assets/Scripts; enabled only in a check build.
#if DTNP_TOUCH_CHECKS
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

public sealed class MenuPresentationChecks : MonoBehaviour
{
    string folder;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        var args = Environment.GetCommandLineArgs(); int index = Array.IndexOf(args, "-dtnp-menu-pictures");
        if (index < 0 || index + 1 >= args.Length || Object.FindAnyObjectByType<MenuPresentationChecks>() != null) return;
        var runner = new GameObject("Menu presentation checks").AddComponent<MenuPresentationChecks>(); runner.folder = args[index + 1];
        DontDestroyOnLoad(runner.gameObject);
    }
    IEnumerator Start()
    {
        Directory.CreateDirectory(folder); Application.runInBackground = true;
        yield return new WaitForSecondsRealtime(2);
        foreach (var resolution in new[] { new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(3840, 2160) })
        {
            Screen.SetResolution(resolution.x, resolution.y, FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(2);
            if (Screen.width != resolution.x || Screen.height != resolution.y) { Debug.LogError($"PRESENTATION_RESOLUTION_MISMATCH requested={resolution} actual={Screen.width}x{Screen.height}"); Application.Quit(1); yield break; }
            var home = Object.FindAnyObjectByType<NorthPoleHome>();
            if (home.CurrentPage == NorthPoleHome.Page.Level) home.OpenHome(); else home.Navigate(NorthPoleHome.Page.Home);
            yield return Capture("home", resolution);
            home.Navigate(NorthPoleHome.Page.Network); yield return Capture("host-join", resolution);
            home.Navigate(NorthPoleHome.Page.Home); home.SelectedEvilDwarf = false; home.StartSelectedLevel();
            yield return new WaitForSecondsRealtime(2); yield return Capture("santa", resolution);
            home = Object.FindAnyObjectByType<NorthPoleHome>(); home.OpenHome(); home.SelectedEvilDwarf = true; home.StartSelectedLevel();
            yield return new WaitForSecondsRealtime(2);
            var dwarf = DarkElfIndustry.Instance;
            foreach (var balance in new[] { ("Wood", 120), ("Stone", 80), ("Coal", 40) })
                typeof(DarkElfIndustry).GetField("<" + balance.Item1 + ">k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(dwarf, balance.Item2);
            yield return Capture("dwarf", resolution);
            SnowmanEnemyGame.Instance.ShowSettings = true; SnowmanEnemyGame.Instance.SettingsTab = 1;
            yield return Capture("settings", resolution); SnowmanEnemyGame.Instance.ShowSettings = false;
            foreach (float scale in new[] { 1.25f, 1.5f })
            {
                NorthPoleUIInput.ScalePreference = scale; yield return Capture("dwarf-scale-" + Mathf.RoundToInt(scale * 100), resolution);
            }
            NorthPoleUIInput.ScalePreference = 1;
        }
        Debug.Log("MENU_PRESENTATION_ALL_OK");
        Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
        yield return new WaitForSecondsRealtime(1);
        if (!Array.Exists(Environment.GetCommandLineArgs(), a => a == "-dtnp-hold-ui")) Application.Quit(0);
    }
    IEnumerator Capture(string name, Vector2Int size)
    {
        yield return new WaitForSecondsRealtime(.6f);
        string path = Path.Combine(folder, name + "-" + size.x + "x" + size.y + ".png");
        ScreenCapture.CaptureScreenshot(path); yield return new WaitForSecondsRealtime(.6f);
        if (!File.Exists(path)) { Debug.LogError("MENU_SCREENSHOT_MISSING " + path); Application.Quit(1); yield break; }
        Debug.Log("MENU_SCREENSHOT_OK " + path);
    }
}
#endif
