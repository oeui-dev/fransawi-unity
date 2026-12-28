using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace L7it
{
    // The scene that carries the writer's work. Data lives in Assets/Resources/Dialogues/<id>.json,
    // one file per scene, and nothing here invents a word: the text, the register and the effects
    // all come from the file. The callback runs exactly once, whatever ends the scene.
    public class DialogueFrench : MonoBehaviour
    {
        static DialogueFrench _i;

        public static DialogueFrench I
        {
            get
            {
                if (_i == null)
                {
                    var go = new GameObject("DialogueFrench");
                    _i = go.AddComponent<DialogueFrench>();
                }
                return _i;
            }
        }

        [Serializable]
        public class Choice
        {
            public string text;
            public string register;
            public string requires;
            public string effect;
            public string[] reply;
            public string next;
        }

        [Serializable]
        public class Stage
        {
            public string id;
            public string[] lines;
            public Choice[] choices;
            public string effect;
            public string next;
        }

        [Serializable]
        public class Exit
        {
            public string effect;
        }

        [Serializable]
        public class Scene
        {
            public string id;
            public string place;
            public string speaker;
            public string register;
            public float timer;
            public string[] lines;
            public Choice[] choices;
            public Choice silence;
            public Stage[] stages;
            public Exit exit;
        }

        // Who the camera frames while the scene plays. Set before StartDialogue when the caller knows.
        public Transform Focus;

        // Every register the player has spoken in, and every value an effect set. Kept here until the
        // story classes that consume them exist (HassanState, Chapitre2State).
        public readonly Dictionary<string, int> Registers = new Dictionary<string, int>();
        public readonly Dictionary<string, float> Values = new Dictionary<string, float>();

        public bool IsOpen { get { return _open; } }
        public string CurrentId { get { return _scene != null ? _scene.id : ""; } }

        Scene _scene;
        Action _onDone;
        bool _open, _finished, _choosing;
        List<string> _queue = new List<string>();
        List<Choice> _choices = new List<Choice>();
        Choice _silence;
        string _stagePending;
        float _timer, _timerLeft;

        Canvas _canvas;
        GameObject _dim, _card;
        Text _name, _body, _timerText, _place;
        Button[] _btns = new Button[5];
        Text[] _btnText = new Text[5];
        Button _continue;

        void Awake() { if (_i == null) _i = this; }

        // ------------------------------------------------------------------ public

        public void StartDialogue(string dialogueId, Action onDone)
        {
            if (string.IsNullOrEmpty(dialogueId))
            {
                Debug.LogWarning("[L7it] dialogue called with no id");
                if (onDone != null) onDone();
                return;
            }
            if (_open) Finish();

            var asset = Resources.Load<TextAsset>("Dialogues/" + dialogueId);
            if (asset == null)
            {
                Debug.LogError("[L7it] dialogue missing: Resources/Dialogues/" + dialogueId + ".json");
                if (onDone != null) onDone();
                return;
            }

            var scene = JsonUtility.FromJson<Scene>(asset.text);
            if (scene == null || (scene.lines == null && scene.choices == null))
            {
                Debug.LogError("[L7it] dialogue did not parse: " + dialogueId);
                if (onDone != null) onDone();
                return;
            }

            EnsureUi();

            _scene = scene;
            _onDone = onDone;
            _open = true;
            _finished = false;
            _choosing = false;
            _choices = new List<Choice>();
            _silence = scene.silence;
            _stagePending = null;
            _timer = Mathf.Max(0f, scene.timer);
            _timerLeft = _timer;
            _queue = new List<string>();
            if (scene.lines != null) _queue.AddRange(scene.lines);

            _place.text = string.IsNullOrEmpty(scene.place) ? "" : scene.place;
            _dim.SetActive(true);
            _card.SetActive(true);
            _timerText.gameObject.SetActive(false);

            Time.timeScale = 0f;
            if (Game.Player != null && Focus != null) Game.Player.Focus(Focus);

            Debug.Log("[L7it] dialogue open " + scene.id + " place=" + scene.place + " register=" + scene.register
                      + " lines=" + (scene.lines == null ? 0 : scene.lines.Length)
                      + " choices=" + (scene.choices == null ? 0 : scene.choices.Length)
                      + " timer=" + _timer.ToString("0"));

            ShowNextLine();
        }

        public void Finish()
        {
            if (_finished) return;
            _finished = true;
            _open = false;
            _choosing = false;

            if (_dim != null) _dim.SetActive(false);
            if (_card != null) _card.SetActive(false);

            Time.timeScale = 1f;
            if (Game.Player != null) Game.Player.Clear();

            var scene = _scene;
            if (scene != null && scene.exit != null) ApplyEffect(scene.exit.effect);

            var cb = _onDone;
            _onDone = null;
            _scene = null;
            _queue.Clear();
            _choices.Clear();

            Debug.Log("[L7it] dialogue close " + (scene != null ? scene.id : "?"));
            if (cb == null) return;
            try { cb(); }
            catch (Exception e) { Debug.LogError("[L7it] dialogue callback threw: " + e.Message); }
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
                Debug.LogWarning("[L7it] dialogue destroyed while open");
                if (cb != null) cb();
            }
            if (_i == this) _i = null;
        }

        // ------------------------------------------------------------------ loop

        void Update()
        {
            if (!_open) return;

            if (_choosing && _timer > 0f)
            {
                _timerLeft -= Time.unscaledDeltaTime;
                _timerText.text = Mathf.Max(0f, _timerLeft).ToString("0.0");
                if (_timerLeft <= 0f)
                {
                    Debug.Log("[L7it] dialogue timer ran out, the silence is the answer");
                    Choose(-1);
                    return;
                }
            }

            if (_choosing) return;

            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                Advance();
        }

        void Advance()
        {
            if (!_open || _choosing) return;
            ShowNextLine();
        }

        // ------------------------------------------------------------------ lines

        void ShowNextLine()
        {
            if (!_open) return;

            if (_queue.Count > 0)
            {
                var line = _queue[0];
                _queue.RemoveAt(0);
                SetLine(line);
                ShowChoices(false);
                if (_continue != null) _continue.gameObject.SetActive(true);
                return;
            }

            if (!string.IsNullOrEmpty(_stagePending))
            {
                var id = _stagePending;
                _stagePending = null;
                EnterStage(id);
                return;
            }

            if (_choices != null && _choices.Count > 0)
            {
                ShowChoices(true);
                return;
            }

            Finish();
        }

        void EnterStage(string id)
        {
            var stages = _scene != null ? _scene.stages : null;
            if (stages != null)
            {
                for (int i = 0; i < stages.Length; i++)
                {
                    if (stages[i] == null || stages[i].id != id) continue;
                    ApplyEffect(stages[i].effect);
                    _choices = new List<Choice>();
                    if (stages[i].choices != null) _choices.AddRange(stages[i].choices);
                    _stagePending = stages[i].next;
                    if (stages[i].lines != null) _queue.AddRange(stages[i].lines);
                    ShowNextLine();
                    return;
                }
            }
            Debug.LogWarning("[L7it] dialogue stage not found: " + id);
            Finish();
        }

        void SetLine(string line)
        {
            string who = _scene != null ? _scene.speaker : "";
            string text = line;
            int bar = line.IndexOf('|');
            if (bar > 0)
            {
                who = line.Substring(0, bar);
                text = line.Substring(bar + 1);
            }
            _name.text = who;
            _body.text = text;
        }

        // ------------------------------------------------------------------ choices

        void ShowChoices(bool on)
        {
            for (int i = 0; i < _btns.Length; i++) if (_btns[i] != null) _btns[i].gameObject.SetActive(false);
            if (!on)
            {
                _choosing = false;
                if (_timerText != null) _timerText.gameObject.SetActive(false);
                return;
            }

            _choosing = true;
            if (_continue != null) _continue.gameObject.SetActive(false);

            int slot = 0;
            for (int i = 0; i < _choices.Count && slot < 4; i++)
            {
                var c = _choices[i];
                if (c == null) continue;
                bool locked = !string.IsNullOrEmpty(c.requires) && !Met(c.requires);
                string label = c.text;
                if (locked) label = c.text + "   (il te manque : " + c.requires + ")";
                SetButton(slot, label, locked, i);
                slot++;
            }
            // The silence is always there, last, and it is a choice like any other.
            SetButton(slot, "...", false, -1);

            if (_timer > 0f)
            {
                _timerLeft = _timer;
                _timerText.gameObject.SetActive(true);
                _timerText.text = _timer.ToString("0.0");
            }

            Debug.Log("[L7it] dialogue choices " + (_scene != null ? _scene.id : "?") + " shown=" + (slot + 1));
        }

        void SetButton(int slot, string label, bool locked, int index)
        {
            var b = _btns[slot];
            if (b == null) return;
            b.gameObject.SetActive(true);
            UiKit.Grey(b, locked);
            if (_btnText[slot] != null) _btnText[slot].text = label;
            int captured = index;
            b.onClick.RemoveAllListeners();
            b.onClick.AddListener(() => Choose(captured));
        }

        static bool Met(string requires)
        {
            if (string.IsNullOrEmpty(requires)) return true;
            // Trace, flag, used-word, relation and day conditions are answered by StoryBridge.
            // Anything it does not recognise falls through to the old word rule below.
            bool known;
            bool met = StoryBridge.Met(requires, out known);
            if (known) return met;
            var p = LearningProfile.I;
            if (p != null && p.HasWord(requires)) return true;
            return FrenchDB.ById(requires) != null;
        }

        void Choose(int index)
        {
            if (!_open || !_choosing) return;

            Choice ch = index < 0 ? _silence : _choices[index];
            if (ch == null)
            {
                Debug.LogWarning("[L7it] dialogue choice missing at " + index);
                Finish();
                return;
            }
            if (!string.IsNullOrEmpty(ch.requires) && !Met(ch.requires)) return;

            _choosing = false;
            _choices = new List<Choice>();
            _timerLeft = 0f;
            if (_timerText != null) _timerText.gameObject.SetActive(false);

            if (!string.IsNullOrEmpty(ch.register))
            {
                int n;
                Registers.TryGetValue(ch.register, out n);
                Registers[ch.register] = n + 1;
            }

            Debug.Log("[L7it] dialogue choice " + (_scene != null ? _scene.id : "?") + " -> " + ch.text
                      + " register=" + ch.register);

            ApplyEffect(ch.effect);

            _stagePending = ch.next;
            _queue.Clear();
            if (ch.reply != null) _queue.AddRange(ch.reply);
            ShowNextLine();
        }

        // ------------------------------------------------------------------ effects

        // [FLAG:met_fatima] [XP:Oral:20] [REL:Omar:+8] [REL:Omar:respect:+4] [ARGENT:-1.2] [WORD:je_voudrais]
        // Anything else is stored as a value under its own name, so the writing never needs code.
        void ApplyEffect(string effect)
        {
            if (string.IsNullOrEmpty(effect)) return;
            int i = 0;
            while (i < effect.Length)
            {
                int a = effect.IndexOf('[', i);
                if (a < 0) break;
                int b = effect.IndexOf(']', a);
                if (b < 0) break;
                string token = effect.Substring(a + 1, b - a - 1);
                i = b + 1;
                var parts = token.Split(':');
                if (parts.Length < 2) continue;

                string kind = parts[0].Trim().ToUpperInvariant();
                switch (kind)
                {
                    case "FLAG":
                        if (Game.State != null) Game.State.SetFlag(parts[1]);
                        break;
                    case "XP":
                        if (parts.Length >= 3)
                        {
                            float amount = Parse(parts[2]);
                            var p = LearningProfile.I;
                            if (p != null) p.AddXP(parts[1], amount);
                        }
                        break;
                    case "REL":
                        if (parts.Length == 3) Relation(parts[1], "confiance", Parse(parts[2]));
                        else if (parts.Length >= 4) Relation(parts[1], parts[2], Parse(parts[3]));
                        break;
                    case "ARGENT":
                        if (Game.State != null) Game.State.flous += Parse(parts[1]);
                        break;
                    case "WORD":
                        {
                            var p = LearningProfile.I;
                            if (p != null) p.AddCollected(parts[1]);
                        }
                        break;
                    // [TRACE:id:kind:what:from:eventId] and [USE:mot] come from StoryBridge, so the
                    // writing can leave a trace and move the word counter without touching code.
                    case "TRACE":
                        StoryBridge.Trace(parts);
                        break;
                    case "USE":
                        StoryBridge.Use(parts.Length >= 2 ? parts[1] : null);
                        break;
                    default:
                        {
                            float v = Parse(parts[parts.Length - 1]);
                            Values[kind.ToLowerInvariant()] = v;
                            break;
                        }
                }
                Debug.Log("[L7it] dialogue effect " + token);
            }
        }

        static void Relation(string who, string field, float amount)
        {
            if (Game.State == null) return;
            var r = Game.State.Rel(who);
            if (r == null) return;
            int n = Mathf.RoundToInt(amount);
            if (field == "respect") r.respect += n;
            else if (field == "tendresse") r.tendresse += n;
            else if (field == "dahk") r.dahk += n;
            else r.confiance += n;
        }

        static float Parse(string s)
        {
            float v;
            return float.TryParse(s, System.Globalization.NumberStyles.Float,
                                  System.Globalization.CultureInfo.InvariantCulture, out v) ? v : 0f;
        }

        // ------------------------------------------------------------------ the panel

        void EnsureUi()
        {
            if (_canvas != null) return;
            UiKit.EnsureEventSystem();
            _canvas = UiKit.NewCanvas("DialogueCanvas", 45);

            var dim = UiKit.Panel(_canvas.transform, "dim", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                                  new Vector2(4000f, 2400f), new Color(0f, 0f, 0f, 0.42f), true);
            _dim = dim.gameObject;

            var card = UiKit.Panel(_canvas.transform, "card", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f),
                                   new Vector2(1400f, 620f), new Color(0.03f, 0.04f, 0.05f, 0.95f));
            _card = card.gameObject;

            _name = UiKit.Label(card, "", 38, new Color(0.98f, 0.80f, 0.32f), TextAnchor.UpperLeft, FontStyle.Bold);
            _name.rectTransform.offsetMin = new Vector2(44f, 548f);
            _name.rectTransform.offsetMax = new Vector2(-44f, -18f);

            _place = UiKit.Label(card, "", 22, new Color(0.72f, 0.70f, 0.64f), TextAnchor.UpperRight);
            _place.rectTransform.offsetMin = new Vector2(44f, 548f);
            _place.rectTransform.offsetMax = new Vector2(-44f, -24f);

            _timerText = UiKit.Label(card, "", 30, new Color(0.98f, 0.80f, 0.32f), TextAnchor.UpperRight, FontStyle.Bold);
            _timerText.rectTransform.offsetMin = new Vector2(44f, 500f);
            _timerText.rectTransform.offsetMax = new Vector2(-44f, -60f);
            _timerText.gameObject.SetActive(false);

            _body = UiKit.Label(card, "", 30, new Color(0.95f, 0.94f, 0.90f), TextAnchor.UpperLeft);
            _body.rectTransform.offsetMin = new Vector2(44f, 70f);
            _body.rectTransform.offsetMax = new Vector2(-44f, -76f);
            _body.lineSpacing = 1.15f;

            for (int i = 0; i < 5; i++)
            {
                float y = 24f + i * 72f;
                var b = UiKit.Btn(card, "", new Vector2(0.5f, 0f), new Vector2(0f, y), new Vector2(1310f, 62f), null);
                _btns[i] = b;
                _btnText[i] = b.GetComponentInChildren<Text>();
                b.gameObject.SetActive(false);
            }

            _continue = UiKit.Btn(card, "CONTINUER", new Vector2(1f, 0f), new Vector2(-24f, 24f), new Vector2(260f, 58f), Advance);
            _continue.gameObject.SetActive(false);

            _dim.SetActive(false);
            _card.SetActive(false);
        }
    }
}
