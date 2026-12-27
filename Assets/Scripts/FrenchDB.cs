using System.Collections.Generic;
using UnityEngine;

namespace L7it
{
    // One French word, as the game meets it: heard from a person, in a place, at a level.
    // Written to Assets/Resources/FrenchDB.json and loaded once at boot.
    [System.Serializable]
    public class WordData
    {
        public string id;
        public string fr;
        public string article;      // le, la, les, l', or "" for a verb, an adjective, an expression
        public string darija;
        public string ar;           // Arabic script, for documents and signs only
        public string level;        // A1, A2, B1, B2
        public string category;     // commerce, cafe, rue, ecole, administration, sante, travail, famille, temps, verbe, expression
        public string example_fr;
        public string example_darija;
        public string speaker;      // who said it in the game
        public string place;        // where it was heard
        public string audio;        // key of the sound file
        public string register;     // poli, neutre, soutenu, argot, vide
        public string door;         // the door this word opens, if it is a golden word
        public int verbGroup;       // 1, 2, 3, or 0 if not a verb

        public string Full
        {
            get
            {
                if (string.IsNullOrEmpty(article)) return fr;
                if (article == "l'") return "l'" + fr;
                return article + " " + fr;
            }
        }
    }

    // The word database. One JSON file, one index per level and per category, no ScriptableObject
    // per word and no database: 600 words do not need either.
    public static class FrenchDB
    {
        static List<WordData> _all;
        static Dictionary<string, List<WordData>> _byLevel;
        static Dictionary<string, WordData> _byId;
        static readonly List<string> _recent = new List<string>();
        static readonly System.Random _rng = new System.Random();

        public static bool Loaded { get { return _all != null; } }
        public static int Count { get { return _all == null ? 0 : _all.Count; } }

        public static void Load()
        {
            if (_all != null) return;

            _all = new List<WordData>();
            _byLevel = new Dictionary<string, List<WordData>>();
            _byId = new Dictionary<string, WordData>();

            var asset = Resources.Load<TextAsset>("FrenchDB");
            if (asset == null)
            {
                Debug.LogWarning("[L7it] FrenchDB.json is missing from Assets/Resources - the words are empty");
                return;
            }

            // JsonUtility cannot read a bare array, so the file wraps it: { "words": [ ... ] }
            var file = JsonUtility.FromJson<WordFile>(asset.text);
            if (file == null || file.words == null)
            {
                Debug.LogWarning("[L7it] FrenchDB.json did not parse");
                return;
            }

            for (int i = 0; i < file.words.Length; i++)
            {
                var w = file.words[i];
                if (w == null || string.IsNullOrEmpty(w.fr)) continue;
                if (string.IsNullOrEmpty(w.level)) w.level = "A2";
                _all.Add(w);

                List<WordData> bucket;
                if (!_byLevel.TryGetValue(w.level, out bucket))
                {
                    bucket = new List<WordData>();
                    _byLevel[w.level] = bucket;
                }
                bucket.Add(w);

                if (!string.IsNullOrEmpty(w.id)) _byId[w.id] = w;
            }

            Debug.Log("[L7it] FrenchDB loaded " + _all.Count + " words, A1=" + LevelCount("A1")
                      + " A2=" + LevelCount("A2") + " B1=" + LevelCount("B1") + " B2=" + LevelCount("B2"));
        }

        [System.Serializable]
        class WordFile { public WordData[] words; }

        public static int LevelCount(string level)
        {
            if (_byLevel == null || level == null) return 0;
            List<WordData> b;
            return _byLevel.TryGetValue(level, out b) ? b.Count : 0;
        }

        public static WordData ById(string id)
        {
            if (_byId == null || string.IsNullOrEmpty(id)) return null;
            WordData w;
            return _byId.TryGetValue(id, out w) ? w : null;
        }

        public static List<WordData> All
        {
            get
            {
                if (_all == null) Load();
                return _all;
            }
        }

        // The pool a question draws its wrong answers from: same level, same category when that
        // still leaves enough words to fill three options, the whole list as a last resort.
        public static List<WordData> Pool(string level, string category)
        {
            if (_all == null) Load();
            var outp = new List<WordData>();
            if (_all == null) return outp;
            for (int i = 0; i < _all.Count; i++)
            {
                var w = _all[i];
                if (w == null) continue;
                if (!string.IsNullOrEmpty(level) && w.level != level) continue;
                if (!string.IsNullOrEmpty(category) && w.category != category) continue;
                outp.Add(w);
            }
            if (outp.Count < 4 && !string.IsNullOrEmpty(category)) return Pool(level, null);
            return outp;
        }

        // Never null, never the same word twice in a row, and falls back to A2 when the level is
        // unknown - a missing level must not stop a scene.
        public static WordData RandomWord(string level)
        {
            if (_all == null) Load();
            if (_all == null || _all.Count == 0) return null;

            List<WordData> bucket;
            if (level == null || !_byLevel.TryGetValue(level, out bucket) || bucket.Count == 0)
            {
                if (!_byLevel.TryGetValue("A2", out bucket) || bucket.Count == 0) bucket = _all;
            }

            for (int attempt = 0; attempt < 12; attempt++)
            {
                var w = bucket[_rng.Next(bucket.Count)];
                if (w == null) continue;
                if (_recent.Contains(w.id)) continue;
                Remember(w);
                return w;
            }

            var fallback = bucket[_rng.Next(bucket.Count)];
            Remember(fallback);
            return fallback;
        }

        static void Remember(WordData w)
        {
            if (w == null || string.IsNullOrEmpty(w.id)) return;
            _recent.Add(w.id);
            while (_recent.Count > 10) _recent.RemoveAt(0);
        }

        public static void Shuffle(List<string> list)
        {
            if (list == null) return;
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                var tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }

        public static void Shuffle(List<int> list)
        {
            if (list == null) return;
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                var tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }
    }
}
