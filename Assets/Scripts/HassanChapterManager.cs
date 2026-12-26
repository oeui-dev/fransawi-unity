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
  int xp,int money,int skip,params Objective[] objectives){
  Chapter c=new Chapter{title=title,niveau=niveau,intro=intro,outro=outro,
   rewardXP=xp,rewardMoney=money,daysSkip=skip};
  c.objectives.AddRange(objectives);return c;
 }
 void Build(){
   Obj("bonjour","SpeakWord","9ra Bonjour b sout 3ali 9bel ma tkhtefi",1)));
   Obj("larbi_threat","Cutscene","Directeur Larbi kayji l centre",2)));
   Obj("document_incomplete","Collect","L9a document na9es",7)));
   Obj("concours_announced","Cutscene","Larbi kay3len concours",2)));
   Obj("archive_warning","Cutscene","Archive ghadi tetna9el gheda",2)));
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
   "  "+objectiveProgress+"/"+o.requiredCount;
  if(marker){
   marker.target=Loc(o.locationIndex);marker.label=o.description;
   marker.ui.gameObject.SetActive(o.type=="GoTo");
  }
 }
 void Update(){
  if(chapterIndex>=chapters.Count)return;
  Objective o=chapters[chapterIndex].objectives[objectiveIndex];
  if(o.type=="GoTo"&&Vector3.Distance(
   CompleteObjective();
 }
 public void Notify(string eventId,int amount=1){
  if(chapterIndex>=chapters.Count)return;
  Objective o=chapters[chapterIndex].objectives[objectiveIndex];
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
    chapters[chapter].objectives.Count-1);
   Refresh();
  }
 }
    }
