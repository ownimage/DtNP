using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public sealed class ElfBuilder : MonoBehaviour
{
    public GameObject hammer;
    CharacterController controller;
    Animator animator;
    Vector3 destination, facing;
    bool hasDestination;
    float verticalVelocity;
    public bool Working { get; private set; }
    public bool Arrived => !hasDestination;
    public string Activity => Working ? "Hammering ice blocks" : hasDestination ? "Walking to construction" : "Ready for work";

    void Awake()
    {
        controller=GetComponent<CharacterController>();animator=GetComponentInChildren<Animator>();
        if(hammer!=null)hammer.SetActive(false);
    }
    public void GoTo(Vector3 point, Vector3 lookAt)
    {
        destination=point;facing=lookAt;hasDestination=true;SetWorking(false);
    }
    public void SetWorking(bool value)
    {
        Working=value;if(animator!=null)animator.SetBool("Working",value);
        if(hammer!=null)hammer.SetActive(value);
    }
    void Update()
    {
        if (NorthPoleHome.IsPaused) return;
        Vector3 delta=Vector3.ProjectOnPlane(destination-transform.position,Vector3.up);
        float speed=0;
        if(hasDestination)
        {
            if(delta.magnitude<.16f)hasDestination=false;
            else
            {
                speed=2.8f;transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(delta),450*Time.deltaTime);
                controller.Move(delta.normalized*Mathf.Min(speed*Time.deltaTime,delta.magnitude));
            }
        }
        if(!hasDestination)
        {
            Vector3 look=Vector3.ProjectOnPlane(facing-transform.position,Vector3.up);
            if(look.sqrMagnitude>.01f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(look),450*Time.deltaTime);
        }
        if(controller.isGrounded&&verticalVelocity<0)verticalVelocity=-2;
        verticalVelocity+=Physics.gravity.y*Time.deltaTime;controller.Move(Vector3.up*verticalVelocity*Time.deltaTime);
        animator.SetFloat("Speed",speed>.1f?1:0,.12f,Time.deltaTime);
    }
}
