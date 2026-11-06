using UnityEngine;
[RequireComponent(typeof(CharacterController))]
public class SantaPlayer : MonoBehaviour {
 CharacterController controller; Animator animator; float velocity;
 void Awake(){controller=GetComponent<CharacterController>();animator=GetComponentInChildren<Animator>();}
 void Update(){if(Camera.main==null)return;var cam=Camera.main.transform;Vector3 forward=Vector3.ProjectOnPlane(cam.forward,Vector3.up).normalized;Vector3 right=Vector3.ProjectOnPlane(cam.right,Vector3.up).normalized;Vector3 move=Vector3.ClampMagnitude(forward*Input.GetAxisRaw("Vertical")+right*Input.GetAxisRaw("Horizontal"),1);bool run=Input.GetKey(KeyCode.LeftShift);bool grounded=controller.isGrounded;if(grounded && velocity<0)velocity=-2;if(grounded && Input.GetKeyDown(KeyCode.Space))velocity=6;velocity+=Physics.gravity.y*Time.deltaTime;controller.Move((move*(run?6:3.5f)+Vector3.up*velocity)*Time.deltaTime);if(GetComponent<SantaBazooka>()==null && move.sqrMagnitude>.01f)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(move),12*Time.deltaTime);animator.SetFloat("Speed",move.magnitude*(run?2:1),.12f,Time.deltaTime);animator.SetBool("Airborne",!controller.isGrounded);}
 void OnGUI(){GUI.Box(new Rect(16,16,450,58),"DEFEND THE NORTH POLE — Father Christmas\nWASD / Arrows: walk   Shift: run   Space: jump   Q / E: orbit");}
}

