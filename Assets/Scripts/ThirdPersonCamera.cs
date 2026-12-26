using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class ThirdPersonCamera : MonoBehaviour {
 public Transform target; public float distance=4.2f,height=1.7f;
 float yaw,pitch=12f; Vector3 vel;
 void LateUpdate(){
  yaw+=Input.GetAxis("Mouse X")*2.2f;
  pitch=Mathf.Clamp(pitch-Input.GetAxis("Mouse Y")*1.6f,-18f,52f);
  Quaternion rot=Quaternion.Euler(pitch,yaw,0);
  Vector3 pivot=target.position+Vector3.up*height;
  Vector3 desired=pivot-rot*Vector3.forward*distance;
  RaycastHit hit;
  if(Physics.SphereCast(pivot,0.25f,(desired-pivot).normalized,out hit,distance))
   desired=pivot+(desired-pivot).normalized*Mathf.Max(0.6f,hit.distance-0.15f);
  transform.position=Vector3.SmoothDamp(transform.position,desired,ref vel,0.06f);
  transform.LookAt(pivot);
 }
}
