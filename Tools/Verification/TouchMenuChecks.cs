// Copy into scratch Assets/Editor, or Scripts with DTNP_TOUCH_CHECKS for a test player.
// Exercises real Input System touch events,
// EventSystem dispatch and gameplay controls, never invokes button callbacks.
#if UNITY_EDITOR || DTNP_TOUCH_CHECKS
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

#if UNITY_EDITOR
[InitializeOnLoad]
public static class TouchMenuChecks
{
    const string Active = "TouchMenuChecks.Active";
    static TouchMenuChecks() { EditorApplication.update += Tick; }
    public static void Run()
    {
        SessionState.SetBool(Active, true);
        EditorSceneManager.OpenScene("Assets/Scenes/SantaExploration.unity");
        EditorApplication.EnterPlaymode();
    }
    public static void RunWorld()
    {
        SessionState.SetBool("TouchMenuChecks.WorldOnly", true); Run();
    }
    static void Tick()
    {
        if (!SessionState.GetBool(Active, false) || !EditorApplication.isPlaying || Time.unscaledTime < 2 || Object.FindAnyObjectByType<TouchMenuRunner>() != null) return;
        SessionState.SetBool(Active, false);
        var runner = new GameObject("Touch verification runner").AddComponent<TouchMenuRunner>();
        runner.SkipMenus = SessionState.GetBool("TouchMenuChecks.WorldOnly", false);
        SessionState.SetBool("TouchMenuChecks.WorldOnly", false);
    }
}
#endif

public sealed class TouchMenuRunner : MonoBehaviour
{
    public bool SkipMenus;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if (Environment.GetCommandLineArgs().Contains("-dtnp-touch-check") && Object.FindAnyObjectByType<TouchMenuRunner>() == null)
            new GameObject("Touch verification runner").AddComponent<TouchMenuRunner>();
    }
    Touchscreen touch;
    int touchId = 10;
    bool failed;
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static object Call(object target, string method, params object[] values) => target.GetType().GetMethod(method, Flags).Invoke(target, values);
    static void Check(bool pass, string message) { if (!pass) throw new Exception(message); Debug.Log("TOUCH_CHECK_OK " + message); }
    void Start()
    {
        DontDestroyOnLoad(gameObject);
        Application.runInBackground = true;
#if UNITY_EDITOR
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        touch = InputSystem.AddDevice<Touchscreen>();
#if UNITY_EDITOR
        if (!Environment.GetCommandLineArgs().Contains("-dtnp-touch-desktop-approved"))
        {
            Debug.LogError("Touch checks focus the Game view. Obtain a short desktop-access session and pass -dtnp-touch-desktop-approved, or use background-only compilation/build checks.");
            Finish(2); return;
        }
        EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();
#endif
        StartCoroutine(Guard(Suite()));
    }
    static void Finish(int code)
    {
#if UNITY_EDITOR
        EditorApplication.Exit(code);
#else
        Application.Quit(code);
#endif
    }
    IEnumerator Guard(IEnumerator routine)
    {
        while (!failed)
        {
            bool more = false; object next = null;
            try { more = routine.MoveNext(); if (more) next = routine.Current; }
            catch (Exception error) { failed = true; Debug.LogException(error); Finish(1); }
            if (!more || failed) yield break;
            if (next is IEnumerator child) yield return Guard(child); else yield return next;
        }
    }
    IEnumerator Frames(int count = 4) { for (int i = 0; i < count; i++) yield return null; }
    void Send(int id, UnityEngine.InputSystem.TouchPhase phase, Vector2 position)
        => InputSystem.QueueStateEvent(touch, new TouchState { touchId = id, phase = phase, position = position });
    static Vector2 Center(RectTransform rect)
    {
        Vector3[] corners = new Vector3[4]; rect.GetWorldCorners(corners); return (corners[0] + corners[2]) * .5f;
    }
    IEnumerator Tap(Vector2 position)
    {
        int id = ++touchId; Send(id, UnityEngine.InputSystem.TouchPhase.Began, position); yield return Frames(3);
        Send(id, UnityEngine.InputSystem.TouchPhase.Ended, position); yield return Frames(5);
    }
    static NorthPoleTouchButton Button(string name)
    {
        var found = Object.FindObjectsByType<NorthPoleTouchButton>().Where(b => b.isActiveAndEnabled && b.name == name).ToArray();
        if (found.Length != 1) throw new Exception("Expected one button '" + name + "', found " + found.Length + "; available=" + string.Join(" | ", Object.FindObjectsByType<NorthPoleTouchButton>().Select(b => b.name)));
        return found[0];
    }
    IEnumerator Reveal(RectTransform rect)
    {
        Canvas.ForceUpdateCanvases();
        var scroll = rect.GetComponentInParent<ScrollRect>();
        if (scroll != null)
        {
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, rect);
            float delta = -scroll.viewport.rect.height * .5f - bounds.center.y;
            var position = scroll.content.anchoredPosition;
            position.y = Mathf.Clamp(position.y + delta, 0, Mathf.Max(0, scroll.content.rect.height - scroll.viewport.rect.height));
            scroll.content.anchoredPosition = position; scroll.StopMovement();
        }
        yield return Frames(3);
    }
    IEnumerator TapButton(string name)
    {
        var button = Button(name); yield return Reveal((RectTransform)button.transform);
        button = Button(name);
        Check(button.interactable, "button enabled: " + name);
        yield return Tap(Center((RectTransform)button.transform));
    }
    IEnumerator Until(Func<bool> test, float seconds, string message)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (!test() && Time.realtimeSinceStartup < until) yield return null;
        Check(test(), message);
    }
    IEnumerator Suite()
    {
        yield return Frames(12);
#if UNITY_EDITOR
        Check(new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]).FindProperty("activeInputHandler").intValue == 1, "Input System only");
#endif
        Check(EventSystem.current != null && EventSystem.current.currentInputModule is UnityEngine.InputSystem.UI.InputSystemUIInputModule, "native EventSystem module");
        foreach (string scene in new[] { "Assets/Scenes/SantaExploration.unity", "Assets/Scenes/NorthPoleBaseBuilding.unity" })
        {
            if (SceneManager.GetActiveScene().path != scene) { SceneManager.LoadScene(scene); yield return Frames(10); }
            if (!SkipMenus) yield return Menus();
            yield return World();
            Debug.Log("TOUCH_SCENE_ALL_OK " + scene);
        }
        Debug.Log("TOUCH_MENU_ALL_OK"); Finish(0);
    }
    IEnumerator Menus()
    {
        Check(NorthPoleHome.IsPaused, "Home initially pauses solo");
        yield return TapButton("Play as Evil Dwarf");
        var home = Object.FindAnyObjectByType<NorthPoleHome>();
        Check((bool)home.GetType().GetProperty("SelectedEvilDwarf", Flags).GetValue(home), "touch changes character");
        yield return TapButton("Play as Santa");
        var showreels = Button("Showreels"); yield return Reveal((RectTransform)showreels.transform);
        Vector2 point = Center((RectTransform)showreels.transform); int id = ++touchId;
        Send(id, UnityEngine.InputSystem.TouchPhase.Began, point); yield return Frames(2);
        Send(id, UnityEngine.InputSystem.TouchPhase.Moved, point + Vector2.right * Screen.width * .4f); yield return Frames(2);
        Send(id, UnityEngine.InputSystem.TouchPhase.Ended, point + Vector2.right * Screen.width * .4f); yield return Frames(4);
        Check(Object.FindObjectsByType<NorthPoleTouchButton>().Any(b => b.name == "Start level"), "dragged-off button does not activate");
        yield return TapButton("Settings"); yield return TapButton("General");
        var slider = Object.FindObjectsByType<Slider>().First(s => s.name == "Tree regrowth (seconds)");
        Check(slider.handleRect.rect.height <= ((RectTransform)slider.transform).rect.height + .1f, "slider handle stays inside its touch row");
        yield return Reveal((RectTransform)slider.transform);
        point = Center((RectTransform)slider.transform); id = ++touchId;
        Send(id, UnityEngine.InputSystem.TouchPhase.Began, point); yield return Frames(2);
        Send(id, UnityEngine.InputSystem.TouchPhase.Moved, point + Vector2.right * 40); yield return Frames(3);
        Send(id, UnityEngine.InputSystem.TouchPhase.Ended, point + Vector2.right * 40); yield return Frames(3);
        Check(SnowmanEnemyGame.Instance.TreeRegrowthSeconds != 60, "touch slider changes value");
        yield return TapButton("Reset regrowth to 60 seconds"); Check(SnowmanEnemyGame.Instance.TreeRegrowthSeconds == 60, "touch reset");
        yield return TapButton("Portals"); yield return TapButton("Snowmen"); yield return TapButton("Dark Elf"); yield return TapButton("Close settings");
        yield return TapButton("Two players — Host / Join");
        var address = Object.FindObjectsByType<InputField>().Single(f => f.name == "Host address");
        var keyboardButton = Object.FindObjectsByType<NorthPoleTouchButton>().Where(b => b.name == "Keyboard").OrderByDescending(b => Center((RectTransform)b.transform).y).First();
        yield return Reveal((RectTransform)keyboardButton.transform); yield return Tap(Center((RectTransform)keyboardButton.transform));
        yield return TapButton("Clear"); yield return TapButton("1"); yield return TapButton("2"); yield return TapButton("7"); yield return TapButton("."); yield return TapButton("0"); yield return TapButton("."); yield return TapButton("0"); yield return TapButton("."); yield return TapButton("1");
        Check(address.text == "127.0.0.1", "touch address keyboard edits text");
        yield return TapButton("Backspace"); Check(address.text == "127.0.0.", "touch backspace"); yield return TapButton("1"); yield return TapButton("Done");
        var port = Object.FindObjectsByType<InputField>().Single(f => f.name == "Port (both PCs)"); port.text = "47891";
        yield return TapButton("Join game — Evil Dwarf");
        yield return Until(() => !NorthPoleNetwork.Active, 16, "refused join recovers"); yield return Frames(12);
        Check(NorthPoleHome.IsPaused, "failed join returns Home");
        yield return TapButton("Two players — Host / Join"); yield return TapButton("Host game — Santa");
        yield return Until(() => Object.FindObjectsByType<NorthPoleTouchButton>().Any(b => b.name == "Cancel connection"), 12, "host waiting screen");
        yield return TapButton("Cancel connection"); yield return Until(() => !NorthPoleNetwork.Active, 10, "host cancellation"); yield return Frames(12);
        yield return TapButton("Showreels"); yield return Frames(8);
        yield return TapButton("Showreel: Pixie"); yield return Frames(6);
        yield return TapButton("Freeze pixie"); yield return TapButton("Resume flight"); yield return TapButton("Zoom in"); yield return TapButton("Recenter"); yield return TapButton("Restart");
        yield return TapButton("Back to showreels"); yield return TapButton("Back to home");
    }
    IEnumerator World()
    {
        yield return TapButton("Play as Santa");
        yield return TapButton("Start level"); Check(!NorthPoleHome.IsPaused && !NorthPoleHome.PlayingEvilDwarf, "touch starts Santa");
        var game = BaseBuildingGame.Instance; var player = game.Player; var rts = Camera.main.GetComponent<NorthPoleRtsCamera>();
        SnowmanEnemyGame.Instance.EnemiesPaused = true;
        var pad = Object.FindObjectsByType<NorthPoleTouchPad>().Single(p => !p.Work);
        Vector2 point = Center((RectTransform)pad.transform) + Vector2.right * (45 * NorthPoleGui.Scale); int id = ++touchId;
        Vector3 start = player.transform.position; Send(id, UnityEngine.InputSystem.TouchPhase.Began, point); yield return new WaitForSecondsRealtime(.35f);
        Debug.Log($"TOUCH_PAD_DIAGNOSTIC focus={Application.isFocused} localBlocked={NorthPoleHome.LocalInputBlocked} movement={NorthPoleUIInput.Movement} point={point} hit={NorthPoleUIInput.Hit(point)} padCenter={Center((RectTransform)pad.transform)}");
        Check(NorthPoleInput.Movement.x > .2f, "movement pad produces input");
        Send(id, UnityEngine.InputSystem.TouchPhase.Ended, point); yield return Frames(5);
        Check(Vector3.Distance(start, player.transform.position) > .2f, "touch movement changes player position");
        Check(NorthPoleInput.Movement.sqrMagnitude == 0, "movement releases");
        yield return Harvest(false);
        var helper = game.GetComponentInChildren<ElfBuilder>();
        player.Teleport(SnowmanEnemyGame.Ground(helper.transform.position + Vector3.forward * 8) + Vector3.up * .1f);
        rts.LookAtWorld(helper.transform.position); yield return new WaitForSecondsRealtime(.8f);
        yield return Tap(Camera.main.WorldToScreenPoint(helper.transform.position + Vector3.up));
        yield return TapButton("Pixie dust collector"); Check(helper.RequestedRole == HelperRole.PixieDustCollector, "touch assigns dust role");
        yield return TapButton("Gatherer"); Check(helper.RequestedRole == HelperRole.Gatherer, "touch assigns gatherer role");
        yield return TapButton("Builder"); Check(helper.RequestedRole == HelperRole.Builder, "touch assigns builder role"); yield return TapButton("Done");
        Vector3 site = new(-68, 0, 0); Check(game.CanPlaceBase(site, out site, out _), "test base clearing");
        rts.LookAtWorld(site); yield return new WaitForSecondsRealtime(.8f);
        yield return Tap(Camera.main.WorldToScreenPoint(site));
        Check(Object.FindObjectsByType<NorthPoleTouchButton>().Any(b => b.name == "Create base and build plan"), "touch selects base location");
        yield return TapButton("Cancel placement"); Check(game.Sites.Length == 0, "cancel creates no base");
        yield return Tap(Camera.main.WorldToScreenPoint(site));
        yield return TapButton("✓  Circular fort walls"); yield return TapButton("✓  Santa's Workshop");
        game.Inventory.AddWood(20); yield return Frames(3); int before = game.Inventory.Wood;
        yield return TapButton("Create base and build plan"); Check(game.Sites.Length == 1 && game.Inventory.Wood == before - 20, "touch creates base and charges once");
        Time.timeScale = 4;
        yield return Until(() => game.Sites[0].HasHouse, 65, "real helper completes igloo and house"); Time.timeScale = 1; yield return Frames(4);
        yield return TapButton("Manage house / new helper roles"); yield return TapButton("Gatherer"); Check(game.Sites[0].OutputRole == HelperRole.Gatherer, "touch sets future house role"); yield return TapButton("Done");
        var source = Resources.Load<GameObject>("Enemies/TexturedSnowman");
        Vector3 targetPoint = player.transform.position + Vector3.ProjectOnPlane(Camera.main.transform.right, Vector3.up).normalized * 6;
        var target = Instantiate(source, SnowmanEnemyGame.Ground(targetPoint), Quaternion.identity);
        foreach (var part in target.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = 0;
        foreach (var collider in target.GetComponentsInChildren<Collider>()) collider.enabled = true;
        if (target.GetComponent<SnowmanPlayer>() != null) target.GetComponent<SnowmanPlayer>().enabled = false;
        if (target.GetComponent<SnowmanTarget>() == null) target.AddComponent<SnowmanTarget>();
        Physics.SyncTransforms();
        rts.LookAtWorld((targetPoint + player.transform.position) * .5f); yield return new WaitForSecondsRealtime(.8f);
        var weapon = player.GetComponent<SantaBazooka>(); int shots = weapon.ShotsFired;
        Vector3 aim = target.GetComponent<CharacterController>() != null ? target.GetComponent<CharacterController>().bounds.center : target.transform.position + Vector3.up;
        Vector2 aimScreen = Camera.main.WorldToScreenPoint(aim);
        Physics.Raycast(Camera.main.ScreenPointToRay(aimScreen), out var aimHit, 600);
        Debug.Log($"TOUCH_SHOOT_DIAGNOSTIC aim={aim} screen={aimScreen} hit={aimHit.collider?.name} ui={NorthPoleUIInput.Hit(aimScreen)} focus={Application.isFocused} enabled={weapon.enabled}");
        yield return Tap(aimScreen);
        yield return Until(() => weapon.ShotsFired > shots, 3, "touch fires bazooka at enemy");
        yield return new WaitForSecondsRealtime(.8f);
        shots = weapon.ShotsFired;
        pad = Object.FindObjectsByType<NorthPoleTouchPad>().Single(p => !p.Work);
        point = Center((RectTransform)pad.transform) + Vector2.right * (34 * NorthPoleGui.Scale); id = ++touchId;
        Send(id, UnityEngine.InputSystem.TouchPhase.Began, point); yield return Frames(3);
        yield return Tap(aimScreen);
        yield return Until(() => weapon.ShotsFired > shots, 3, "second finger fires while movement pad is held");
        Send(id, UnityEngine.InputSystem.TouchPhase.Ended, point); yield return Frames(4);
        float zoomBefore = rts.Zoom;
        Vector2 middle = new(Screen.width * .6f, Screen.height * .5f);
        int leftFinger = ++touchId, rightFinger = ++touchId;
        Send(leftFinger, UnityEngine.InputSystem.TouchPhase.Began, middle - Vector2.right * 35);
        Send(rightFinger, UnityEngine.InputSystem.TouchPhase.Began, middle + Vector2.right * 35); yield return Frames(3);
        Send(leftFinger, UnityEngine.InputSystem.TouchPhase.Moved, middle - Vector2.right * 70);
        Send(rightFinger, UnityEngine.InputSystem.TouchPhase.Moved, middle + Vector2.right * 70); yield return Frames(4);
        Check(rts.Zoom < zoomBefore, "two-finger pinch zooms");
        Send(rightFinger, UnityEngine.InputSystem.TouchPhase.Ended, middle + Vector2.right * 70);
        Send(leftFinger, UnityEngine.InputSystem.TouchPhase.Ended, middle - Vector2.right * 70); yield return Frames(4);
        Check(game.Sites.Length == 1, "pinch release creates no base");
        yield return TapButton("Home"); Check(NorthPoleHome.IsPaused, "touch opens Home"); yield return TapButton("Continue level"); Check(!NorthPoleHome.IsPaused, "touch continues");
        yield return TapButton("Home"); yield return TapButton("Play as Evil Dwarf"); yield return TapButton("Restart level"); yield return Frames(16);
        Check(NorthPoleHome.PlayingEvilDwarf && !NorthPoleHome.IsPaused, "touch restarts as dwarf");
        Check(Object.FindObjectsByType<Text>().Any(t => t.text.Contains("YOUR EVIL DWARF")), "prominent dwarf owner HUD");
        yield return Harvest(true);
        Vector3 dwarfGround = SnowmanEnemyGame.Ground(new Vector3(-10, 0, -20));
        rts = Camera.main.GetComponent<NorthPoleRtsCamera>(); rts.LookAtWorld(dwarfGround); yield return new WaitForSecondsRealtime(.8f);
        Vector2 dwarfScreen = Camera.main.WorldToScreenPoint(dwarfGround);
        Physics.Raycast(Camera.main.ScreenPointToRay(dwarfScreen), out var dwarfHit, 600);
        Debug.Log($"TOUCH_DWARF_DIAGNOSTIC point={dwarfGround} screen={dwarfScreen} hit={dwarfHit.collider?.name} ui={NorthPoleUIInput.Hit(dwarfScreen)} focus={Application.isFocused}");
        yield return Tap(dwarfScreen);
        yield return TapButton("Stone Mine\n30 wood"); yield return TapButton("Rotate +15°"); yield return TapButton("Move preview"); yield return TapButton("Cancel");
        yield return Mine();
        yield return TapButton("Home");
    }
    IEnumerator Mine()
    {
        var dwarf = DarkElfIndustry.Instance; var building = EvilDwarfBuilding.Instance;
        var body = dwarf.GetComponent<CharacterController>();
        body.enabled = false; dwarf.transform.position = SnowmanEnemyGame.Ground(new Vector3(-10, 0, -20)) + Vector3.up * .12f; body.enabled = true;
        typeof(DarkElfIndustry).GetField("<Wood>k__BackingField", Flags).SetValue(dwarf, 80);
        Vector3 site = DarkElfIndustry.StoneSite;
        Check(building.CanPlace(EvilDwarfBuilding.Choice.StoneMine, site, Quaternion.identity, out var reason), "clear native mine site: " + reason);
        Camera.main.GetComponent<NorthPoleRtsCamera>().LookAtWorld(site); yield return new WaitForSecondsRealtime(.8f);
        yield return Tap(Camera.main.WorldToScreenPoint(SnowmanEnemyGame.Ground(site)));
        yield return TapButton("Stone Mine\n30 wood"); yield return Frames(8);
        Vector3 preview = (Vector3)typeof(EvilDwarfBuilding).GetField("site", Flags).GetValue(building);
        Check(Vector3.ProjectOnPlane(preview - site, Vector3.up).magnitude < .3f, "touch preview retains last world position after release");
        yield return TapButton("Build at preview");
        Check(dwarf.StoneMine != null && dwarf.Wood == 50, "native mine confirmation pays thirty wood once");
        Time.timeScale = 4; yield return Until(() => dwarf.StoneMine.Complete, 12, "native mine completes"); Time.timeScale = 1;
        body.enabled = false; dwarf.transform.position = SnowmanEnemyGame.Ground(dwarf.StoneMine.MiningPoint) + Vector3.up * .12f; body.enabled = true; body.Move(Vector3.down * .3f);
        Physics.SyncTransforms(); yield return Frames(4);
        var work = Object.FindObjectsByType<NorthPoleTouchPad>().Single(p => p.Work);
        Vector2 point = Center((RectTransform)work.transform); int id = ++touchId; int stone = dwarf.Stone;
        Send(id, UnityEngine.InputSystem.TouchPhase.Began, point);
        yield return Until(() => dwarf.Stone > stone, 8, "touch Work mines real stone");
        Send(id, UnityEngine.InputSystem.TouchPhase.Ended, point); yield return Frames(4);
        Check(dwarf.Stone == stone + 10 && !NorthPoleUIInput.WorkHeld, "mining pays ten stone and Work releases");
    }
    IEnumerator Harvest(bool dwarfMode)
    {
        var game = BaseBuildingGame.Instance;
        var dwarf = DarkElfIndustry.Instance;
        var player = game.Player;
        var root = dwarfMode ? dwarf.transform : player.transform;
        var body = root.GetComponent<CharacterController>();
        var navigator = new DarkElfNavigator(root, body);
        HarvestableTree tree = null;
        foreach (var candidate in HarvestableTree.Trees)
        {
            if (candidate == null || !candidate.CanHarvest) continue;
            for (float radius = 2; radius <= 4.2f && tree == null; radius += .35f)
                for (int direction = 0; direction < 16; direction++)
                {
                    Vector3 point = SnowmanEnemyGame.Ground(candidate.transform.position + Quaternion.Euler(0, direction * 22.5f, 0) * Vector3.forward * radius);
                    if (!navigator.Clear(point)) continue;
                    Vector3 delta = candidate.transform.position - point;
                    if (Physics.Raycast(point + Vector3.up, delta.normalized, out var hit, delta.magnitude, ~0, QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(candidate.transform)) continue;
                    if (dwarfMode) { body.enabled = false; root.position = point + Vector3.up * .12f; body.enabled = true; body.Move(Vector3.down * .2f); }
                    else { player.Teleport(point + Vector3.up * .1f); if (!player.GetComponent<SantaHarvesting>().CanReach(candidate)) continue; }
                    tree = candidate; break;
                }
            if (tree != null) break;
        }
        Check(tree != null, "clear real tree stance: " + (dwarfMode ? "dwarf" : "Santa"));
        Physics.SyncTransforms(); yield return Frames(5);
        int before = dwarfMode ? dwarf.Wood : game.Inventory.Wood;
        var work = Object.FindObjectsByType<NorthPoleTouchPad>().Single(p => p.Work);
        Vector2 at = Center((RectTransform)work.transform); int id = ++touchId;
        Send(id, UnityEngine.InputSystem.TouchPhase.Began, at);
        yield return Until(() => (dwarfMode ? dwarf.Wood : game.Inventory.Wood) > before, 7, "touch Work harvests real tree");
        Send(id, UnityEngine.InputSystem.TouchPhase.Ended, at); yield return Frames(5);
        Check((dwarfMode ? dwarf.Wood : game.Inventory.Wood) == before + 10, "one touch harvest pays exactly ten wood");
        Check(!NorthPoleUIInput.WorkHeld, "Work releases");
    }
}
#endif
