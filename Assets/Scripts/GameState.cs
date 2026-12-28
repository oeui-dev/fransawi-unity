using System;
using System.Collections.Generic;
using UnityEngine;

namespace L7it
{
    // Withheld: a word the wall never shows at all, gated on the whole story
    // (Ensemble never appears in the bad ending).
    public enum WordState { Learned = 0, Used = 1, Fading = 2, Lost = 3, Withheld = 4 }

    // One word on the wall. The wall is data, not a painted texture, so words can grow,
    // fade and be re-learned without touching the scene.
    [Serializable]
    public class WordEntry
    {
        public string french;
        public string darija;
        public string kind;     // verbe (red), nom (blue), adjectif (green)
        public int state;       // WordState
        public float fade;      // 0 solid .. 1 gone
        public int uses;
        public string place;    // where it first appeared
    }

    // The whole player state of the game he is designing: four language stats,
    // motivation, confidence and money (Flous, kept apart from the dirham HUD model).
    // Lathar: every event leaves exactly one trace. The finale is the sum of these.
    [Serializable]
    public class Trace
    {
        public string id;
        public string kind;     // mot, page, photo, lettre, fleur, dette, secret, erreur
        public string what;
        public string from;     // character or place that holds it
        public string eventId;  // which event produced it
    }

    // A clue as the player believes it, kept apart from what is true: the whole
    // mystery of the letter F depends on the belief being wrong.
    [Serializable]
    public class Clue
    {
        public string id;
        public string what;
        public string believedByPlayer;
        public string truth;
        public bool revealed;
    }

    // Salma (and anyone else who needs it) has four separate axes, moved by different
    // things: keeping a secret, asking before photographing, laughing with her, not at her.
    [Serializable]
    public class Relation
    {
        public string id;
        public int confiance;
        public int respect;
        public int tendresse;
        public int dahk;
    }

    [Serializable]
    public class PlayerState
    {
        public int ecoute = 12;
        public int parole = 8;
        public int lecture = 10;
        public int ecriture = 6;
        public int motivation = 55;
        public int dahk = 20;   // humour
        public int hozn = 10;   // sadness
        public int amal = 25;   // hope
        public int confiance = 25;
        public float flous = 20f;   // centimes exist: a flower costs 2.50 DH

        // The three-beat day the whole game hangs on.
        // phase: 0 = matin au centre, 1 = apres-midi dans la rue, 2 = nuit au biro
        public int day = 1;
        public int phase = 0;

        public int level = 1;               // A1 = 1
        public string chapter = "Prologue";
        public string place = "Zn9a";

        public List<WordEntry> words = new List<WordEntry>();
        public List<string> mistakes = new List<string>();
        public List<string> helped = new List<string>();
        public List<Trace> traces = new List<Trace>();
        public int wanted = 0;
        public List<Clue> clues = new List<Clue>();

        // Scene 22, the biggest switch in the game: 0 undecided, 1 bought the DELF
        // subject, 2 refused it, 3 asked who gave it. Set once, read by the ending.
        public int delfSubject = 0;

        // Characters who cannot speak any more (Fatima from scene 24) talk in writing.
        public List<string> voiceless = new List<string>();

        // A photo the player took is his (from = "Oued"); a photo someone took of him
        // is theirs (from = "Lina"). Kept apart on purpose, and so is the choice
        // not to take a picture - one relationship depends on it.
        public List<string> declinedPhotos = new List<string>();
        public List<string> askedPhotos = new List<string>();
        public List<string> photosWithoutAsking = new List<string>();
        public List<Relation> relations = new List<Relation>();

        // Flags the writing sets, one string each: met_fatima, bonjour_said, larbi_threat.
        // Saved with the rest of the player, so a scene does not forget what was said.
        public List<string> flags = new List<string>();

        public bool HasFlag(string flag)
        {
            if (string.IsNullOrEmpty(flag) || flags == null) return false;
            return flags.Contains(flag);
        }

        public void SetFlag(string flag)
        {
            if (string.IsNullOrEmpty(flag)) return;
            if (flags == null) flags = new List<string>();
            if (flags.Contains(flag)) return;
            flags.Add(flag);
            Debug.Log("[L7it] flag set: " + flag);
        }

        const string Key = "l7it.save.v1";

        public WordEntry Word(string french)
        {
            for (int i = 0; i < words.Count; i++)
                if (words[i].french == french) return words[i];
            var w = new WordEntry { french = french, state = (int)WordState.Learned, fade = 0f };
            words.Add(w);
            return w;
        }

        public void Use(string french)
        {
            var w = Word(french);
            w.state = (int)WordState.Used;
            w.fade = 0f;
            w.uses++;
            confiance = Mathf.Min(100, confiance + 2);
            parole = Mathf.Min(100, parole + 1);
            Save();
            Debug.Log("[L7it] word used: " + french + " uses=" + w.uses + " confiance=" + confiance);
        }

        public void Fade(string french)
        {
            var w = Word(french);
            if (w.state != (int)WordState.Used)
            {
                w.state = (int)WordState.Fading;
                w.fade = 1f;
            }
            Save();
            Debug.Log("[L7it] word lost: " + french);
        }

        public void AddTrace(string id, string kind, string what, string from, string eventId)
        {
            for (int i = 0; i < traces.Count; i++)
                if (traces[i].id == id) return;
            traces.Add(new Trace { id = id, kind = kind, what = what, from = from, eventId = eventId });
            Save();
            Debug.Log("[L7it] trace: " + id + " (" + kind + ") from " + from + " - " + traces.Count + " total");
        }

        public void AddClue(string id, string what, string belief, string truth)
        {
            for (int i = 0; i < clues.Count; i++)
                if (clues[i].id == id) return;
            clues.Add(new Clue { id = id, what = what, believedByPlayer = belief, truth = truth, revealed = false });
            Save();
            Debug.Log("[L7it] clue: " + id + " believed=" + belief);
        }

        // The wall loses words in bulk when a story choice takes them, not only from neglect.
        public void FadeAllWords()
        {
            for (int i = 0; i < words.Count; i++)
            {
                if (words[i].state == (int)WordState.Used)
                {
                    words[i].state = (int)WordState.Fading;
                    words[i].fade = 1f;
                }
            }
            Save();
            Debug.Log("[L7it] every wall word starts to fade");
        }

        // One query for the finale: what did this character or place end up holding?
        public List<Trace> TracesFrom(string holder)
        {
            var list = new List<Trace>();
            for (int i = 0; i < traces.Count; i++)
                if (traces[i].from == holder) list.Add(traces[i]);
            return list;
        }

        public bool HasTrace(string id)
        {
            for (int i = 0; i < traces.Count; i++)
                if (traces[i].id == id) return true;
            return false;
        }

        public Relation Rel(string id)
        {
            for (int i = 0; i < relations.Count; i++)
                if (relations[i].id == id) return relations[i];
            var r = new Relation { id = id };
            relations.Add(r);
            return r;
        }

        // Jalousie is derived, never stored: it exists only where a third party's
        // state depends on how close the player is to someone else.
        public int Jalousie(string who, string aboutWhom)
        {
            var r = Rel(aboutWhom);
            return Mathf.Clamp((r.confiance + r.tendresse) / 4, 0, 50);
        }

        public void AdvancePhase()
        {
            phase++;
            if (phase > 2) { phase = 0; day++; }
            Save();
            Debug.Log("[L7it] day " + day + " phase " + phase);
        }

        public void TakePhoto(string id, string what, string place, string eventId)
        {
            AddTrace(id, "photo", what, "Oued", eventId);
            dahk = Mathf.Min(100, dahk + 1);
            Save();
        }

        public void DeclinePhoto(string id, string why)
        {
            if (declinedPhotos.Contains(id)) return;
            declinedPhotos.Add(id);
            Save();
            Debug.Log("[L7it] did not photograph " + id + " (" + why + ")");
        }

        public bool DeclinedPhoto(string id) { return declinedPhotos.Contains(id); }

        public void Mistake(string tag)
        {
            mistakes.Add(tag);
            Save();
        }

        public void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public static PlayerState Load()
        {
            string s = PlayerPrefs.GetString(Key, "");
            if (string.IsNullOrEmpty(s)) return new PlayerState();
            try { return JsonUtility.FromJson<PlayerState>(s) ?? new PlayerState(); }
            catch { return new PlayerState(); }
        }
    }
}
