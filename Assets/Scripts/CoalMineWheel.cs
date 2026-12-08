using UnityEngine;

// Only the separated tower wheel moves; construction still owns the whole mine.
public sealed class CoalMineWheel : MonoBehaviour
{
    public Transform Wheel;
    public Vector3 Axis = Vector3.right;
    [Min(0)] public float DegreesPerSecond = 12;
    DarkElfStructure structure;
    void Awake() { structure=GetComponentInParent<DarkElfStructure>(); }
    void Update() { Advance(Time.deltaTime); }
    public void Advance(float seconds)
    {
        if(structure==null||!structure.Complete||Wheel==null)return;
        if(SnowmanEnemyGame.Instance!=null&&SnowmanEnemyGame.Instance.EnemiesPaused)return;
        Rotate(seconds);
    }
    internal void Rotate(float seconds)
    {
        if(Wheel!=null)Wheel.Rotate(Axis,DegreesPerSecond*Mathf.Max(0,seconds),Space.Self);
    }
}
