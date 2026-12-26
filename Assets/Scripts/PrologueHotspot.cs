using System;
using UnityEngine;

// Small interactable the Prologue bootstrap puts on the key, the desk, the
// tableau and the letter: it just forwards Interact() to a callback.
public class PrologueHotspot : MonoBehaviour, IInteractable
{
    public string promptText = "Interagir";
    public System.Action onInteract;

    public string Prompt { get { return promptText; } }
    public void Interact() { if (onInteract != null) onInteract(); }
}
