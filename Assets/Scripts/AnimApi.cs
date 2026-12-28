using UnityEngine;

namespace L7it
{
    // The handle the story, dialogue and quest systems use, so a line of French drives a performance
    // instead of a mouth moving on its own. Every call is safe on a character with no animator.
    public static class AnimApi
    {
        public static void Talk(GameObject who, bool on)
        {
            SetBool(who, "talking", on);
        }

        public static void Sit(GameObject who, bool on)
        {
            SetBool(who, "sit", on);
        }

        public static void Crouch(GameObject who, bool on)
        {
            SetBool(who, "crouch", on);
        }

        public static void Interact(GameObject who)
        {
            var a = AnimatorOf(who);
            if (a == null) return;
            if (Has(a, "interact")) a.SetTrigger("interact");
        }

        // Plays a written beat: "larbi_turn_to_player", "fatima_offer_flower", "baker_lift_head"...
        public static void Beat(GameObject who, string beat, Transform target)
        {
            if (who == null) return;
            var b = who.GetComponent<ScriptedBeat>();
            if (b != null) b.Play(beat, target);
        }

        public static void LookAt(GameObject who, Transform target)
        {
            if (who == null) return;
            var f = who.GetComponent<FaceRig>();
            if (f != null) f.LookAt(target);
        }

        // Hold a prop: the marker transform is where the hand goes. right=false holds with the left hand.
        public static void Hold(GameObject who, bool right, Transform target, float weight)
        {
            if (who == null) return;
            var h = who.GetComponent<HandIK>();
            if (h == null) return;
            h.Hold(right, target, weight);
        }

        static void SetBool(GameObject who, string param, bool value)
        {
            var a = AnimatorOf(who);
            if (a == null) return;
            if (Has(a, param)) a.SetBool(param, value);
        }

        static Animator AnimatorOf(GameObject who)
        {
            if (who == null) return null;
            var a = who.GetComponent<Animator>();
            if (a == null) a = who.GetComponentInChildren<Animator>();
            return a;
        }

        static bool Has(Animator a, string name)
        {
            if (a == null) return false;
            var ps = a.parameters;
            for (int i = 0; i < ps.Length; i++) if (ps[i].name == name) return true;
            return false;
        }
    }
}
