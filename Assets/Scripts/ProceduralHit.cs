using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class ProceduralHit:MonoBehaviour{
 public Transform hips; Rigidbody[] bones; Animator anim;
 CharacterController cc; bool ragdoll; float timer; Vector3 staggerVel;
 void Awake(){
  anim=GetComponentInChildren<Animator>();cc=GetComponent<CharacterController>();
  bones=GetComponentsInChildren<Rigidbody>();
  foreach(Rigidbody b in bones){b.isKinematic=true;
   Collider c=b.GetComponent<Collider>();if(c)c.isTrigger=true;}
 }
 public void Hit(Vector3 point,Vector3 dir,float force){
  if(ragdoll)return;
  if(force<4.5f){anim.SetTrigger("Stagger");staggerVel=dir*force*0.35f;return;}
  ragdoll=true;timer=0f;anim.enabled=false;if(cc)cc.enabled=false;
  Rigidbody closest=null;float best=999f;
  foreach(Rigidbody b in bones){b.isKinematic=false;
   Collider c=b.GetComponent<Collider>();if(c)c.isTrigger=false;
   float d=Vector3.Distance(point,b.position);if(d<best){best=d;closest=b;}}
  if(closest)closest.AddForceAtPosition(dir*force*18f+Vector3.up*force*3f,point,ForceMode.Impulse);
 }
 void Update(){
  if(staggerVel.magnitude>0.05f){
   transform.position+=staggerVel*Time.deltaTime;
   staggerVel=Vector3.Lerp(staggerVel,Vector3.zero,7f*Time.deltaTime);
  }
  if(!ragdoll)return; timer+=Time.deltaTime;
  Rigidbody hipRb=hips.GetComponent<Rigidbody>();
  if(timer>2.2f&&hipRb.velocity.magnitude<0.6f)GetUp();
 }
 void GetUp(){
  RaycastHit hit;Vector3 p=hips.position;
  if(Physics.Raycast(p+Vector3.up,Vector3.down,out hit,4f))p=hit.point;
  transform.position=p;
  transform.rotation=Quaternion.Euler(0f,hips.eulerAngles.y,0f);
  foreach(Rigidbody b in bones){b.isKinematic=true;
   Collider c=b.GetComponent<Collider>();if(c)c.isTrigger=true;}
  ragdoll=false;anim.enabled=true;if(cc)cc.enabled=true;anim.SetTrigger("GetUp");
 }
}
