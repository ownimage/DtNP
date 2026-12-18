using UnityEngine;

public enum NorthPoleCurrency { Wood, Stone, Coal }

// Shared by Santa and all his helpers for this level.
public sealed class SantaResources : MonoBehaviour
{
    public const int HouseCost = 20;
    public const int FuelCost = 10;
    public const float HeatSeconds = 30;
    readonly int[] balances=new int[3];
    public int Wood => balances[0];
    public int Stone => balances[1];
    public int Coal => balances[2];
    public void AddWood(int amount){if(amount>0)balances[0]=(int)System.Math.Min(int.MaxValue,(long)balances[0]+amount);}
    public bool TrySpend(NorthPoleCurrency currency,int amount)
    {
        int index=(int)currency;
        if(index<0||index>=balances.Length||amount<0||balances[index]<amount)return false;
        balances[index]-=amount;return true;
    }
    public static Rect Panel => NorthPoleHome.PlayingEvilDwarf
        ? new Rect(NorthPoleGui.Width - 354, 16, 338, 50)
        : new Rect(NorthPoleGui.Width - 496, 12, 480, 58);
    GUIStyle balance, workforce;
    public static bool PointerOverPanel()
    {
        return SnowmanEnemyGame.Instance!=null&&Panel.Contains(NorthPoleGui.Pointer);
    }
    void OnGUI()
    {
        if (NorthPoleHome.IsPaused) return;
        using var guiScale=NorthPoleGui.Begin();
        var dwarf = NorthPoleHome.PlayingEvilDwarf ? DarkElfIndustry.Instance : null;
        if (dwarf != null)
        {
            GUI.Box(Panel, "EVIL DWARF'S RESOURCES");
            GUI.Label(new Rect(Panel.x+12,Panel.y+25,105,22),"Wood  "+dwarf.Wood);
            GUI.Label(new Rect(Panel.x+120,Panel.y+25,100,22),"Stone  "+dwarf.Stone);
            GUI.Label(new Rect(Panel.x+228,Panel.y+25,100,22),"Coal  "+dwarf.Coal);
        }
        else if (BaseBuildingGame.Instance is BaseBuildingGame game)
        {
            balance ??= new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(1, .83f, .43f) } };
            workforce ??= new GUIStyle(GUI.skin.button) { fontSize = 16, alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white } };
            Rect area = Panel;
            var previous = GUI.color;
            GUI.color = new Color(.035f, .105f, .16f, .96f);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
            GUI.Label(new Rect(area.x, area.y, 196, area.height), $"WOOD   {Wood:N0}", balance);
            int builders = game.BuilderCount;
            int gatherers = game.HelperCount - builders;
            bool enabledBefore = GUI.enabled;
            GUI.enabled = enabledBefore && builders > 0;
            if (GUI.Button(new Rect(area.x + 196, area.y + 8, 128, 42), $"Builders  {builders}", workforce))
                game.CycleHelper(HelperRole.Builder);
            GUI.enabled = enabledBefore && gatherers > 0;
            if (GUI.Button(new Rect(area.x + 330, area.y + 8, 142, 42), $"Gatherers  {gatherers}", workforce))
                game.CycleHelper(HelperRole.WoodGatherer);
            GUI.enabled = enabledBefore;
        }
    }
}
