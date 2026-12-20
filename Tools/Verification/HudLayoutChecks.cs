// Copy into a scratch project's Assets/Scripts only. No desktop input or windows.
// In that copy ONLY, replace Screen.width/height in NorthPoleGui.cs with
// HudLayoutChecks.ViewWidth/ViewHeight. Null graphics ignores SetResolution;
// this injects layout dimensions while testing the real uGUI hierarchy/bounds.
#if UNITY_EDITOR || DTNP_HUD_LAYOUT_CHECKS
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
#endif

public sealed class HudLayoutChecks : MonoBehaviour
{
    public static int ViewWidth = 1920, ViewHeight = 1080;
    const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    NorthPoleMenuUI ui;
    BaseBuildingGame game;
    NorthPoleMinimap map;
    RectTransform content;
    int cases;
    static void Set(object target, string field, object value) => target.GetType().GetField(field, Flags).SetValue(target, value);
    static void Property(Type type, object target, string name, object value) => type.GetProperty(name, Flags).SetValue(target, value);
    static object Call(object target, string method, params object[] args) => target.GetType().GetMethod(method, Flags).Invoke(target, args);
    static void Check(bool pass, string message) { if (!pass) throw new Exception(message); }

#if UNITY_EDITOR
    public static void Build()
    {
        HousePlanChecks.PrepareResources();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, "Assets/HudLayout.unity");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] { "Assets/HudLayout.unity" }, target = BuildTarget.StandaloneWindows64,
            locationPathName = "Builds/HudLayout/HudLayout.exe", options = BuildOptions.Development,
            extraScriptingDefines = new[] { "DTNP_HUD_LAYOUT_CHECKS" }
        });
        Check(report.summary.result == BuildResult.Succeeded, "Headless layout build failed");
        Debug.Log("HUD_LAYOUT_BUILD_OK");
    }
#endif
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if (Environment.GetCommandLineArgs().Contains("-dtnp-layout-checks")) new GameObject("Headless HUD checks").AddComponent<HudLayoutChecks>();
    }
    void Start() { Application.runInBackground = true; StartCoroutine(Guard(Suite())); }
    IEnumerator Guard(IEnumerator routine)
    {
        while (true)
        {
            bool more; object next;
            try { more = routine.MoveNext(); next = more ? routine.Current : null; }
            catch (Exception error) { Debug.LogException(error); Application.Quit(1); yield break; }
            if (!more) yield break;
            if (next is IEnumerator child) yield return Guard(child); else yield return next;
        }
    }
    Rect Bounds(RectTransform target)
    {
        var corners = new Vector3[4]; target.GetWorldCorners(corners);
        var points = corners.Select(content.InverseTransformPoint).ToArray();
        float left = points.Min(p => p.x), right = points.Max(p => p.x);
        float top = -points.Max(p => p.y), bottom = -points.Min(p => p.y);
        return new Rect(left, top, right - left, bottom - top);
    }
    void Onscreen(Rect rect, string name)
    {
        Check(rect.xMin >= -.1f && rect.yMin >= -.1f && rect.xMax <= NorthPoleGui.Width + .1f && rect.yMax <= NorthPoleGui.Height + .1f,
            name + " is clipped: " + rect + " screen=" + NorthPoleGui.Width + "x" + NorthPoleGui.Height);
    }
    NorthPoleTouchButton Button(string text) => content.GetComponentsInChildren<NorthPoleTouchButton>().Single(b => b.name == text);
    void Click(string text)
    {
        var button = Button(text);
        var rect = (RectTransform)button.transform;
        var corners = new Vector3[4]; rect.GetWorldCorners(corners);
        var data = new PointerEventData(EventSystem.current) { pointerId = -1, button = PointerEventData.InputButton.Left, position = (corners[0] + corners[2]) * .5f };
        ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerClickHandler);
    }
    void Clear()
    {
        foreach (Transform child in content.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
        ((System.Collections.Generic.List<Action>)typeof(NorthPoleMenuUI).GetField("bindings", Flags).GetValue(ui)).Clear();
    }
    void BuildUI()
    {
        Clear(); Call(ui, "BuildGame"); Canvas.ForceUpdateCanvases();
        var buttons = new[] { "Home", "Settings", "Camera", "Follow" }.Select(s => Bounds((RectTransform)Button(s).transform)).ToArray();
        foreach (var rect in buttons) Onscreen(rect, "Toolbar");
        Check(buttons.All(r => Mathf.Abs(r.y - 12) < .1f), "Toolbar must stay on one top row");
        for (int i = 1; i < buttons.Length; i++) Check(buttons[i].xMin >= buttons[i-1].xMax + 7.9f, "Toolbar overlap");
        Check(buttons[0].xMin >= (map.Visible ? map.Panel.xMax + 11.9f : 15.9f), "Toolbar overlaps minimap");
        Check(buttons[3].xMax <= NorthPoleGui.Width - 576 - 11.9f, "Toolbar overlaps resource bar");
        if (map.Visible) { Onscreen(map.Panel, "Minimap"); Check(map.Panel.y == 12, "Minimap is not top-left"); }
        Onscreen(BaseBuildingGame.NativePanel, "Construction panel");
    }
    void CheckFooter(string action)
    {
        var create = Button(action); var cancel = Button(action.StartsWith("Create") ? "Cancel placement" : "Deselect base");
        var footer = create.transform.parent;
        Check(footer.name == "Base actions" && cancel.transform.parent == footer, "Actions need a fixed footer");
        Check(footer.GetComponentInParent<ScrollRect>() == null, "Footer is inside scroll viewport");
        Onscreen(Bounds((RectTransform)create.transform), action); Onscreen(Bounds((RectTransform)cancel.transform), cancel.name);
        var scroll = content.GetComponentsInChildren<ScrollRect>().Single(s => s.name.StartsWith("Base options"));
        Check(scroll.viewport.rect.height > 0 && scroll.verticalScrollbar != null, "Options need a usable viewport and scrollbar");
        Check(Bounds(scroll.viewport).yMax <= Bounds((RectTransform)footer).yMin + .1f, "Options overlap footer");
        scroll.verticalNormalizedPosition = 0; Canvas.ForceUpdateCanvases();
        var last = scroll.content.GetComponentsInChildren<RectTransform>().Max(t => -t.anchoredPosition.y + t.rect.height);
        Check(scroll.content.rect.height >= last - .1f, "Option content does not include the last row");
        CheckFooterStill(action);
    }
    void CheckFooterStill(string action)
    {
        Onscreen(Bounds((RectTransform)Button(action).transform), "Footer after scroll");
    }
    IEnumerator Suite()
    {
        var owner = new GameObject("Test home").AddComponent<NorthPoleHome>(); owner.enabled = false;
        ui = new GameObject("Test UI").AddComponent<NorthPoleMenuUI>(); ui.enabled = false; ui.Initialize(owner);
        content = (RectTransform)typeof(NorthPoleMenuUI).GetField("content", Flags).GetValue(ui);
        var inactive = new GameObject("Inactive test gameplay"); inactive.SetActive(false);
        game = inactive.AddComponent<BaseBuildingGame>();
        Property(typeof(BaseBuildingGame), null, "Instance", game);
        Property(typeof(BaseBuildingGame), game, "Inventory", inactive.AddComponent<SantaResources>());
        var camera = new GameObject("Main Camera", typeof(Camera), typeof(NorthPoleRtsCamera)); camera.tag = "MainCamera";
        camera.GetComponent<NorthPoleRtsCamera>().enabled = false;
        map = camera.AddComponent<NorthPoleMinimap>(); map.enabled = false; map.Configure(camera.GetComponent<NorthPoleRtsCamera>());
        var site = inactive.AddComponent<FortBaseSite>(); site.siteName = "Test base";
        foreach (var size in new[] { new Vector2Int(1280,720), new Vector2Int(1920,1080), new Vector2Int(3840,2160), new Vector2Int(1920,1200) })
        {
            ViewWidth = size.x; ViewHeight = size.y;
            yield return null; yield return null;
            foreach (float scale in new[] { .85f, 1, 1.25f, 1.5f })
            {
                NorthPoleUIInput.ScalePreference = scale;
                var canvas = ui.GetComponentInChildren<Canvas>(); canvas.scaleFactor = NorthPoleGui.Scale;
                content.sizeDelta = new Vector2(NorthPoleGui.Width, NorthPoleGui.Height);
                foreach (bool visible in new[] { true, false })
                {
                    Property(typeof(NorthPoleMinimap), map, "Visible", visible);
                    Property(typeof(BaseBuildingGame), game, "Selected", null); Set(game, "candidate", (Vector3?)Vector3.zero);
                    for (int cannons = 0; cannons <= 4; cannons++)
                    {
                        Set(game, "plannedIgloos", 4); Set(game, "plannedCannons", cannons);
                        BuildUI(); CheckFooter("Create base and build plan"); cases++;
                    }
                    // Rebuild retains scroll position when a plan choice changes.
                    BuildUI();
                    var scroll = content.GetComponentsInChildren<ScrollRect>().Single(s => s.name.StartsWith("Base options"));
                    scroll.verticalNormalizedPosition = .4f; scroll.onValueChanged.Invoke(new Vector2(0,.4f));
                    BuildUI(); scroll = content.GetComponentsInChildren<ScrollRect>().Single(s => s.name.StartsWith("Base options"));
                    Check(Mathf.Abs(scroll.verticalNormalizedPosition - .4f) < .01f, "Plan rebuild lost scroll position");
                    // Native pointer dispatch exercises cancellation and the pinned Done action.
                    Click("Cancel placement"); Check(!((Vector3?)typeof(BaseBuildingGame).GetField("candidate",Flags).GetValue(game)).HasValue, "Cancel did not clear candidate");
                    Property(typeof(BaseBuildingGame), game, "Selected", site); Property(typeof(FortBaseSite), site, "HasHouse", true);
                    BuildUI(); CheckFooter("Extend automatic build plan");
                    Check(Button("Manage house / new helper roles") != null, "Missing house management option");
                    Set(game, "managingHouse", true); BuildUI();
                    var done = Button("Done"); Check(done.GetComponentInParent<ScrollRect>() == null, "Done is inside scroll");
                    Onscreen(Bounds((RectTransform)done.transform), "Done"); Click("Done");
                    Check(!(bool)typeof(BaseBuildingGame).GetField("managingHouse",Flags).GetValue(game), "Done did not close management");
                    Set(ui, "cameraMenu", true); BuildUI();
                    var cameraPanel = content.Find("Camera controls") as RectTransform;
                    Onscreen(Bounds(cameraPanel), "Camera panel");
                    Check(!map.Visible || Bounds(cameraPanel).xMin > map.Panel.xMax, "Camera panel covers minimap"); Set(ui, "cameraMenu", false);
                    cases += 4;
                }
                Debug.Log($"HUD_LAYOUT_CASE_OK {size.x}x{size.y} scale={scale} logical={NorthPoleGui.Width}x{NorthPoleGui.Height}");
            }
        }
        // The new five-option row must clear all cannon targets when zero is selected.
        Set(game, "plannedIgloos", 4); Set(game, "plannedCannons", 4);
        Property(typeof(BaseBuildingGame), game, "Selected", null); Set(game, "candidate", (Vector3?)Vector3.zero);
        BuildUI();
        var zero = content.GetComponentsInChildren<NorthPoleTouchButton>().Single(b => b.name=="0" && Mathf.Abs(((RectTransform)b.transform).anchoredPosition.y+390)<.1f);
        zero.onClick.Invoke();
        Check((int)typeof(BaseBuildingGame).GetField("plannedIgloos",Flags).GetValue(game)==0 && (int)typeof(BaseBuildingGame).GetField("plannedCannons",Flags).GetValue(game)==0,"Zero igloos did not clear roof cannons");
        BuildUI(); CheckFooter("Create base and build plan");
        HousePlanChecks.Run(game);
        Debug.Log("HUD_LAYOUT_ALL_OK cases=" + cases); Application.Quit(0);
    }
}
#endif
