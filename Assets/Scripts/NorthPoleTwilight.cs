using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Runtime atmosphere shared by the two gameplay scenes; authored scenes stay intact.
public static class NorthPoleTwilight
{
    public static void Apply(Camera camera)
    {
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.64f,.69f,.80f);
        RenderSettings.ambientEquatorColor=new Color(.58f,.61f,.69f);
        RenderSettings.ambientGroundColor=new Color(.40f,.45f,.54f);
        RenderSettings.reflectionIntensity=.65f;
        RenderSettings.fog=true;
        RenderSettings.fogMode=FogMode.Linear;
        RenderSettings.fogColor=new Color(.46f,.52f,.64f);
        RenderSettings.fogStartDistance=150;RenderSettings.fogEndDistance=440;
        foreach(var light in Object.FindObjectsByType<Light>())
        {
            if(light.type!=LightType.Directional || light.gameObject.scene!=camera.gameObject.scene)continue;
            light.color=new Color(1,.93f,.84f);
            light.intensity=1.25f;
            light.transform.rotation=Quaternion.Euler(38,-35,0);
            light.shadows=LightShadows.Soft;
        }
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=RenderSettings.fogColor;
        camera.allowHDR=true;
        camera.GetUniversalAdditionalCameraData().renderPostProcessing=true;
        var volume=camera.GetComponent<Volume>();
        if(volume==null)volume=camera.gameObject.AddComponent<Volume>();
        volume.isGlobal=true;volume.priority=10;
        var profile=ScriptableObject.CreateInstance<VolumeProfile>();
        var bloom=profile.Add<Bloom>(true);
        bloom.threshold.Override(1.1f);bloom.intensity.Override(.65f);
        bloom.scatter.Override(.65f);
        volume.sharedProfile=profile;
        var owner=camera.gameObject.AddComponent<NorthPoleTwilightProfile>();owner.Profile=profile;
    }
}
public sealed class NorthPoleTwilightProfile : MonoBehaviour
{
    public VolumeProfile Profile;
    void OnDestroy()
    {
        if(Profile==null)return;
        foreach(var component in Profile.components)if(component!=null)Destroy(component);
        Destroy(Profile);
    }
}
