using UnityEngine;

public sealed partial class BaseBuildingGame
{
    float optionsScrollPosition = 1;
    string optionsScrollKey;
    internal string UIKey => $"{Selected?.GetEntityId()}:{SelectedHelper?.GetEntityId()}:{SelectedHelper?.RequestedRole}:{managingHouse}:{candidate.HasValue}:{plannedIgloos}:{plannedCannons}:{plannedWalls}:{plannedHouse}:{plannedWorkshop}:{string.Join(",", plannedLevels)}:{Selected?.HasHouse}:{Selected?.HasWorkshop}:{Selected?.FactoryLevel}";
    internal static Rect NativePanel
    {
        get
        {
            var map = NorthPoleMinimap.Instance;
            float top = Mathf.Max(map != null && map.Visible ? map.Panel.yMax + 12 : 84, NorthPoleGui.Height - 700);
            return new Rect(16, top, 480, NorthPoleGui.Height - top - 16);
        }
    }
    internal void BuildNativeUI(NorthPoleMenuUI ui, Transform root)
    {
        var area = NativePanel;
        bool assignment = SelectedHelper != null || managingHouse;
        bool planning = Selected != null || candidate.HasValue;
        var panel = ui.Panel(root, area, "Santa construction and jobs");
        float footerHeight = assignment ? 84 : planning ? 156 : 0;
        float optionsHeight = assignment ? 640 : !planning ? 200 : 588 + plannedCannons * 70 + (Selected != null && Selected.HasHouse ? 222 : 148);
        string viewKey = $"{Selected?.GetEntityId()}:{SelectedHelper?.GetEntityId()}:{managingHouse}:{candidate.HasValue}";
        if (optionsScrollKey != viewKey) { optionsScrollKey = viewKey; optionsScrollPosition = 1; }
        var list = ui.Scroll(panel, new Rect(0, 0, area.width, area.height - footerHeight), optionsHeight, "Base options — scroll for more", true);
        var scroll = list.GetComponentInParent<UnityEngine.UI.ScrollRect>();
        scroll.verticalNormalizedPosition = optionsScrollPosition;
        scroll.onValueChanged.AddListener(value => { if (optionsScrollKey == viewKey) optionsScrollPosition = value.y; });
        var footer = footerHeight > 0 ? ui.Panel(panel, new Rect(0, area.height - footerHeight, area.width, footerHeight), "Base actions") : null;
        if (SelectedHelper != null || managingHouse)
        {
            var worker = SelectedHelper;
            var house = Selected;
            ui.Label(list, new Rect(12, 8, 430, 50), worker != null ? worker.name : "Gingerbread House", 25);
            ui.LiveLabel(list, new Rect(12, 62, 430, 66), () => worker != null ? worker.Activity : house != null ? house.HeatStatus : "", 21);
            for (int i = 0; i < 5; i++)
            {
                var role = (HelperRole)i;
                bool selected = worker != null ? worker.RequestedRole == role : house != null && house.OutputRole == role;
                ui.Button(list, new Rect(12 + i % 2 * 222, 140 + i / 2 * 76, 214, 68), RoleName(role), () =>
                {
                    if (worker != null) worker.SetRole(role); else if (house != null) house.OutputRole = role;
                    ui.Rebuild();
                }, selected);
            }
            if (worker == null && house != null)
                ui.Choice(list, new Rect(12, 378, 436, 60), $"Heat house ({SantaResources.FuelCost} wood / helper)", () => house.Heating, value => house.Heating = value);
            else ui.LiveLabel(list, new Rect(12, 378, 430, 100), () => worker != null && worker.RequestedRole != worker.Role ? "Changes role after the current construction step." : "Role applies to this helper. House roles apply to future helpers.", 20);
            if(worker==null && house!=null)
            {
                ui.LiveLabel(list,new Rect(12,450,430,80),()=> $"Factory L{house.FactoryLevel}: future helpers fire {house.FactoryLevel} buttons and gather at {100+(house.FactoryLevel-1)*50}%. Existing helpers keep their level.",20);
                ui.Button(list,new Rect(12,540,436,78),house.UpgradeDescription,()=>{house.UpgradeFactory();ui.Rebuild();},enabled:()=>house.CanUpgradeFactory);
            }
            ui.Button(footer, new Rect(12, 12, 436, 60), "Done", () => { SelectedHelper = null; managingHouse = false; ui.Rebuild(); }); return;
        }
        ui.Label(list, new Rect(12, 4, 436, 48), "NORTH POLE OUTPOSTS", 25);
        if (Selected == null && !candidate.HasValue)
        {
            ui.Label(list, new Rect(12, 60, 430, 126), "Tap clear snow to choose a base location. Tap a gingerbread helper to assign a role, or tap a house to choose the jobs of new helpers.", 23); return;
        }
        var site = Selected;
        ui.LiveLabel(list, new Rect(12, 60, 430, 56), () => site != null ? site.siteName + " — " + site.JobName : "NEW BASE — choose your plan", 23);
        ui.Choice(list, new Rect(12, 130, 436, 60), "Circular fort walls", () => plannedWalls, v => plannedWalls = v, site == null || !site.PlannedWalls);
        ui.Choice(list, new Rect(12, 202, 436, 60), "Gingerbread House (20 wood)", () => plannedHouse, v => plannedHouse = v, site == null || !site.PlannedHouse);
        ui.Choice(list, new Rect(12, 274, 436, 60), "Santa's Workshop", () => plannedWorkshop, v => plannedWorkshop = v, site == null || !site.PlannedWorkshop);
        ui.Label(list, new Rect(12, 346, 430, 36), "Igloos", 23);
        for (int i = 0; i <= 4; i++)
        {
            int count = i;
            ui.Button(list, new Rect(12 + i * 88.8f, 390, 80.8f, 58), i.ToString(), () => { plannedIgloos = count; plannedCannons = Mathf.Min(plannedCannons, count); ui.Rebuild(); }, plannedIgloos == i, () => site == null || count >= site.PlannedIgloos);
        }
        ui.Label(list, new Rect(12, 462, 430, 40), "Roof cannons (one per igloo)", 23);
        for (int i = 0; i <= plannedIgloos; i++)
        {
            int count = i; float cell = 444f / (plannedIgloos + 1);
            ui.Button(list, new Rect(12 + i * cell, 514, cell - 8, 58), i.ToString(), () => { plannedCannons = count; ui.Rebuild(); }, plannedCannons == i, () => site == null || count >= site.PlannedCannons);
        }
        float y = 588;
        for (int i = 0; i < plannedCannons; i++)
        {
            int slot = i;
            ui.Label(list, new Rect(12, y, 130, 58), RoofNames[i], 22);
            for (int level = 1; level <= FortCannon.MaxLevel; level++)
            {
                int target = level;
                ui.Button(list, new Rect(150 + (level - 1) * 76, y, 68, 58), "L" + level, () => { plannedLevels[slot] = target; ui.Rebuild(); }, plannedLevels[slot] == level, () => site == null || target >= site.PlannedLevel(slot));
            }
            y += 70;
        }
        ui.LiveLabel(list, new Rect(12, y, 430, 80), () => site != null ? $"Builders: {site.WorkingCount} working / {site.CrewCount} assigned\n{Mathf.RoundToInt(site.Progress * 100)}%" : placementMessage, 21);
        bool Affordable() => !plannedHouse || site != null && site.PlannedHouse || Inventory.Wood >= SantaResources.HouseCost;
        ui.LiveLabel(list, new Rect(12, y + 86, 430, 50), () => Affordable() ? BuilderCount == 0 ? "The nearest available helper becomes a Builder when you confirm." : "Resources available." : $"Need {SantaResources.HouseCost - Inventory.Wood} more wood, or untick the house.", 21);
        ui.Button(footer, new Rect(12, 8, 436, 72), site == null ? "Create base and build plan" : "Extend automatic build plan", () =>
        {
            if (site == null && candidate.HasValue) CreateBase(candidate.Value, plannedIgloos, plannedCannons, plannedWalls, plannedLevels, plannedHouse, plannedWorkshop);
            else if (site != null) site.SetPlan(plannedIgloos, plannedCannons, plannedWalls, plannedLevels, plannedHouse, plannedWorkshop);
            ui.Rebuild();
        }, enabled: Affordable);
        if (site != null && site.HasHouse)
            ui.Button(list, new Rect(12, y + 146, 436, 64), "Manage house / new helper roles", () => { managingHouse = true; ui.Rebuild(); });
        ui.Button(footer, new Rect(12, 88, 436, 60), site == null ? "Cancel placement" : "Deselect base", () => { ClearCandidate(); Selected = null; ui.Rebuild(); });
    }
}
