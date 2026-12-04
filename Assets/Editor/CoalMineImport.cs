using UnityEditor;

public static class CoalMineImport
{
    [MenuItem("Tools/Defend the North Pole/Import Coal Mine")]
    public static void Build()
    {
        StoneMineImport.BuildMine("Assets/Buildings/CoalMine", "CoalMine", true);
    }
}
