using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Chapitre2ChoiceUI:MonoBehaviour{
 public static Chapitre2ChoiceUI I;
 public GameObject panel;public TextMeshProUGUI titleText,bodyText,timerText;
 public Button[] buttons;
 Action<int> callback;float timer;bool active;
 void Awake(){I=this;panel.SetActive(false);}
 public void Show(string title,string body,string[] options,
  Action<int> cb,float seconds=0f){
  callback=cb;timer=seconds;active=true;
  panel.SetActive(true);titleText.text=title;bodyText.text=body;
  Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
  for(int i=0;i<buttons.Length;i++){
   int captured=i;bool visible=i<options.Length;
   buttons[i].gameObject.SetActive(visible);
   if(!visible)continue;
   buttons[i].GetComponentInChildren<TextMeshProUGUI>().text=options[i];
   buttons[i].onClick.RemoveAllListeners();
   buttons[i].onClick.AddListener(()=>Choose(captured));
  }
 }
 void Update(){
  if(!active||timer<=0f)return;
  timer-=Time.deltaTime;
  if(timerText)timerText.text=Mathf.CeilToInt(timer)+"s";
  if(timer<=0f)Choose(-1);
 }
 void Choose(int index){
  if(!active)return;active=false;panel.SetActive(false);
  Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
  if(callback!=null)callback(index);
 }
}
