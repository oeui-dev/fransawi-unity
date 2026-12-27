using System.Collections.Generic;
using UnityEngine;

namespace L7it
{
    // Every prop that changes across the story is a state machine with named states: not a bool,
    // not a rebuild. A scene sets the state it needs, a capture can force any state for a frame,
    // and the prop's own geometry is built once with every state present.
    public class StoryProp
    {
        public string id;
        public string[] states;
        public GameObject[] roots;
        public int current = -1;

        public bool Has(string state)
        {
            for (int i = 0; i < states.Length; i++) if (states[i] == state) return true;
            return false;
        }

        public int IndexOf(string state)
        {
            for (int i = 0; i < states.Length; i++) if (states[i] == state) return i;
            return -1;
        }

        public void Apply(int i)
        {
            if (i < 0 || i >= states.Length) return;
            for (int k = 0; k < roots.Length; k++)
            {
                if (roots[k] == null) continue;
                roots[k].SetActive(k == i);
            }
            current = i;
            Debug.Log("[L7it] prop " + id + " = " + states[i] + " (" + i + "/" + (states.Length - 1) + ")");
        }
    }

    public static class StoryProps
    {
        static readonly Dictionary<string, StoryProp> _all = new Dictionary<string, StoryProp>();

        // Register a prop with its state names and one root object per state, in the same order.
        // A null root is allowed: that state is "nothing visible".
        public static StoryProp Register(string id, string[] states, GameObject[] roots)
        {
            var p = new StoryProp();
            p.id = id;
            p.states = states;
            p.roots = roots;
            _all[id] = p;
            if (states.Length != roots.Length)
                Debug.LogWarning("[L7it] prop " + id + " has " + states.Length + " states but " + roots.Length + " roots");
            return p;
        }

        public static StoryProp Get(string id)
        {
            StoryProp p;
            return _all.TryGetValue(id, out p) ? p : null;
        }

        public static void Set(string id, string state)
        {
            var p = Get(id);
            if (p == null) { Debug.LogWarning("[L7it] no prop named " + id); return; }
            int i = p.IndexOf(state);
            if (i < 0) { Debug.LogWarning("[L7it] prop " + id + " has no state " + state); return; }
            p.Apply(i);
        }

        public static void SetIndex(string id, int index)
        {
            var p = Get(id);
            if (p == null) { Debug.LogWarning("[L7it] no prop named " + id); return; }
            p.Apply(index);
        }

        public static int Count { get { return _all.Count; } }

        // Capture route, so a frame of any state can be taken without a rebuild or a key press:
        // ?prop=enseigne:2&prop=page:1 . Called once at boot; harmless when there is no query.
        public static void ForceFromUrl()
        {
            string url = Application.absoluteURL;
            if (string.IsNullOrEmpty(url)) return;
            int q = url.IndexOf('?');
            if (q < 0) return;
            string query = url.Substring(q + 1);
            string[] parts = query.Split('&');
            int forced = 0;
            for (int i = 0; i < parts.Length; i++)
            {
                if (!parts[i].StartsWith("prop=")) continue;
                string body = parts[i].Substring(5);
                int colon = body.LastIndexOf(':');
                if (colon <= 0) continue;
                string id = body.Substring(0, colon);
                string val = body.Substring(colon + 1);
                var p = Get(id);
                if (p == null) { Debug.LogWarning("[L7it] url prop " + id + " is not registered"); continue; }
                int idx;
                if (int.TryParse(val, out idx)) p.Apply(idx);
                else p.Apply(p.IndexOf(val));
                forced++;
            }
            if (forced > 0) Debug.Log("[L7it] url forced " + forced + " prop state(s), props=" + _all.Count);
        }
    }

    // The one prop in the game whose change is physical: the tôle over the cafe sign falls.
    // This does the fall and nothing else - the sound is the audio agent's, the trigger is the
    // scene's. It also hands the same object back for the Rebelle ending, where the plate hangs
    // on the back-room wall as a trophy.
    public class FallsWhenTold : MonoBehaviour
    {
        public bool dropped;
        Rigidbody _rb;

        public void Drop()
        {
            if (dropped) return;
            dropped = true;
            _rb = gameObject.GetComponent<Rigidbody>();
            if (_rb == null) _rb = gameObject.AddComponent<Rigidbody>();
            _rb.isKinematic = false;
            _rb.useGravity = true;
            _rb.mass = 2.5f;
            // Unity 6 renamed these: drag and angularDrag are gone, linear and angular damping.
            _rb.linearDamping = 0.05f;
            _rb.angularDamping = 0.1f;
            // Four screws let go at once: a small outward push, so it leaves the wall instead of
            // sliding down it.
            var away = transform.forward;
            _rb.AddForce(away * 0.6f + Vector3.up * 0.15f, ForceMode.VelocityChange);
            _rb.AddTorque(transform.right * 0.4f, ForceMode.VelocityChange);
            Debug.Log("[L7it] prop tôle dropped at " + transform.position.ToString("F2"));
        }

        public void Hang(Transform where, Vector3 localPos)
        {
            dropped = false;
            _rb = gameObject.GetComponent<Rigidbody>();
            if (_rb != null) { _rb.isKinematic = true; _rb.useGravity = false; }
            transform.SetParent(where, false);
            transform.localPosition = localPos;
            transform.localRotation = Quaternion.identity;
            Debug.Log("[L7it] prop tôle hung on " + where.name + " at " + localPos.ToString("F2"));
        }
    }
}
