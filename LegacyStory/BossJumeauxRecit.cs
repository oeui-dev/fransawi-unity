using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class BossJumeauxRecit:MonoBehaviour{
 public static BossJumeauxRecit I;
 int step,understanding,mistakes;
 string[][] data={
  new string[]{"Il ___ beau à la gare.","faisait","a fait",
   "Imparfait: jaw dyal scene.","Bennis: Le train a fait beau ?"},
  new string[]{"Les gens ___ sur le quai.","attendaient","ont attendu soudain",
   "Imparfait: nass kanou kaystennaw.","Bennis: Les gens ont fait quoi ?"},
  new string[]{"Soudain, le train ___ .","est arrivé","arrivait tous les jours",
   "Passé composé: événement soudain.","Bennis: Le train arrivait, ou il est arrivé ?"},
  new string[]{"Omar ___ vers les livres.","a couru","courait quand il était petit",
   "Passé composé: action dyal daba f 9issa.","Bennis: Omar courait enfant, ou aujourd'hui ?"},
  new string[]{"Salma ___ quand le gang est venu.","a crié","criait dans sa chambre",
   "Passé composé: Salma ghowtat f hadath.","Bennis: Qui a crié ? Salma ou Omar ?"},
  new string[]{"Et moi, j'___ le document.","ai trouvé","trouvais tous les jours",
   "Passé composé: l9iti document.","Bennis: Tu trouves le document chaque jour ?"}
 };
 void Awake(){I=this;}
 public void StartRecit(){
  step=0;understanding=40;mistakes=0;
  CutscenePlayer.I.StartCutscene(new string[]{
   "Bennis|Raconte. Qu'est-ce qui s'est passé ?",
   "Passé Composé|Ana chno w9e3.",
   "Imparfait|W ana chno kan kayw9e3 f jaw w 9alb."},
   ()=>ShowStep(""));
 }
 void ShowStep(string feedback){
  if(step>=data.Length){Finish();return;}
  string[] d=data[step];
  Chapitre2ChoiceUI.I.Show("Boss Jumeaux",
   feedback+"\n"+d[0]+"\nBennis kayfhem: "+understanding+"%",
   new string[]{d[1],d[2],"je ne sais pas"},
   index=>{
    bool ok=index==0;
    string next;
    if(ok){
     understanding=Mathf.Min(100,understanding+12);
     next="Bennis kayhazz rasou. "+d[3];
    }else{
     mistakes++;understanding=Mathf.Max(0,understanding-14);
     next=d[4]+"\n"+d[3];
    }
    step++;ShowStep(next);
   },18f);
 }
 void Finish(){
  if(mistakes>=3){
   Chapitre2ChoiceUI.I.Show("Bennis ma fhemch",
    "Chkoun dar chno ? Ikhtar résumé s7i7.",
    new string[]{
     "Il faisait beau, les gens attendaient, et soudain le train est arrivé. Omar a couru, Salma a crié, et j'ai trouvé le document.",
     "Le train faisait beau, Omar a crié, Salma a couru, et le document m'a trouvé.",
     "Hier demain, nous allons hier."},
    index=>{
     if(index==0)understanding=75;
     EndRecit();
    },25f);
  }else EndRecit();
 }
 void EndRecit(){
  bool good=understanding>=65;
  if(good)HassanState.I.AddRel("Bennis",14f);
  else HassanState.I.AddRel("Bennis",5f);
  LearningProfile.I.AddXP("Grammaire",220);
  CutscenePlayer.I.StartCutscene(new string[]{
   "Nta|Il faisait beau, les gens attendaient, et soudain le train est arrivé.",
   "Nta|Omar a couru, Salma a crié, et j'ai trouvé le document.",
   "Bennis kaychouf document, w wejho kaytbdel.",
   "Bennis|Hassan avait raison. Larbi va vendre le centre."},
   ()=>HassanChapterManager.I.Notify("boss_twins"));
 }
}
