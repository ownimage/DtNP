#if DTNP_PERFORMANCE_CHECKS
// Copy to a scratch project only; exclude from release players.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
public class PerformanceProbe:MonoBehaviour {
[RuntimeInitializeOnLoadMethod] static void Boot(){if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-probe")>=0){Application.runInBackground=true;DontDestroyOnLoad(new GameObject("Probe").AddComponent<PerformanceProbe>());}}
IEnumerator Start(){yield return new WaitForSecondsRealtime(3);var home=FindAnyObjectByType<NorthPoleHome>();if(!NorthPoleNetwork.Active)home.StartSelectedLevel();else {float deadline=Time.realtimeSinceStartup+90;while(!NorthPoleNetwork.InMatch && Time.realtimeSinceStartup<deadline)yield return null;}yield return new WaitForSecondsRealtime(4);var pixies=FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t=>t.name=="Roaming Pixie").ToArray();Debug.Log("PROBE_START timeScale="+Time.timeScale+" pixies="+pixies.Length+" nodes="+NorthPoleNetwork.ReplicatedNodes+" fullscreen="+Screen.fullScreen+" mode="+Screen.fullScreenMode+" size="+Screen.width+"x"+Screen.height);Vector3 before=pixies.Length>0?pixies[0].transform.position:Vector3.zero;var wing=pixies.Length>0?pixies[0].Find("Model/LeftWing"):null;var initialWing=wing!=null?wing.localRotation:Quaternion.identity;float wingMotion=0;var samples=new List<float>();float end=Time.realtimeSinceStartup+(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-probe-long")>=0?90:15);while(Time.realtimeSinceStartup<end){samples.Add(Time.unscaledDeltaTime*1000);if(wing!=null)wingMotion=Mathf.Max(wingMotion,Quaternion.Angle(initialWing,wing.localRotation));yield return null;}samples.Sort();Debug.Log("PROBE_RESULT wingMotion="+wingMotion+" finished="+NorthPoleMatch.Finished+" frames="+samples.Count+" medianMs="+samples[samples.Count/2]+" p95Ms="+samples[(int)(samples.Count*.95f)]+" pixieDistance="+(pixies.Length>0?Vector3.Distance(before,pixies[0].transform.position):-1));if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-probe-hold")<0)Application.Quit();}
}




#endif
