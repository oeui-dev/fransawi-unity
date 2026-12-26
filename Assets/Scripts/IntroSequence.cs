using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class IntroSequence:MonoBehaviour{
 public Image fade;public GameObject letterPanel,keyObject,dictionaryObject;
 public GameObject goldenBonjour;public Animator deskAnimator;
 public TextMeshProUGUI letterText,tableauText;
 PlayerController player;bool deskOpen;
 void Awake(){
  player=GameObject.FindGameObjectWithTag("Player").GetComponent<PlayerController>();
   "Commence par le bureau. Et surtout, n'aie pas peur de parler.\n\nHassan";
  if(goldenBonjour)goldenBonjour.SetActive(false);
  if(dictionaryObject)dictionaryObject.SetActive(false);
  letterPanel.SetActive(false);
 }
 IEnumerator Start(){
  player.inputLocked=true;
  Color c=fade.color;c.a=1f;fade.color=c;
  yield return new WaitForSeconds(1f);
  CutscenePlayer.I.Say("Nta","Dar sghera. Sakat. W lettre 3la tabla.");
  while(fade.color.a>0f){
   c=fade.color;c.a-=Time.deltaTime*0.7f;fade.color=c;yield return null;
  }
  player.inputLocked=false;
  HassanChapterManager.I.Notify("wake_up");
 }
 public void ReadLetter(){
  letterPanel.SetActive(true);
  Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
  HassanChapterManager.I.Notify("read_letter");
 }
 public void CloseLetter(){
  letterPanel.SetActive(false);
  Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
 }
 public void PickKey(){
  HassanState.I.hasDeskKey=true;
  if(keyObject)keyObject.SetActive(false);
  CutscenePlayer.I.Say("Nta","Miftah dyal biro. Chno mkhebbi ldakhel ?");
  HassanChapterManager.I.Notify("get_key");
 }
 public void OpenDesk(){
  if(!HassanState.I.hasDeskKey){
   CutscenePlayer.I.Say("Nta","Biro msdoud. Khassni lmiftah.");
   return;
  }
  if(deskOpen)return;deskOpen=true;
  if(deskAnimator)deskAnimator.SetBool("Open",true);
  if(dictionaryObject)dictionaryObject.SetActive(true);
   CutscenePlayer.I.Say("Nta",
   "Dictionnaire... walakin saf7at na9sin. Chi kalimat herbou mno.");
  HassanChapterManager.I.Notify("open_desk");
 }
 public void ReadTableau(){
  if(tableauText)tableauText.text=LegacyManager.I.PhraseDisplay();
   CutscenePlayer.I.Say("Nta",
   "Une langue ne vit pas dans les livres, elle vit...");
  HassanChapterManager.I.Notify("read_tableau");
 }
 public void ExitHouse(){
  if(!deskOpen){
   CutscenePlayer.I.Say("Nta","Ma n9derch nkherj daba. Biro kaystennani.");
   return;
  }
  if(goldenBonjour)goldenBonjour.SetActive(true);
  HassanChapterManager.I.Notify("exit_house");
 }
}
