using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class CutscenePlayer:MonoBehaviour{
 public static CutscenePlayer I;
 public GameObject panel;public TextMeshProUGUI speakerText,bodyText;
 string[] lines;int index;Action onComplete;
 PlayerController player;
 void Awake(){
  I=this;panel.SetActive(false);
  GameObject p=GameObject.FindGameObjectWithTag("Player");
  if(p)player=p.GetComponent<PlayerController>();
 }
 public void StartCutscene(string[] newLines,Action cb=null){
  lines=newLines;index=0;onComplete=cb;panel.SetActive(true);
  if(player)player.inputLocked=true;
  Cursor.lockState=CursorLockMode.None;Cursor.visible=true;Show();
 }
 void Show(){
  string line=lines[index];int split=line.IndexOf('|');
  if(split>=0){
   speakerText.text=line.Substring(0,split);
   bodyText.text=line.Substring(split+1);
  }else{speakerText.text="";bodyText.text=line;}
 }
 public void Next(){
  index++;
  if(index>=lines.Length){
   panel.SetActive(false);
   if(player)player.inputLocked=false;
   Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
   if(onComplete!=null)onComplete();
  }else Show();
 }
 public void Say(string speaker,string text){
  GameObject s=GameObject.Find("Subtitle");
  if(s)s.GetComponent<TextMeshProUGUI>().text=speaker+": "+text;
 }
}
