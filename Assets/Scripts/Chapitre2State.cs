using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class Chapitre2State:MonoBehaviour{
 public static Chapitre2State I;
 public int phrasesHier,correspondantSatisfaction,teachingSkill;
 public int honorPoli,honorRebelle,honorSoutenu;
 public bool salmaPoemKnown,salmaChildhoodKnown,omarBrotherKnown;
 public bool toldGrandfatherCamp,taughtClass,letterAmiRead;
 public bool trainSecretPhoto,larbiSuspicion;
 public bool bennisLetterSeen,bennisCafeSeen,bennisFlashbackSeen;
 public bool larbiDebtHeard,larbiFlashbackSeen,dinnerDetteSeen;
 public string correspondantProgramme="",anglicismesStyle="";
 public string bennisLetterChoice="";
 void Awake(){I=this;}
 public void AddHonor(string style,int amount){
  if(style=="poli")honorPoli+=amount;
  else if(style=="rebelle")honorRebelle+=amount;
  else if(style=="soutenu")honorSoutenu+=amount;
 }
}
