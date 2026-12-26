using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class WorldState:MonoBehaviour{
 public static WorldState I;
 public float hour=12.5f,honor=0f,lastCrimeTime;
 public int money=20,bank=0,wanted=0;
 public Weather weather=Weather.Sunny;
 public Vector3 lastCrimePos;
 public Dictionary<string,float> reputation=new Dictionary<string,float>();
 void Awake(){I=this;}
 void Update(){hour=(hour+Time.deltaTime/60f)%24f;}
 public void AddHonor(float v){honor=Mathf.Clamp(honor+v,-100f,100f);}
 public void ReportCrime(Vector3 pos,int stars){
  lastCrimePos=pos;lastCrimeTime=Time.time;
  wanted=Mathf.Clamp(Mathf.Max(wanted,stars),0,5);
 }
 public string Zone(Vector3 p){
  if(p.x<0)return "Derb Sultan";
  if(p.z>0)return "Hay Mohammadi";
  return "Centre Ville";
 }
 public float Rep(string z){return reputation.ContainsKey(z)?reputation[z]:0f;}
 public void AddRep(string z,float v){reputation[z]=Mathf.Clamp(Rep(z)+v,-100f,100f);}
}
