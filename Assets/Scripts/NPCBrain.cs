using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.AI;

public class NPCBrain:MonoBehaviour{
 public enum State{Schedule,Talk,Flee,Fight,CallPolice}
 [System.Serializable] public class Memory{public string type;public float time,intensity;}
 public string npcName="Mohssine",job="Buyer";
 public float bravery=0.5f,friendliness=0.6f,aggression=0.3f,mood=0f;
 public Transform home,work,cafe,shelter;
 public List<Memory> memories=new List<Memory>();
 State state=State.Schedule; NavMeshAgent agent; Animator anim;
 Transform player; TextMeshProUGUI subtitle;
 float stateTimer,talkCooldown,punchCooldown; int pendingStars;
 string[] nice={"Salam khoya, labas?","Allah ykhalik a sahbi","Marhba bik f lhouma","Nta weld nass"};
 string[] angry={"Malek m3aya?","Sir b3ad meni","Ghadi n3ayet l police","Ma t9issnich"};
 void Awake(){
  agent=GetComponent<NavMeshAgent>();anim=GetComponentInChildren<Animator>();
  player=GameObject.FindGameObjectWithTag("Player").transform;
  GameObject s=GameObject.Find("Subtitle");
  if(s)subtitle=s.GetComponent<TextMeshProUGUI>();
 }
 void Update(){
  talkCooldown-=Time.deltaTime;punchCooldown-=Time.deltaTime;
  float dist=Vector3.Distance(transform.position,player.position);
  if(state==State.Talk){Face(player.position);stateTimer-=Time.deltaTime;
   if(stateTimer<=0)state=State.Schedule;}
  else if(state==State.Flee){stateTimer-=Time.deltaTime;
   if(stateTimer<=0)state=State.Schedule;}
  else if(state==State.CallPolice){Face(player.position);stateTimer-=Time.deltaTime;
   if(stateTimer<=0){WorldState.I.ReportCrime(player.position,pendingStars);
    Say("Allo, kayn mouchkil hna f "+WorldState.I.Zone(transform.position));
    state=State.Flee;FleeFrom(player.position);}}
  else if(state==State.Fight){
   agent.speed=3.6f;agent.SetDestination(player.position);
   if(dist<1.55f&&punchCooldown<=0){punchCooldown=1.1f;anim.SetTrigger("Punch");
    ProceduralHit ph=player.GetComponent<ProceduralHit>();
    if(ph)ph.Hit(player.position+Vector3.up*1.3f,transform.forward,Random.Range(2f,6f));}
   if(dist>22f)state=State.Schedule;
  }else Schedule();
  anim.SetFloat("Speed",agent.velocity.magnitude,0.15f,Time.deltaTime);
 }
 void Schedule(){
  float h=WorldState.I.hour; Transform dest=cafe; string act="Idle";
  if(WorldState.I.weather==Weather.Rain&&shelter){dest=shelter;act="Idle";}
  else if(h>=7f&&h<18f){dest=work;act="Work";}
  else if(h>=18f&&h<23f){dest=cafe;act="Idle";}
  else{dest=home;act="Sleep";}
  if(!dest)return; agent.speed=WorldState.I.weather==Weather.Rain?2.6f:1.45f;
  if(Vector3.Distance(transform.position,dest.position)>1.4f){
   agent.SetDestination(dest.position);anim.SetBool("Work",false);anim.SetBool("Sleep",false);
  }else{agent.ResetPath();anim.SetBool("Work",act=="Work");anim.SetBool("Sleep",act=="Sleep");}
 }
 void Face(Vector3 p){Vector3 d=p-transform.position;d.y=0;
  if(d.magnitude>0.1f)transform.rotation=Quaternion.Slerp(transform.rotation,
   Quaternion.LookRotation(d),5f*Time.deltaTime);}
 public void Greet(){
  if(talkCooldown>0)return;talkCooldown=4f;state=State.Talk;stateTimer=3f;
  float reaction=friendliness+mood+WorldState.I.honor/120f;
  mood=Mathf.Clamp(mood+0.12f,-1f,1f);AddMemory("Greeted",0.4f);
  Say(reaction>0.25f?nice[Random.Range(0,nice.Length)]:angry[Random.Range(0,angry.Length)]);
  if(reaction>0.8f)WorldState.I.AddRep(WorldState.I.Zone(transform.position),1f);
 }
 public void Antagonize(){
  if(talkCooldown>0)return;talkCooldown=3f;
  mood=Mathf.Clamp(mood-0.35f,-1f,1f);AddMemory("Insulted",0.8f);
  Say(angry[Random.Range(0,angry.Length)]);WorldState.I.AddHonor(-1f);
  if(aggression>0.65f&&bravery>0.5f)state=State.Fight;
  else if(bravery<0.35f){state=State.Flee;FleeFrom(player.position);}
  else WitnessCrime("Insult",1);
 }
 public void WitnessCrime(string type,int stars){
  AddMemory(type,1f);
  if(WorldState.I.honor>60f&&stars<=1&&friendliness>0.7f){Say("Safi, ghadi nsmeh lik had lmera");return;}
  if(bravery<0.35f){state=State.Flee;FleeFrom(player.position);Say("Ya latif");}
  else{state=State.CallPolice;stateTimer=3f;pendingStars=stars;Say("Ghadi n3ayet l police");}
 }
 void FleeFrom(Vector3 from){
  stateTimer=7f;agent.speed=4.2f;
  Vector3 dir=(transform.position-from).normalized;
  Vector3 target=transform.position+dir*28f+Random.insideUnitSphere*6f;
  NavMeshHit hit;
  if(NavMesh.SamplePosition(target,out hit,18f,NavMesh.AllAreas))agent.SetDestination(hit.position);
 }
 public void ReactToHorn(){
  if(Vector3.Distance(transform.position,player.position)<9f){
   mood-=0.08f;Say("Wach ma katshoufch a sahbi?");}
 }
 public void AddMemory(string type,float intensity){
  memories.Add(new Memory{type=type,time=Time.time,intensity=intensity});
  foreach(Collider c in Physics.OverlapSphere(transform.position,6f)){
   NPCBrain other=c.GetComponentInParent<NPCBrain>();
   if(other&&other!=this)other.ReceiveGossip(type,intensity*0.5f);
  }
 }
 public void ReceiveGossip(string type,float intensity){
  foreach(Memory m in memories)if(m.type==type)return;
  memories.Add(new Memory{type=type,time=Time.time,intensity=intensity});
  if(type=="Insulted"||type=="Stole")mood-=0.1f;
 }
 public bool Remembers(string type){
  foreach(Memory m in memories)if(m.type==type)return true;return false;
 }
 public void Say(string line){
  if(subtitle){subtitle.text=npcName+": "+line;
   CancelInvoke(nameof(ClearSubtitle));Invoke(nameof(ClearSubtitle),3.2f);}
 }
 void ClearSubtitle(){if(subtitle)subtitle.text="";}
}
