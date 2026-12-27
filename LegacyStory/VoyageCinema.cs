using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class VoyageCinema:MonoBehaviour{
 public static VoyageCinema I;
 public GameObject panel;public TextMeshProUGUI titleText,bodyText,feedback;
 public Button[] buttons;public AudioSource audioSource;
 public Transform player,parisSpawn,returnSpawn;
 public Transform[] parisSpots;
 string mode;int step,score;float timer;
 void Awake(){I=this;panel.SetActive(false);}
 public void StartMode(string newMode){
  mode=newMode;step=0;score=0;panel.SetActive(true);
  Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
  if(mode=="paris"&&parisSpawn)Teleport(parisSpawn);
  ShowStep();
 }
 void Teleport(Transform target){
  CharacterController cc=player.GetComponent<CharacterController>();
  if(cc)cc.enabled=false;
  player.position=target.position;player.rotation=target.rotation;
  if(cc)cc.enabled=true;
 }
 void Update(){
  if(!panel.activeSelf)return;
  if(mode=="doublage"||mode=="festival"){
   timer-=Time.deltaTime;
   if(timer<=0f)Answer("__timeout__");
  }
 }
 void ShowStep(){
  feedback.text="Score: "+score;
  if(mode=="port")PortStep();
  else if(mode=="paris")ParisStep();
  else DoublageStep();
 }
 void Choice(string title,string body,string correct,string a,string b,string c){
  titleText.text=title;bodyText.text=body;timer=12f;
  List<string> answers=new List<string>{correct,a,b,c};
  FrenchDB.Shuffle(answers);
  for(int i=0;i<buttons.Length;i++){
   int captured=i;
   buttons[i].GetComponentInChildren<TextMeshProUGUI>().text=answers[i];
   buttons[i].onClick.RemoveAllListeners();
   buttons[i].onClick.AddListener(()=>Answer(answers[captured]));
  }
  bodyText.text+="\n__CORRECT__"+correct;
 }
 string CorrectAnswer(){
  string marker="__CORRECT__";
  int i=bodyText.text.IndexOf(marker);
  return bodyText.text.Substring(i+marker.Length);
 }
 void PortStep(){
  if(step==0)Choice("Port: Québec",
   "J'ai stationné mon char près du dépanneur.",
   "Garé ma voiture près du magasin","Mangeyt tonobil","Chrit dar","Sefet lettre");
  else if(step==1)Choice("Port: Belgique",
   "Ça coûte nonante dirhams.",
   "90 dirhams","19 dirhams","900 dirhams","9 dirhams");
  else if(step==2)Choice("Port: Marseille",
   "Peuchère, il fait une chaleur terrible.",
   "Expression de pitié, il fait très chaud","Il pleut","Le train part","Je suis riche");
  else if(step==3)Choice("Port: voyageur",
   "On arrive tôt, si Dieu le veut, on prendra le train.",
   "Ghadi nwselou bekri w nakhdou tran","Ma ghadi nsafrouch","Tran tba3","Centre tsedd");
  else CompleteMode();
 }
 void ParisStep(){
  if(step<parisSpots.Length&&parisSpots[step])Teleport(parisSpots[step]);
  if(step==0)Choice("Paris, jour 1: café",
   "Serveur: Vous désirez ?",
   "Je voudrais un café, s'il vous plaît.","Je suis un café.","Donne café vite.","La gare mange.");
  else if(step==1)Choice("Paris, jour 2: métro",
   "Excusez-moi, pour aller au musée ?",
   "Prenez la ligne 4, direction Porte de Clignancourt.","Le musée dort.","Je suis le métro.","Hier demain.");
  else if(step==2)Choice("Paris, jour 3: rencontre",
   "Tu parles français avec un accent du Maroc, c'est beau.",
   "Merci, j'ai appris dans mon quartier.","Non, je ne parle pas.","Mon accent est une erreur.","Je veux rentrer sans parler.");
  else CompleteMode();
 }
 void DoublageStep(){
  bool festival=mode=="festival";
  if(step==0)Choice(festival?"Festival":"Cinéma doublage",
   "Scene: héros kaychouf darou ghadi tetba3. Goul ligne s7i7a bzerba.",
   "Je ne laisserai pas vendre cette maison.","Je mange la maison.","Hier je demain.","La maison parle anglais.");
  else if(step==1)Choice(festival?"Festival":"Cinéma doublage",
   "Scene: sahbou khayef yghlat.",
   "Parle, même si tu te trompes.","Tais-toi pour toujours.","La peur enseigne.","Ne parle jamais.");
  else if(step==2)Choice(festival?"Festival":"Cinéma doublage",
   "Scene: ostad kayrje3.",
   "Une langue ne s'apprend pas avec la peur.","Une langue vit dans un coffre.","Les livres suffisent.","Le silence gagne.");
  else if(step==3)Choice(festival?"Festival":"Cinéma doublage",
   "Scene: jomhour kaytsenna lkhitab.",
   "Notre quartier a une voix.","Notre quartier doit se taire.","Je vends le centre.","Personne ne parle ici.");
  else if(step==4)Choice(festival?"Festival":"Cinéma doublage",
   "Scene lakhra bla sous titres.",
   "Elle vit dans la bouche des gens qui osent la parler.",
   "Elle vit dans un tiroir fermé.","Elle meurt si on parle.","Elle appartient au directeur.");
  else CompleteMode();
 }
 void Answer(string answer){
  string correct=CorrectAnswer();
  bodyText.text=bodyText.text.Replace("\n__CORRECT__"+correct,"");
  bool ok=answer==correct;
  if(ok){score++;feedback.text="Très bien.";}
  else feedback.text="La bonne réponse: "+correct;
  if(mode=="paris"&&CalendarDeadline.I)CalendarDeadline.I.AdvanceDays(1);
  step++;Invoke(nameof(ShowStep),1f);
 }
 void CompleteMode(){
  panel.SetActive(false);
  Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
  bool success=score>=3;
  if(mode=="paris"&&returnSpawn)Teleport(returnSpawn);
  if(!success){
   CutscenePlayer.I.Say("Nta","Ma kemmeltch mzyan. N3awed men be3d.");
   return;
  }
  if(mode=="port"){
   HassanState.I.AddRegister(false,10f);
   LearningProfile.I.AddXP("Ecoute",150);
   HassanChapterManager.I.Notify("port_accents");
  }else if(mode=="paris"){
   HassanState.I.AddRegister(false,12f);HassanState.I.AddCourage(12f);
   LearningProfile.I.AddXP("Oral",220);
   HassanChapterManager.I.Notify("paris_trip");
  }else if(mode=="doublage"){
   LearningProfile.I.AddXP("Oral",160);
   HassanChapterManager.I.Notify("cinema_doublage");
  }else{
   LearningProfile.I.AddXP("Oral",240);
   HassanState.I.territoryFrancophone=
    Mathf.Min(100f,HassanState.I.territoryFrancophone+12f);
   HassanChapterManager.I.Notify("festival_film");
  }
 }
}
