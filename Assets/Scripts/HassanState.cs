using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class HassanState:MonoBehaviour{
 public static HassanState I;
 public bool hasDeskKey,readBonjour,metBennis,metSalma,metOmar;
 public bool cafeLiberated,documentIncomplete,documentComplete;
 public bool salmaSecretKnown,omarSecretKnown,bennisSecretKnown;
 public bool bennisSuspended,salmaTruthKnown,phraseComplete;
 public bool boughtDELFSubject,refusedDELFSubject,tookLarbiMoney,silentForLarbi;
 public bool passedDELF,wonConcours,centreSaved;
 public string trainChoice="",finalChoice="",biggestFear="",biggestWish="";
 public int helpedStrangers,dictionaryPages,letterPages;
 public float courage=20f,fear=60f,registerBook=0f,registerStreet=0f;
 public float territoryFrancophone=20f;
 public Dictionary<string,float> relationships=new Dictionary<string,float>{
  {"Bennis",0f},{"Salma",0f},{"Omar",15f},{"Larbi",-25f},
  {"Argotistes",0f},{"Ecrivain",0f},{"Photographe",0f},
  {"Fleuriste",0f},{"Musicien",0f}
 };
 void Awake(){I=this;}
 public float Rel(string id){return relationships.ContainsKey(id)?relationships[id]:0f;}
 public void AddRel(string id,float v){
  relationships[id]=Mathf.Clamp(Rel(id)+v,-100f,100f);
 }
 public void AddCourage(float v){
  courage=Mathf.Clamp(courage+v,0f,100f);
  fear=Mathf.Clamp(fear-v*0.6f,0f,100f);
 }
 public void AddFear(float v){
  fear=Mathf.Clamp(fear+v,0f,100f);
  courage=Mathf.Clamp(courage-v*0.4f,0f,100f);
 }
 public void AddRegister(bool book,float v){
  if(book)registerBook=Mathf.Clamp(registerBook+v,0f,100f);
  else registerStreet=Mathf.Clamp(registerStreet+v,0f,100f);
 }
 public void HelpStranger(string id=""){
  helpedStrangers++;AddCourage(2f);
  if(id!="")AddRel(id,12f);
 }
 public void SetFlag(string flag){
  if(flag=="met_bennis")metBennis=true;
  else if(flag=="met_salma")metSalma=true;
  else if(flag=="met_omar")metOmar=true;
  else if(flag=="cafe_liberated")cafeLiberated=true;
  else if(flag=="document_incomplete")documentIncomplete=true;
  else if(flag=="document_complete")documentComplete=true;
  else if(flag=="salma_secret")salmaSecretKnown=true;
  else if(flag=="omar_secret")omarSecretKnown=true;
  else if(flag=="bennis_secret")bennisSecretKnown=true;
  else if(flag=="bennis_suspended")bennisSuspended=true;
  else if(flag=="salma_truth")salmaTruthKnown=true;
  else if(flag=="phrase_complete")phraseComplete=true;
  else if(flag=="bought_subject")boughtDELFSubject=true;
  else if(flag=="refused_subject")refusedDELFSubject=true;
  else if(flag=="took_larbi_money"){tookLarbiMoney=true;silentForLarbi=true;}
  else if(flag=="passed_delf")passedDELF=true;
  else if(flag=="won_concours")wonConcours=true;
 }
}
