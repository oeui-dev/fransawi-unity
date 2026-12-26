using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class ObjectiveTrigger:MonoBehaviour,IInteractable{
 public string objectiveId,prompt="Bda";
 public string dialogueId,bossId,voyageMode;
 public string[] lines;public int quizCount;
 public bool startExam,debate,trainMode,archiveMode,finalDayMode;
 public string Prompt{get{return prompt;}}
 public void Interact(){
  if(HassanChapterManager.I.CurrentObjectiveId()!=objectiveId){
   CutscenePlayer.I.Say("","Machi daba. Kemmel objectif li 3ndek daba.");
   return;
  }
  if(bossId!=""){BossBattle.I.StartBoss(bossId);return;}
  if(debate){DebateAnglicismes.I.StartDebate();return;}
  if(voyageMode!=""){VoyageCinema.I.StartMode(voyageMode);return;}
  if(trainMode){TrainEvent.I.StartTrain();return;}
  if(archiveMode){ArchiveInfiltration.I.StartInfiltration();return;}
  if(finalDayMode){FinalDay.I.StartFinalDay();return;}
  StartCoroutine(Run());
 }
 IEnumerator Run(){
  if(lines!=null&&lines.Length>0){
   bool done=false;
   CutscenePlayer.I.StartCutscene(lines,()=>{done=true;});
   yield return new WaitUntil(()=>done);
  }
  if(dialogueId!=""){
   bool done=false;
   DialogueFrench.I.StartDialogue(dialogueId,()=>{done=true;});
   yield return new WaitUntil(()=>done);
  }
  for(int i=0;i<quizCount;i++){
   bool done=false;
   QuizManager.I.ShowQuiz(
    FrenchDB.RandomWord(LearningProfile.I.Niveau),ok=>{done=true;});
   yield return new WaitUntil(()=>done);
  }
  if(startExam){
   ExamDELF exam=FindObjectOfType<ExamDELF>();
   exam.StartExam();
   yield return new WaitUntil(()=>!exam.panel.activeSelf);
  }
  HassanChapterManager.I.Notify(objectiveId);
 }
}
