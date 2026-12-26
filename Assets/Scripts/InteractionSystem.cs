using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class InteractionSystem:MonoBehaviour{
 public TextMeshProUGUI prompt; Camera cam;
 void Awake(){cam=Camera.main;}
 void Update(){
  RaycastHit hit; IInteractable it=null; NPCBrain npc=null;
  if(Physics.Raycast(cam.transform.position,cam.transform.forward,out hit,3.4f)){
   it=hit.collider.GetComponentInParent<IInteractable>();
   npc=hit.collider.GetComponentInParent<NPCBrain>();
  }
  if(prompt)prompt.text = npc!=null
   ?"[G] Salam    [R] Stafaz    "+npc.npcName+" : "+npc.job
   :(it!=null?"[E] "+it.Prompt:"");
  if(it!=null&&Input.GetKeyDown(KeyCode.E))it.Interact();
  if(npc!=null&&Input.GetKeyDown(KeyCode.G))npc.Greet();
  if(npc!=null&&Input.GetKeyDown(KeyCode.R))npc.Antagonize();
 }
}
