using UnityEngine;
public class SnowmanFollowCamera : MonoBehaviour {
 public Transform target; float yaw=25; float distance=9;
 void LateUpdate(){if(target==null)return; yaw+=(Input.GetKey(KeyCode.E)?1:0)*70*Time.deltaTime; yaw-=(Input.GetKey(KeyCode.Q)?1:0)*70*Time.deltaTime;if(!SnowmanEnemyGame.PointerOverPanel()&&!BaseBuildingGame.PointerOverPanel())distance=Mathf.Clamp(distance-Input.mouseScrollDelta.y,5,15);Vector3 focus=target.position+Vector3.up*1.5f;Vector3 desired=focus+Quaternion.Euler(27,yaw,0)*new Vector3(0,0,-distance); if(Physics.Linecast(focus,desired,out RaycastHit hit,~(1<<2),QueryTriggerInteraction.Ignore))desired=hit.point+hit.normal*.3f;transform.position=Vector3.Lerp(transform.position,desired,1-Mathf.Exp(-10*Time.deltaTime));transform.LookAt(focus);}
}

