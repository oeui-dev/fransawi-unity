using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class LegacyManager:MonoBehaviour{
 public static LegacyManager I;
 public TextMeshProUGUI[] tableauTexts;
 public GameObject letterPanel;public TextMeshProUGUI letterText;
 public bool[] phraseFragments=new bool[6];
 public List<string> dictionaryPageIds=new List<string>();
 public List<string> unlockedCategories=new List<string>();
 public List<int> letterPageIds=new List<int>();
 string[] phraseParts={
  "Une langue","ne vit pas","dans les livres,",
  "elle vit","dans la bouche des gens","qui osent la parler."
 };
 string[] letters={
  "Lettre dyal dar: DELF B2 9bel ma ykammel l3am, wla dar tetba3.",
  "Saf7a 1: Centre f khatar. Phrase na9sa machi ghir phrase, hiya miftah.",
  "Saf7a 2: Bennis kan taleb 3ndi. Hreb nhar imtihan, w ana sam7tou.",
  "Saf7a 3: Document dyal centre kayn f archive. Larbi ma 3ndo hta ha9 ybi3o.",
  "Saf7a lakhra: Ma kentch 3aref wach ghadi tenja7. Kent ghir 3aref anna khassek tjereb."
 };
 void Awake(){
  I=this;phraseFragments[0]=true;phraseFragments[1]=true;
  phraseFragments[2]=true;phraseFragments[3]=true;
  RefreshTableau();
 }
 public string PhraseDisplay(){
  string result="";
  for(int i=0;i<phraseParts.Length;i++)
   result+=(phraseFragments[i]?phraseParts[i]:"________")+" ";
  return result.Trim();
 }
 void RefreshTableau(){
  foreach(TextMeshProUGUI t in tableauTexts)
   if(t)t.text=PhraseDisplay();
 }
 public void CollectPhraseFragment(int index){
  if(index<0||index>=phraseFragments.Length||phraseFragments[index])return;
  phraseFragments[index]=true;RefreshTableau();
  LearningProfile.I.AddXP("Lecture",80);
  bool complete=true;
  foreach(bool b in phraseFragments)if(!b)complete=false;
  if(complete){
   HassanState.I.SetFlag("phrase_complete");
   HassanChapterManager.I.Notify("phrase_parfaite");
  }
 }
 public int PhraseCount(){
  int count=0;foreach(bool b in phraseFragments)if(b)count++;
  return count;
 }
 public void CollectDictionaryPage(string id,string category){
  if(dictionaryPageIds.Contains(id))return;
  dictionaryPageIds.Add(id);
  HassanState.I.dictionaryPages=dictionaryPageIds.Count;
  if(!unlockedCategories.Contains(category))unlockedCategories.Add(category);
  LearningProfile.I.AddXP("Vocabulaire",60);
  CutscenePlayer.I.Say("Dictionnaire",
   "Saf7a rj3at: kalimat dyal "+category+" t7ellou.");
  HassanChapterManager.I.Notify("Collect",1);
 }
 public void CollectLetterPage(int index){
  if(letterPageIds.Contains(index))return;
  letterPageIds.Add(index);
  HassanState.I.letterPages=letterPageIds.Count;
  letterPanel.SetActive(true);
  letterText.text=letters[Mathf.Clamp(index,0,letters.Length-1)];
  Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
  HassanChapterManager.I.Notify("letter_page_"+index);
 }
 public void CloseLetter(){
  letterPanel.SetActive(false);
  Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
 }
}
