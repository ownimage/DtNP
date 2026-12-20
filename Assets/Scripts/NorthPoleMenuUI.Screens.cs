using UnityEngine;

public sealed partial class NorthPoleMenuUI
{
    void BuildGallery()
    {
        BackgroundScreen(); Heading("Showreels");
        Button(content, new Rect(24, 24, 230, 64), "Back to home", () => home.Navigate(NorthPoleHome.Page.Home));
        var reels = home.Showreels;
        float width = Mathf.Min(1420, Width - 48);
        int columns = Mathf.Max(1, Mathf.FloorToInt(width / 320));
        float tileWidth = (width - 24) / columns;
        var list = Scroll(content, new Rect((Width - width) / 2, 112, width, Height - 132), Mathf.CeilToInt((float)reels.Count / columns) * 300, "Showreel gallery");
        for (int i = 0; i < reels.Count; i++)
        {
            int index = i;
            var button = Button(list, new Rect(i % columns * tileWidth + 8, i / columns * 300 + 8, tileWidth - 16, 280), "", () => reels.OpenTile(index), enabled: () => reels.ReadyAt(index));
            button.gameObject.name = "Showreel: " + reels.NameAt(i);
            var portrait = Element("Portrait", button.transform, new Rect(8, 8, tileWidth - 32, 210)).gameObject.AddComponent<UnityEngine.UI.RawImage>();
            portrait.raycastTarget = false;
            bindings.Add(() => { if (portrait != null) { portrait.texture = reels.PortraitAt(index); portrait.enabled = portrait.texture != null; } });
            Label(button.transform, new Rect(4, 222, tileWidth - 24, 50), reels.NameAt(i), 23);
        }
    }
    void BuildViewer()
    {
        var reels = home.Showreels; var viewer = reels.CurrentViewer;
        var toolbar = Panel(content, new Rect(0, 0, Width, NorthPoleShowreels.ToolbarHeight), "Showreel controls");
        Button(toolbar, new Rect(16, 12, 230, 64), "Back to showreels", reels.CloseViewer);
        Label(toolbar, new Rect(260, 12, 300, 64), reels.CurrentName, 27).color = Gold;
        if (viewer.CanRestart) Button(toolbar, new Rect(576, 12, 144, 64), "Restart", reels.RestartViewer);
        if (viewer.CanFreeze)
            Button(toolbar, new Rect(736, 12, 190, 64), viewer.Frozen ? "Resume flight" : "Freeze pixie", () => { viewer.Frozen = !viewer.Frozen; Rebuild(); });
        if (viewer.IsTreeShowreel)
        {
            Button(toolbar, new Rect(736, 12, 142, 64), "Santa", () => { reels.SwitchCutter(false); Rebuild(); }, !viewer.UsesDwarf);
            Button(toolbar, new Rect(890, 12, 170, 64), "Evil Dwarf", () => { reels.SwitchCutter(true); Rebuild(); }, viewer.UsesDwarf, () => viewer.CanUseDwarf);
        }
        Button(toolbar, new Rect(16, 94, 230, 64), viewer.TouchOrbits ? "Touch drag: Orbit" : "Touch drag: Move", () => { viewer.TouchOrbits = !viewer.TouchOrbits; Rebuild(); });
        Button(toolbar, new Rect(262, 94, 150, 64), "Zoom in", () => viewer.ZoomBy(.88f));
        Button(toolbar, new Rect(428, 94, 150, 64), "Zoom out", () => viewer.ZoomBy(1 / .88f));
        Button(toolbar, new Rect(594, 94, 160, 64), "Recenter", viewer.Recenter);
        LiveLabel(toolbar, new Rect(772, 90, Mathf.Max(200, Width - 790), 76), () => viewer.Status ?? "Drag to move/orbit. Pinch to zoom.", 20, TextAnchor.MiddleLeft);
    }
    void BuildSettings()
    {
        BackgroundScreen(); Heading("Game settings");
        var game = SnowmanEnemyGame.Instance;
        Button(content, new Rect(24, 24, 240, 64), "Close settings", () => { game.ShowSettings = false; Rebuild(); });
        float width = Mathf.Min(980, Width - 48), left = (Width - width) / 2;
        string[] names = { "Snowmen", "Dark Elf", "General", "Portals" }; int[] tabs = { 0, 2, 1, 3 };
        for (int i = 0; i < 4; i++)
        {
            int tab = tabs[i];
            Button(content, new Rect(left + i * width / 4, 112, width / 4 - 8, 64), names[i], () => { game.SettingsTab = tab; Rebuild(); }, game.SettingsTab == tab);
        }
        float size = game.SettingsTab == 1 ? 1210 : game.SettingsTab == 0 ? 850 : 640;
        var list = Scroll(content, new Rect(left, 192, width, Height - 212), size, "Settings controls");
        width -= 16;
        if (game.SettingsTab == 2)
        {
            var dwarf = DarkElfIndustry.Instance;
            LiveLabel(list, new Rect(24, 12, width - 48, 80), () => "DARK ELF — " + (dwarf != null ? dwarf.Activity : "Not present"), 26);
            LiveLabel(list, new Rect(24, 108, width - 48, 60), () => dwarf == null ? "" : $"Wood {dwarf.Wood:N0}    Stone {dwarf.Stone:N0}    Coal {dwarf.Coal:N0}", 26);
            LiveLabel(list, new Rect(24, 188, width - 48, 70), () => dwarf == null ? "" : $"Trees cut: {dwarf.TreesCut}    Snowmen pressed: {dwarf.SnowmenMade}\nWork: {Mathf.RoundToInt(dwarf.Progress * 100)}%", 24);
            Label(list, new Rect(24, 276, width - 48, 120), "Stone mine: 30 wood\nCoal mine: 40 wood\nPress: 40 stone + 20 coal\nEach pressed snowman burns 2 coal", 23);
            Button(list, new Rect(24, 420, width - 48, 64), "Find Evil Dwarf on camera", () => { game.ShowSettings = false; Camera.main?.GetComponent<NorthPoleRtsCamera>()?.FollowEvilDwarf(); Rebuild(); });
            Label(list, new Rect(24, 506, width - 48, 100), "Enemy pause also pauses his work and the press. The gameplay world keeps running while these settings are open.", 22); return;
        }
        if (game.SettingsTab == 3)
        {
            var portals = TopHatSnowmanSpawns.Instance;
            if (portals == null) return;
            LiveLabel(list, new Rect(24, 8, width - 48, 64), () => $"Portal carrot snowmen: {portals.AliveCount} active\nSpawn points placed: {portals.Points.Count}");
            Range(list, 86, width, "Spawn points", () => portals.PointCount, v => portals.PointCount = Mathf.RoundToInt(v), 0, TopHatSnowmanSpawns.MaximumPoints, true);
            Range(list, 198, width, "Spawn interval (seconds)", () => portals.SpawnInterval, v => portals.SpawnInterval = v, 1, 60);
            Range(list, 310, width, "Maximum portal snowmen", () => portals.PopulationLimit, v => portals.PopulationLimit = Mathf.RoundToInt(v), 0, TopHatSnowmanSpawns.MaximumPopulation, true);
            Label(list, new Rect(24, 422, width - 48, 76), "Player-controlled dwarf mode requires paid spawn points. This control cannot add free points.", 22);
            Button(list, new Rect(24, 520, width - 48, 64), "Reset portal defaults", () => { portals.PointCount = 3; portals.SpawnInterval = 20; portals.PopulationLimit = 14; }); return;
        }
        if (game.SettingsTab == 1)
        {
            Range(list, 8, width, "Tree regrowth (seconds)", () => game.TreeRegrowthSeconds, v => game.TreeRegrowthSeconds = v, 5, 300);
            Button(list, new Rect(24, 114, width - 48, 64), "Reset regrowth to 60 seconds", () => game.TreeRegrowthSeconds = 60);
            var audio = NorthPoleAudio.Instance;
            if (audio != null)
            {
                Range(list, 198, width, "Music volume", () => audio.MusicVolume, v => audio.MusicVolume = v, 0, 1);
                Range(list, 310, width, "Sound effects", () => audio.EffectsVolume, v => audio.EffectsVolume = v, 0, 1);
            }
            var pixies = Object.FindAnyObjectByType<NorthPolePixies>();
            if (pixies != null)
            {
                Range(list, 422, width, "Pixies", () => pixies.Count, v => pixies.Count = Mathf.RoundToInt(v), 0, 30, true);
                Range(list, 534, width, "Pixie speed (m/s)", () => pixies.Speed, v => pixies.Speed = v, 0, 15);
                Range(list, 646, width, "Dust drops / minute / pixie", () => pixies.DropsPerMinute, v => pixies.DropsPerMinute = v, 0, 12);
            }
            Label(list, new Rect(24, 764, width - 48, 60), "UI size — applies to menus and gameplay controls", 24);
            float[] scales = { .85f, 1, 1.25f, 1.5f };
            for (int i = 0; i < scales.Length; i++)
            {
                float scale = scales[i];
                Button(list, new Rect(24 + i * (width - 48) / 4, 836, (width - 64) / 4, 64), Mathf.RoundToInt(scale * 100) + "%", () => { NorthPoleUIInput.ScalePreference = scale; Rebuild(); }, Mathf.Approximately(NorthPoleUIInput.ScalePreference, scale));
            }
            Label(list, new Rect(24, 926, width - 48, 106), "Touch: use the movement pad; hold Work to chop/mine. Tap an enemy to shoot or snow to plan a base. Drag the world to move the camera. Pinch to zoom; use Camera for orbit and tilt.", 23);
            Label(list, new Rect(24, 1050, width - 48, 90), "Windows touchscreen target: Lenovo Yoga C930, 4K. Increase UI size if controls feel small on your display.", 22); return;
        }
        LiveLabel(list, new Rect(24, 8, width - 48, 50), () => $"Press snowmen: {game.AliveCount} / {game.PopulationLimit}", 24);
        Range(list, 70, width, "Maximum press snowmen", () => game.PopulationLimit, v => game.PopulationLimit = Mathf.RoundToInt(v), 0, SnowmanEnemyGame.MaximumPopulation, true);
        Button(list, new Rect(24, 178, width - 48, 64), "Pause / Resume snowmen", () => game.EnemiesPaused = !game.EnemiesPaused);
        LiveLabel(list, new Rect(24, 250, width - 48, 36), () => game.EnemiesPaused ? "Snowmen and dwarf industry paused" : "Snowmen and dwarf industry running", 22);
        Range(list, 298, width, "Move speed (m/s)", () => game.MoveSpeed, v => game.MoveSpeed = v, 0, 3);
        Range(list, 410, width, "Tracking (0 wander, 1 chase)", () => game.Tracking, v => game.Tracking = v, 0, 1);
        Range(list, 522, width, "Attack range (m)", () => game.FireRange, v => game.FireRange = v, 2, 25);
        Range(list, 634, width, "Press cycle (seconds)", () => game.RespawnSeconds, v => game.RespawnSeconds = v, 1, 60);
        Button(list, new Rect(24, 750, width - 48, 64), "Reset snowman defaults", () => { game.MoveSpeed = 1.1f; game.Tracking = .7f; game.FireRange = 10; game.RespawnSeconds = 12; game.PopulationLimit = 14; });
    }
}
