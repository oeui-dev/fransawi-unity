using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ArchiveInfiltration:MonoBehaviour{
 [System.Serializable] public class Ally{
  public string id,line;public GameObject allyObject,obstacleObject;
 }
 [System.Serializable] public class Guard{
  public Transform body;public Transform[] waypoints;
  public float speed=2f;public int index;
 }
 public static ArchiveInfiltration I;
 public Transform player,checkpoint,documentObject;
 public Ally[] allies;public Guard[] guards;
 public GameObject checkpointPanel,archiveDoor;
 public TextMeshProUGUI detectionText,checkpointText;
 public Button[] checkpointButtons;
 bool active,checkpointOpen,bluffUsed;
 float detection;int checkpointStep;
 void Awake(){I=this;checkpointPanel.SetActive(false);}
 public void StartInfiltration(){
  active=true;detection=0f;WorldState.I.hour=23.2f;
  CutscenePlayer.I.Say("Nta",
   "Bibliothèque Nationale. Document dyal jeddi ldakhel, w gheda ghadi ydi3.");
  foreach(Ally ally in allies){
   bool helps=AllyHelps(ally.id);
   if(ally.allyObject)ally.allyObject.SetActive(helps);
   if(helps&&ally.obstacleObject)ally.obstacleObject.SetActive(false);
   if(helps)CutscenePlayer.I.Say(ally.id,ally.line);
  }
  if(LegacyManager.I.PhraseCount()<5)
   CutscenePlayer.I.Say("Nta",
    "Phrase na9sa bzaf. Signature ma ghadi ttfhemch.");
 }
 bool AllyHelps(string id){
  if(id=="Ecrivain")return HassanState.I.helpedStrangers>=3||HassanState.I.Rel(id)>=20f;
  if(id=="Photographe")return HassanState.I.Rel(id)>=20f;
  if(id=="Fleuriste")return HassanState.I.Rel(id)>=20f;
  if(id=="Musicien")return HassanState.I.Rel(id)>=20f;
  if(id=="Omar")return HassanState.I.Rel("Omar")>=45f;
  if(id=="Argotistes")
   return HassanState.I.omarSecretKnown&&
    (HassanState.I.Rel("Argotistes")>=25f||HassanState.I.trainChoice=="steal");
  if(id=="Salma")return HassanState.I.Rel("Salma")>=40f;
  return false;
 }

 void Update(){
  if(!active)return;
  PatrolGuards();
  UpdateDetection();
  if(checkpoint&&!checkpointOpen&&archiveDoor&&archiveDoor.activeSelf&&
   OpenCheckpoint();
  if(documentObject&&documentObject.gameObject.activeSelf&&
   CollectDocument();
 }
 void PatrolGuards(){
  foreach(Guard guard in guards){
   if(!guard.body||guard.waypoints.Length==0)continue;
   Transform target=guard.waypoints[guard.index];
    guard.body.position,target.position,guard.speed*Time.deltaTime);
   Vector3 dir=target.position-guard.body.position;dir.y=0f;
   if(dir.magnitude>0.1f)
     guard.body.rotation,Quaternion.LookRotation(dir),4f*Time.deltaTime);
   if(Vector3.Distance(guard.body.position,target.position)<0.6f)
    guard.index=(guard.index+1)%guard.waypoints.Length;
  }
 }
 void UpdateDetection(){
  bool seen=false;
  foreach(Guard guard in guards){
   if(!guard.body)continue;
   Vector3 toPlayer=player.position-guard.body.position;
   float dist=toPlayer.magnitude;
   if(dist>10f)continue;
   if(Vector3.Angle(guard.body.forward,toPlayer)>65f)continue;
   RaycastHit hit;
    !hit.transform.CompareTag("Player");
   if(!blocked)seen=true;
  }
  float distraction=1f;
  if(AllyHelps("Musicien"))distraction-=0.35f;
  if(AllyHelps("Argotistes"))distraction-=0.35f;
  if(AllyHelps("Photographe"))distraction-=0.2f;
  distraction=Mathf.Max(0.25f,distraction);
  detection+=seen?Time.deltaTime*34f*distraction:-Time.deltaTime*16f;
  detection=Mathf.Clamp(detection,0f,100f);
  if(detectionText)
    "Del: "+Mathf.RoundToInt(detection)+"%";
  if(detection>=100f)Caught();
 }
 void Caught(){
  detection=0f;HassanState.I.AddFear(8f);
  CharacterController cc=player.GetComponent<CharacterController>();
  if(cc)cc.enabled=false;
  player.position=checkpoint.position-checkpoint.forward*4f;
  if(cc)cc.enabled=true;
   CutscenePlayer.I.Say("Nta",
   "Halte. Cette archive est fermée. Sortez, s'il vous plaît.");
 }
 void OpenCheckpoint(){
  checkpointOpen=true;checkpointStep=0;
  checkpointPanel.SetActive(true);
  Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
  ShowCheckpoint();
 }
 void ShowCheckpoint(){
  string[][] data={
   new string[]{
    "Je veux entrer, c'est tout."},
   new string[]{
    "Larbi m'a dit d'entrer."},
   new string[]{
    "Je ne sais pas, ouvre seulement."}
  };
  if(checkpointStep>=data.Length){PassCheckpoint();return;}
  string[] d=data[checkpointStep];
  checkpointText.text=d[0];
  string[] answers={d[1],d[2],d[3]};
  System.Array.Sort(answers);
  for(int i=0;i<checkpointButtons.Length;i++){
   int captured=i;
   checkpointButtons[i].GetComponentInChildren<TextMeshProUGUI>().text=answers[i];
   checkpointButtons[i].onClick.RemoveAllListeners();
    ()=>AnswerCheckpoint(answers[captured],d[1]));
  }
 }
 void AnswerCheckpoint(string answer,string correct){
  if(answer==correct){
   checkpointStep++;
   HassanState.I.AddRegister(true,5f);
   LearningProfile.I.AddXP("Oral",35);
   ShowCheckpoint();
  }else{
   detection=Mathf.Min(100f,detection+35f);
   HassanState.I.AddFear(4f);
   checkpointText.text="Employé: Pardon ? Reformulez, s'il vous plaît.";
   Invoke(nameof(ShowCheckpoint),1.1f);
  }
 }
 public void UseBluff(){
  if(bluffUsed||(!AllyHelps("Omar")&&!AllyHelps("Argotistes"))){
   CutscenePlayer.I.Say("Nta","Ma 3ndi hta wahed ydir diversion daba.");
   return;
  }
  bluffUsed=true;detection=0f;
   CutscenePlayer.I.Say("Nta",
   "Monsieur, quelqu'un a perdu un dictionnaire dehors !");
  PassCheckpoint();
 }
 void PassCheckpoint(){
  checkpointOpen=false;checkpointPanel.SetActive(false);
  if(archiveDoor)archiveDoor.SetActive(false);
  Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
   CutscenePlayer.I.Say("Nta",
   "Très bien. Archive du centre Hassan, au fond à gauche.");
 }
 public void CollectDocument(){
  if(!active)return;
  if(archiveDoor&&archiveDoor.activeSelf){
   CutscenePlayer.I.Say("Nta","Archive msdouda. Khassni ndouz checkpoint.");
   return;
  }
  active=false;
  if(documentObject)documentObject.gameObject.SetActive(false);
  HassanState.I.SetFlag("document_complete");
  HassanState.I.SetFlag("salma_truth");
  HassanChapterManager.I.Notify("archive_document");
  CutscenePlayer.I.StartCutscene(new string[]{
   "Nta|Phrase kamla. Hiya signature, w hiya miftah."},
   ()=>{
    LegacyManager.I.CollectPhraseFragment(4);
    LegacyManager.I.CollectPhraseFragment(5);
    LearningProfile.I.AddXP("Lecture",250);
    HassanState.I.AddCourage(15f);
   });
 }
     }
