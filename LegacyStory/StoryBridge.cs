using UnityEngine;

namespace L7it
{
    // The two things a dialogue could not do: leave a trace behind it, and read one back later.
    // Nothing here invents content. It turns a token written in a dialogue file into a trace in
    // Game.State, and a "requires" string into a yes or a no. The writing stays in the JSON.
    public static class StoryBridge
    {
        // [TRACE:id:kind:what:from:eventId] - the token that makes "every event leaves a trace" true.
        public static void Trace(string[] parts)
        {
            if (Game.State == null) return;
            if (parts == null || parts.Length < 6)
            {
                Debug.LogWarning("[L7it] TRACE needs id:kind:what:from:eventId, got " +
                                 (parts == null ? "null" : string.Join(":", parts)));
                return;
            }
            Game.State.AddTrace(parts[1], parts[2], parts[3], parts[4], parts[5]);
        }

        // [USE:ensemble] - the player has used the word on purpose, in the world, to somebody.
        // This is the only thing that moves the word counter: not reading it, not being told it.
        public static void Use(string word)
        {
            if (string.IsNullOrEmpty(word)) return;
            if (Game.State != null) Game.State.Use(word);
            var p = LearningProfile.I;
            if (p != null) p.AddCollected(word);
            Debug.Log("[L7it] word used on purpose: " + word);
        }

        // A "requires" string the writing can use:
        //   trace:ensemble-avec-les-autres      flag:enseigne-tombee
        //   used:ensemble                       word:je_voudrais
        //   conf:salma:60      respect:salma:40      day:30
        // Several separated by ',' must all hold. Several separated by '|' : any of them.
        // A bare word with no colon is read as a trace id, because that is the common case.
        // known=false means: this is not a condition I understand, so the caller keeps its old rule.
        public static bool Met(string requires, out bool known)
        {
            known = false;
            if (string.IsNullOrEmpty(requires)) return true;

            string[] groups = requires.Split('|');
            for (int g = 0; g < groups.Length; g++)
            {
                string[] atoms = groups[g].Split(',');
                bool allKnown = true;
                bool allMet = true;
                for (int a = 0; a < atoms.Length; a++)
                {
                    bool k;
                    bool m = Atom(atoms[a].Trim(), out k);
                    if (!k) allKnown = false;
                    if (!m) allMet = false;
                }
                if (allKnown) known = true;
                if (allMet) return true;
            }
            return false;
        }

        static bool Atom(string s, out bool known)
        {
            known = false;
            if (string.IsNullOrEmpty(s)) return false;

            int c = s.IndexOf(':');
            if (c < 0)
            {
                known = true;
                return Game.State != null && Game.State.HasTrace(s);
            }

            string kind = s.Substring(0, c).Trim().ToLowerInvariant();
            string rest = s.Substring(c + 1).Trim();

            switch (kind)
            {
                case "trace":
                    known = true;
                    return Game.State != null && Game.State.HasTrace(rest);

                case "flag":
                    known = true;
                    return Game.State != null && Game.State.HasFlag(rest);

                case "word":
                    known = true;
                    {
                        var p = LearningProfile.I;
                        return p != null && p.HasWord(rest);
                    }

                case "used":
                    known = true;
                    return UsedAtLeast(rest, 1);

                case "conf":
                case "respect":
                    return Axis(kind, rest, out known);

                case "day":
                    {
                        int d;
                        if (!int.TryParse(rest, out d)) return false;
                        known = true;
                        return Game.State != null && Game.State.day >= d;
                    }
            }
            return false;
        }

        static bool UsedAtLeast(string word, int n)
        {
            if (Game.State == null || Game.State.words == null) return false;
            for (int i = 0; i < Game.State.words.Count; i++)
            {
                var w = Game.State.words[i];
                if (w != null && w.french == word) return w.uses >= n;
            }
            return false;
        }

        static bool Axis(string kind, string rest, out bool known)
        {
            known = false;
            int second = rest.IndexOf(':');
            if (second < 0) return false;
            string who = rest.Substring(0, second).Trim();
            int n;
            if (!int.TryParse(rest.Substring(second + 1).Trim(), out n)) return false;
            known = true;
            if (Game.State == null) return false;
            var r = Game.State.Rel(who);
            if (r == null) return false;
            return kind == "conf" ? r.confiance >= n : r.respect >= n;
        }
    }
}
