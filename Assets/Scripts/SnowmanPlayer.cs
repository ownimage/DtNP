using UnityEngine;
[RequireComponent(typeof(CharacterController))]
public class SnowmanPlayer : MonoBehaviour {
 public Transform visual;
 CharacterController controller; float fall; float phase;
 void Awake(){controller=GetComponent<CharacterController>();}
 void Update(){
 float x=NorthPoleInput.Movement.x,z=NorthPoleInput.Movement.y;
 var camera=Camera.main;if(camera==null)return;
 Vector3 forward=Vector3.ProjectOnPlane(camera.transform.forward,Vector3.up).normalized;
 Vector3 right=Vector3.ProjectOnPlane(camera.transform.right,Vector3.up).normalized;
 Vector3 direction=Vector3.ClampMagnitude(forward*z+right*x,1);
 float speed=NorthPoleInput.Held(UnityEngine.InputSystem.Key.LeftShift)?7:4;
 if(controller.isGrounded && fall<0)fall=-2;
 if(controller.isGrounded && NorthPoleInput.Pressed(UnityEngine.InputSystem.Key.Space))fall=6;
 fall+=Physics.gravity.y*Time.deltaTime;
 controller.Move((direction*speed+Vector3.up*fall)*Time.deltaTime);
 if(direction.sqrMagnitude>.01f){transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(direction),12*Time.deltaTime);phase+=Time.deltaTime*speed*2.5f;}
 if(visual!=null){visual.localRotation=Quaternion.Euler(0,0,direction.sqrMagnitude>.01f?Mathf.Sin(phase)*5:0);}
 }
 void OnGUI(){
        using var guiScale=NorthPoleGui.Begin();GUI.Box(new Rect(16,16,430,58),"DEFEND THE NORTH POLE — Snowman exploration\nWASD / Arrows: walk   Shift: run   Space: hop   Q / E: orbit");}
}

