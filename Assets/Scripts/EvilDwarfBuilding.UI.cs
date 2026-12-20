using UnityEngine;

public sealed partial class EvilDwarfBuilding
{
    internal string UIKey => $"{menu}:{selected}:{rotating}";
    internal void BuildNativeUI(NorthPoleMenuUI ui, Transform root)
    {
        if (!menu && !selected.HasValue) return;
        var list = ui.Scroll(root, Panel, 640, "Evil Dwarf construction");
        ui.Label(list, new Rect(12, 4, 436, 48), "EVIL DWARF CONSTRUCTION", 25);
        if (menu)
        {
            for (int i = 0; i < 4; i++)
            {
                var choice = (Choice)i;
                Cost(choice, out int wood, out int stone, out int coal);
                string cost = wood > 0 ? wood + " wood" : stone + " stone + " + coal + " coal";
                var button = ui.Button(list, new Rect(12, 70 + i * 88, 436, 78), Title(choice) + "\n" + cost, () =>
                {
                    selected = choice; yaw = 0; rotating = false; menu = false;
                    message = "Move the preview, then tap snow to confirm. Rotate buttons lock its position.";
                    ui.Rebuild();
                });
                ui.BindButtonText(button, () => Title(choice) + "\n" + cost + (owner.CanAfford(wood, stone, coal) ? "" : " (insufficient)"));
            }
            ui.LiveLabel(list, new Rect(12, 432, 436, 80), () => $"Available: {owner.Wood} wood, {owner.Stone} stone, {owner.Coal} coal.\nUnaffordable options can be previewed.", 22);
            ui.Button(list, new Rect(12, 536, 436, 64), "Cancel", () => { Close(); ui.Rebuild(); }); return;
        }
        var current = selected.Value;
        Cost(current, out int w, out int s, out int c);
        ui.Label(list, new Rect(12, 62, 436, 90), Title(current) + $"\nCost: {w} wood, {s} stone, {c} coal", 24);
        ui.LiveLabel(list, new Rect(12, 160, 436, 128), () => (owner.CanAfford(w, s, c) ? "Resources available.\n" : "Insufficient resources.\n") + (current == Choice.SnowmanPress ? "Fuel: 2 coal / new snowman.\n" : "") + message, 21);
        void Turn(float delta) { yaw = Mathf.Repeat(yaw + delta, 360); rotating = true; rotatePointer = NorthPoleInput.MousePosition; ui.Rebuild(); }
        ui.Button(list, new Rect(12, 304, 214, 64), "Rotate −15°", () => Turn(-15));
        ui.Button(list, new Rect(238, 304, 210, 64), "Rotate +15°", () => Turn(15));
        ui.Button(list, new Rect(12, 382, 436, 64), "Move preview", () => { rotating = false; ui.Rebuild(); });
        ui.Button(list, new Rect(12, 460, 436, 72), "Build at preview", () =>
        {
            if (selected.HasValue && hasSite)
            {
                if (TryBuild(selected.Value, site, out var reason)) Close();
                else message = reason;
                ui.Rebuild();
            }
        }, enabled: () => hasSite && owner.CanAfford(w, s, c) && !NorthPoleNetwork.BuildPending);
        ui.Button(list, new Rect(12, 552, 436, 64), "Cancel", () => { Close(); ui.Rebuild(); });
    }
}
