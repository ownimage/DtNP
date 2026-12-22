using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Local presentation only: constructed at runtime, never saved into authored
// scenes or sent through the host's visual-world synchronisation.
[DefaultExecutionOrder(-11000)]
public sealed partial class NorthPoleMenuUI : MonoBehaviour, INorthPoleLocalUI
{
    public static bool Active => instance != null;
    static NorthPoleMenuUI instance;
    NorthPoleHome home;
    Canvas canvas;
    RectTransform content, touchControls, keyboard;
    Font font;
    string key;
    readonly List<Action> bindings = new();
    bool cameraMenu;
    static readonly Color Background = new(.035f, .075f, .12f, .98f);
    static readonly Color PanelColour = new(.055f, .12f, .18f, .97f);
    static readonly Color Gold = new(1, .83f, .43f);
    internal float Width => NorthPoleGui.Width;
    internal float Height => NorthPoleGui.Height;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { instance = null; }
    internal void Initialize(NorthPoleHome owner)
    {
        instance = this; home = owner;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var root = new GameObject("North Pole local UI", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
        content = Element("Screens", root.transform, new Rect(0, 0, Width, Height));
        touchControls = Element("Touch controls", root.transform, new Rect(0, 0, Width, Height));
        if (EventSystem.current == null)
        {
            var events = new GameObject("North Pole UI events", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(transform, false);
        }
        var module = EventSystem.current.GetComponent<InputSystemUIInputModule>();
        if (module == null) module = EventSystem.current.gameObject.AddComponent<InputSystemUIInputModule>();
        module.pointerBehavior = UIPointerBehavior.SingleMouseOrPenButMultiTouchAndTrack;
        EventSystem.current.pixelDragThreshold = Mathf.RoundToInt(12 * NorthPoleGui.Scale);
    }
    void Update()
    {
        if (!Application.isFocused || NorthPoleHome.LocalInputBlocked) NorthPoleUIInput.ResetActions();
    }
    internal void Rebuild() { key = null; }
    void LateUpdate()
    {
        if (home == null || canvas == null) return;
        canvas.scaleFactor = NorthPoleGui.Scale;
        content.sizeDelta = touchControls.sizeDelta = new Vector2(Width, Height);
        bool game = !NorthPoleMatch.Finished && home.CurrentPage == NorthPoleHome.Page.Level && (!NorthPoleNetwork.Active || NorthPoleNetwork.InMatch);
        var encounter = SnowmanEnemyGame.Instance;
        bool settings = !NorthPoleNetwork.Active && encounter != null && encounter.ShowSettings;
        var reels = home.Showreels;
        string next = $"{NorthPoleMatch.Finished}:{NorthPoleMatch.Sandbox}:{NorthPoleMatch.Instance?.Result}:{home.CurrentPage}:{home.LevelStarted}:{home.SelectedEvilDwarf}:{NorthPoleNetwork.Active}:{NorthPoleNetwork.InMatch}:{Screen.width}:{Screen.height}:{NorthPoleUIInput.ScalePreference}:{settings}:{encounter?.SettingsTab}:{reels.CurrentName}:{cameraMenu}:{NorthPoleMinimap.Instance?.Visible}:{BaseBuildingGame.Instance?.UIKey}:{EvilDwarfBuilding.Instance?.UIKey}";
        if (key != next)
        {
            key = next; bindings.Clear();
            CloseKeyboard(); Clear(content);
            if (NorthPoleMatch.Finished) BuildResult();
            else if (NorthPoleNetwork.Active && !NorthPoleNetwork.InMatch) BuildWaiting();
            else if (settings) BuildSettings();
            else if (game) BuildGame();
            else if (home.CurrentPage == NorthPoleHome.Page.Showreels)
            {
                if (reels.ViewingCharacter) BuildViewer(); else BuildGallery();
            }
            else if (home.CurrentPage == NorthPoleHome.Page.Network) BuildNetwork();
            else if (home.CurrentPage == NorthPoleHome.Page.Restarting) { BackgroundScreen(); Label(content, new Rect(Width / 2 - 300, Height / 2 - 40, 600, 80), "Loading the North Pole…", 32); }
            else BuildHome();
        }
        bool touches = game && !settings;
        if (touchControls.gameObject.activeSelf != touches) touchControls.gameObject.SetActive(touches);
        if (touches && touchControls.childCount == 0) BuildTouchControls();
        // Resolution/scale changes reposition only the persistent touch pad;
        // ordinary selection changes never interrupt a held movement contact.
        if (touches) PositionTouchControls();
        foreach (var update in bindings) update();
    }
    void OnApplicationFocus(bool focused) { if (!focused) NorthPoleUIInput.ResetActions(); }
    void OnDestroy() { if (instance == this) instance = null; NorthPoleUIInput.ResetActions(); }
    static void Clear(RectTransform parent)
    {
        foreach (Transform child in parent) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
    }
    internal RectTransform Element(string name, Transform parent, Rect rect)
    {
        var element = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        element.SetParent(parent, false); Place(element, rect); return element;
    }
    internal static void Place(RectTransform element, Rect rect)
    {
        element.anchorMin = element.anchorMax = new Vector2(0, 1); element.pivot = new Vector2(0, 1);
        element.anchoredPosition = new Vector2(rect.x, -rect.y); element.sizeDelta = rect.size;
    }
    internal RectTransform Panel(Transform parent, Rect rect, string name = "Panel", Color? colour = null)
    {
        var panel = Element(name, parent, rect); var image = panel.gameObject.AddComponent<Image>(); image.color = colour ?? PanelColour; return panel;
    }
    internal Text Label(Transform parent, Rect rect, string text, int size = 22, TextAnchor alignment = TextAnchor.MiddleCenter)
    {
        var label = Element("Text", parent, rect).gameObject.AddComponent<Text>();
        label.font = font; label.fontSize = size; label.text = text; label.color = Color.white; label.raycastTarget = false;
        label.alignment = alignment; label.horizontalOverflow = HorizontalWrapMode.Wrap; label.verticalOverflow = VerticalWrapMode.Truncate;
        return label;
    }
    internal Text LiveLabel(Transform parent, Rect rect, Func<string> read, int size = 22, TextAnchor alignment = TextAnchor.MiddleCenter)
    {
        var label = Label(parent, rect, read(), size, alignment); bindings.Add(() => { if (label != null) label.text = read(); }); return label;
    }
    internal NorthPoleTouchButton Button(Transform parent, Rect rect, string text, Action click, bool selected = false, Func<bool> enabled = null)
    {
        var root = Panel(parent, rect, text, selected ? new Color(.09f, .38f, .32f) : new Color(.12f, .23f, .32f));
        var button = root.gameObject.AddComponent<NorthPoleTouchButton>();
        button.targetGraphic = root.GetComponent<Image>();
        var colours = button.colors; colours.normalColor = Color.white; colours.highlightedColor = new Color(1.2f, 1.2f, 1.2f);
        colours.pressedColor = new Color(.6f, .8f, .9f); colours.disabledColor = new Color(.4f, .4f, .4f, .7f); button.colors = colours;
        Label(root, new Rect(10, 4, rect.width - 20, rect.height - 8), text, 22);
        button.onClick.AddListener(() => { NorthPoleUIInput.ConsumeRelease(); click(); });
        if (enabled != null) { button.interactable = enabled(); bindings.Add(() => { if (button != null) button.interactable = enabled(); }); }
        return button;
    }
    internal void BindButtonText(NorthPoleTouchButton button, Func<string> read)
    {
        var text = button.GetComponentInChildren<Text>();
        bindings.Add(() => { if (text != null) text.text = read(); });
    }
    internal void Choice(Transform parent, Rect rect, string text, Func<bool> read, Action<bool> write, bool enabled = true)
    {
        var button = Button(parent, rect, (read() ? "✓  " : "○  ") + text, () => { write(!read()); Rebuild(); }, read(), () => enabled);
        var label = button.GetComponentInChildren<Text>();
        bindings.Add(() => { if (label != null) label.text = (read() ? "✓  " : "○  ") + text; });
    }
    internal RectTransform Scroll(Transform parent, Rect rect, float contentHeight, string name = "Scroll", bool showScrollbar = false)
    {
        var root = Panel(parent, rect, name);
        var viewport = Element("Viewport", root, new Rect(0, 0, rect.width - (showScrollbar ? 24 : 0), rect.height));
        viewport.gameObject.AddComponent<RectMask2D>();
        var list = Element("Content", viewport, new Rect(0, 0, rect.width - 16, Mathf.Max(rect.height, contentHeight)));
        var scroll = root.gameObject.AddComponent<ScrollRect>(); scroll.viewport = viewport; scroll.content = list;
        scroll.horizontal = false; scroll.vertical = true; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 50;
        if (showScrollbar)
        {
            var track = Panel(root, new Rect(rect.width - 20, 4, 16, rect.height - 8), "Scroll track", new Color(.12f, .23f, .32f));
            var handle = Panel(track, new Rect(0, 0, 16, 48), "Scroll handle", Gold);
            handle.offsetMin = handle.offsetMax = Vector2.zero;
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = handle; bar.targetGraphic = handle.GetComponent<Image>(); bar.direction = Scrollbar.Direction.BottomToTop;
            scroll.verticalScrollbar = bar; scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        }
        return list;
    }
    internal void Range(Transform parent, float y, float width, string title, Func<float> read, Action<float> write, float min, float max, bool whole = false)
    {
        LiveLabel(parent, new Rect(12, y, width - 24, 36), () => title + ": " + read().ToString(whole ? "0" : "0.##"), 22, TextAnchor.MiddleLeft);
        var track = Panel(parent, new Rect(20, y + 40, width - 40, 52), title);
        var line = Panel(track, new Rect(0, 21, width - 40, 10), "Track", new Color(.25f, .35f, .43f)); line.GetComponent<Image>().raycastTarget = false;
        var slideArea = Element("Handle slide area", track, new Rect(24, 0, width - 88, 52));
        var handle = Panel(slideArea, new Rect(0, 0, 48, 52), "Handle", Gold);
        // Slider stretches Y anchors across its container. A zero Y size delta
        // keeps the handle 52 high, rather than adding another 52 to the row.
        handle.pivot = new Vector2(.5f, .5f); handle.sizeDelta = new Vector2(48, 0); handle.anchoredPosition = Vector2.zero;
        var slider = track.gameObject.AddComponent<Slider>(); slider.handleRect = handle; slider.targetGraphic = handle.GetComponent<Image>();
        slider.minValue = min; slider.maxValue = max; slider.wholeNumbers = whole; slider.SetValueWithoutNotify(read());
        slider.onValueChanged.AddListener(write.Invoke);
        bindings.Add(() => { if (slider != null) slider.SetValueWithoutNotify(read()); });
    }
    void BackgroundScreen() => Panel(content, new Rect(0, 0, Width, Height), "Background", Background);
    void Heading(string title) => Label(content, new Rect(24, 22, Width - 48, 70), title, 40).color = Gold;

    void BuildHome()
    {
        BackgroundScreen(); Heading("Defend the North Pole");
        float width = Mathf.Min(840, Width - 48), left = (Width - width) / 2;
        var list = Scroll(content, new Rect(left, 106, width, Height - 126), 740, "Home choices");
        if (NorthPoleNetwork.InMatch)
        {
            Label(list, new Rect(16, 8, width - 48, 90), "The match keeps running while Home is open.\nYour character stops until you return.");
            Button(list, new Rect(24, 118, width - 64, 72), "Return to match", home.Resume);
            Button(list, new Rect(24, 210, width - 64, 72), "Surrender", NorthPoleNetwork.Surrender); return;
        }
        Button(list, new Rect(24, 12, (width - 80) / 2, 72), "Play as Santa", () => { home.SelectedEvilDwarf = false; Rebuild(); }, !home.SelectedEvilDwarf);
        Button(list, new Rect(width / 2, 12, (width - 80) / 2, 72), "Play as Evil Dwarf", () => { home.SelectedEvilDwarf = true; Rebuild(); }, home.SelectedEvilDwarf);
        Button(list,new Rect(24,92,width-64,72),NorthPoleMatch.Sandbox ? "Mode: Sandbox (Santa recovers)" : "Mode: Commander Duel",()=>{NorthPoleMatch.Sandbox=!NorthPoleMatch.Sandbox;Rebuild();},enabled:()=>!home.LevelStarted);
        Button(list, new Rect(24, 184, width - 64, 64), "Continue level", home.Resume, enabled: () => home.LevelStarted);
        Button(list, new Rect(24, 260, width - 64, 72), home.LevelStarted ? "Restart level" : "Start level", home.StartSelectedLevel);
        Button(list, new Rect(24, 348, width - 64, 64), "Two players — Host / Join", () => home.Navigate(NorthPoleHome.Page.Network));
        Button(list, new Rect(24, 428, width - 64, 64), "Showreels", () => home.Navigate(NorthPoleHome.Page.Showreels));
        Button(list, new Rect(24, 508, width - 64, 64), "Settings", () => { SnowmanEnemyGame.Instance.SettingsTab = 1; SnowmanEnemyGame.Instance.ShowSettings = true; Rebuild(); });
        Button(list, new Rect(24, 588, width - 64, 64), "Exit to Windows", NorthPoleHome.ExitToWindows);
        LiveLabel(list, new Rect(24, 664, width - 64, 70), () => NorthPoleNetwork.LastMessage, 20);
    }
    void BuildWaiting()
    {
        BackgroundScreen(); Heading("Two players");
        LiveLabel(content, new Rect(Width / 2 - 430, Height / 2 - 150, 860, 220), () => NorthPoleNetwork.WaitingText, 28);
        Button(content, new Rect(Width / 2 - 200, Height / 2 + 110, 400, 72), "Cancel connection", NorthPoleNetwork.Leave);
    }
    void BuildNetwork()
    {
        BackgroundScreen(); Heading("Two players — Direct connection");
        float width = Mathf.Min(940, Width - 48);
        var list = Scroll(content, new Rect((Width - width) / 2, 106, width, Height - 126), 770, "Connection settings");
        Label(list, new Rect(24, 8, width - 64, 64), "Choose your commander. Either player can host or join.", 25);
        Button(list,new Rect(24,76,210,58),"Santa",()=>{NorthPoleNetwork.SelectedFaction=NorthPoleSide.Santa;Rebuild();},NorthPoleNetwork.SelectedFaction==NorthPoleSide.Santa);
        Button(list,new Rect(248,76,230,58),"Evil Dwarf",()=>{NorthPoleNetwork.SelectedFaction=NorthPoleSide.Dwarf;Rebuild();},NorthPoleNetwork.SelectedFaction==NorthPoleSide.Dwarf);
        Input(list, new Rect(24, 190, width - 240, 64), "Host address", NorthPoleNetwork.Address, v => NorthPoleNetwork.Address = v, 253, false);
        Input(list, new Rect(24, 306, width - 240, 64), "Port (both PCs)", NorthPoleNetwork.PortText, v => NorthPoleNetwork.PortText = v, 5, true);
        bool Valid() => int.TryParse(NorthPoleNetwork.PortText, out int p) && p >= 1024 && p <= 65535;
        Button(list, new Rect(24, 388, (width - 80) / 2, 72), "Host game", () => { if (Valid()) NorthPoleNetwork.Host(int.Parse(NorthPoleNetwork.PortText)); }, enabled: Valid);
        Button(list, new Rect(width / 2, 388, (width - 80) / 2, 72), "Join game", () => { if (Valid()) NorthPoleNetwork.Join(NorthPoleNetwork.Address, int.Parse(NorthPoleNetwork.PortText)); }, enabled: () => Valid() && !string.IsNullOrWhiteSpace(NorthPoleNetwork.Address));
        LiveLabel(list, new Rect(24, 462, width - 64, 40), () => Valid() ? "" : "Choose a port from 1024 to 65535.", 20);
        Label(list, new Rect(24, 512, width - 64, 100), "On the same network, enter the host PC's LAN address. Use the same complete build on both PCs. Internet direct hosting needs a reachable address and TCP port forwarding.", 21);
        LiveLabel(list, new Rect(24, 620, width - 64, 60), () => NorthPoleNetwork.LastMessage, 20);
        Button(list, new Rect(24, 688, width - 64, 64), "Back to home", () => home.Navigate(NorthPoleHome.Page.Home));
    }
    void Input(Transform parent, Rect rect, string title, string value, Action<string> write, int limit, bool numeric)
    {
        Label(parent, new Rect(rect.x, rect.y - 44, rect.width, 40), title, 23, TextAnchor.MiddleLeft);
        var root = Panel(parent, rect, title, new Color(.15f, .23f, .3f));
        var text = Label(root, new Rect(14, 0, rect.width - 28, rect.height), value, 27, TextAnchor.MiddleLeft);
        var field = root.gameObject.AddComponent<InputField>(); field.textComponent = text; field.targetGraphic = root.GetComponent<Image>();
        field.characterLimit = limit; field.contentType = numeric ? InputField.ContentType.IntegerNumber : InputField.ContentType.Standard;
        field.lineType = InputField.LineType.SingleLine; field.text = value; field.onValueChanged.AddListener(write.Invoke);
        Button(parent, new Rect(rect.xMax + 12, rect.y, 168, rect.height), "Keyboard", () => OpenKeyboard(field, numeric));
    }
    void CloseKeyboard() { if (keyboard != null) { keyboard.gameObject.SetActive(false); Destroy(keyboard.gameObject); keyboard = null; } }
    void OpenKeyboard(InputField field, bool numeric)
    {
        CloseKeyboard(); NorthPoleUIInput.ConsumeRelease();
        float width = Mathf.Min(1060, Width - 24), height = numeric ? 246 : 402;
        keyboard = Panel(canvas.transform, new Rect((Width - width) / 2, Height - height - 12, width, height), "On-screen keyboard", Background);
        Label(keyboard, new Rect(12, 4, width - 160, 44), numeric ? "Port keyboard" : "Address keyboard", 23, TextAnchor.MiddleLeft);
        Button(keyboard, new Rect(width - 140, 4, 128, 48), "Done", CloseKeyboard);
        string[] rows = numeric ? new[] { "1234567890" } : new[] { "1234567890", "qwertyuiop", "asdfghjkl", "zxcvbnm.-:" };
        for (int row = 0; row < rows.Length; row++)
        {
            float cell = (width - 24) / 10;
            for (int col = 0; col < rows[row].Length; col++)
            {
                string character = rows[row][col].ToString();
                Button(keyboard, new Rect(12 + col * cell, 62 + row * 64, cell - 6, 58), character, () =>
                {
                    if (field == null || field.text.Length >= field.characterLimit) return;
                    int at = Mathf.Clamp(field.caretPosition, 0, field.text.Length);
                    field.text = field.text.Insert(at, character); field.caretPosition = at + 1;
                });
            }
        }
        float bottom = height - 74;
        Button(keyboard, new Rect(12, bottom, 220, 62), "Backspace", () =>
        {
            if (field == null) return;
            int at = Mathf.Clamp(field.caretPosition, 0, field.text.Length);
            if (at > 0) { field.text = field.text.Remove(at - 1, 1); field.caretPosition = at - 1; }
        });
        Button(keyboard, new Rect(244, bottom, 160, 62), "Clear", () => { if (field != null) field.text = ""; });
        Button(keyboard, new Rect(416, bottom, 130, 62), "←", () => { if (field != null) field.caretPosition = Mathf.Max(0, field.caretPosition - 1); });
        Button(keyboard, new Rect(558, bottom, 130, 62), "→", () => { if (field != null) field.caretPosition = Mathf.Min(field.text.Length, field.caretPosition + 1); });
    }
}
