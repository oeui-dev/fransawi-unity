using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BossBattle:MonoBehaviour{
 [System.Serializable] public class BossDef{
  public string id,name,intro,defeatLine;public int hp=100;
 }
 [System.Serializable] public class Question{
  public string text,correct,explanation;
  public List<string> answers=new List<string>();
  public bool allCorrect;
 }
 public static BossBattle I;
 public GameObject panel;public TextMeshProUGUI bossText,questionText,feedback;
 public Button[] buttons;public List<BossDef> bosses=new List<BossDef>();
 BossDef current;Question question;int bossHp,hearts,round;
 float timer;
 void Awake(){
  I=this;panel.SetActive(false);
  bosses.Add(new BossDef{id="boss_present_articles",
   name="Présent et Articles",
   intro="Ila ghlatti fiya, nass ma ghadi yfehmoukch.",
   defeatLine="Daba nass kayfehmouk."});
  bosses.Add(new BossDef{id="boss_twins",
   name="Jumeaux Passé Composé et Imparfait",
   intro="Ana chno w9e3. W ana chno kan kayw9e3.",
   defeatLine="Daba t9der t7ki 9issa jeddek."});
  bosses.Add(new BossDef{id="boss_conditionnel",
   name="Madame Conditionnel",
   intro="Si tu n'avais pas appris, regarde ta vie.",
   defeatLine="Had l7ayat machi dyalek. Rje3 l dyalek."});
  bosses.Add(new BossDef{id="boss_subjonctif",
   name="Monsieur Subjonctif",
   intro="Ma bghitsh conjugaison. Goul chno khayef mno w chno kattemenna.",
   defeatLine="Daba soutek sade9."});
 }
 public void StartBoss(string id){
  current=bosses.Find(b=>b.id==id);if(current==null)return;
  bossHp=current.hp;hearts=5;round=0;panel.SetActive(true);
  Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
  feedback.text=current.intro;
  if(id=="boss_conditionnel"&&ConditionnelAlternate.I)
   ConditionnelAlternate.I.SetAlternate(true);
  NextQuestion();
 }
 void Update(){
  if(!panel.activeSelf)return;
  timer-=Time.deltaTime;
  if(timer<=0f)Answer("__timeout__");
 }
 Question MakeQuestion(){
  Question q=new Question();
  if(current.id=="boss_present_articles"){
   if(Random.value<0.5f){
    WordData w=FrenchDB.RandomWord("A1");
    while(w.article=="")w=FrenchDB.RandomWord("A1");
    q.text="____ "+w.fr; q.correct=w.article;
    q.answers.AddRange(new string[]{"le","la","les","l'"});
    q.explanation="La réponse: "+w.Full;
   }else{
    string[] verbs={"parler","aller","être","avoir","manger","finir"};
    string verb=verbs[Random.Range(0,verbs.Length)];
    int person=Random.Range(0,6);
    q.text=ConjugationEngine.Pronoms[person]+" ___ ("+verb+")";
    q.correct=ConjugationEngine.Present(verb,person);
    q.answers.Add(q.correct);
    for(int p=0;p<6&&q.answers.Count<4;p++){
     string form=ConjugationEngine.Present(verb,p);
     if(!q.answers.Contains(form))q.answers.Add(form);
    }
    q.explanation="Présent dyal "+verb;
   }
  }else if(current.id=="boss_twins"){
   string[][] data={
    new string[]{"Quand j'étais enfant, je ___ dans la rue. (jouer)","jouais","ai joué","jouerai","Imparfait: habitude f passé."},
    new string[]{"Soudain, le train ___ . (arriver)","est arrivé","arrivait","arrivera","Passé composé: événement w9e3."},
    new string[]{"Chaque matin, Hassan ___ le centre. (ouvrir)","ouvrait","a ouvert","ouvrira","Chaque matin: habitude."},
    new string[]{"Un jour, Bennis ___ de l'examen. (s'enfuir)","s'est enfui","s'enfuyait","s'enfuira","Un jour: événement wahed."},
    new string[]{"Quand Larbi est entré, les élèves ___ . (parler)","parlaient","ont parlé","parleront","Imparfait: décor, passé composé: événement."}
   };
   string[] d=data[Random.Range(0,data.Length)];
   q.text=d[0];q.correct=d[1];q.explanation=d[4];
   q.answers.AddRange(new string[]{d[1],d[2],d[3],"je ne sais pas"});
  }else if(current.id=="boss_conditionnel"){
   string[][] data={
    new string[]{"Si j'avais de l'argent, je ___ le centre.","sauverais","sauverai","sauvais","Si plus imparfait, conditionnel."},
    new string[]{"Si tu parlais chaque jour, tu ___ .","progresserais","progresseras","progressais","Conditionnel présent."},
    new string[]{"Si Hassan était là, il ___ fier.","serait","sera","était","Être au conditionnel: serait."},
    new string[]{"Si nous avions le document, Larbi ne ___ pas vendre.","pourrait","pourra","pouvait","Pouvoir: pourrait."},
    new string[]{"Si je n'avais pas peur, je ___ la parole.","prendrais","prendrai","prenais","Prendre: prendrais."}
   };
   string[] d=data[Random.Range(0,data.Length)];
   q.text=d[0];q.correct=d[1];q.explanation=d[4];
   q.answers.AddRange(new string[]{d[1],d[2],d[3],"je ne sais pas"});
  }else{
   if(round==0){
    q.text="Qu'est-ce qui te fait le plus peur ?";
    q.allCorrect=true;q.correct="perdre la maison";
    q.answers.AddRange(new string[]{
     "perdre la maison","décevoir Hassan",
     "parler devant la foule","voir le centre fermer"});
    q.explanation="Monsieur Subjonctif kaytsennet.";
   }else if(round==1){
    q.text="Qu'est-ce que tu souhaites vraiment ?";
    q.allCorrect=true;q.correct="sauver le centre";
    q.answers.AddRange(new string[]{
     "sauver le centre","parler sans peur",
     "rendre Hassan fier","donner une voix au quartier"});
    q.explanation="Daba goulha b subjonctif.";
   }else{
    string[][] data={
     new string[]{"Je veux que tu ___ courageux. (être)","sois","es","seras","Vouloir que plus subjonctif."},
     new string[]{"Bien que je ___ peur, je continue. (avoir)","aie","ai","aurai","Bien que plus subjonctif."},
     new string[]{"Il faut que nous ___ le centre. (sauver)","sauvions","sauvons","sauverons","Il faut que plus subjonctif."},
     new string[]{"Je suis heureux que Salma ___ la vérité. (dire)","dise","dit","dira","Émotion plus subjonctif."},
     new string[]{"Avant que Larbi ___ , parlons. (partir)","parte","part","partira","Avant que plus subjonctif."}
    };
    string[] d=data[Random.Range(0,data.Length)];
    q.text=d[0];q.correct=d[1];q.explanation=d[4];
    q.answers.AddRange(new string[]{d[1],d[2],d[3],"je ne sais pas"});
   }
  }
  FrenchDB.Shuffle(q.answers);return q;
 }
 void NextQuestion(){
  question=MakeQuestion();timer=22f;Refresh();
  questionText.text=question.text;
  for(int i=0;i<buttons.Length;i++){
   int captured=i;
   buttons[i].GetComponentInChildren<TextMeshProUGUI>().text=question.answers[i];
   buttons[i].onClick.RemoveAllListeners();
   buttons[i].onClick.AddListener(()=>Answer(question.answers[captured]));
  }
 }
 void Refresh(){
  bossText.text=current.name+"\nBoss HP: "+bossHp+
   "    Courage: "+hearts+" coeurs";
 }
 void Answer(string answer){
  bool ok=question.allCorrect||answer==question.correct;
  if(current.id=="boss_subjonctif"&&round==0)
   HassanState.I.biggestFear=answer;
  if(current.id=="boss_subjonctif"&&round==1)
   HassanState.I.biggestWish=answer;
  round++;
  if(ok){
   bossHp-=20;HassanState.I.AddCourage(3f);
   feedback.text="Très bien. "+question.explanation;
   if(current.id=="boss_conditionnel"&&ConditionnelAlternate.I)
    ConditionnelAlternate.I.RestorePiece();
  }else{
   hearts--;HassanState.I.AddFear(5f);
   feedback.text="La bonne réponse: "+question.correct+
    "\n"+question.explanation+"\nOmar: Kemmel, ma twa9efch.";
  }
  Refresh();
  if(bossHp<=0)Win();
  else if(hearts<=0)Lose();
  else Invoke(nameof(NextQuestion),1.2f);
 }
 void Win(){
  panel.SetActive(false);
  Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
  if(ConditionnelAlternate.I)ConditionnelAlternate.I.SetAlternate(false);
  LearningProfile.I.AddXP("Grammaire",180);
  HassanState.I.AddCourage(12f);
  CutscenePlayer.I.Say(current.name,current.defeatLine);
  HassanChapterManager.I.Notify(current.id);
 }
 void Lose(){
  panel.SetActive(false);
  Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
  if(ConditionnelAlternate.I)ConditionnelAlternate.I.SetAlternate(false);
  CutscenePlayer.I.Say("Bennis",
   "Une langue ne s'apprend pas avec la peur. Reviens quand tu es prêt.");
 }
}
