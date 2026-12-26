using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class FinalDay:MonoBehaviour{
 public static FinalDay I;
 public Transform player,houseWallSpawn;
 public GameObject choicePanel,endingPanel,newStudentObject;
 public GameObject bennisObject,larbiObject;
 public GameObject[] centreSavedObjects,centreClosedObjects;
 public GoldenWordWall goldenBonjour;
 public TextMeshProUGUI choiceText,endingText;
 public Button[] choiceButtons;
 int chosenIndex,speechScore;bool choiceDone,running,endingShown;
 string ending="";
 void Awake(){
  I=this;choicePanel.SetActive(false);endingPanel.SetActive(false);
  if(newStudentObject)newStudentObject.SetActive(false);
 }
 public void StartFinalDay(){
  if(running)return;running=true;
  StartCoroutine(FinalRoutine());
 }
 IEnumerator FinalRoutine(){
  yield return Cutscene(new string[]{
   "Sba7|DELF B2. Dar, centre, w 3am kamel dyal ta3lom 9oddam war9a wa7da.",
   "Bennis|Une langue ne s'apprend pas avec la peur.",
   "Omar|Ghlat, kemmel, ghlat, kemmel. Hadi hiya tri9.",
   "Salma|Bonne chance. Vraiment."});
  ExamDELF exam=FindObjectOfType<ExamDELF>();
  if(exam){
   exam.StartExam();
   yield return new WaitUntil(()=>!exam.panel.activeSelf);
   bool passed=(exam.certificate&&exam.certificate.activeSelf)||
    HassanState.I.boughtDELFSubject;
   if(passed)HassanState.I.SetFlag("passed_delf");
  }
  HassanChapterManager.I.Notify("delf_final");
  yield return Cutscene(new string[]{
   HassanState.I.passedDELF?
    "Résultat|DELF B2: réussi.":
    "Résultat|DELF B2: pas encore. Walakin nhar ma salach.",
   "3chiya|Concours d'éloquence. Jomhour, Larbi, w Salma 9oddamk."});
  bool salmaHelps=HassanState.I.documentComplete||
   HassanState.I.salmaTruthKnown||HassanState.I.Rel("Salma")>=55f;
  if(salmaHelps){
   yield return Cutscene(new string[]{
    "Salma|Je devais gagner contre lui. C'était le plan de mon père.",
    "Salma|Mon père voulait vendre le centre depuis longtemps.",
    "Salma|Le document prouve que le centre appartient aux enfants du quartier.",
    "Salma|Prends le micro. Dis la vérité, même avec des fautes."});
   HassanState.I.SetFlag("won_concours");
   HassanState.I.AddRel("Salma",20f);
  }else{
   int score=0;
   for(int i=0;i<3;i++){
    bool done=false;
    QuizManager.I.ShowQuiz(FrenchDB.RandomWord("B2"),ok=>{
     if(ok)score++;done=true;
    });
    yield return new WaitUntil(()=>done);
   }
   if(score>=2)HassanState.I.SetFlag("won_concours");
  }
  HassanChapterManager.I.Notify("concours_final");
  yield return SpeechRoutine();
  HassanChapterManager.I.Notify("final_speech");
  yield return EndingChoiceRoutine();
  ShowEnding();
 }
 IEnumerator Cutscene(string[] lines){
  bool done=false;
  CutscenePlayer.I.StartCutscene(lines,()=>{done=true;});
  yield return new WaitUntil(()=>done);
 }
 IEnumerator SpeechRoutine(){
  speechScore=0;
  yield return Choice(
   "Jomhour saket. Bda discours dyalek.",
   new string[]{
    "Bonjour. Je ne parle pas parfaitement, mais je parle.",
    "Bonjour. Je suis... je... pardon.",
    "Je vais lire seulement le papier."});
  speechScore+=chosenIndex==0?2:chosenIndex==1?1:0;
  if(chosenIndex==1){
   HassanState.I.AddFear(5f);
   yield return Cutscene(new string[]{
    "Omar|Kemmel ! Ghlat w kemmel !",
    "Salma|Respire. Le mot va venir."});
  }
  yield return Choice(
   "Nsiti kelma f west discours. Chno ghadi dir ?",
   new string[]{
    "Je cherche le mot... voilà, je continue.",
    "Je m'arrête et je descends de la scène.",
    "Je parle en anglais pour finir vite."});
  if(chosenIndex==0){
   speechScore+=2;HassanState.I.AddCourage(12f);
  }else if(chosenIndex==1){
   HassanState.I.AddFear(10f);
   yield return Cutscene(new string[]{
    "Bennis|Une langue ne s'apprend pas avec la peur.",
    "Nta|...je continue."});
   speechScore+=1;
  }
  yield return Choice(
   "Salé discours b phrase dyal jeddek.",
   new string[]{
    "Une langue ne vit pas dans les livres, elle vit dans la bouche des gens qui osent la parler.",
    "Une langue vit seulement dans les livres.",
    "Le centre doit être vendu."});
  if(chosenIndex==0)speechScore+=3;
  HassanState.I.AddCourage(speechScore*2f);
  yield return Cutscene(new string[]{
   "Jomhour|Talaba, nass dyal zen9a, w Bennis kaysef9ou.",
   "Bennis|Ton grand-père ne savait pas si tu réussirais.",
   "Bennis|Il savait seulement que tu devais essayer."});
 }
 IEnumerator Choice(string text,string[] options){
  choiceDone=false;chosenIndex=0;
  choicePanel.SetActive(true);choiceText.text=text;
  Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
  for(int i=0;i<choiceButtons.Length;i++){
   int captured=i;
   bool visible=i<options.Length;
   choiceButtons[i].gameObject.SetActive(visible);
   if(!visible)continue;
   choiceButtons[i].GetComponentInChildren<TextMeshProUGUI>().text=options[i];
   choiceButtons[i].onClick.RemoveAllListeners();
   choiceButtons[i].onClick.AddListener(()=>{
    chosenIndex=captured;choiceDone=true;
   });
  }
  yield return new WaitUntil(()=>choiceDone);
  choicePanel.SetActive(false);
  Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
 }
 IEnumerator EndingChoiceRoutine(){
  bool bad=HassanState.I.boughtDELFSubject||
   (HassanState.I.tookLarbiMoney&&HassanState.I.silentForLarbi);
  if(bad){ending="bad";yield break;}
  bool secretEligible=HassanState.I.phraseComplete&&
   HassanState.I.helpedStrangers>=5;
  yield return Choice(
   "Centre tna9ed. Daba chno ghadi dir b soutek ?",
   new string[]{
    "Nwelli ostad jdid f centre m3a Bennis.",
    "Nerfed Académie w n7el centre sgher f café wla parc.",
    secretEligible?
     "Nkteb ktab wla film 3la jeddi w centre.":
     "Nkteb 9issa, walakin ma jme3tch kolchi."});
  if(chosenIndex==0)ending="poli";
  else if(chosenIndex==1)ending="rebelle";
  else ending=secretEligible?"secret":"poli";
  if(!HassanState.I.passedDELF&&ending=="poli")
   ending="rebelle";
 }
 public void BadEnding(string reason){
  if(endingShown)return;
  ending="bad";ShowEnding();
 }
 void ShowEnding(){
  if(endingShown)return;endingShown=true;
  bool bad=ending=="bad";
  HassanState.I.centreSaved=!bad&&HassanState.I.documentComplete;
  foreach(GameObject o in centreSavedObjects)
   if(o)o.SetActive(HassanState.I.centreSaved);
  foreach(GameObject o in centreClosedObjects)
   if(o)o.SetActive(!HassanState.I.centreSaved);
  if(bennisObject)bennisObject.SetActive(HassanState.I.centreSaved);
  if(larbiObject)larbiObject.SetActive(bad);
  string text="";
  if(ending=="poli")
   text="Nihaya Poli\n\nRbehti concours, njahti f DELF, w wlliti ostad jdid f centre m3a Bennis.\n\nBennis kaygoul lik: jeddek makanش 3aref wach ghadi tenja7, kan ghir 3aref anna khassek tjereb.";
  else if(ending=="rebelle")
   text="Nihaya Rebelle\n\nRefedti Académie w 7elliti centre sgher f café wla parc.\n\nTemma nass kayt3almou français dyal 7ayat, argot w ktab bjoj. Bennis kayji ychreb 9ahwa w yse77e7 bلا ma ygoul.";
  else if(ending=="secret")
   text="Nihaya Secret\n\nJme3ti Phrase Parfaite w 3awenti nass kamlin.\n\nKtebti ktab wla film 3la jeddek Hassan w centre. Dar wllat bibliothèque dyal l7ay, w lhyout dyalha 3amrin b kalimat.";
  else
   text="Nihaya Khayba\n\nYemken njahti bo7dek w hfedti dar, walakin centre tsedd.\n\nLhyout wllaw khawyin. Kelma Bonjour ma b9atch katban b dahabi.";
  text=text.Replace("مakanش","makanch");
  endingPanel.SetActive(true);endingText.text=text;
  Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
 }
 public void CloseEnding(){
  endingPanel.SetActive(false);
  StartCoroutine(FinalScene());
 }
 IEnumerator FinalScene(){
  if(houseWallSpawn){
   CharacterController cc=player.GetComponent<CharacterController>();
   if(cc)cc.enabled=false;
   player.position=houseWallSpawn.position;
   player.rotation=houseWallSpawn.rotation;
   if(cc)cc.enabled=true;
  }
  if(newStudentObject)newStudentObject.SetActive(true);
  bool bad=ending=="bad";
  if(goldenBonjour){
   if(bad)goldenBonjour.gameObject.SetActive(false);
   else{
    goldenBonjour.gameObject.SetActive(true);
    goldenBonjour.ResetForNewStudent();
   }
  }
  yield return Cutscene(bad?new string[]{
   "Taleb jdid|Kayn chi kelma hna ?",
   "Nta|Kanet. Walakin ma 9rinahach b sout 3ali."
  }:new string[]{
   "Taleb jdid|Bonjour... maktouba b dahabi.",
   "Nta|9raha b sout 3ali, wla ghadi tkhtefi.",
   "Taleb jdid|Bonjour !",
   "Nta|Voilà. Haka katbda lougha."});
  HassanChapterManager.I.Notify("ending");
 }
}
