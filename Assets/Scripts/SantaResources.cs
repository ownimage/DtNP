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
    public static Rect Panel => new Rect(Mathf.Max(16,NorthPoleGui.Width-354),16,338,50);
    public static bool PointerOverPanel()
    {
        return SnowmanEnemyGame.Instance!=null&&Panel.Contains(NorthPoleGui.Pointer);
    }
    void OnGUI()
    {
        if (NorthPoleHome.IsPaused) return;
        using var guiScale=NorthPoleGui.Begin();
        var dwarf = NorthPoleHome.PlayingEvilDwarf ? DarkElfIndustry.Instance : null;
        GUI.Box(Panel,dwarf != null ? "EVIL DWARF'S RESOURCES" : "SANTA'S RESOURCES");
        GUI.Label(new Rect(Panel.x+12,Panel.y+25,105,22),"Wood  "+(dwarf != null ? dwarf.Wood : Wood));
        if (dwarf != null)
        {
            GUI.Label(new Rect(Panel.x+120,Panel.y+25,100,22),"Stone  "+dwarf.Stone);
            GUI.Label(new Rect(Panel.x+228,Panel.y+25,100,22),"Coal  "+dwarf.Coal);
        }
        else if (BaseBuildingGame.Instance is BaseBuildingGame game)
        {
            GUI.Label(new Rect(Panel.x+110,Panel.y+25,220,22),$"Helpers  {game.HelperCount}     Building  {game.BuilderCount}");
        }
    }
}
