using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class TrainEvent:MonoBehaviour{
 public static TrainEvent I;
 public GameObject documentObject,photographerObject,larbiObject;
 public GameObject[] searchPoints,gangObjects,policeObjects;
 bool searching;int searched;
 void Awake(){
  I=this;
  if(documentObject)documentObject.SetActive(false);
  foreach(GameObject o in searchPoints)if(o)o.SetActive(false);
  foreach(GameObject o in gangObjects)if(o)o.SetActive(false);
  foreach(GameObject o in policeObjects)if(o)o.SetActive(false);
 }
 bool SecretAvailable(){
  return HassanState.I.Rel("Photographe")>=20f;
 }
 public void StartTrain(){
  if(HassanChapterManager.I.CurrentObjectiveId()!="train_choice")return;
  Chapitre2Director.I.StartDay(14,"Train w Boss Jumeaux",
   "Bla sla7. B kalimat, choix, w herba f gare.",10f);
  foreach(GameObject o in gangObjects)if(o)o.SetActive(true);
  CutscenePlayer.I.StartCutscene(new string[]{
   "Gare|Sda3, nass, ktob, w train kaydkhol bchwiya.",
   "Bennis|Protège les dictionnaires avec moi.",
   "Omar|Les Argotistes ghadi yakhdou ktobhom. Larbi ma bghach y3tihom lihom.",
   "Chef gang rival|Les livres, vite !"},
   ShowChoice);
 }
 void ShowChoice(){
  string secret=SecretAvailable()?
   "Secret: lmosawira tsawer document":
   "Secret: khassek t3awen lmosawira 9bel";
  Chapitre2ChoiceUI.I.Show("Train dyal dictionnaires",
   "Chno ghadi dir ?",
   new string[]{
    "7mi train m3a Bennis",
    "Sre9 ktob m3a Les Argotistes",
    secret},
   Choose,30f);
 }
 void Choose(int index){
  if(index==2&&!SecretAvailable()){
   CutscenePlayer.I.Say("Nta",
    "Lmosawira ma kat3refnich mzyan. Ma ghadi t3awenni daba.");
   ShowChoice();return;
  }
  if(index<0)index=0;
  if(index==0)StartCoroutine(Protect());
  else if(index==1)Steal();
  else SecretPhoto();
 }
 IEnumerator Protect(){
  HassanState.I.trainChoice="protect";
  Chapitre2State.I.AddHonor("poli",18);
  Chapitre2State.I.larbiSuspicion=true;
  HassanState.I.AddRel("Bennis",16f);
  HassanState.I.AddRel("Omar",-4f);
  HassanState.I.AddCourage(12f);
  foreach(GameObject o in policeObjects)if(o)o.SetActive(true);
  if(larbiObject)larbiObject.SetActive(true);
  HassanChapterManager.I.Notify("train_choice");
  CutscenePlayer.I.Say("Larbi","Toi... tu protèges le centre maintenant ?");
  for(int i=0;i<3;i++){
   bool done=false;
   QuizManager.I.ShowQuiz(FrenchDB.RandomWord("A2"),ok=>{done=true;});
   yield return new WaitUntil(()=>done);
  }
  foreach(GameObject o in gangObjects)if(o)o.SetActive(false);
  BeginSearch();
 }
 void Steal(){
  HassanState.I.trainChoice="steal";
  Chapitre2State.I.AddHonor("rebelle",18);
  HassanState.I.AddRel("Omar",16f);
  HassanState.I.AddRel("Argotistes",18f);
  HassanState.I.AddRel("Bennis",-10f);
  HassanState.I.AddFear(8f);
  WorldState.I.money+=80;
  WorldState.I.wanted=Mathf.Max(WorldState.I.wanted,1);
  LegacyManager.I.CollectDictionaryPage("train_page_1","Rue");
  LegacyManager.I.CollectDictionaryPage("train_page_2","Culture");
  HassanChapterManager.I.Notify("train_choice");
  CutscenePlayer.I.Say("Bennis","Qu'est-ce que tu fais ? J'ai peur pour toi.");
  BeginSearch();
 }
 void SecretPhoto(){
  HassanState.I.trainChoice="secret";
  Chapitre2State.I.trainSecretPhoto=true;
  Chapitre2State.I.AddHonor("poli",8);
  Chapitre2State.I.AddHonor("rebelle",8);
  HassanState.I.AddRel("Photographe",14f);
  HassanState.I.AddCourage(10f);
  if(photographerObject)photographerObject.SetActive(true);
  HassanChapterManager.I.Notify("train_choice");
  CutscenePlayer.I.StartCutscene(new string[]{
   "Lmosawira|Ma tser9ch w ma t7arebch. Ana nsawer document.",
   "Lmosawira|Tsouira t9der tkon dalil, ila 3refti kifach tsta3melha."},
   CollectDocument);
 }
 void BeginSearch(){
  searching=true;searched=0;
  foreach(GameObject o in searchPoints)if(o)o.SetActive(true);
  CutscenePlayer.I.Say("Nta","9elleb bin ktob. Kayn document 9dim hna.");
 }
 public void SearchPoint(GameObject point){
  if(!searching)return;
  point.SetActive(false);searched++;
  if(searched>=2&&documentObject)documentObject.SetActive(true);
 }
 public void CollectDocument(){
  searching=false;
  if(documentObject)documentObject.SetActive(false);
  HassanState.I.SetFlag("document_incomplete");
  HassanChapterManager.I.Notify("document_incomplete");
  CutscenePlayer.I.StartCutscene(new string[]{
   "Document|Le centre appartient aux enfants du quartier...",
   "Document|Bina dyal centre machi dyal Larbi.",
   "Document|Walakin signature w phrase na9sin.",
   "Nta|Khassni n7ki l Bennis chno w9e3, b passé composé w imparfait."},
   ()=>BossJumeauxRecit.I.StartRecit());
 }
}
