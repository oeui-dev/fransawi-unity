using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class ConditionnelAlternate:MonoBehaviour{
 public static ConditionnelAlternate I;
 public GameObject[] normalObjects,alternateObjects;
 public Renderer[] wallWords;public Color normalFog,alternateFog;
 int restored;
 void Awake(){I=this;SetAlternate(false);}
 public void SetAlternate(bool alternate){
  restored=0;
  foreach(GameObject o in normalObjects)if(o)o.SetActive(!alternate);
  foreach(GameObject o in alternateObjects)if(o)o.SetActive(alternate);
  RenderSettings.fogColor=alternate?alternateFog:normalFog;
  foreach(Renderer r in wallWords)
   if(r)r.material.SetColor("_EmissionColor",
    alternate?new Color(0.08f,0.08f,0.08f):new Color(1f,0.78f,0.1f));
  if(alternate)CutscenePlayer.I.Say("Madame Conditionnel",
   "Si tu n'avais pas appris, la maison serait vendue, le centre fermé, les murs vides.");
 }
 public void RestorePiece(){
  if(restored<normalObjects.Length&&normalObjects[restored])
   normalObjects[restored].SetActive(true);
  if(restored<alternateObjects.Length&&alternateObjects[restored])
   alternateObjects[restored].SetActive(false);
  restored++;
 }
}
