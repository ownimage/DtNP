using UnityEngine;

public sealed partial class FortBaseSite
{
    public int FactoryLevel { get; private set; } = 1;
    public int UpgradeWood => FactoryLevel == 1 ? 40 : 80;
    public int UpgradeDust => FactoryLevel == 1 ? 10 : 25;
    public string UpgradeDescription => FactoryLevel >= 3 ? "Factory L3 — maximum" :
        $"Upgrade factory to L{FactoryLevel+1}: {UpgradeWood} wood + {UpgradeDust} dust";
    public bool CanUpgradeFactory => !NorthPoleMatch.Finished && HasHouse && FactoryLevel < 3 &&
        OwnedGame.Inventory.Wood >= UpgradeWood && OwnedGame.Inventory.PixieDust >= UpgradeDust;
    public bool UpgradeFactory()
    {
        if (NorthPoleNetwork.IsClient) { NorthPoleNetwork.RequestSantaAction(this, 4, 0); return false; }
        if (!NorthPoleMatch.CanChange || !CanUpgradeFactory) return false;
        var inventory = OwnedGame.Inventory;
        // Both balances checked before either payment; all simulation runs on the host thread.
        inventory.TrySpend(NorthPoleCurrency.Wood,UpgradeWood);
        inventory.TrySpend(NorthPoleCurrency.PixieDust,UpgradeDust);
        FactoryLevel++; return true;
    }
}
