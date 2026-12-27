using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class DebateAnglicismes:MonoBehaviour{
 public static DebateAnglicismes I;
 public GameObject[] frenchSigns,englishSigns;
 public GameObject[] englishBubbles,frenchBubbles;
 public string[] cafeWallWords={"bonjour","hier","quand","demain","café"};
 string[][] roundsData={
  new string[]{"C'est fun ici.","amusant","fun","triste"},
  new string[]{"On fait un meeting demain.","réunion","meeting","dormir"},
  new string[]{"Je suis busy, mais je viens.","occupé","busy","content"},
  new string[]{"C'est ok pour toi ?","d'accord","ok","hier"},
  new string[]{"On fait du shopping après.","achats","shopping","travail"},
  new string[]{"La deadline, c'est demain.","date limite","deadline","fête"}
 };
 int index,gangHp,crowd;string style="poli";
 void Awake(){I=this;SetCafeFrench(false);}
 public void StartDebate(){
  if(HassanChapterManager.I.CurrentObjectiveId()!="debate_anglicismes")return;
  Chapitre2Director.I.StartDay(11,"Les Anglicismes f café",
   "Beddel kol kelma anglais b français",16f);
  CutscenePlayer.I.StartCutscene(new string[]{
   "Chef Anglicismes|C'est fun ici. On fait un meeting demain, je suis busy mais c'est ok.",
   "Omar|Ana kanfhemhom, walakin Bennis ghadi ymot ila sme3hom.",
   "Salma|On dit réunion, occupé, amusant. Ce n'est pas difficile."},
   ()=>{
    Chapitre2ChoiceUI.I.Show("Style dyal débat",
     "Kifach ghadi tghlab Les Anglicismes ?",
     new string[]{
      "Poli: char7 lihom b adab",
      "Rebelle: dahak m3ahom b argot w français",
      "Soutenu: hder b7al Salma"},
     ChooseStyle);
   });
 }
 void ChooseStyle(int index){
  style=index==0?"poli":index==1?"rebelle":"soutenu";
  Chapitre2State.I.anglicismesStyle=style;
  this.index=0;gangHp=100;crowd=style=="poli"?55:40;
  string line=style=="poli"?"Explique-nous, mais doucement.":
   style=="rebelle"?"Wesh, tu parles notre langue aussi ?":
   "Tu parles comme Salma... ou comme Larbi.";
  CutscenePlayer.I.Say("Chef Anglicismes",line);
  ShowRound("");
 }
 void ShowRound(string feedback){
  if(index>=roundsData.Length||gangHp<=0){Win();return;}
  string[] d=roundsData[index];
  List<string> options=new List<string>{d[1],d[2],d[3],"je ne sais pas"};
  FrenchDB.Shuffle(options);
  Chapitre2ChoiceUI.I.Show("Les Anglicismes",
   feedback+"\nChef: "+d[0]+"\nGang HP: "+gangHp+"  Jomhour: "+crowd+"%",
   options.ToArray(),choice=>{
    bool ok=choice>=0&&options[choice]==d[1];
    string nextFeedback;
    if(ok){
     int damage=style=="soutenu"?24:20;
     gangHp-=damage;crowd=Mathf.Min(100,crowd+(style=="poli"?16:11));
     nextFeedback="Jomhour: Oui ! "+d[1]+" !";
     HassanState.I.territoryFrancophone=
      Mathf.Min(100f,HassanState.I.territoryFrancophone+6f);
    }else{
     crowd=Mathf.Max(0,crowd-12);
     nextFeedback="La bonne réponse: "+d[1];
    }
    index++;
    if(crowd<=0)Lose();
    else ShowRound(nextFeedback);
   },style=="rebelle"?18f:14f);
 }
 void SetCafeFrench(bool french){
  foreach(GameObject o in frenchSigns)if(o)o.SetActive(french);
  foreach(GameObject o in englishSigns)if(o)o.SetActive(!french);
  foreach(GameObject o in frenchBubbles)if(o)o.SetActive(french);
  foreach(GameObject o in englishBubbles)if(o)o.SetActive(!french);
 }
 void Win(){
  SetCafeFrench(true);
  HassanState.I.SetFlag("cafe_liberated");
  Chapitre2State.I.AddHonor(style,15);
  foreach(string word in cafeWallWords)
   GoldenWordWall.NotifyWordUsed(word);
  string[] lines;
  if(style=="poli"){
   HassanState.I.AddRel("Omar",8f);
   lines=new string[]{
    "Chef Anglicismes|D'accord... réunion, occupé, amusant.",
    "Chef Anglicismes|Tu expliques sans nous humilier. On reste amis."};
  }else if(style=="rebelle"){
   HassanState.I.AddRel("Omar",14f);HassanState.I.AddRel("Argotistes",10f);
   lines=new string[]{
    "Chef Anglicismes|Tu connais la rue et le livre. Respect.",
    "Omar|Ghlabtihom bjoj loughat."};
  }else{
   HassanState.I.AddRel("Salma",12f);Chapitre2State.I.larbiSuspicion=true;
   lines=new string[]{
    "Chef Anglicismes|On te respecte. Mais tu parles comme Larbi.",
    "Salma|Non. Il parle comme quelqu'un qui a appris."};
  }
  CutscenePlayer.I.StartCutscene(lines,()=>{
   LearningProfile.I.AddXP("Oral",170);
   HassanChapterManager.I.Notify("debate_anglicismes");
   Chapitre2Director.I.UnlockWord("réunion");
  });
 }
 void Lose(){
  SetCafeFrench(false);
  CutscenePlayer.I.Say("Les Anglicismes",
   "Le café reste fun, busy et ok... pour le moment.");
 }
}
