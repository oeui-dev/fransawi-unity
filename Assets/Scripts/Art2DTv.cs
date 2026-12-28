using UnityEngine;
using UnityEngine.UI;

namespace L7it
{
    // The cafe television: our own French news channel, built as layers so the ticker
    // crawls, the lower third changes with the story and the clock reads the game's clock.
    public class Art2DTv : MonoBehaviour
    {
        public Vector3 CafePos;
        public float CafeSide = 1f;
        public Transform Root;

        // what is on the screen, and for how long: a bulletin that cuts back to the desk
        struct Beat { public int kind; public int lower; public float secs; }
        static readonly Beat[] Bulletin =
        {
            new Beat { kind = 0, lower = 0, secs = 13f },   // the desk, wide
            new Beat { kind = 0, lower = 1, secs = 9f },    // the anchor speaks
            new Beat { kind = 1, lower = 0, secs = 11f },   // report: the tram
            new Beat { kind = 0, lower = 2, secs = 8f },
            new Beat { kind = 2, lower = 0, secs = 11f },   // report: water
            new Beat { kind = 3, lower = 0, secs = 12f },   // the weather
            new Beat { kind = 0, lower = 3, secs = 8f },
            new Beat { kind = 4, lower = 0, secs = 11f },   // report: the souk
        };

        Texture2D _desk, _weather, _rep1, _rep2, _rep3;
        Material _screen, _ticker;
        Material[] _lowers = new Material[4];
        GameObject _lowerGo, _bugGo;
        Text _clock;
        int _step;
        float _t, _clockTick;
        string _lastClock = "";

        void Start()
        {
            if (CafePos == Vector3.zero)
            {
                Art2D.Say("tv", 0, "no cafe node found, television skipped");
                enabled = false;
                return;
            }
            _desk = Art2D.Tex("TV/tv_desk");
            _weather = Art2D.Tex("TV/tv_weather");
            _rep1 = Art2D.Tex("TV/tv_report_1");
            _rep2 = Art2D.Tex("TV/tv_report_2");
            _rep3 = Art2D.Tex("TV/tv_report_3");
            if (_desk == null) { Art2D.Say("tv", 0, "tv_desk texture missing"); enabled = false; return; }

            float side = CafeSide >= 0f ? 1f : -1f;
            float x = side * (World.FacadeX + 0.255f);
            float y = 2.05f;
            float z = CafePos.z;
            float yaw = Art2D.StreetYaw(x);
            const float sw = 1.52f, sh = 0.855f;

            Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 right = rot * Vector3.right;
            Vector3 n = -(rot * Vector3.forward);          // out toward the street
            Vector3 c = new Vector3(x, y, z);

            // the set: a dark bezel behind the panel, against the cafe's back wall
            var bezel = Mats.Flat("TvBezel", new Color(0.05f, 0.05f, 0.06f), 0.35f, 0.2f);
            B.Box(Root, bezel, new Vector3(x + side * 0.035f, y, z), new Vector3(0.07f, sh + 0.11f, sw + 0.11f));
            B.Box(Root, bezel, new Vector3(x + side * 0.02f, y - sh * 0.5f - 0.06f, z),
                new Vector3(0.05f, 0.03f, 0.22f));   // a stand under it

            _screen = Art2D.Make(_desk, 0.05f, true, false, false);
            Art2D.Quad(Root, _screen, c, yaw, sw, sh);
            Art2D.Say("tv", _screen != null ? 1 : 0, "screen, lower thirds and ticker at the cafe");

            _lowers[0] = null;
            for (int i = 1; i <= 3; i++)
                _lowers[i] = Art2D.Make(Art2D.Tex("TV/tv_lowerthird_" + i), 0.05f, false, true, false);

            _lowerGo = Art2D.Quad(Root, _lowers[1], c + n * 0.004f, yaw, sw, sh);
            if (_lowerGo != null) _lowerGo.SetActive(false);

            _ticker = Art2D.Make(Art2D.Tex("TV/tv_ticker"), 0.05f, true, true, true);
            if (_ticker != null)
            {
                _ticker.mainTextureScale = new Vector2(1f / 3f, 1f);
                Art2D.Quad(Root, _ticker, c + n * 0.005f + Vector3.up * (-sh * 0.5f + 0.065f), yaw, sw, 0.13f);
            }
            var tab = Art2D.Make(Art2D.Tex("TV/tv_ticker_tab"), 0.05f, true, true, false);
            Art2D.Quad(Root, tab, c + n * 0.006f + right * (-sw * 0.5f + 0.115f) + Vector3.up * (-sh * 0.5f + 0.065f),
                yaw, 0.23f, 0.099f);

            var bug = Art2D.Make(Art2D.Tex("TV/tv_bug"), 0.05f, false, true, false);
            _bugGo = Art2D.Quad(Root, bug, c + n * 0.006f + right * (sw * 0.5f - 0.17f) + Vector3.up * (sh * 0.5f - 0.075f),
                yaw, 0.30f, 0.11f);

            // the clock: the game's own clock, not a fixed one
            var clockGo = Label(Root, "00:00", c + n * 0.007f + right * (sw * 0.5f - 0.44f) + Vector3.up * (sh * 0.5f - 0.075f),
                Quaternion.Euler(0f, yaw, 0f), 0.075f, new Color(0.97f, 0.96f, 0.93f), 0.24f);
            if (clockGo != null) _clock = clockGo.GetComponentInChildren<Text>();

            Show();
            Debug.Log("[Art2D] television at " + x.ToString("0.0") + "," + y.ToString("0.0") + "," + z.ToString("0.0"));
        }

        GameObject Label(Transform parent, string s, Vector3 pos, Quaternion rot, float h, Color color, float widthMeters)
        {
            var go = new GameObject("tvclock");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(widthMeters * 100f, h * 100f);
            rt.localScale = Vector3.one * 0.01f;
            var tgo = new GameObject("text");
            var trt = tgo.AddComponent<RectTransform>();
            trt.SetParent(rt, false);
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            var txt = tgo.AddComponent<Text>();
            txt.font = Sign.Font;
            txt.text = s;
            txt.fontSize = Mathf.Max(10, Mathf.RoundToInt(h * 100f * 0.78f));
            txt.fontStyle = FontStyle.Bold;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleRight;
            txt.raycastTarget = false;
            return go;
        }

        Texture2D CardFor(int kind)
        {
            if (kind == 1) return _rep1;
            if (kind == 2) return _rep2;
            if (kind == 3) return _weather;
            if (kind == 4) return _rep3;
            return _desk;
        }

        void Show()
        {
            Beat b = Bulletin[_step];
            var card = CardFor(b.kind);
            if (_screen != null && card != null) _screen.mainTexture = card;
            if (_lowerGo != null)
            {
                bool on = b.lower > 0 && _lowers[b.lower] != null;
                _lowerGo.SetActive(on);
                if (on) _lowerGo.GetComponent<MeshRenderer>().sharedMaterial = _lowers[b.lower];
            }
            Debug.Log("[Art2D] tv beat " + _step + " card " + b.kind);
        }

        string GameClock()
        {
            int phase = Game.State != null ? Game.State.phase : 0;
            int baseMin = phase == 0 ? 8 * 60 + 12 : (phase == 1 ? 14 * 60 + 38 : 19 * 60 + 21);
            int total = baseMin + Mathf.FloorToInt(Time.time / 2f);   // a minute every two seconds
            return string.Format("{0:00}:{1:00}", (total / 60) % 24, total % 60);
        }

        void Update()
        {
            if (_screen == null) return;
            _t += Time.deltaTime;
            if (_t >= Bulletin[_step].secs)
            {
                _t = 0f;
                _step = (_step + 1) % Bulletin.Length;
                Show();
            }
            if (_ticker != null)
                _ticker.mainTextureOffset = new Vector2((Time.time * 0.02f) % 1f, 0f);
            if (_clock != null)
            {
                _clockTick += Time.deltaTime;
                if (_clockTick > 1f)
                {
                    _clockTick = 0f;
                    string s = GameClock();
                    if (s != _lastClock) { _lastClock = s; _clock.text = s; }
                }
            }
        }
    }
}
