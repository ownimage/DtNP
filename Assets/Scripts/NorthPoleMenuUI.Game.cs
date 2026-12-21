using UnityEngine;

public sealed partial class NorthPoleMenuUI
{
    void BuildGame()
    {
        var map = NorthPoleMinimap.Instance;
        float left = map != null && map.Visible ? map.Panel.xMax + 12 : 16;
        float right = Width - 576 - 12;
        float buttonWidth = Mathf.Min(150, (right - left - 24) / 4);
        Button(content, new Rect(left, 12, buttonWidth, 60), "Home", home.OpenHome);
        Button(content, new Rect(left + buttonWidth + 8, 12, buttonWidth, 60), "Settings", () => { SnowmanEnemyGame.Instance.ShowSettings = true; Rebuild(); }, enabled: () => !NorthPoleNetwork.Active);
        var rts = Camera.main != null ? Camera.main.GetComponent<NorthPoleRtsCamera>() : null;
        if (rts != null)
        {
            Button(content, new Rect(left + (buttonWidth + 8) * 2, 12, buttonWidth, 60), "Camera", () => { cameraMenu = !cameraMenu; Rebuild(); }, cameraMenu);
            Button(content, new Rect(left + (buttonWidth + 8) * 3, 12, buttonWidth, 60), "Follow", rts.Recenter);
        }
        BuildWealth();
        if (NorthPoleNetwork.InMatch)
        {
            var rect = NorthPoleNetwork.StatusRect;
            var status = Panel(content, rect, "Connection status");
            LiveLabel(status, new Rect(8, 0, rect.width - 16, rect.height), () => NorthPoleNetwork.StatusText, 19);
        }
        if (!NorthPoleHome.PlayingEvilDwarf) BaseBuildingGame.Instance?.BuildNativeUI(this, content);
        else EvilDwarfBuilding.Instance?.BuildNativeUI(this, content);
        if (map != null && map.Visible)
        {
            var click = Panel(content, map.Map, "Minimap touch surface", Color.clear);
            click.gameObject.AddComponent<NorthPoleMinimapTouch>();
        }
        if (cameraMenu && rts != null)
        {
            float y = 84;
            var panel = Panel(content, new Rect(left, y, 420, Mathf.Min(554, Height - y - 16)), "Camera controls");
            var list = Scroll(panel, new Rect(8, 8, 404, Mathf.Min(538, Height - y - 32)), 620, "Camera choices");
            Button(list, new Rect(8, 8, 370, 56), "Close camera controls", () => { cameraMenu = false; Rebuild(); });
            Button(list, new Rect(8, 76, 180, 56), "Follow Santa", rts.FollowSanta);
            Button(list, new Rect(198, 76, 180, 56), "Follow dwarf", () => rts.FollowEvilDwarf());
            Button(list, new Rect(8, 144, 180, 56), "Zoom in", () => rts.SetZoom(rts.Zoom * .88f));
            Button(list, new Rect(198, 144, 180, 56), "Zoom out", () => rts.SetZoom(rts.Zoom / .88f));
            Button(list, new Rect(8, 212, 180, 56), "Rotate left", () => rts.Rotate(-15));
            Button(list, new Rect(198, 212, 180, 56), "Rotate right", () => rts.Rotate(15));
            Button(list, new Rect(8, 280, 180, 56), "Tilt up", () => rts.Orbit(new Vector2(0, -40)));
            Button(list, new Rect(198, 280, 180, 56), "Tilt down", () => rts.Orbit(new Vector2(0, 40)));
            Button(list, new Rect(8, 348, 370, 56), rts.TouchOrbits ? "Touch drag: Orbit" : "Touch drag: Move", () => { rts.TouchOrbits = !rts.TouchOrbits; Rebuild(); });
            if (map != null) Button(list, new Rect(8, 416, 370, 56), map.Visible ? "Hide minimap" : "Show minimap", () => { map.ToggleVisible(); Rebuild(); });
            Label(list, new Rect(8, 484, 370, 110), "One finger: move/orbit\nTwo fingers: pinch to zoom or drag to orbit\nTap the minimap to move the camera", 21);
        }
    }
    void BuildWealth()
    {
        float width = 560, left = Width - width - 16;
        var panel = Panel(content, new Rect(left, 12, width, NorthPoleHome.PlayingEvilDwarf ? 208 : 122), "Player resources");
        if (NorthPoleHome.PlayingEvilDwarf)
        {
            Label(panel, new Rect(12, 4, width - 24, 34), NorthPoleNetwork.IsClient ? "YOUR EVIL DWARF • JOINING PLAYER" : "YOUR EVIL DWARF", 23).color = Gold;
            LiveLabel(panel, new Rect(12, 40, width - 24, 42), () =>
            {
                var dwarf = DarkElfIndustry.Instance;
                return dwarf == null ? "Loading resources…" : $"WOOD {dwarf.Wood:N0}   STONE {dwarf.Stone:N0}   COAL {dwarf.Coal:N0}";
            }, 26).color = Gold;
            LiveLabel(panel, new Rect(12, 88, width - 24, 34), () => $"PRESS {NorthPoleNetwork.PressAlive} / {NorthPoleNetwork.PressCap}     PORTAL {NorthPoleNetwork.PortalAlive} / {NorthPoleNetwork.PortalCap}", 22);
            LiveLabel(panel, new Rect(12, 126, width - 24, 32), () =>
            {
                float mine = EvilDwarfBuilding.Instance != null ? EvilDwarfBuilding.Instance.DisplayMiningFraction : 0;
                float chop = DarkElfIndustry.Instance != null ? DarkElfIndustry.Instance.Progress : 0;
                return mine > 0 ? $"Mining {Mathf.RoundToInt(mine * 100)}% • hold Work / R" : chop > 0 ? $"Chopping {Mathf.RoundToInt(chop * 100)}% • hold Work / R" : "Stand near a tree/mine, then hold Work";
            }, 20);
            LiveLabel(panel,new Rect(12,164,width-24,36),()=> $"HEALTH {DarkElfIndustry.Instance?.GetComponent<DwarfHealth>()?.Health:0}/100 • Axe: Q / Axe attack",22); return;
        }
        var game = BaseBuildingGame.Instance;
        LiveLabel(panel, new Rect(8, 4, width - 16, 45), () => game == null ? "Loading resources…" : $"WOOD {game.Inventory.Wood:N0}     PIXIE DUST {game.Inventory.PixieDust:N0}", 27).color = Gold;
        string[] jobs = { "Wood", "Builders", "Dust", "Gatherers", "Army" };
        for (int i = 0; i < 5; i++)
        {
            var role = (HelperRole)i;
            var button = Button(panel, new Rect(8 + i * 110, 56, 103, 58), jobs[i], () => { game.CycleHelper(role); Rebuild(); }, enabled: () => game != null && game.RoleCount(role) > 0);
            var label = button.GetComponentInChildren<UnityEngine.UI.Text>(); label.fontSize = 18; int index = i;
            bindings.Add(() => { if (label != null) label.text = jobs[index] + "\n" + (game != null ? game.RoleCount(role) : 0); });
        }
    }
    void BuildTouchControls()
    {
        var stick = Panel(touchControls, new Rect(0, 0, 170, 170), "Movement pad", new Color(.08f, .19f, .25f, .88f));
        stick.pivot = new Vector2(.5f, .5f);
        stick.gameObject.AddComponent<NorthPoleTouchPad>();
        Label(stick, new Rect(0, 0, 170, 170), "▲\n◀    MOVE    ▶\n▼", 22);
        var work = Panel(touchControls, new Rect(0, 0, 170, 64), "Hold Work", new Color(.16f, .3f, .25f, .96f));
        work.gameObject.AddComponent<NorthPoleTouchPad>().Work = true;
        Label(work, new Rect(4, 0, 162, 64), "Hold Work\nChop / mine", 22);
        Button(touchControls, new Rect(0, 0, 170, 56), "Run on / off", () => NorthPoleUIInput.Run = !NorthPoleUIInput.Run);
        Button(touchControls, new Rect(0, 0, 170, 56), "Jump / Axe", () => {if(NorthPoleHome.PlayingEvilDwarf)DwarfAxe.Request();else NorthPoleUIInput.Jump = true;});
        Button(touchControls, new Rect(0, 0, 170, 56), "Ground aim", () => NorthPoleUIInput.AimAtGround = !NorthPoleUIInput.AimAtGround);
    }
    void PositionTouchControls()
    {
        float x = Width - 194, y = Height - 194;
        var stick = (RectTransform)touchControls.GetChild(0);
        Place(stick, new Rect(x + 85, y + 85, 170, 170)); stick.pivot = new Vector2(.5f, .5f);
        Place((RectTransform)touchControls.GetChild(1), new Rect(x - 190, Height - 92, 170, 76));
        Place((RectTransform)touchControls.GetChild(2), new Rect(x - 190, Height - 156, 170, 56));
        Place((RectTransform)touchControls.GetChild(3), new Rect(x - 190, Height - 220, 170, 56));
        Place((RectTransform)touchControls.GetChild(4), new Rect(x, Height - 258, 170, 56));
        touchControls.GetChild(3).gameObject.SetActive(true);
        touchControls.GetChild(3).GetComponentInChildren<UnityEngine.UI.Text>().text=NorthPoleHome.PlayingEvilDwarf ? "Axe attack" : "Jump";
        touchControls.GetChild(4).gameObject.SetActive(!NorthPoleHome.PlayingEvilDwarf);
        touchControls.GetChild(2).GetComponentInChildren<UnityEngine.UI.Text>().text = NorthPoleUIInput.Run ? "Run: ON" : "Run: off";
        touchControls.GetChild(4).GetComponentInChildren<UnityEngine.UI.Text>().text = NorthPoleUIInput.AimAtGround ? "Ground aim: ON" : "Ground aim: off";
    }
}
