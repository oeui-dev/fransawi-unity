using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class PlayerController : MonoBehaviour {
 public float walkSpeed=1.6f, runSpeed=5.2f;
 public bool inputLocked;
 CharacterController cc; Animator anim; Transform cam;
 float speed, velY, speedVel;
 void Awake(){cc=GetComponent<CharacterController>();anim=GetComponentInChildren<Animator>();cam=Camera.main.transform;}
 void Update(){
  float h=inputLocked?0:Input.GetAxisRaw("Horizontal");
  float v=inputLocked?0:Input.GetAxisRaw("Vertical");
  Vector3 input=new Vector3(h,0,v); if(input.magnitude>1)input.Normalize();
  Vector3 f=cam.forward; f.y=0; f.Normalize();
  Vector3 r=cam.right; r.y=0; r.Normalize();
  Vector3 dir=(f*input.z+r*input.x);
  bool run=Input.GetKey(KeyCode.LeftShift)&&input.magnitude>0.1f;
  float target=input.magnitude<0.1f?0:(run?runSpeed:walkSpeed);
  float angle=dir.magnitude>0.1f?Vector3.Angle(transform.forward,dir):0;
  if(angle>100f)target*=0.3f; else if(angle>50f)target*=0.65f;
  speed=Mathf.SmoothDamp(speed,target,ref speedVel,run?0.35f:0.22f);
  if(dir.magnitude>0.1f){
   Quaternion rot=Quaternion.LookRotation(dir);
   float turn=run?4.5f:7f;
   transform.rotation=Quaternion.Slerp(transform.rotation,rot,turn*Time.deltaTime);
  }
  velY=cc.isGrounded?-2f:velY-18f*Time.deltaTime;
  cc.Move((transform.forward*speed+Vector3.up*velY)*Time.deltaTime);
  anim.SetFloat("Speed",speed,0.12f,Time.deltaTime);
  anim.SetBool("Running",run&&speed>2.5f);
 }
}
