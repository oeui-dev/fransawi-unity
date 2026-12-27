using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class GoldenWordWall:MonoBehaviour,IInteractable{
 public string objectiveId;
 public string wordFr="bonjour";public bool isTutorial;
 public TextMeshPro text3D;public Renderer wallRenderer;
 public ParticleSystem voiceParticles;
 public static Dictionary<string,GoldenWordWall> Registry=
  new Dictionary<string,GoldenWordWall>();
 Transform player;bool entered,permanent,disappeared;
 float timer;int disappearedDay,useCount;
 public string Prompt{get{return "9ra b sout 3ali: "+wordFr;}}
 void Awake(){
  player=GameObject.FindGameObjectWithTag("Player").transform;
  Registry[wordFr.ToLower()]=this;
  if(text3D)text3D.text=wordFr;
 }
 void Update(){
  float dist=Vector3.Distance(transform.position,player.position);
  if(disappeared){
   if(LearningProfile.I.currentDay>disappearedDay)Respawn();
   return;
  }
  if(wallRenderer&&!permanent){
   float glow=0.65f+Mathf.Sin(Time.time*3f)*0.3f;
   wallRenderer.material.SetColor("_EmissionColor",
    new Color(glow,glow*0.75f,0.08f));
  }
  if(dist<5f&&!entered){entered=true;timer=14f;
   CutscenePlayer.I.Say("Kelma dahabiya",
    wordFr+" ... 9raha b sout 3ali, wla ghadi tkhtefi.");}
  if(entered&&!permanent){
   timer-=Time.deltaTime;
   if(Input.GetKeyDown(KeyCode.V)&&dist<5f)ReadAloud();
   if(dist>8.5f||timer<=0f)Disappear();
  }
 }
 public void Interact(){ReadAloud();}
 public void ReadAloud(){
  if(permanent||disappeared)return;
  permanent=true;useCount++;Grow();
  if(voiceParticles)voiceParticles.Play();
  LearningProfile.I.AddCollected(wordFr);
  LearningProfile.I.AddXP("Oral",isTutorial?40:20);
  HassanState.I.AddCourage(isTutorial?12f:4f);
  CutscenePlayer.I.Say("Nta",wordFr+" !");
  if(isTutorial){
   HassanState.I.readBonjour=true;
   HassanChapterManager.I.Notify("bonjour");
  }
  HassanChapterManager.I.Notify("Collect",1);
 }
 void Disappear(){
  disappeared=true;disappearedDay=LearningProfile.I.currentDay;
  if(text3D)text3D.gameObject.SetActive(false);
  if(wallRenderer)wallRenderer.enabled=false;
  HassanState.I.AddFear(6f);
  CutscenePlayer.I.Say("Nta","Khtafat... hit ma 9ritihach.");
 }
 void Respawn(){
  disappeared=false;entered=false;
  if(text3D)text3D.gameObject.SetActive(true);
  if(wallRenderer)wallRenderer.enabled=true;
 }
 void Grow(){
  float scale=1f+useCount*0.16f;
  transform.localScale=Vector3.one*scale;
  if(wallRenderer)
   wallRenderer.material.SetColor("_EmissionColor",new Color(1f,0.78f,0.1f));
 }
 public static void NotifyWordUsed(string word){
  GoldenWordWall wall;
  if(Registry.TryGetValue(word.ToLower(),out wall)&&wall.permanent){
   wall.useCount++;wall.Grow();
  }
 }
 public void ResetForNewStudent(){
  permanent=false;disappeared=false;entered=false;useCount=0;
  transform.localScale=Vector3.one;
  if(text3D)text3D.gameObject.SetActive(true);
  if(wallRenderer)wallRenderer.enabled=true;
 }
}
