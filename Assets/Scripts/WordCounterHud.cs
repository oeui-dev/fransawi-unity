using UnityEngine;
using UnityEngine.UI;

namespace L7it
{
    // The one number that moves all year: how many words the player has actually used on somebody.
    // Not a score, not XP, not an experience bar. A count of words, and how far B2 still is.
    // It reads Game.State.words, so a word counts the moment [USE:...] fires in a dialogue.
    public class WordCounterHud : MonoBehaviour
    {
        public static WordCounterHud I;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            var go = new GameObject("WordCounterHud");
            go.AddComponent<WordCounterHud>();
        }

        public const int Target = 300;   // the golden words the year is measured in

        Text _count;
        Text _level;
        int _shown = -1;
        float _tick;

        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            Build();
        }

        void Build()
        {
            UiKit.EnsureEventSystem();
            var canvas = UiKit.NewCanvas("WordCounterCanvas", 21);
            var rt = UiKit.Panel(canvas.transform, "counter", new Vector2(1f, 1f), new Vector2(1f, 1f),
                                 new Vector2(-24f, -96f), new Vector2(360f, 84f), new Color(0f, 0f, 0f, 0f));

            _count = UiKit.Label(rt, "", 26, new Color(0.98f, 0.80f, 0.32f), TextAnchor.UpperRight, FontStyle.Bold);
            _count.rectTransform.offsetMin = new Vector2(0f, 40f);
            _count.rectTransform.offsetMax = new Vector2(0f, 0f);

            _level = UiKit.Label(rt, "", 20, new Color(0.78f, 0.76f, 0.70f), TextAnchor.UpperRight);
            _level.rectTransform.offsetMin = new Vector2(0f, 8f);
            _level.rectTransform.offsetMax = new Vector2(0f, -40f);

            Refresh(true);
        }

        void Update()
        {
            _tick += Time.unscaledDeltaTime;
            if (_tick < 0.4f) return;
            _tick = 0f;
            Refresh(false);
        }

        public void Refresh(bool force)
        {
            int used = UsedWords();
            if (!force && used == _shown) return;
            _shown = used;

            if (_count != null) _count.text = "mots employés " + used + " / " + Target;

            string niveau = "";
            var p = LearningProfile.I;
            if (p != null)
            {
                niveau = p.Niveau;
                if (!string.IsNullOrEmpty(niveau)) niveau = "niveau " + niveau;
            }
            if (_level != null) _level.text = niveau;

            Debug.Log("[L7it] word counter used=" + used + "/" + Target + " level=" + niveau);
        }

        public static int UsedWords()
        {
            if (Game.State == null || Game.State.words == null) return 0;
            int n = 0;
            for (int i = 0; i < Game.State.words.Count; i++)
            {
                var w = Game.State.words[i];
                if (w != null && w.uses > 0) n++;
            }
            return n;
        }
    }
}
