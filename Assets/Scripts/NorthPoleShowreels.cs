using System;
using UnityEngine;

public sealed class NorthPoleShowreels : IDisposable
{
    internal const float ToolbarHeight = 184;

    sealed class Tile
    {
        public readonly string Name;
        public readonly Func<Transform> Actor;
        public readonly string AttackerResource;
        public readonly string BuildingResource;
        public readonly bool IsTreeShowreel;
        public readonly bool IsFortShowreel;
        public readonly bool IsStoneSpawnShowreel;
        public readonly bool IsChristmasShowreel;
        public NorthPoleCharacterViewer Viewer;

        public Tile(string name, Func<Transform> actor, string attackerResource = null, bool treeShowreel = false, bool fortShowreel = false)
        {
            Name = name;
            Actor = actor;
            AttackerResource = attackerResource;
            IsTreeShowreel = treeShowreel;
            IsFortShowreel = fortShowreel;
        }

        public Tile(string name, string buildingResource, bool stoneSpawnShowreel = false, bool christmasShowreel = false)
        {
            Name = name;
            BuildingResource = buildingResource;
            IsStoneSpawnShowreel = stoneSpawnShowreel;
            IsChristmasShowreel = christmasShowreel;
        }
    }

    readonly Tile[] tiles;
    Tile requested, current;
    bool prepared, restartRequested;
    bool? requestedDwarf;
    Vector2 scroll;

    public NorthPoleShowreels(SantaPlayer santa)
    {
        tiles = new[]
        {
            new Tile("Santa", () => santa.transform),
            new Tile("Evil Dwarf", () => DarkElfIndustry.Instance == null ? null : DarkElfIndustry.Instance.transform),
            new Tile("Snowman", () => santa.transform, "Enemies/TexturedSnowman"),
            new Tile("Top Hat Snowman", () => santa.transform, "Enemies/TopHatSnowman"),
            new Tile("Pixie", "Christmas/Pixie", christmasShowreel: true),
            new Tile("Gingerbread_house", "Christmas/Gingerbread_house", christmasShowreel: true),
            new Tile("Gingerbread_man", "Christmas/Gingerbread_man", christmasShowreel: true),
            new Tile("Santas_Workshop", "Christmas/Santas_Workshop", christmasShowreel: true),
            new Tile("Coal Mine", "Buildings/CoalMine"),
            new Tile("Stone Mine", "Buildings/StoneMine"),
            new Tile("Snow Press", "Buildings/SnowmanFactory"),
            new Tile("Stone Snowman Spawn", "Buildings/StoneSnowman", stoneSpawnShowreel: true),
            new Tile("Tree Harvesting", () => santa.transform, treeShowreel: true),
            new Tile("Igloo Base", () => santa.transform, fortShowreel: true)
        };
    }

    public bool ViewingCharacter => current != null;
    internal int Count => tiles.Length;
    internal string NameAt(int index) => tiles[index].Name;
    internal Texture PortraitAt(int index) => tiles[index].Viewer?.Portrait;
    internal bool ReadyAt(int index) => tiles[index].Viewer != null;
    internal string CurrentName => current?.Name ?? "";
    internal NorthPoleCharacterViewer CurrentViewer => current?.Viewer;
    internal void OpenTile(int index) { if (ReadyAt(index)) requested = tiles[index]; }
    internal void CloseViewer() { requested = null; }
    internal void RestartViewer() { restartRequested = true; }
    internal void SwitchCutter(bool dwarf) { requestedDwarf = dwarf; }

    public void Update()
    {
        if (!prepared) Prepare();
        foreach (var tile in tiles) tile.Viewer?.FinishPortrait();

        if (requested != current)
        {
            current?.Viewer.Close();
            current = requested;
            current?.Viewer.Open();
        }
        if (restartRequested)
        {
            current?.Viewer.Restart();
            restartRequested = false;
        }
        if (requestedDwarf.HasValue)
        {
            current?.Viewer.SelectTreeCutter(requestedDwarf.Value);
            requestedDwarf = null;
        }
        current?.Viewer.UpdateView();
    }

    void Prepare()
    {
        prepared = true;
        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
        Transform pine = null;
        Material snow = null;
        foreach (var root in tiles[0].Actor().gameObject.scene.GetRootGameObjects())
        {
            if (pine == null && root.activeInHierarchy && (root.name == "Snow Pine" || root.name.StartsWith("SnowPine")) &&
                (!root.TryGetComponent<HarvestableTree>(out var harvestable) || harvestable.CanHarvest))
                pine = root.transform;
            if (root.name == "Snowfield" && root.TryGetComponent<Renderer>(out var ground))
                snow = ground.sharedMaterial;
        }
        for (int i = 0; i < tiles.Length; i++)
        {
            if (tiles[i].BuildingResource != null)
            {
                var model = Resources.Load<GameObject>(tiles[i].BuildingResource);
                if (model != null)
                    tiles[i].Viewer = new NorthPoleCharacterViewer(null, pine, snow, i, buildingPrefab: model,
                        stoneSpawnShowreel: tiles[i].IsStoneSpawnShowreel, christmasShowreel: tiles[i].IsChristmasShowreel);
                else Debug.LogError("Showreel prefab missing: " + tiles[i].BuildingResource);
                continue;
            }
            var actor = tiles[i].Actor();
            if (actor == null) continue;
            if (tiles[i].IsFortShowreel)
            {
                tiles[i].Viewer = new NorthPoleCharacterViewer(actor, null, null, i, fortShowreel: true);
                continue;
            }
            if (tiles[i].IsTreeShowreel)
            {
                if (pine == null)
                {
                    Debug.LogError("Tree showreel could not find the scene pine.");
                    continue;
                }
                var dwarf = DarkElfIndustry.Instance;
                tiles[i].Viewer = new NorthPoleCharacterViewer(actor, pine, snow, i,
                    treeShowreel: true, dwarf: dwarf == null ? null : dwarf.transform);
                continue;
            }
            GameObject attacker = null;
            if (tiles[i].AttackerResource != null)
            {
                attacker = Resources.Load<GameObject>(tiles[i].AttackerResource);
                if (attacker == null)
                {
                    Debug.LogError("Showreel prefab missing: " + tiles[i].AttackerResource);
                    continue;
                }
            }
            tiles[i].Viewer = new NorthPoleCharacterViewer(actor, pine, snow, i, attacker);
        }
    }

    public void DrawViewer()
    {
        current.Viewer.DrawHealthBars();
        var controls = new Rect(0, 0, NorthPoleGui.Width, ToolbarHeight);
        GUI.DrawTexture(controls, Texture2D.whiteTexture, ScaleMode.StretchToFill, false, 0,
            new Color(.055f, .095f, .15f), 0, 0);
        var navigation = new GUIStyle(GUI.skin.button) { fontSize = 20 };
        var title = new GUIStyle(GUI.skin.label) { fontSize = current.Name.Length > 17 ? 22 : 27, fontStyle = FontStyle.Bold };
        if (GUI.Button(new Rect(20, 16, 184, 44), "Back to showreels", navigation)) requested = null;
        GUI.Label(new Rect(226, 14, 245, 48), current.Name, title);
        float restartX = 475;
        if (current.Viewer.IsTreeShowreel)
        {
            bool dwarf = current.Viewer.UsesDwarf;
            if (GUI.Toggle(new Rect(475, 16, 98, 44), !dwarf, "Santa", navigation) && dwarf)
                requestedDwarf = false;
            if (current.Viewer.CanUseDwarf &&
                GUI.Toggle(new Rect(580, 16, 132, 44), dwarf, "Evil Dwarf", navigation) && !dwarf)
                requestedDwarf = true;
            restartX = 724;
        }
        if (current.Viewer.CanRestart && GUI.Button(new Rect(restartX, 16, 122, 44), "Restart", navigation))
            restartRequested = true;
        if (current.Viewer.CanFreeze && GUI.Button(new Rect(610, 16, 145, 44), current.Viewer.Frozen ? "Resume flight" : "Freeze pixie", navigation))
            current.Viewer.Frozen = !current.Viewer.Frozen;
        if (current.Viewer.Status != null && !current.Viewer.CanFreeze)
            GUI.Label(new Rect(610, 23, NorthPoleGui.Width - 630, 34), current.Viewer.Status, navigation);
        var viewer = current.Viewer;
        if (GUI.Button(new Rect(20, 66, 190, 38), viewer.TouchOrbits ? "Touch drag: Orbit" : "Touch drag: Move", navigation))
            viewer.TouchOrbits = !viewer.TouchOrbits;
        if (GUI.Button(new Rect(220, 66, 105, 38), "Zoom in", navigation)) viewer.ZoomBy(.88f);
        if (GUI.Button(new Rect(335, 66, 105, 38), "Zoom out", navigation)) viewer.ZoomBy(1 / .88f);
        if (GUI.Button(new Rect(450, 66, 110, 38), "Recenter", navigation)) viewer.Recenter();
        GUI.Label(new Rect(578, 73, NorthPoleGui.Width - 598, 26),
            "Drag with Shift to move, Alt to orbit, or Ctrl to zoom",
            new GUIStyle(GUI.skin.label) { fontSize = 17 });
    }

    public bool DrawGallery()
    {
        const float gap = 24;
        float width = Mathf.Min(1380, NorthPoleGui.Width - 64);
        float left = (NorthPoleGui.Width - width) * .5f;
        float tileWidth = Mathf.Min(320, width - 20);
        float pictureHeight = (tileWidth - 16) * .75f;
        float tileHeight = pictureHeight + 72;
        var title = new GUIStyle(GUI.skin.label) { fontSize = 48, fontStyle = FontStyle.Bold };
        var caption = new GUIStyle(GUI.skin.label) { fontSize = 24, alignment = TextAnchor.MiddleCenter };
        var navigation = new GUIStyle(GUI.skin.button) { fontSize = 20 };
        GUI.Label(new Rect(left, 115, width, 68), "Showreels", title);
        bool back = GUI.Button(new Rect(left, 48, 180, 42), "Back to home", navigation);

        int columns = Mathf.Max(1, Mathf.FloorToInt((width - 20 + gap) / (tileWidth + gap)));
        int rows = (tiles.Length + columns - 1) / columns;
        scroll = GUI.BeginScrollView(new Rect(left, 204, width, NorthPoleGui.Height - 252),
            scroll, new Rect(0, 0, width - 20, rows * (tileHeight + gap)));
        for (int i = 0; i < tiles.Length; i++)
        {
            var tile = tiles[i];
            var rect = new Rect(i % columns * (tileWidth + gap), i / columns * (tileHeight + gap),
                tileWidth, tileHeight);
            if (GUI.Button(rect, GUIContent.none) && tile.Viewer != null) requested = tile;
            var portrait = tile.Viewer?.Portrait;
            if (portrait != null)
                GUI.DrawTexture(new Rect(rect.x + 8, rect.y + 8, tileWidth - 16, pictureHeight), portrait);
            GUI.Label(new Rect(rect.x, rect.y + pictureHeight + 9, rect.width, 55), tile.Name, caption);
        }
        GUI.EndScrollView();
        return back;
    }

    public void Dispose()
    {
        foreach (var tile in tiles) tile.Viewer?.Dispose();
    }
}
