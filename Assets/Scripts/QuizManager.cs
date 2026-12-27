using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace L7it
{
    // The question that pays for a word. One contract matters more than the rest: the callback
    // runs exactly once, on every path - right, wrong, timeout, Escape, or the panel closed by
    // something else. Callers wait on it with WaitUntil, so a miss hangs the scene for good.
    public class QuizManager : MonoBehaviour
    {
        static QuizManager _i;

        public static QuizManager I
        {
            get
            {
                if (_i == null)
                {
                    var go = new GameObject("QuizManager");
                    _i = go.AddComponent<QuizManager>();
                }
                return _i;
            }
        }

        public bool IsOpen { get { return _open; } }

        WordData _word;
        Action<bool> _onDone;
        bool _open, _answered, _finished, _ok;
        float _t, _limit, _closeAt;
        string _type;

        Canvas _canvas;
        GameObject _dim, _card;
        Text _prompt, _timer, _correction;
        Button[] _btns = new Button[4];
        Text[] _btnText = new Text[4];
        Button _continue;
        string[] _opts = new string[4];
        int _correct;

        void Awake() { if (_i == null) _i = this; }

        // ------------------------------------------------------------------ public

        public void ShowQuiz(WordData mot, Action<bool> onDone)
        {
            if (mot == null)
            {
                Debug.LogWarning("[L7it] quiz called with no word - handing straight back");
                if (onDone != null) onDone(false);
                return;
            }

            // Two questions at once is a caller bug. Close the old one so neither caller waits for ever.
            if (_open) Finish(false);

            EnsureUi();

            _word = mot;
            _onDone = onDone;
            _open = true;
            _answered = false;
            _finished = false;
            _ok = false;
            _t = 0f;
            _limit = LimitFor(mot.level);
            _opts = new string[4];

            BuildQuestion(mot);

            _dim.SetActive(true);
            _card.SetActive(true);
            _prompt.gameObject.SetActive(true);
            _timer.gameObject.SetActive(true);
            _timer.text = _limit.ToString("0.0");
            _correction.gameObject.SetActive(false);
            _continue.gameObject.SetActive(false);
            for (int i = 0; i < 4; i++)
            {
                if (_btns[i] == null) continue;
                bool on = !string.IsNullOrEmpty(_opts[i]);
                _btns[i].gameObject.SetActive(on);
                UiKit.Grey(_btns[i], false);
                if (on) _btnText[i].text = _opts[i];
            }

            Time.timeScale = 0f;
            if (Game.Player != null) Game.Player.Clear();

            int count = 0;
            for (int i = 0; i < 4; i++) if (!string.IsNullOrEmpty(_opts[i])) count++;
            Debug.Log("[L7it] quiz open word=" + mot.id + " level=" + mot.level + " type=" + _type
                      + " options=" + count + " chrono=" + _limit.ToString("0"));
        }

        // Idempotent. Every path out of a question comes through here.
        public void Finish(bool ok)
        {
            if (_finished) return;
            _finished = true;
            _open = false;
            _answered = false;

            if (_dim != null) _dim.SetActive(false);
            if (_card != null) _card.SetActive(false);

            Time.timeScale = 1f;

            var cb = _onDone;
            _onDone = null;
            _word = null;

            Debug.Log("[L7it] quiz close ok=" + ok);
            if (cb == null) return;
            try { cb(ok); }
            catch (Exception e) { Debug.LogError("[L7it] quiz callback threw: " + e.Message); }
        }

        // ------------------------------------------------------------------ loop

        void Update()
        {
            if (!_open) return;

            if (!_answered)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) { Debug.Log("[L7it] quiz skip: escape"); Answer(-1); return; }
                _t += Time.unscaledDeltaTime;
                if (_timer != null) _timer.text = Mathf.Max(0f, _limit - _t).ToString("0.0");
                if (_t >= _limit) { Debug.Log("[L7it] quiz skip: time out"); Answer(-1); }
                return;
            }

            if (_ok && Time.unscaledTime >= _closeAt) { Finish(true); return; }
            if (!_ok && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
                Finish(false);
        }

        void OnDestroy()
        {
            if (_open)
            {
                Time.timeScale = 1f;
                var cb = _onDone;
                _onDone = null;
                _open = false;
                _finished = true;
                Debug.LogWarning("[L7it] quiz destroyed while open - handing back false");
                if (cb != null) cb(false);
            }
            if (_i == this) _i = null;
        }

        void Pick(int i) { Answer(i); }

        void Answer(int index)
        {
            if (!_open || _answered) return;
            _answered = true;
            _ok = index >= 0 && index == _correct;
            _closeAt = Time.unscaledTime + 0.7f;

            for (int i = 0; i < 4; i++) if (_btns[i] != null) _btns[i].gameObject.SetActive(false);
            if (_timer != null) _timer.gameObject.SetActive(false);

            _prompt.gameObject.SetActive(false);
            _correction.gameObject.SetActive(true);
            _correction.text = CorrectionText(_ok);
            if (_continue != null) _continue.gameObject.SetActive(!_ok);

            Debug.Log("[L7it] quiz answer word=" + (_word != null ? _word.id : "?") + " pick=" + index
                      + " correct=" + _correct + " ok=" + _ok + " t=" + _t.ToString("0.0"));

            if (_word != null)
            {
                if (_ok)
                {
                    var p = LearningProfile.I;
                    if (p != null) p.AddCollected(_word.id);
                }
                else if (Game.State != null && Game.State.mistakes != null && !Game.State.mistakes.Contains(_word.id))
                {
                    Game.State.mistakes.Add(_word.id);
                }
            }
        }

        // ------------------------------------------------------------------ the question

        static float LimitFor(string level)
        {
            if (level == "A1") return 20f;
            if (level == "A2") return 18f;
            if (level == "B1") return 15f;
            return 12f;
        }

        static string TypeFor(WordData w)
        {
            string level = string.IsNullOrEmpty(w.level) ? "A2" : w.level;
            if (level == "A2" && !string.IsNullOrEmpty(w.article)) return "article";
            if (level == "B1" && !string.IsNullOrEmpty(w.example_fr) && !string.IsNullOrEmpty(w.fr) && w.example_fr.Contains(w.fr)) return "trou";
            if (level == "B2" && !string.IsNullOrEmpty(w.example_darija)) return "phrase";
            return "sens";
        }

        void BuildQuestion(WordData w)
        {
            _type = TypeFor(w);
            string correct;
            var distractors = new List<string>();

            if (_type == "article")
            {
                correct = w.article;
                var arts = new List<string> { "le", "la", "les", "l'" };
                for (int i = 0; i < arts.Count; i++) if (arts[i] != correct) distractors.Add(arts[i]);
                _prompt.text = "Quel article ?\n\n" + w.fr;
            }
            else if (_type == "trou")
            {
                correct = w.fr;
                distractors = Distractors(w, correct, "fr");
                _prompt.text = "Complète la phrase.\n\n" + w.example_fr.Replace(w.fr, "______");
            }
            else if (_type == "phrase")
            {
                correct = w.example_darija;
                distractors = Distractors(w, correct, "example_darija");
                _prompt.text = "Tu entends :\n\n« " + w.example_fr + " »\n\nQue veut dire cette phrase ?";
            }
            else
            {
                correct = string.IsNullOrEmpty(w.darija) ? w.example_darija : w.darija;
                if (string.IsNullOrEmpty(correct)) correct = w.fr;
                distractors = Distractors(w, correct, "darija");
                _prompt.text = "Que veut dire « " + w.Full + " » ?";
            }

            if (string.IsNullOrEmpty(correct))
            {
                correct = w.fr;
                Debug.LogWarning("[L7it] quiz: no answer text for " + w.id + " - using the French word");
            }

            var all = new List<string>();
            all.Add(correct);
            for (int i = 0; i < distractors.Count && all.Count < 4; i++)
            {
                var d = distractors[i];
                if (string.IsNullOrEmpty(d) || d == correct || all.Contains(d)) continue;
                all.Add(d);
            }
            if (all.Count < 4) Debug.LogWarning("[L7it] quiz: only " + all.Count + " options for " + w.id + " (the word list is short)");

            FrenchDB.Shuffle(all);
            _correct = all.IndexOf(correct);
            for (int i = 0; i < all.Count && i < 4; i++) _opts[i] = all[i];
        }

        List<string> Distractors(WordData w, string correct, string field)
        {
            var outp = new List<string>();
            AddFrom(FrenchDB.Pool(w.level, w.category), field, correct, outp);
            if (outp.Count < 3) AddFrom(FrenchDB.Pool(w.level, null), field, correct, outp);
            if (outp.Count < 3) AddFrom(FrenchDB.Pool(null, null), field, correct, outp);
            return outp;
        }

        static void AddFrom(List<WordData> pool, string field, string correct, List<string> outp)
        {
            if (pool == null) return;
            for (int i = 0; i < pool.Count && outp.Count < 3; i++)
            {
                var x = pool[i];
                if (x == null) continue;
                string v;
                if (field == "fr") v = x.fr;
                else if (field == "darija") v = string.IsNullOrEmpty(x.darija) ? x.example_darija : x.darija;
                else v = x.example_darija;
                if (string.IsNullOrEmpty(v) || v == correct || outp.Contains(v)) continue;
                outp.Add(v);
            }
        }

        // No red cross. A wrong answer shows the word where it was heard, then gives the hand back.
        string CorrectionText(bool ok)
        {
            if (_word == null) return "";
            string s = ok ? "Bien." : "Le mot juste :";
            s += "\n\n" + _word.Full;
            if (!string.IsNullOrEmpty(_word.darija)) s += "  ·  " + _word.darija;
            if (!string.IsNullOrEmpty(_word.example_fr))
            {
                s += "\n\n« " + _word.example_fr + " »";
                string who = _word.speaker;
                if (!string.IsNullOrEmpty(_word.place)) who = string.IsNullOrEmpty(who) ? _word.place : who + ", " + _word.place;
                if (!string.IsNullOrEmpty(who)) s += "\n— " + who;
            }
            if (string.IsNullOrEmpty(_word.example_fr)) s += "\n\n" + _word.example_darija;
            return s;
        }

        // ------------------------------------------------------------------ the panel

        void EnsureUi()
        {
            if (_canvas != null) return;
            UiKit.EnsureEventSystem();
            _canvas = UiKit.NewCanvas("QuizCanvas", 40);

            var dim = UiKit.Panel(_canvas.transform, "dim", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                                  new Vector2(4000f, 2400f), new Color(0f, 0f, 0f, 0.60f), true);
            _dim = dim.gameObject;

            var card = UiKit.Panel(_canvas.transform, "card", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -60f),
                                   new Vector2(1180f, 640f), new Color(0.05f, 0.06f, 0.07f, 0.97f));
            _card = card.gameObject;

            _prompt = UiKit.Label(card, "", 34, new Color(0.96f, 0.95f, 0.90f), TextAnchor.UpperLeft);
            _prompt.rectTransform.offsetMin = new Vector2(48f, 300f);
            _prompt.rectTransform.offsetMax = new Vector2(-48f, -46f);
            _prompt.lineSpacing = 1.1f;

            _timer = UiKit.Label(card, "", 30, new Color(0.98f, 0.80f, 0.32f), TextAnchor.UpperRight, FontStyle.Bold);
            _timer.rectTransform.offsetMin = new Vector2(48f, 560f);
            _timer.rectTransform.offsetMax = new Vector2(-48f, -18f);

            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                float x = (i % 2 == 0) ? -292f : 292f;
                float y = (i < 2) ? 156f : 46f;
                var b = UiKit.Btn(card, "", new Vector2(0.5f, 0f), new Vector2(x, y), new Vector2(548f, 92f), () => Pick(idx));
                _btns[i] = b;
                _btnText[i] = b.GetComponentInChildren<Text>();
            }

            _correction = UiKit.Label(card, "", 32, new Color(0.95f, 0.94f, 0.90f), TextAnchor.UpperLeft);
            _correction.rectTransform.offsetMin = new Vector2(48f, 120f);
            _correction.rectTransform.offsetMax = new Vector2(-48f, -40f);
            _correction.lineSpacing = 1.12f;
            _correction.gameObject.SetActive(false);

            _continue = UiKit.Btn(card, "CONTINUER", new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(340f, 66f), () => Finish(_ok));
            _continue.gameObject.SetActive(false);

            _dim.SetActive(false);
            _card.SetActive(false);
        }
    }
}
