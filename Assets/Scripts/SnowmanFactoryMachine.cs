using UnityEngine;

// Samples one synchronized baked clip; all linkage parts share the same clock.
public sealed class SnowmanFactoryMachine : MonoBehaviour
{
    public AnimationClip Cycle;
    float progress,finish=-1;
    bool powered;
    public float PoseTime { get; private set; }
    public void SetProduction(float normalizedProgress,bool hasFuelAndRoom){progress=Mathf.Clamp01(normalizedProgress);powered=hasFuelAndRoom;}
    public void Produced(){finish=6.1f;Sample(finish);}
    void Awake(){Sample(0);}
    void Sample(float time){PoseTime=time;if(Cycle!=null)Cycle.SampleAnimation(gameObject,time);}
    public void Tick(float dt)
    {
        var owner=GetComponentInParent<DarkElfStructure>();var game=SnowmanEnemyGame.Instance;
        if(owner==null||!owner.Complete||(game!=null&&game.EnemiesPaused))return;
        if(finish>=0){finish=Mathf.Min(8,finish+Mathf.Max(0,dt));Sample(finish);if(finish>=8)finish=-1;}
        else if(powered)Sample(progress*6.1f);
    }
    void Update(){Tick(Time.deltaTime);}
}
