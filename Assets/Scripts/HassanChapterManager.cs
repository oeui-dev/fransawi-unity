using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class HassanChapterManager:MonoBehaviour{
 [System.Serializable] public class Objective{
  public string id,type,description;public int locationIndex,requiredCount=1;
 }
 [System.Serializable] public class Chapter{
  public string title,niveau,intro,outro;
  public List<Objective> objectives=new List<Objective>();
  public int rewardXP,rewardMoney,daysSkip;
 }
 public static HassanChapterManager I;
 public Transform player;public Transform[] locations;
 public GameObject[] quartierGates;
 public WorldMarker marker;public TextMeshProUGUI objectiveText,chapterText;
 public GameObject chapterPanel;
 public List<Chapter> chapters=new List<Chapter>();
 public int chapterIndex,objectiveIndex,objectiveProgress;
 public bool loadedFromSave;
 void Awake(){I=this;Build();}
 void Start(){if(!loadedFromSave)StartChapter(0);}
 Objective Obj(string id,string type,string desc,int loc,int count=1){
  return new Objective{id=id,type=type,description=desc,
   locationIndex=loc,requiredCount=count};
 }
 Chapter Chap(string title,string niveau,string intro,string outro,
  int xp,int money,int skip,params Objective[] objectives){
  Chapter c=new Chapter{title=title,niveau=niveau,intro=intro,outro=outro,
   rewardXP=xp,rewardMoney=money,daysSkip=skip};
  c.objectives.AddRange(objectives);return c;
 }
 void Build(){
  chapters.Add(Chap("Prologue: Dar Hassan","A0",
   "Katfi9 f dar sghera khallaha lik jeddek Hassan.",
   "Bonjour b9at maktouba b dahabi. System dyal lo3ba tfhem.",80,0,0,
   Obj("wake_up","Cutscene","Fi9 f dar",0),
   Obj("read_letter","Cutscene","9ra lettre dyal jeddek",0),
   Obj("get_key","Collect","Khod miftah dyal biro",0),
   Obj("open_desk","Cutscene","7el biro w chouf dictionnaire",0),
   Obj("read_tableau","Study","9ra phrase na9sa f tableau",0),
   Obj("exit_house","GoTo","Khrej l zen9a",1),
   Obj("bonjour","SpeakWord","9ra Bonjour b sout 3ali 9bel ma tkhtefi",1)));
  chapters.Add(Chap("Chapitre 1: Médina","A1",
   "Awal nhar f centre. Bennis sarem, Salma rival, Omar maykhafch yghlat.",
   "Kelma herbat mn dictionnaire, w Larbi hadded centre b tsad.",350,50,45,
   Obj("go_centre","GoTo","Sir l centre dyal français",2),
   Obj("meet_bennis","Talk","Tla9a ostad Bennis",2),
   Obj("meet_salma","Talk","Tla9a Salma, rival dyalek",2),
   Obj("meet_omar","Talk","Tla9a Omar, sahbek jdid",2),
   Obj("survival_boulangerie","Talk","Survie: boulangerie",3),
   Obj("survival_souk","Talk","Survie: souk",4),
   Obj("survival_cafe","Talk","Survie: café",5),
   Obj("survival_tri9","Talk","Survie: sewwel 3la tri9",1),
   Obj("collect_10","Collect","Jme3 10 kalimat mn lhyout",1,10),
   Obj("boss_present_articles","Boss","Boss: Présent w Articles",2),
   Obj("escaped_word","Collect","Chedd lkelma li herbat mn dictionnaire",1),
   Obj("letter_page_1","Collect","9ra saf7a lowla mn lettre jeddek",0),
   Obj("larbi_threat","Cutscene","Directeur Larbi kayji l centre",2)));
  chapters.Add(Chap("Chapitre 2: Hay Center","A2",
   "Camp f parc, groupe WhatsApp, w nta bin kalimat ktab w kalimat zen9a.",
   "Document na9es kaygoul bina centre machi dyal Larbi.",650,90,60,
   Obj("camp_parc","Cutscene","Camp m3a talaba f parc b lil",6),
   Obj("whatsapp_group","Talk","Groupe WhatsApp dyal classe",6),
   Obj("register_lessons","Lesson","T3lem mn Bennis w Omar",2),
   Obj("study_10","Study","Rاجع 10 kalimat f biro",0,10),
   Obj("debate_anglicismes","Debate","7arrer café mn Les Anglicismes",5),
   Obj("boss_twins","Boss","Boss: Jumeaux Passé Composé w Imparfait",2),
   Obj("salma_secret","Cutscene","Salma katbki wra centre",2),
   Obj("train_choice","Choice","Train dyal dictionnaires: 7mi wla sre9",7),
   Obj("document_incomplete","Collect","L9a document na9es",7)));
  chapters.Add(Chap("Chapitre 3: Hay Café w Port","B1",
   "Cinéma, argot, verlan, port, w voyage sgher l Paris.",
   "Larbi 3len concours d'éloquence. Centre ghadi yl3eb 3la hyatou.",1000,150,75,
   Obj("cinema_doublage","Doublage","Dir doublage l scene f cinéma",9),
   Obj("musicien_argot","Talk","T3lem argot mn musicien dyal zen9a",5),
   Obj("festival_film","Doublage","Festival du film bla sous titres",9),
   Obj("port_accents","Talk","Fhem voyageurs b accents mokhtalfin f port",8),
   Obj("paris_trip","Travel","Voyage 3 ayam l Paris",10),
   Obj("omar_secret","Cutscene","Omar kaygoul lik sir Les Argotistes",8),
   Obj("boss_conditionnel","Boss","Boss: Madame Conditionnel",6),
   Obj("bennis_secret","Cutscene","Sir Bennis w jeddek",2),
   Obj("concours_announced","Cutscene","Larbi kay3len concours",2)));
  chapters.Add(Chap("Chapitre 4: Hay Officiel w Hay Lil","B2",
   "DELF blanc, idara, police de la langue, w lil kay3red 3lik tri9 sahla.",
   "Bennis twa9ef, w archive ghadi tetna9el gheda.",1500,220,90,
   Obj("delf_blanc","Exam","Dwez DELF blanc",2),
   Obj("entretien_embauche","Talk","Entretien d'embauche",11),
   Obj("police_langue","Talk","Police de la langue f Hay Officiel",11),
   Obj("administration","Talk","Langage soutenu m3a idara",11),
   Obj("write_5","Write","Kteb 5 jomal soutenues",0,5),
   Obj("hay_lil_casino","Debate","Casino dyal éloquence",12),
   Obj("hay_lil_choice","Choice","Marché noir: sujet DELF b flous",12),
   Obj("salma_discovery","Cutscene","Salma katktechef plan dyal baba ha",2),
   Obj("boss_subjonctif","Boss","Boss f holm: Monsieur Subjonctif",0),
   Obj("bennis_accused","Cutscene","Larbi kayttehem Bennis b ghch",2),
   Obj("archive_warning","Cutscene","Archive ghadi tetna9el gheda",2)));
  chapters.Add(Chap("Chapitre 5: Colline Académie","C1",
   "Lila lakhra. Bibliothèque Nationale, document kamel, w Phrase Parfaite.",
   "Discours machi parfait, walakin kamel. Hada howa message.",2500,500,0,
   Obj("archive_infiltration","GoTo","Sir l Bibliothèque Nationale b lil",13),
   Obj("archive_document","Collect","Dkhol archive w l9a document kamel",13),
   Obj("phrase_parfaite","SpeakWord","Kemmel Phrase Parfaite",13),
   Obj("delf_final","Exam","Sba7: DELF B2",2),
   Obj("concours_final","Debate","3chiya: concours ded Salma",14),
   Obj("final_speech","SpeakWord","Discours dyalek 9oddam jomhour",14),
   Obj("ending","Cutscene","Nihaya w awal scene men jdid",0)));
 }
 public string CurrentObjectiveId(){
  if(chapterIndex>=chapters.Count)return "";
  return chapters[chapterIndex].objectives[objectiveIndex].id;
 }
 Transform Loc(int i){
  return i>=0&&i<locations.Length?locations[i]:transform;
 }
 public void StartChapter(int index){
  chapterIndex=index;objectiveIndex=0;objectiveProgress=0;
  for(int i=0;i<quartierGates.Length;i++)
   if(quartierGates[i])quartierGates[i].SetActive(i>index);
  if(index>=chapters.Count){
   objectiveText.text="Story salat.";return;
  }
  Chapter c=chapters[index];
  chapterPanel.SetActive(true);
  chapterText.text=c.title+"  "+c.niveau+"\n\n"+c.intro;
  Refresh();
 }
 public void CloseChapterPanel(){chapterPanel.SetActive(false);}
 void Refresh(){
  if(chapterIndex>=chapters.Count)return;
  Objective o=chapters[chapterIndex].objectives[objectiveIndex];
  objectiveText.text=chapters[chapterIndex].title+"\n"+o.description+
   "  "+objectiveProgress+"/"+o.requiredCount;
  if(marker!=null){
   marker.target=Loc(o.locationIndex);marker.label=o.description;
   marker.ui.gameObject.SetActive(o.type=="GoTo");
  }
 }
 void Update(){
  if(chapterIndex>=chapters.Count)return;
  Objective o=chapters[chapterIndex].objectives[objectiveIndex];
  if(o.type=="GoTo"&&Vector3.Distance(
   player.position,Loc(o.locationIndex).position)<3.2f)
   CompleteObjective();
 }
 public void Notify(string eventId,int amount=1){
  if(chapterIndex>=chapters.Count)return;
  Objective o=chapters[chapterIndex].objectives[objectiveIndex];
  bool match=eventId==o.id||
   (eventId==o.type&&o.id.StartsWith(o.type.ToLower()));
  if(!match)return;
  objectiveProgress+=amount;
  if(objectiveProgress>=o.requiredCount)CompleteObjective();
  else Refresh();
 }
 void CompleteObjective(){
  Chapter c=chapters[chapterIndex];
  LearningProfile.I.AddXP("Vocabulaire",40);
  objectiveIndex++;objectiveProgress=0;
  if(objectiveIndex>=c.objectives.Count){
   LearningProfile.I.AddXP("Oral",c.rewardXP);
   WorldState.I.money+=c.rewardMoney;
   HassanState.I.AddCourage(8f);
   if(CalendarDeadline.I&&c.daysSkip>0)
    CalendarDeadline.I.AdvanceDays(c.daysSkip);
   chapterPanel.SetActive(true);
   chapterText.text=c.title+"\n\n"+c.outro;
   StartChapter(chapterIndex+1);
  }else Refresh();
 }
 public void LoadProgress(int chapter,int objective){
  loadedFromSave=true;StartChapter(chapter);
  if(chapter<chapters.Count){
   objectiveIndex=Mathf.Clamp(objective,0,
    chapters[chapter].objectives.Count-1);
   Refresh();
  }
 }
}
