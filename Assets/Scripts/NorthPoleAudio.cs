using UnityEngine;

public sealed class NorthPoleAudio : MonoBehaviour
{
    public enum Shot { Bazooka, Cannon, Carrot }
    public static NorthPoleAudio Instance { get; private set; }
    public AudioClip MusicClip { get; private set; }
    public AudioSource MusicSource { get; private set; }
    public int[] Played { get; } = new int[3];
    public int[] ImpactsPlayed { get; } = new int[3];
    public float MusicVolume { get => musicVolume; set {musicVolume=Mathf.Clamp01(value);if(MusicSource!=null)MusicSource.volume=musicVolume;RefreshVoices();} }
    public float EffectsVolume { get => effectsVolume; set {effectsVolume=Mathf.Clamp01(value);RefreshVoices();} }
    float musicVolume=.18f,effectsVolume=.7f,nextCarrot,nextCarrotImpact;
    readonly AudioClip[] clips=new AudioClip[3];
    readonly AudioClip[] impacts=new AudioClip[3];
    readonly AudioSource[] voices=new AudioSource[16];
    readonly float[] gains=new float[16],busyUntil=new float[16];
    readonly Shot[] kinds=new Shot[16];
    public static void Ensure(){if(Instance==null)new GameObject("North Pole sound and music").AddComponent<NorthPoleAudio>();}
    void Awake()
    {
        Instance=this;
        clips[0]=Resources.Load<AudioClip>("NorthPoleAudio/Bazooka");clips[1]=Resources.Load<AudioClip>("NorthPoleAudio/Cannon");clips[2]=Resources.Load<AudioClip>("NorthPoleAudio/Carrot");
        impacts[0]=Resources.Load<AudioClip>("NorthPoleAudio/BazookaHit");impacts[1]=Resources.Load<AudioClip>("NorthPoleAudio/CannonHit");impacts[2]=Resources.Load<AudioClip>("NorthPoleAudio/CarrotHit");
        MusicClip=Resources.Load<AudioClip>("NorthPoleAudio/WinterPatrol");
        MusicSource=gameObject.AddComponent<AudioSource>();MusicSource.playOnAwake=false;MusicSource.loop=true;
        MusicSource.spatialBlend=0;MusicSource.volume=musicVolume;MusicSource.priority=180;MusicSource.clip=MusicClip;
        if(MusicClip!=null)MusicSource.Play();else Debug.LogError("Winter Patrol music clip is missing");
        for(int i=0;i<voices.Length;i++){voices[i]=gameObject.AddComponent<AudioSource>();voices[i].playOnAwake=false;voices[i].spatialBlend=0;voices[i].dopplerLevel=0;}
        foreach(var clip in clips)if(clip==null)Debug.LogError("A North Pole weapon sound is missing");
        foreach(var clip in impacts)if(clip==null)Debug.LogError("A North Pole impact sound is missing");
    }
    public AudioClip GetClip(Shot shot)=>clips[(int)shot];
    public AudioClip GetImpactClip(Shot shot)=>impacts[(int)shot];
    void RefreshVoices()
    {
        float sum=0;for(int i=0;i<voices.Length;i++)if(busyUntil[i]>Time.time)sum+=gains[i]*effectsVolume;
        float scale=Mathf.Min(1,Mathf.Max(.15f,.9f-musicVolume*.75f)/Mathf.Max(.001f,sum));
        for(int i=0;i<voices.Length;i++)if(voices[i]!=null)voices[i].volume=gains[i]*effectsVolume*scale;
    }
    void Update(){RefreshVoices();}
    public static void Play(Shot kind,Vector3 position){NorthPoleNetwork.PlaySound(kind,position);if(Instance!=null)Instance.PlayShot(kind,position,false);}
    public static void PlayImpact(Shot kind,Vector3 position){if(Instance!=null)Instance.PlayShot(kind,position,true);}
    void PlayShot(Shot kind,Vector3 position,bool impact)
    {
        var clip=impact?impacts[(int)kind]:clips[(int)kind];if(clip==null)return;
        if(kind==Shot.Carrot&&Time.time<(impact?nextCarrotImpact:nextCarrot))return;
        int slot=-1;float oldest=float.PositiveInfinity;
        for(int i=0;i<voices.Length;i++)
        {
            if(busyUntil[i]<=Time.time){slot=i;break;}
            if((kind!=Shot.Carrot||kinds[i]==Shot.Carrot)&&busyUntil[i]<oldest){oldest=busyUntil[i];slot=i;}
        }
        if(slot<0)return;
        if(kind==Shot.Carrot){if(impact)nextCarrotImpact=Time.time+.07f;else nextCarrot=Time.time+.07f;}
        Vector3 focus=Camera.main!=null&&Camera.main.GetComponent<NorthPoleRtsCamera>()!=null?Camera.main.GetComponent<NorthPoleRtsCamera>().Focus:position;
        float distance=Vector3.ProjectOnPlane(position-focus,Vector3.up).magnitude;
        float gain=(kind==Shot.Carrot ? .45f : kind==Shot.Cannon ? .85f : 1)*Mathf.Lerp(1,.12f,Mathf.Clamp01(distance/100));
        var voice=voices[slot];voice.Stop();voice.clip=clip;voice.loop=false;voice.priority=kind==Shot.Carrot?180:80;
        voice.panStereo=Camera.main!=null?Mathf.Clamp((Camera.main.WorldToViewportPoint(position).x-.5f)*.9f,-.65f,.65f):0;
        gains[slot]=gain;busyUntil[slot]=Time.time+clip.length;kinds[slot]=kind;RefreshVoices();voice.Play();
        if(impact)ImpactsPlayed[(int)kind]++;else Played[(int)kind]++;
    }
    void OnDestroy(){if(Instance==this)Instance=null;}
}
