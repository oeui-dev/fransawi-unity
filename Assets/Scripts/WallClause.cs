using System.Collections;
using UnityEngine;

namespace L7it
{
    // The first interaction of the game, and the proof that a choice leaves a trace.
    // It puts one prompt on Fatima. The first time she asks what "ensemble" means.
    // The second time she remembers what the player answered, because the answer is a trace.
    // Nothing here is placed by hand: it finds Fatima where the cast spawned her.
    public class WallClause : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (UnityEngine.Object.FindFirstObjectByType<WallClause>() != null) return;
            var go = new GameObject("WallClause");
            go.AddComponent<WallClause>();
            Debug.Log("[L7it] wall clause boot");
        }

        void Start()
        {
            StartCoroutine(Install());
        }

        IEnumerator Install()
        {
            // The cast is spawned in the first frames; wait for Fatima before giving up on her.
            GameObject fatima = null;
            for (int i = 0; i < 120 && fatima == null; i++)
            {
                fatima = GameObject.Find("Cast_fatima");
                if (fatima == null) yield return null;
            }

            Vector3 at;
            if (fatima != null) at = fatima.transform.position;
            else
            {
                at = new Vector3(7.2f, 0.2f, -43f);   // Fatima's stall, from World.cs
                Debug.LogWarning("[L7it] wall clause: Cast_fatima not found, using the stall position");
            }

            var go = new GameObject("FatimaParle");
            go.transform.position = at;
            var it = go.AddComponent<Interactable>();
            it.Title = "Fatima";
            it.Body = "Elle t'attend derrière ses fleurs, et elle regarde le mur.";
            it.ReadLabel = "PARLER";
            it.Radius = 3.4f;
            it.OnRead = Talk;
            Game.Interactables.Add(it);

            Debug.Log("[L7it] wall clause prompt installed at " + at.x.ToString("0.00") + "," +
                      at.y.ToString("0.00") + "," + at.z.ToString("0.00"));
        }

        void Talk()
        {
            if (Game.State == null) return;

            string id;
            if (Game.State.HasTrace("ensemble-avec-les-autres")) id = "fatima-rappel";
            else if (HasAnyAnswer()) id = "fatima-rappel-faux";
            else id = "le-mur-ensemble";

            Debug.Log("[L7it] wall clause talk -> " + id);
            DialogueFrench.I.StartDialogue(id, null);
        }

        static bool HasAnyAnswer()
        {
            return Game.State.HasTrace("ensemble-en-meme-temps")
                || Game.State.HasTrace("ensemble-pas-seul")
                || Game.State.HasTrace("ensemble-je-ne-sais-pas");
        }
    }
}
