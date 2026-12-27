using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class CalendarDeadline:MonoBehaviour{
 public static CalendarDeadline I;
 public int totalDays=365;public TextMeshProUGUI dateText;
 int lastRentDay,lastWarning;
 void Awake(){I=this;}
 public int DaysLeft{
  get{return Mathf.Max(0,totalDays-LearningProfile.I.currentDay);}
 }
 public float CentreRisk{
  get{
   float risk=70f-HassanState.I.territoryFrancophone*0.35f;
   if(HassanChapterManager.I)risk-=HassanChapterManager.I.chapterIndex*7f;
   if(HassanState.I.documentComplete)risk=0f;
   return Mathf.Clamp(risk,0f,100f);
  }
 }
 void Update(){
  int day=LearningProfile.I.currentDay;
  string season=day<90?"Printemps":day<180?"Été":day<270?"Automne":"Hiver";
  if(dateText)dateText.text="Jour "+day+" / "+totalDays+"  "+season+
   "\nDELF B2 dans "+DaysLeft+" jours"+
   "\nRisque centre: "+Mathf.RoundToInt(CentreRisk)+"%";
  if(day-lastRentDay>=30){
   lastRentDay=day;WorldState.I.money=Mathf.Max(0,WorldState.I.money-50);
   CutscenePlayer.I.Say("Dar","Kra w masarif dyal dar: na9sou 50 MAD.");
  }
  CheckWarning(90);CheckWarning(30);CheckWarning(7);
  if(day>totalDays&&!HassanState.I.passedDELF&&FinalDay.I)
   FinalDay.I.BadEnding("deadline");
 }
 void CheckWarning(int days){
  if(DaysLeft<=days&&lastWarning!=days){
   lastWarning=days;
   CutscenePlayer.I.StartCutscene(new string[]{
    "Lettre officielle|Plus que "+days+" jours avant la vente de la maison.",
    "Nta|Ma b9ach lwa9t. Khassni nkemmel."});
  }
 }
 public void AdvanceDays(int days){
  LearningProfile.I.currentDay+=days;
  LearningProfile.I.energy=100f;LearningProfile.I.concentration=100f;
 }
}
