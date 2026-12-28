using UnityEngine;
using UnityEngine.UI;

namespace L7it
{
    // THE STREET WALL (distinct from WallClause.cs, which is Fatima and the dialogue).
    // The street wall has two layers. On top, the one word in gold. Under it, painted in the wall's
    // own value so it reads at nothing from the street, the whole clause - which comes back at
    // readability 4 and is the last image of the game: at six in the morning the words turn gold
    // one by one, and the last one does not, because the street copy carries « ensemble » as part
    // of the sentence and that word is the one that waits to be said with him.
    //
    // Per word, not per layer: one UI Text with rich-text colour tags, rewritten as the light
    // moves. That is a string rebuild per step, not an object per word, so it costs nothing.
    public class StreetWallClause : MonoBehaviour
    {
        // The writer's sentence, exact, four lines, with its enjambment: « elle vit » closes the
        // second line and runs into the third. The street copy ends on « ensemble. » - the word the
        // courtyard copy keeps as Fatima's chalk signature instead.
        public static readonly string[] Lines = new string[]
        {
            "Une langue ne vit pas",
            "dans les livres, elle vit",
            "dans la bouche des gens",
            "qui osent la parler ensemble.",
        };

        public Text text;
        public int Level;                 // 0..4, the readability domain
        public bool DawnGold;
        public bool DeuxVoix;             // the trace that lets the last word turn too

        int _lit = -1;                    // how many words are gold
        int _wordCount;

        static readonly string Hidden = "8F7D6E";    // the wall's own value: painted over
        static readonly string Readable = "EBE0B0";
        static readonly string Gold = "FFD142";

        public static string Sentence { get { return string.Join(" ", Lines); } }

        // The count comes from the text, never from a number in the code: if the writer adds a word
        // the last word has to move with it, or the shot breaks silently.
        void Awake()
        {
            _wordCount = Sentence.Split(' ').Length;
            _clean = new string[_wordCount];
            var raw = Sentence.Split(' ');
            for (int i = 0; i < raw.Length; i++)
                _clean[i] = raw[i].TrimEnd('.', ',', ';', ':', '!', '?');
        }

        string[] _clean;

        public void SetLevel(int level)
        {
            Level = Mathf.Clamp(level, 0, 4);
            Apply();
            Debug.Log("[L7it] wall clause level=" + Level + " shown=" + (Level >= 4)
                + " dawn=" + DawnGold + " last=" + LastLit() + " words=" + _wordCount);
        }

        public void SetDeuxVoix(bool on)
        {
            DeuxVoix = on;
            Apply();
            Debug.Log("[L7it] wall clause deux-voix=" + on + " last=" + LastLit());
        }

        // Six o'clock: the words go gold one by one and the last one waits.
        public void Dawn()
        {
            DawnGold = true;
            StopAllCoroutines();
            StartCoroutine(TurnOneByOne());
        }

        System.Collections.IEnumerator TurnOneByOne()
        {
            int last = DeuxVoix ? _wordCount : _wordCount - 1;
            for (int n = 1; n <= last; n++)
            {
                _lit = n;
                Render();
                yield return new WaitForSeconds(0.12f);
            }
            Debug.Log("[L7it] wall clause dawn done lit=" + _lit + "/" + _wordCount + " last=" + LastLit());
        }

        // The dark word is "ensemble", not "ensemble." - a full stop inside the lit token reads as a
        // typo in the last shot of the game.
        public bool LastLit() { return DeuxVoix; }

        void Apply()
        {
            if (DawnGold) return;                    // the coroutine owns the render once dawn runs
            _lit = Level >= 4 ? _wordCount : -1;     // before the scene, the whole clause is painted
            Render();
        }

        void Render()
        {
            if (text == null) return;
            var sb = new System.Text.StringBuilder();
            int w = 0;
            for (int l = 0; l < Lines.Length; l++)
            {
                var words = Lines[l].Split(' ');
                for (int i = 0; i < words.Length; i++)
                {
                    string c = (Level >= 4 || DawnGold) ? (w < _lit ? Gold : Hidden) : Hidden;
                    if (Level < 4 && !DawnGold) c = Hidden;
                    sb.Append("<color=#").Append(c).Append(">").Append(words[i]).Append("</color>");
                    w++;
                    if (i < words.Length - 1) sb.Append(' ');
                }
                if (l < Lines.Length - 1) sb.Append('\n');
            }
            text.text = sb.ToString();
        }

        public void Verify()
        {
            Debug.Log("[L7it] wall clause lines=" + Lines.Length + " words=" + _wordCount
                + " longest=" + Longest() + " chars");
        }

        static int Longest()
        {
            int m = 0;
            for (int i = 0; i < Lines.Length; i++) if (Lines[i].Length > m) m = Lines[i].Length;
            return m;
        }
    }
}
