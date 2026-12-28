using System.Collections.Generic;
using UnityEngine;

namespace L7it
{
    // What Oued knows, what he can do, and what he has in his pocket. This is the spine the
    // economy, the notebook and the DELF all read from.
    //
    // Money is earned by USING French to a person, never by reciting it: the wage is paid on a
    // word said in a real situation, capped per day, and spent on ordinary life - bread, a coffee,
    // the tram. `flous` is a float because the prices need centimes.
    public class LearningProfile : MonoBehaviour
    {
        // Lazy accessor: the spec found fourteen singletons that were never instantiated, so every
        // X.I was null on first use. This one creates itself instead of waiting to be placed.
        static LearningProfile _i;
        public static LearningProfile I
        {
            get
            {
                if (_i == null)
                {
                    var go = new GameObject("LearningProfile");
                    _i = go.AddComponent<LearningProfile>();
                }
                return _i;
            }
        }

        public int currentDay;
        public float energy = 100f;
        public float concentration = 100f;

        // Vocabulaire, Grammaire, Oral, Lecture, Ecoute
        public Dictionary<string, float> xp = new Dictionary<string, float>();

        // The golden words that became permanent, in the order they were said.
        public List<string> collected = new List<string>();

        // The pocket.
        public float flous;

        // Per-word wage: what the quarter pays for a word used in a real situation, before the
        // day's cap. Set from the narrative agent's scale; see GOLDEN_WORDS.md.
        public static float WageFor(string level)
        {
            switch (level)
            {
                case "A0": return 5f;
                case "A1": return 3f;
                case "A2": return 4f;
                case "B1": return 6f;
                case "B2": return 8f;
                default: return 3f;
            }
        }

        // The cap per day, so the player cannot find a loop and break the economy.
        public static float DailyCap(string niveau)
        {
            switch (niveau)
            {
                case "A2": return 40f;
                case "B1": return 60f;
                case "B2": return 80f;
                default: return 25f;
            }
        }

        public float earnedToday;

        // A0 0, A1 600, A2 1800, B1 4200, B2 8000, on the sum of the five skills.
        public string Niveau
        {
            get
            {
                float total = TotalXP;
                if (total >= 8000f) return "B2";
                if (total >= 4200f) return "B1";
                if (total >= 1800f) return "A2";
                if (total >= 600f) return "A1";
                return "A0";
            }
        }

        public float TotalXP
        {
            get
            {
                float t = 0f;
                foreach (var kv in xp) t += kv.Value;
                return t;
            }
        }

        void Awake()
        {
            _i = this;
            if (xp == null) xp = new Dictionary<string, float>();
            if (collected == null) collected = new List<string>();
            Load();
        }

        static readonly string[] Skills = { "Vocabulaire", "Grammaire", "Oral", "Lecture", "Ecoute" };

        // An unknown skill is ignored rather than thrown: a typo in a scene must not stop the game.
        public void AddXP(string skill, float amount)
        {
            if (string.IsNullOrEmpty(skill) || amount == 0f) return;
            bool known = false;
            for (int i = 0; i < Skills.Length; i++) if (Skills[i] == skill) { known = true; break; }
            if (!known)
            {
                Debug.LogWarning("[L7it] AddXP with an unknown skill: " + skill);
                return;
            }
            float cur;
            xp.TryGetValue(skill, out cur);
            xp[skill] = cur + amount;
        }

        public float XP(string skill)
        {
            float v;
            return xp != null && skill != null && xp.TryGetValue(skill, out v) ? v : 0f;
        }

        // Idempotent: a word collected twice is one word.
        public void AddCollected(string wordId)
        {
            if (string.IsNullOrEmpty(wordId)) return;
            if (collected.Contains(wordId)) return;
            collected.Add(wordId);
        }

        public bool HasWord(string wordId)
        {
            return !string.IsNullOrEmpty(wordId) && collected.Contains(wordId);
        }

        // Pays for a word actually used on a person. Returns what was actually paid, which is 0
        // once the day's cap is reached - the caller can show the silence rather than a coin.
        public float PayForWord(string level)
        {
            float wage = WageFor(level);
            float cap = DailyCap(Niveau);
            float room = cap - earnedToday;
            if (room <= 0f) return 0f;
            float paid = Mathf.Min(wage, room);
            earnedToday += paid;
            flous += paid;
            return paid;
        }

        public void AdvanceDay()
        {
            currentDay++;
            energy = 100f;
            concentration = Mathf.Min(100f, concentration + 20f);
            earnedToday = 0f;
            Save();
        }

        // One key, one JSON blob. The notebook, the calendar and the exam all read from here.
        [System.Serializable]
        class SaveData
        {
            public int day;
            public float energy;
            public float concentration;
            public float flous;
            public float earnedToday;
            public string[] xpKeys;
            public float[] xpValues;
            public string[] collected;
        }

        public void Save()
        {
            var d = new SaveData();
            d.day = currentDay;
            d.energy = energy;
            d.concentration = concentration;
            d.flous = flous;
            d.earnedToday = earnedToday;

            var keys = new List<string>();
            var vals = new List<float>();
            foreach (var kv in xp) { keys.Add(kv.Key); vals.Add(kv.Value); }
            d.xpKeys = keys.ToArray();
            d.xpValues = vals.ToArray();
            d.collected = collected.ToArray();

            PlayerPrefs.SetString("fransawi.save", JsonUtility.ToJson(d));
            PlayerPrefs.Save();
        }

        public void Load()
        {
            var raw = PlayerPrefs.GetString("fransawi.save", "");
            if (string.IsNullOrEmpty(raw)) return;
            var d = JsonUtility.FromJson<SaveData>(raw);
            if (d == null) return;

            currentDay = d.day;
            energy = d.energy > 0f ? d.energy : 100f;
            concentration = d.concentration > 0f ? d.concentration : 100f;
            flous = d.flous;
            earnedToday = d.earnedToday;

            xp.Clear();
            if (d.xpKeys != null && d.xpValues != null)
                for (int i = 0; i < d.xpKeys.Length && i < d.xpValues.Length; i++)
                    xp[d.xpKeys[i]] = d.xpValues[i];

            collected.Clear();
            if (d.collected != null)
                for (int i = 0; i < d.collected.Length; i++) AddCollected(d.collected[i]);

            Debug.Log("[L7it] profile loaded: day=" + currentDay + " niveau=" + Niveau + " flous=" + flous.ToString("0.00")
                      + " words=" + collected.Count);
        }
    }
}
