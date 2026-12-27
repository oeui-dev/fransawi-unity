using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

namespace L7it
{
    // The shell around the game: a real options screen with tabs, the way the reference build
    // has one. His design language, his four languages, and the small toggles that make a build
    // read as a product rather than a demo.
    public static class Settings
    {
        public static float brightness = 1f;
        public static float contrast = 1f;
        public static float gamma = 1f;
        public static float resolutionScale = 1f;
        public static int shadowQuality = 2;      // 0 off, 1 low, 2 medium, 3 high
        public static float viewDistance = 180f;
        public static bool postProcessing = true;
        public static bool showFps = false;
        public static bool headBob = true;
        public static bool cameraSway = true;
        public static string language = "FRANÇAIS";

        public static readonly string[] Languages = { "DARIJA", "FRANÇAIS", "ARABE", "ENGLISH" };

        const string Prefix = "l7it.set.";

        public static void Load()
        {
            brightness = PlayerPrefs.GetFloat(Prefix + "brightness", 1f);
            contrast = PlayerPrefs.GetFloat(Prefix + "contrast", 1f);
            gamma = PlayerPrefs.GetFloat(Prefix + "gamma", 1f);
            resolutionScale = PlayerPrefs.GetFloat(Prefix + "res", 1f);
            shadowQuality = PlayerPrefs.GetInt(Prefix + "shadow", 2);
            viewDistance = PlayerPrefs.GetFloat(Prefix + "view", 180f);
            postProcessing = PlayerPrefs.GetInt(Prefix + "post", 1) == 1;
            showFps = PlayerPrefs.GetInt(Prefix + "fps", 0) == 1;
            headBob = PlayerPrefs.GetInt(Prefix + "bob", 1) == 1;
            cameraSway = PlayerPrefs.GetInt(Prefix + "sway", 1) == 1;
            language = PlayerPrefs.GetString(Prefix + "lang", "FRANÇAIS");
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat(Prefix + "brightness", brightness);
            PlayerPrefs.SetFloat(Prefix + "contrast", contrast);
            PlayerPrefs.SetFloat(Prefix + "gamma", gamma);
            PlayerPrefs.SetFloat(Prefix + "res", resolutionScale);
            PlayerPrefs.SetInt(Prefix + "shadow", shadowQuality);
            PlayerPrefs.SetFloat(Prefix + "view", viewDistance);
            PlayerPrefs.SetInt(Prefix + "post", postProcessing ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "fps", showFps ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "bob", headBob ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "sway", cameraSway ? 1 : 0);
            PlayerPrefs.SetString(Prefix + "lang", language);
            PlayerPrefs.Save();
        }

        public static void Apply()
        {
            RenderSettings.ambientIntensity = Mathf.Clamp(brightness * 0.14f, 0.02f, 0.5f);   // 1.0 brightness = 0.14 ambient
            var cam = Camera.main;
            if (cam != null) cam.farClipPlane = Mathf.Clamp(viewDistance, 40f, 900f);
            switch (shadowQuality)
            {
                case 0: QualitySettings.shadows = ShadowQuality.Disable; break;
                case 1: QualitySettings.shadows = ShadowQuality.HardOnly; QualitySettings.shadowDistance = 18f; break;
                case 2: QualitySettings.shadows = ShadowQuality.All; QualitySettings.shadowDistance = 90f; break;   // 90 = the number BuildScript sets
                default: QualitySettings.shadows = ShadowQuality.All; QualitySettings.shadowDistance = 140f; break;
            }
            if (Game.Player != null)
            {
                Game.Player.HeadBob = headBob;
                Game.Player.CameraSway = cameraSway;
            }
        }
    }

    public class OptionsPanel : MonoBehaviour
    {
        public bool IsOpen { get { return _root != null && _root.gameObject.activeSelf; } }

        RectTransform _root;
        RectTransform _content;
        Text _fpsText;
        string _tab = "GRAPHIQUES";
        float _fpsAccum;
        int _fpsFrames;

        static readonly string[] Tabs = { "LANGUE", "COMMANDES", "GRAPHIQUES", "JEU" };

        public void Build()
        {
            Settings.Load();

            var p = Panel(null, "options", new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.02f, 0.03f, 0.04f, 0.96f));
            _root = p;
            Stretch(_root);

            var title = Label(_root, "OPTIONS", 44, new Color(0.98f, 0.80f, 0.32f), TextAnchor.UpperLeft, FontStyle.Bold);
            title.rectTransform.offsetMin = new Vector2(64f, -140f);
            title.rectTransform.offsetMax = new Vector2(-64f, -64f);

            // tabs down the left
            for (int i = 0; i < Tabs.Length; i++)
            {
                string tab = Tabs[i];
                var b = Button(_root, tab, new Vector2(0f, 1f), new Vector2(64f, -190f - i * 72f), new Vector2(300f, 60f), () => { _tab = tab; Refresh(); });
                b.name = "tab_" + tab;
            }

            var close = Button(_root, "RETOUR", new Vector2(1f, 0f), new Vector2(-64f, 56f), new Vector2(240f, 64f), Toggle);
            close.name = "options_close";

            _content = Panel(_root, "content", new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f));
            _content.offsetMin = new Vector2(400f, 140f);
            _content.offsetMax = new Vector2(-64f, -150f);

            _fpsText = Label(_root, "", 20, new Color(0.6f, 0.9f, 0.6f), TextAnchor.UpperRight);
            _fpsText.rectTransform.offsetMin = new Vector2(-260f, -60f);
            _fpsText.rectTransform.offsetMax = new Vector2(-24f, -20f);

            _root.gameObject.SetActive(false);
            Settings.Apply();
        }

        public void Toggle()
        {
            if (_root == null) return;
            bool open = !_root.gameObject.activeSelf;
            _root.gameObject.SetActive(open);
            if (open) Refresh();
            if (Game.Player != null) Game.Player.Frozen = open;
            if (open) Time.timeScale = 0f; else Time.timeScale = 1f;
        }

        void Update()
        {
            if (_fpsText == null || !Settings.showFps)
            {
                if (_fpsText != null && _fpsText.text != "") _fpsText.text = "";
                return;
            }
            _fpsAccum += Time.unscaledDeltaTime;
            _fpsFrames++;
            if (_fpsAccum >= 0.5f)
            {
                _fpsText.text = Mathf.RoundToInt(_fpsFrames / _fpsAccum) + " FPS";
                _fpsAccum = 0f; _fpsFrames = 0;
            }
        }

        void Clear()
        {
            if (_content == null) return;
            for (int i = _content.childCount - 1; i >= 0; i--)
                Destroy(_content.GetChild(i).gameObject);
        }

        void Refresh()
        {
            Clear();
            float y = 0f;
            switch (_tab)
            {
                case "LANGUE":
                    {
                        var note = Label(_content, "Langue de l'interface", 26, new Color(0.9f, 0.9f, 0.88f), TextAnchor.UpperLeft);
                        note.rectTransform.offsetMin = new Vector2(0f, -40f);
                        note.rectTransform.offsetMax = new Vector2(0f, 0f);
                        y = 64f;
                        for (int i = 0; i < Settings.Languages.Length; i++)
                        {
                            string lang = Settings.Languages[i];
                            var b = Button(_content, (Settings.language == lang ? "> " : "  ") + lang, new Vector2(0f, 1f), new Vector2(0f, -y), new Vector2(360f, 56f), () =>
                            {
                                Settings.language = lang; Settings.Save(); Refresh();
                            });
                            b.name = "lang_" + lang;
                            y += 64f;
                        }
                        var honest = Label(_content, "Seul le français est ecrit pour l'instant. Les autres langues changeront l'interface quand leurs textes existeront.", 20, new Color(0.7f, 0.72f, 0.75f), TextAnchor.UpperLeft);
                        honest.rectTransform.offsetMin = new Vector2(0f, -y - 90f);
                        honest.rectTransform.offsetMax = new Vector2(-200f, -y - 20f);
                        break;
                    }
                case "COMMANDES":
                    {
                        string[] lines =
                        {
                            "ZQSD / WASD  —  marcher",
                            "MAJ  —  courir",
                            "SOURIS  —  regarder",
                            "E  —  parler, lire, choisir",
                            "F  —  mode photo",
                            "1 2 3  —  les trois moments du jour",
                            "ECHAP  —  options",
                        };
                        for (int i = 0; i < lines.Length; i++)
                        {
                            var t = Label(_content, lines[i], 24, new Color(0.92f, 0.92f, 0.90f), TextAnchor.UpperLeft);
                            t.rectTransform.offsetMin = new Vector2(0f, -(i * 44f) - 40f);
                            t.rectTransform.offsetMax = new Vector2(0f, -(i * 44f));
                        }
                        break;
                    }
                case "GRAPHIQUES":
                    {
                        AddSlider("LUMINOSITÉ", 0.3f, 2f, Settings.brightness, v => { Settings.brightness = v; Settings.Apply(); });
                        AddSlider("CONTRASTE", 0.5f, 1.8f, Settings.contrast, v => { Settings.contrast = v; });
                        AddSlider("GAMMA", 0.5f, 1.8f, Settings.gamma, v => { Settings.gamma = v; });
                        AddSlider("ECHELLE DE RESOLUTION", 0.5f, 1f, Settings.resolutionScale, v =>
                        {
                            Settings.resolutionScale = v;
                            ScalableBufferManager.ResizeBuffers(v, v);
                        });
                        AddSlider("DISTANCE DE VUE", 60f, 400f, Settings.viewDistance, v => { Settings.viewDistance = v; Settings.Apply(); });
                        AddToggle("QUALITÉ DES OMBRES", Settings.shadowQuality > 0, () =>
                        {
                            Settings.shadowQuality = Settings.shadowQuality > 0 ? 0 : 2; Settings.Apply();
                        });
                        AddToggle("POST-TRAITEMENT", Settings.postProcessing, () => { Settings.postProcessing = !Settings.postProcessing; });
                        AddToggle("AFFICHER FPS", Settings.showFps, () => { Settings.showFps = !Settings.showFps; });
                        AddToggle("BALANCEMENT DE TETE", Settings.headBob, () => { Settings.headBob = !Settings.headBob; Settings.Apply(); });
                        AddToggle("MOUVEMENT DE CAMÉRA", Settings.cameraSway, () => { Settings.cameraSway = !Settings.cameraSway; Settings.Apply(); });
                        break;
                    }
                default:
                    {
                        var t = Label(_content, "L7it li Kayheder\n\nJour 1  ·  le centre, la rue, le mur", 26, new Color(0.92f, 0.92f, 0.90f), TextAnchor.UpperLeft);
                        t.rectTransform.offsetMin = new Vector2(0f, -120f);
                        t.rectTransform.offsetMax = new Vector2(0f, 0f);
                        var b = Button(_content, "REPRENDRE", new Vector2(0f, 1f), new Vector2(0f, -160f), new Vector2(300f, 60f), Toggle);
                        b.name = "resume";
                        break;
                    }
            }
            Settings.Save();
        }

        void AddSlider(string label, float min, float max, float val, UnityAction<float> cb)
        {
            float y = 40f + _sliderY;
            _sliderY += 78f;
            var t = Label(_content, label, 22, new Color(0.86f, 0.88f, 0.90f), TextAnchor.UpperLeft);
            t.rectTransform.offsetMin = new Vector2(0f, -y + 34f);
            t.rectTransform.offsetMax = new Vector2(0f, -y + 62f);
            var value = Label(_content, val.ToString("0.00"), 22, new Color(0.95f, 0.78f, 0.30f), TextAnchor.UpperRight);
            value.rectTransform.offsetMin = new Vector2(0f, -y + 34f);
            value.rectTransform.offsetMax = new Vector2(0f, -y + 62f);

            var bg = Panel(_content, "slbg_" + label, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -y), new Vector2(520f, 12f), new Color(0.20f, 0.22f, 0.25f, 1f), true);
            var fill = Panel(bg, "fill", new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(520f, 12f), new Color(0.92f, 0.70f, 0.26f, 1f));
            var handle = Panel(bg, "handle", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(26f, 26f), new Color(0.98f, 0.96f, 0.90f, 1f), true);
            var slider = bg.gameObject.AddComponent<Slider>();
            slider.minValue = min; slider.maxValue = max; slider.value = val;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            var shown = value;
            slider.onValueChanged.AddListener(v => { if (shown != null) shown.text = v.ToString("0.00"); cb(v); });
            _sliderY += 8f;
        }

        float _sliderY;

        void AddToggle(string label, bool on, UnityAction cb)
        {
            float y = 40f + _sliderY;
            _sliderY += 62f;
            var t = Label(_content, label, 22, new Color(0.86f, 0.88f, 0.90f), TextAnchor.UpperLeft);
            t.rectTransform.offsetMin = new Vector2(0f, -y + 4f);
            t.rectTransform.offsetMax = new Vector2(0f, -y + 32f);
            var b = Button(_content, on ? "OUI" : "NON", new Vector2(0f, 1f), new Vector2(360f, -y + 26f), new Vector2(110f, 40f), () => { cb(); Refresh(); });
            b.name = "toggle_" + label;
        }

        // --- small UI helpers, same look as the HUD ---
        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        static Font UIFont()
        {
            var f = Resources.Load<Font>("Fonts/Main");
            if (f == null) f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return f;
        }

        RectTransform Panel(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size, Color color, bool raycast = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent != null ? parent : transform, false);
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.pivot = new Vector2(aMin.x, aMax.y);
            rt.anchoredPosition = pos;
            if (size != Vector2.zero) rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return rt;
        }

        Text Label(Transform parent, string text, int size, Color color, TextAnchor anchor, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject("label", typeof(RectTransform), typeof(Text));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent != null ? parent : transform, false);
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, size + 12f);
            var t = go.GetComponent<Text>();
            t.font = UIFont();
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.text = text;
            return t;
        }

        Button Button(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, UnityAction action)
        {
            var rt = Panel(parent, "btn_" + label, anchor, anchor, pos, size, new Color(0.10f, 0.12f, 0.15f, 0.95f), true);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = rt.GetComponent<Image>();
            btn.onClick.AddListener(action);
            var t = Label(rt, label, 24, new Color(0.96f, 0.95f, 0.92f), TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(t.rectTransform);
            return btn;
        }
    }
}
