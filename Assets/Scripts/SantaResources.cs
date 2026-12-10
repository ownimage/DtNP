using UnityEngine;

public enum NorthPoleCurrency { Wood, Stone, Coal }

// Session inventory: wood is currently the only resource the world can award.
public sealed class SantaResources : MonoBehaviour
{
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
        GUI.Box(Panel,"SANTA'S RESOURCES");
        GUI.Label(new Rect(Panel.x+12,Panel.y+25,105,22),"Wood  "+Wood);
        GUI.Label(new Rect(Panel.x+120,Panel.y+25,100,22),"Stone  "+Stone);
        GUI.Label(new Rect(Panel.x+228,Panel.y+25,100,22),"Coal  "+Coal);
    }
}
