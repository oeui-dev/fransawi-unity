using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class Chapitre2Director:MonoBehaviour{
 [System.Serializable] public class WordEntry{
  public string word,objectiveId;public GameObject wordObject;
 }
 public static Chapitre2Director I;
 public GameObject dayTitlePanel;public TextMeshProUGUI dayTitleText;
 public List<WordEntry> words=new List<WordEntry>();
 void Awake(){
  I=this;dayTitlePanel.SetActive(false);
  foreach(WordEntry entry in words)
   if(entry.wordObject)entry.wordObject.SetActive(false);
 }
 public void StartDay(int day,string title,string subtitle,float hour){
  WorldState.I.hour=hour;
  dayTitlePanel.SetActive(true);
  dayTitleText.text="Nhar "+day+"\n"+title+"\n"+subtitle;
  Invoke(nameof(HideTitle),3.2f);
 }
 void HideTitle(){dayTitlePanel.SetActive(false);}
 public void UnlockWord(string word){
  WordEntry entry=words.Find(w=>w.word==word);
  if(entry==null||!entry.wordObject)return;
  entry.wordObject.SetActive(true);
  GoldenWordWall wall=entry.wordObject.GetComponent<GoldenWordWall>();
  if(wall)wall.objectiveId=entry.objectiveId;
  CutscenePlayer.I.Say("Kelma jdida f l7it",
   word+" ... 9raha b sout 3ali, wla ghadi tkhtefi.");
 }
}
