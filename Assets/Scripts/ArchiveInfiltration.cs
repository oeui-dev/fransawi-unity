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
   CutscenePlayer.I.Say("Archive",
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
     Vector3.Distance(player.position,checkpoint.position)<3f)
   OpenCheckpoint();
  if(documentObject&&documentObject.gameObject.activeSelf&&
     Vector3.Distance(player.position,documentObject.position)<1.7f)
   CollectDocument();
 }
 void PatrolGuards(){
  foreach(Guard guard in guards){
   if(!guard.body||guard.waypoints.Length==0)continue;
   Transform target=guard.waypoints[guard.index];
   guard.body.position=Vector3.MoveTowards(
    guard.body.position,target.position,guard.speed*Time.deltaTime);
   Vector3 dir=target.position-guard.body.position;dir.y=0f;
   if(dir.magnitude>0.1f)
    guard.body.rotation=Quaternion.Slerp(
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
   bool blocked=Physics.Linecast(
    guard.body.position+Vector3.up*1.6f,
    player.position+Vector3.up*1.3f,out hit)&&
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
   detectionText.text=seen?"Kaychoufouk: "+Mathf.RoundToInt(detection)+"%":
    "Del: "+Mathf.RoundToInt(detection)+"%";
  if(detection>=100f)Caught();
 }
 void Caught(){
  detection=0f;HassanState.I.AddFear(8f);
  CharacterController cc=player.GetComponent<CharacterController>();
  if(cc)cc.enabled=false;
  player.position=checkpoint.position-checkpoint.forward*4f;
  if(cc)cc.enabled=true;
  CutscenePlayer.I.Say("Garde",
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
    "Employé: Bonsoir. Que cherchez-vous ?",
    "Je cherche un document concernant le centre du quartier.",
    "Donne-moi le document vite.",
    "Je veux entrer, c'est tout."},
   new string[]{
    "Employé: Avez-vous une autorisation ?",
    "Je vous présente la lettre de Hassan, fondateur du centre.",
    "J'ai pas besoin d'autorisation.",
    "Larbi m'a dit d'entrer."},
   new string[]{
    "Employé: Pourquoi ce document est-il important ?",
    "Parce qu'il prouve que le centre appartient aux enfants du quartier.",
    "Parce que je veux le vendre.",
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
   checkpointButtons[i].onClick.AddListener(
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
  CutscenePlayer.I.Say("Omar",
   "Monsieur, quelqu'un a perdu un dictionnaire dehors !");
  PassCheckpoint();
 }
 void PassCheckpoint(){
  checkpointOpen=false;checkpointPanel.SetActive(false);
  if(archiveDoor)archiveDoor.SetActive(false);
  Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
  CutscenePlayer.I.Say("Employé",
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
   "Document|Moi, Hassan, je laisse le centre aux enfants du quartier.",
   "Document|Il ne pourra jamais être vendu par un directeur.",
   "Document|Signature: Une langue ne vit pas dans les livres, elle vit dans la bouche des gens qui osent la parler.",
   "Nta|Phrase kamla. Hiya signature, w hiya miftah."},
   ()=>{
    LegacyManager.I.CollectPhraseFragment(4);
    LegacyManager.I.CollectPhraseFragment(5);
    LearningProfile.I.AddXP("Lecture",250);
    HassanState.I.AddCourage(15f);
   });
 }
}
