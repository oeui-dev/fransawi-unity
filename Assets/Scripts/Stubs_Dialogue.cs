using System;
using System.Collections.Generic;
using UnityEngine;

// STUB LAYER. DialogueFrench is referenced by ObjectiveTrigger (StartDialogue),
// by the translation toggle (showTranslation) and by a reflection call that reads its
// "nodes" field as Dictionary<string,DialogueNode>. His class body was never pasted,
// so this keeps those calls compiling and makes dialogue triggers finish immediately.
public class DialogueNode
{
    public string id = "", speaker = "", text = "", translation = "";
    public List<string> choices = new List<string>();
}

public class DialogueFrench : MonoBehaviour
{
    public static DialogueFrench I;
    public bool showTranslation;
    public Dictionary<string, DialogueNode> nodes = new Dictionary<string, DialogueNode>();

    void Awake() { if (I == null) I = this; }

    public void StartDialogue(string dialogueId, Action onDone)
    {
        Debug.Log("[stub] DialogueFrench.StartDialogue: " + dialogueId);
        if (onDone != null) onDone();
    }
}
