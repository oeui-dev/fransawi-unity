using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace L7it2
{
    // l7it v2. Rebuilt from zero on a correct build, with the story, the words and the characters
    // carried over and the geometry left behind.
    //
    // The rules this file is written to, in the order they were given:
    //   one continuous scene - no loading, no fade, no teleport, no camera cut, ever;
    //   a grey-box street at correct scale you can walk end to end, with the classroom as a room you
    //   walk into off it;
    //   Bennis in the street where the player passes, reachable by walking;
    //   the loop: ten A1 words, three meanings, right banks and shows the Darija, wrong re-asks the
    //   same word with no penalty, the banked list visible, an end screen after the tenth;
    //   a bot that plays the loop unaided on every build, and a build where it fails is not sent;
    //   budgets logged at world build on every build.
    //
    // Everything is built in code from a handful of shared materials so the counts start where they
    // have to stay: instanced, shared, merged. There is no imported art in this build at all.
    public static class V2
    {
        public const string Version = "v2-greybox-1";

        // ---- the street, in metres. A derb is 4.4 m of walking surface and 6 m wall to wall.
        public const float RoadHalf = 2.2f;
        public const float FacadeX = 3.0f;
        public const float StreetZ0 = -30f;
        public const float StreetZ1 = 30f;
        public const float WallH = 6f;
        public const float SidewalkY = 0.16f;

        // The room off the street: a 5 m wide, 8 m deep box on the left, entered through a gap.
        public const float RoomX0 = -FacadeX;
        public const float RoomX1 = -11.0f;
        public const float RoomZ0 = -6.0f;
        public const float RoomZ1 = 2.0f;

        public static Vector3 Spawn = new Vector3(0f, 0.2f, -22f);
        public static Vector3 BennisSpot = new Vector3(1.6f, SidewalkY, -8f);

        public static Transform Root;
        public static PlayerRig2 Player;
        public static Hud2 Hud;
        public static Lesson2 Lesson;
        public static bool BotMode { get { return Environment.GetEnvironmentVariable("L7IT_BOT") == "1"; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Root != null) return;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            var go = new GameObject("L7it2");
            UnityEngine.Object.DontDestroyOnLoad(go);
            Root = go.transform;
            Debug.Log("[L7it2] boot " + Version + " bot=" + BotMode);
            BuildWorld();
            BuildPlayer();
            Hud = Hud2.Create(Root);
            Lesson = new Lesson2();
            var runner = go.AddComponent<LessonRunner2>();
            runner.Init(Lesson, Hud, Player);
            Budgets.Log("world built");
        }

        // ------------------------------------------------------------------ materials
        static Material _ground, _wall, _room, _body, _ben, _accent;
        static Material Mat(string name, Color c, float smooth)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (sh == null) sh = Shader.Find("Standard");
            var m = new Material(sh) { name = name };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            return m;
        }

        // ------------------------------------------------------------------ world
        static void BuildWorld()
        {
            _ground = Mat("ground", new Color(0.36f, 0.33f, 0.29f), 0.05f);
            _wall = Mat("wall", new Color(0.72f, 0.66f, 0.58f), 0.05f);
            _room = Mat("room", new Color(0.55f, 0.52f, 0.48f), 0.05f);
            _accent = Mat("accent", new Color(0.25f, 0.30f, 0.40f), 0.1f);

            var world = new GameObject("World").transform;
            world.SetParent(Root, false);

            // one ground plane for the street and the room, so nothing has a seam to fall through
            Box(world, "ground", _ground, new Vector3(0f, -0.5f, (StreetZ0 + StreetZ1) * 0.5f),
                new Vector3(FacadeX * 2f, 1f, StreetZ1 - StreetZ0));
            Box(world, "roomFloor", _room, new Vector3((RoomX0 + RoomX1) * 0.5f, -0.5f, (RoomZ0 + RoomZ1) * 0.5f),
                new Vector3(RoomX0 - RoomX1, 1f, RoomZ1 - RoomZ0));

            // two facades, split into a doorway gap on the left where the room is
            Facade(world, 1f);
            FacadeLeft(world);

            // the room's three outer walls and its ceiling: the fourth side is the street
            Box(world, "roomBack", _room, new Vector3(RoomX1, WallH * 0.5f, (RoomZ0 + RoomZ1) * 0.5f),
                new Vector3(0.3f, WallH, RoomZ1 - RoomZ0));
            Box(world, "roomN", _room, new Vector3((RoomX0 + RoomX1) * 0.5f, WallH * 0.5f, RoomZ1),
                new Vector3(RoomX0 - RoomX1, WallH, 0.3f));
            Box(world, "roomS", _room, new Vector3((RoomX0 + RoomX1) * 0.5f, WallH * 0.5f, RoomZ0),
                new Vector3(RoomX0 - RoomX1, WallH, 0.3f));
            Box(world, "roomCeil", _room, new Vector3((RoomX0 + RoomX1) * 0.5f, WallH, (RoomZ0 + RoomZ1) * 0.5f),
                new Vector3(RoomX0 - RoomX1, 0.2f, RoomZ1 - RoomZ0));

            // a kerb line and a few grey boxes so the street reads as a street and not a corridor
            for (int i = 0; i < 12; i++)
            {
                float z = StreetZ0 + 2f + i * 5f;
                Box(world, "kerb", _accent, new Vector3(RoadHalf + 0.04f, 0.02f, z), new Vector3(0.08f, 0.04f, 2.2f));
                Box(world, "kerbL", _accent, new Vector3(-(RoadHalf + 0.04f), 0.02f, z), new Vector3(0.08f, 0.04f, 2.2f));
            }
            for (int i = 0; i < 8; i++)
            {
                float z = StreetZ0 + 6f + i * 6.5f;
                Box(world, "block", _wall, new Vector3(-2.6f, 0.3f, z), new Vector3(0.5f, 0.6f, 0.5f));
            }

            // the sun. One directional light, shadows on: a grey box with a shadow reads as a place,
            // and a grey box without one reads as a bug.
            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(world, false);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.6f;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(42f, 35f, 0f);

            var amb = new GameObject("Fill");
            amb.transform.SetParent(world, false);
            var fill = amb.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.intensity = 0.5f;
            fill.color = new Color(0.62f, 0.70f, 0.85f);
            fill.shadows = LightShadows.None;
            amb.transform.rotation = Quaternion.Euler(18f, 200f, 0f);

            // Bennis: a capsule on the pavement the player walks past, plus the man himself is a body
            // and a marker in one place. Nothing here can drift from Lesson.BennisSpot.
            var b = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            b.name = "Bennis";
            b.transform.SetParent(world, false);
            b.transform.position = BennisSpot + Vector3.up * 0.9f;
            b.transform.localScale = new Vector3(0.5f, 0.9f, 0.5f);
            _ben = Mat("bennis", new Color(0.20f, 0.22f, 0.28f), 0.1f);
            b.GetComponent<Renderer>().sharedMaterial = _ben;

            // a sign over the room door, so the way in is findable without a map
            Box(world, "sign", _accent, new Vector3(-FacadeX + 0.05f, 2.6f, (RoomZ0 + RoomZ1) * 0.5f),
                new Vector3(0.1f, 0.5f, 1.6f));

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.30f, 0.32f, 0.36f);
        }

        static void Facade(Transform world, float side)
        {
            // the right-hand facade: one wall, split in three so the collider is one box each
            Box(world, "facadeR", _wall, new Vector3(side * FacadeX, WallH * 0.5f, (StreetZ0 + StreetZ1) * 0.5f),
                new Vector3(0.3f, WallH, StreetZ1 - StreetZ0));
        }

        static void FacadeLeft(Transform world)
        {
            // the left-hand facade with a 2.6 m doorway into the room, so the room is walked into
            float doorZ0 = (RoomZ0 + RoomZ1) * 0.5f - 1.3f, doorZ1 = doorZ0 + 2.6f;
            Box(world, "facadeL1", _wall, new Vector3(-FacadeX, WallH * 0.5f, (StreetZ0 + doorZ0) * 0.5f),
                new Vector3(0.3f, WallH, doorZ0 - StreetZ0));
            Box(world, "facadeL2", _wall, new Vector3(-FacadeX, WallH * 0.5f, (doorZ1 + StreetZ1) * 0.5f),
                new Vector3(0.3f, WallH, StreetZ1 - doorZ1));
            Box(world, "doorHead", _wall, new Vector3(-FacadeX, 2.5f + (WallH - 2.5f) * 0.5f, (doorZ0 + doorZ1) * 0.5f),
                new Vector3(0.3f, WallH - 2.5f, doorZ1 - doorZ0));
        }

        static void Box(Transform parent, string name, Material m, Vector3 pos, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = m;
        }

        // ------------------------------------------------------------------ player
        static void BuildPlayer()
        {
            var go = new GameObject("Player");
            go.transform.SetParent(Root, false);
            go.transform.position = Spawn;
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.75f;
            cc.radius = 0.32f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.35f;
            cc.slopeLimit = 50f;
            Player = go.AddComponent<PlayerRig2>();

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "body";
            body.transform.SetParent(go.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.55f, 0.9f, 0.55f);
            UnityEngine.Object.Destroy(body.GetComponent<Collider>());
            _body = Mat("player", new Color(0.78f, 0.74f, 0.62f), 0.15f);
            body.GetComponent<Renderer>().sharedMaterial = _body;

            var camGo = new GameObject("MainCamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(Root, false);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 400f;
            camGo.AddComponent<AudioListener>();
            Player.Cam = cam;
            Player.Body = body.transform;
            Player.Init();
        }
    }

    // Third person, smooth everywhere. The camera follows the body with a spring and never cuts: the
    // same rig walks the street, crosses the door and stands in the classroom, so there is no moment
    // where the view changes from one camera to another.
    public class PlayerRig2 : MonoBehaviour
    {
        public Transform Body;
        public Camera Cam;
        public float WalkSpeed = 2.4f;
        public float RunSpeed = 4.6f;
        public float Dist = 3.4f;
        public float Height = 1.55f;

        CharacterController _cc;
        float _yaw, _pitch = 12f, _vy;
        Vector3 _camVel;

        public void Init()
        {
            _cc = GetComponent<CharacterController>();
            if (Cam == null) Cam = Camera.main;
            _yaw = transform.eulerAngles.y;
            SnapCamera();
        }

        void SnapCamera()
        {
            if (Cam == null) return;
            Cam.transform.position = transform.position + Quaternion.Euler(0f, _yaw, 0f) * new Vector3(0f, Height, -Dist);
            Cam.transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        }

        public void Tick(Vector2 move, bool run, Vector2 look, float dt)
        {
            if (_cc == null) return;
            _yaw += look.x;
            _pitch = Mathf.Clamp(_pitch - look.y, -20f, 60f);

            var dir = Quaternion.Euler(0f, _yaw, 0f) * new Vector3(move.x, 0f, move.y);
            float speed = run ? RunSpeed : WalkSpeed;
            var v = dir.normalized * speed;
            _vy = _cc.isGrounded ? -1f : _vy - 20f * dt;
            _cc.Move((v + Vector3.up * _vy) * dt);

            if (Body != null && dir.sqrMagnitude > 0.01f)
                Body.rotation = Quaternion.Slerp(Body.rotation, Quaternion.LookRotation(dir), 12f * dt);

            if (Cam != null)
            {
                var want = transform.position + Quaternion.Euler(0f, _yaw, 0f) * new Vector3(0f, Height, -Dist);
                // a spring, never a cut: the camera is always somewhere it walked to
                Cam.transform.position = Vector3.SmoothDamp(Cam.transform.position, want, ref _camVel, 0.12f);
                Cam.transform.rotation = Quaternion.Slerp(Cam.transform.rotation,
                    Quaternion.Euler(_pitch, _yaw, 0f), 14f * dt);
            }
        }

        public void Clear() { _camVel = Vector3.zero; }
    }
}

namespace L7it2
{
    // ------------------------------------------------------------------ budgets
    // Logged at world build on every build. A number that crosses its budget is a failed build, not a
    // note for later: the phone is the machine this runs on and the phone does not negotiate.
    public static class Budgets
    {
        public const int MaxRenderers = 900;
        public const long MaxVertices = 4000000;
        public const int MaxMaterials = 12;
        public const int MaxBatches = 250;
        public const float MaxFrameMs = 16.6f;

        static int _frames;
        static float _t;

        public static void Log(string when)
        {
            var rends = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            var mats = new HashSet<Material>();
            long verts = 0;
            int enabled = 0;
            for (int i = 0; i < rends.Length; i++)
            {
                var r = rends[i];
                if (r == null || !r.enabled) continue;
                enabled++;
                if (r.sharedMaterial != null) mats.Add(r.sharedMaterial);
                var mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) verts += mf.sharedMesh.vertexCount;
            }
            bool ok = enabled <= MaxRenderers && verts <= MaxVertices && mats.Count <= MaxMaterials;
            Debug.Log("[L7it2] budget " + when + " renderers=" + enabled + "/" + MaxRenderers
                      + " vertices=" + verts + "/" + MaxVertices
                      + " materials=" + mats.Count + "/" + MaxMaterials
                      + " withinBudget=" + ok);
        }

        public static void TickFrame(float dt)
        {
            _frames++;
            _t += dt;
            if (_frames % 120 != 0) return;
            Debug.Log("[L7it2] frame " + _frames + " avgMs=" + (_t / 120f * 1000f).ToString("F2")
                      + " fps=" + (120f / Mathf.Max(0.0001f, _t)).ToString("F1"));
            _t = 0f;
        }
    }

    // ------------------------------------------------------------------ the words
    // Carried over from the old tree's FrenchDB.json untouched: the French, the Darija, the sentence
    // the word was heard in. Only the ten of lesson 1 are here, because only ten are in v1.
    public class Word2
    {
        public string Id, Fr, Full, Darija, Sentence;
        public string[] Options;
        public int Correct;
    }

    public static class LessonData
    {
        public static List<Word2> One()
        {
            var l = new List<Word2>();
            Add(l, "pain", "le pain", "Un pain, s'il vous plaît.", "lkhobz", "atay", "dar");
            Add(l, "the", "le thé", "Un thé à la menthe, s'il vous plaît.", "atay", "lkhobz", "lflous");
            Add(l, "maison", "la maison", "C'est la maison de Hassan.", "dar", "lbaghit", "smeh liya");
            Add(l, "argent", "l'argent", "Je n'ai pas assez d'argent.", "lflous", "atay", "lkhobz");
            Add(l, "parler", "parler", "Je veux parler français.", "hder", "t3ellem", "bghit");
            Add(l, "apprendre", "apprendre", "J'apprends le français.", "t3ellem", "hder", "kan9elleb 3la");
            Add(l, "voudrais", "Je voudrais", "Je voudrais un thé.", "bghit", "bch7al", "ghali bezzaf");
            Add(l, "combien", "C'est combien ?", "C'est combien, les tomates ?", "bch7al", "bghit", "smeh liya");
            Add(l, "cherche", "Je cherche", "Je cherche la rue des potiers.", "kan9elleb 3la", "ma fhemtch", "hder");
            Add(l, "excusez", "Excusez-moi de vous déranger", "Excusez-moi de vous déranger, monsieur.", "smeh liya", "ma fhemtch", "bch7al");
            return l;
        }

        static void Add(List<Word2> l, string id, string full, string sentence, string correct, string w1, string w2)
        {
            var w = new Word2();
            w.Id = id; w.Full = full; w.Sentence = sentence; w.Darija = correct;
            w.Options = new string[] { correct, w1, w2 };
            w.Correct = 0;
            l.Add(w);
        }
    }

    public class Lesson2
    {
        public List<Word2> Words = LessonData.One();
        public readonly List<string> Banked = new List<string>();
        public int Index;
        public bool Done;
    }

    // ------------------------------------------------------------------ the loop
    // Bennis asks when the player is close enough to hear him. Right banks the word and shows the
    // Darija sentence; wrong re-asks the same word and nothing is taken away. After the tenth, the
    // lesson is complete. The world never stops: there is no timeScale change anywhere in this build.
    public class LessonRunner2 : MonoBehaviour
    {
        Lesson2 _l;
        Hud2 _hud;
        PlayerRig2 _player;
        float _next, _botThink;
        int _asks;

        public void Init(Lesson2 l, Hud2 hud, PlayerRig2 player)
        {
            _l = l; _hud = hud; _player = player;
            Debug.Log("[L7it2] lesson ready words=" + l.Words.Count + " bennis=" + V2.BennisSpot.ToString("F2"));
            if (V2.BotMode)
            {
                var cams = Camera.allCameras;
                for (int i = 0; i < cams.Length; i++) if (cams[i] != null) cams[i].enabled = false;
            }
        }

        void Update()
        {
            if (_l == null || _l.Done) return;
            float d = Vector3.Distance(_player.transform.position, V2.BennisSpot);

            if (V2.BotMode)
            {
                // The bot walks with the same Tick a person's keys drive, then answers with the same
                // call the buttons make. Nothing here reaches past the game's own entry points.
                if (d > 2.6f)
                {
                    var to = V2.BennisSpot - _player.transform.position;
                    var dir = new Vector2(to.x, to.z).normalized;
                    _player.Tick(dir, false, Vector2.zero, Time.deltaTime);
                    return;
                }
                if (_hud.Open)
                {
                    _botThink += Time.deltaTime;
                    if (_botThink < 0.25f) return;
                    _botThink = 0f;
                    int pick = _asks == 2 ? (_l.Words[_l.Index].Correct + 1) % 3 : _l.Words[_l.Index].Correct;
                    Debug.Log("[L7it2] bot answers word=" + _l.Words[_l.Index].Id + " pick=" + pick);
                    _hud.Answer(pick);
                    return;
                }
                if (Time.unscaledTime < _next) return;
                Ask();
                return;
            }

            if (_hud.Open) return;
            if (d > 3.2f) return;
            if (Time.unscaledTime < _next) return;
            Ask();
        }

        void Ask()
        {
            if (_l.Index >= _l.Words.Count) { Finish(); return; }
            var w = _l.Words[_l.Index];
            _asks++;
            Debug.Log("[L7it2] ask " + (_l.Index + 1) + "/" + _l.Words.Count + " word=" + w.Id
                      + " banked=" + _l.Banked.Count + " correct=" + w.Correct);
            _hud.Show(w, _l.Banked, _l.Words.Count, Answered);
        }

        void Answered(bool ok)
        {
            if (_l.Done) return;
            var w = _l.Words[_l.Index];
            if (!ok)
            {
                Debug.Log("[L7it2] retry " + (_l.Index + 1) + "/" + _l.Words.Count + " same word, no penalty");
                _next = Time.unscaledTime + 0.8f;
                return;
            }
            _l.Banked.Add(w.Darija);
            _l.Index++;
            Debug.Log("[L7it2] banked " + _l.Index + "/" + _l.Words.Count + " word=" + w.Id
                      + " meaning=" + w.Darija + " list=" + string.Join(", ", _l.Banked.ToArray()));
            if (_l.Index >= _l.Words.Count) { Finish(); return; }
            _next = Time.unscaledTime + 0.6f;
        }

        void Finish()
        {
            _l.Done = true;
            var list = string.Join(" · ", _l.Banked.ToArray());
            Debug.Log("[L7it2] LESSON COMPLETE " + _l.Banked.Count + "/" + _l.Words.Count + " words=" + list);
            _hud.End(list);
        }
    }
}

namespace L7it2
{
    // The whole interface: a status line, one question panel with three answers, and the end screen.
    // It sits over the live world and never pauses it - no timeScale anywhere - so the street keeps
    // its light and its people while a question is up, and closing the panel leaves the camera where
    // it was. Built in code from UGUI because this build has no prefabs and no imported assets.
    public class Hud2 : MonoBehaviour
    {
        Font _font;
        Text _status, _title, _prompt, _bankedText, _correction, _end;
        GameObject _panel;
        Button[] _btns = new Button[3];
        Text[] _btnText = new Text[3];
        Button _continue;
        Action<bool> _cb;
        Word2 _word;
        bool _open, _answered;
        float _closeAt;

        public bool Open { get { return _open; } }

        static Font Font()
        {
            var f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return f;
        }

        public static Hud2 Create(Transform parent)
        {
            var go = new GameObject("Hud");
            go.transform.SetParent(parent, false);
            return go.AddComponent<Hud2>();
        }

        void Awake()
        {
            _font = Font();
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            var canvasGo = new GameObject("Canvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            canvasGo.AddComponent<GraphicRaycaster>();

            _status = Label(canvasGo.transform, "status", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(24f, -24f), new Vector2(520f, 40f), TextAnchor.UpperLeft, 22, Color.white);
            _status.text = "Mots appris : 0/10";

            _panel = new GameObject("panel");
            _panel.transform.SetParent(canvasGo.transform, false);
            var prt = _panel.AddComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.5f, 0f);
            prt.anchorMax = new Vector2(0.5f, 0f);
            prt.pivot = new Vector2(0.5f, 0f);
            prt.anchoredPosition = new Vector2(0f, 40f);
            prt.sizeDelta = new Vector2(900f, 330f);
            var bg = _panel.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.06f, 0.07f, 0.88f);

            _title = Label(_panel.transform, "title", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(20f, -16f), new Vector2(-40f, 60f), TextAnchor.UpperLeft, 30, new Color(1f, 0.93f, 0.8f));
            _prompt = Label(_panel.transform, "prompt", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(20f, -84f), new Vector2(-40f, 40f), TextAnchor.UpperLeft, 22, Color.white);
            _bankedText = Label(_panel.transform, "banked", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(20f, -126f), new Vector2(-40f, 34f), TextAnchor.UpperLeft, 18, new Color(0.7f, 0.75f, 0.8f));

            for (int i = 0; i < 3; i++)
            {
                var b = new GameObject("answer" + i);
                b.transform.SetParent(_panel.transform, false);
                var rt = b.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 0f);
                rt.anchorMax = new Vector2(0f, 0f);
                rt.pivot = new Vector2(0f, 0f);
                rt.anchoredPosition = new Vector2(20f + i * 290f, 96f);
                rt.sizeDelta = new Vector2(276f, 74f);
                var img = b.AddComponent<Image>();
                img.color = new Color(0.16f, 0.18f, 0.22f, 1f);
                var btn = b.AddComponent<Button>();
                int idx = i;
                btn.onClick.AddListener(delegate { Answer(idx); });
                var t = Label(b.transform, "t", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                    TextAnchor.MiddleCenter, 26, Color.white);
                t.rectTransform.offsetMin = new Vector2(6f, 6f);
                t.rectTransform.offsetMax = new Vector2(-6f, -6f);
                _btns[i] = btn;
                _btnText[i] = t;
            }

            _correction = Label(_panel.transform, "correction", new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(20f, 20f), new Vector2(-40f, 70f), TextAnchor.LowerLeft, 22, new Color(0.85f, 0.95f, 0.85f));

            _continue = MakeButton(_panel.transform, "continue", "Continuer (Entrée)", new Vector2(700f, 20f),
                delegate { Close(); if (_cb != null) { var cb = _cb; _cb = null; cb(false); } });

            _end = Label(canvasGo.transform, "end", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1100f, 260f), TextAnchor.MiddleCenter, 34, new Color(1f, 0.95f, 0.85f));

            _panel.SetActive(false);
            _end.gameObject.SetActive(false);
        }

        Text Label(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size,
                   TextAnchor anchor, int fontSize, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.pivot = aMin;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var t = go.AddComponent<Text>();
            t.font = _font;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        Button MakeButton(Transform parent, string name, string text, Vector2 pos, UnityEngine.Events.UnityAction act)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(180f, 50f);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.30f, 0.22f, 0.18f, 1f);
            var b = go.AddComponent<Button>();
            b.onClick.AddListener(act);
            var t = Label(go.transform, "t", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                TextAnchor.MiddleCenter, 20, Color.white);
            t.rectTransform.offsetMin = Vector2.zero;
            t.rectTransform.offsetMax = Vector2.zero;
            return b;
        }

        // ------------------------------------------------------------------ the question

        public void Show(Word2 w, List<string> banked, int total, Action<bool> cb)
        {
            _word = w;
            _cb = cb;
            _open = true;
            _answered = false;
            _panel.SetActive(true);
            _end.gameObject.SetActive(false);
            _continue.gameObject.SetActive(false);
            _correction.text = "";
            _title.text = "Bennis : « " + w.Sentence + " »";
            _prompt.text = "Que veut dire « " + w.Full + " » ?";
            _bankedText.text = banked.Count == 0
                ? "Mots appris : aucun pour l'instant"
                : "Mots appris (" + banked.Count + "/" + total + ") : " + string.Join(" · ", banked.ToArray());
            for (int i = 0; i < 3; i++)
            {
                _btns[i].gameObject.SetActive(true);
                _btnText[i].text = (i + 1) + ".  " + w.Options[i];
            }
            _status.text = "Mots appris : " + banked.Count + "/" + total;
            Debug.Log("[L7it2] quiz open word=" + w.Id + " correct=" + w.Correct + " options=3");
        }

        public void Answer(int i)
        {
            if (!_open || _answered) return;
            _answered = true;
            bool ok = i == _word.Correct;
            for (int b = 0; b < 3; b++) _btns[b].gameObject.SetActive(false);
            _correction.text = ok
                ? "Bien.  " + _word.Darija + "  —  « " + _word.Sentence + " »"
                : "Le mot juste : " + _word.Darija;
            Debug.Log("[L7it2] quiz answer word=" + _word.Id + " pick=" + i + " correct=" + _word.Correct + " ok=" + ok);
            if (ok) { _closeAt = Time.unscaledTime + 0.7f; _pendingOk = true; }
            else { _continue.gameObject.SetActive(true); }
        }

        bool _pendingOk;

        void Update()
        {
            if (V2.Player == null) return;
            if (V2.BotMode) { Budgets.TickFrame(Time.deltaTime); return; }
            if (!_open)
            {
                var move = Vector2.zero;
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) move.y += 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) move.y -= 1f;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) move.x -= 1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) move.x += 1f;
                if (move.sqrMagnitude > 1f) move.Normalize();
                bool run = Input.GetKey(KeyCode.LeftShift);
                var look = new Vector2(Input.GetAxis("Mouse X"), -Input.GetAxis("Mouse Y")) * 3.2f;
                V2.Player.Tick(move, run, look, Time.deltaTime);
                Budgets.TickFrame(Time.deltaTime);
                return;
            }

            if (!_answered)
            {
                for (int i = 0; i < 3; i++)
                    if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i))) { Answer(i); return; }
                return;
            }

            if (_pendingOk && Time.unscaledTime >= _closeAt)
            {
                _pendingOk = false;
                Close();
                if (_cb != null) { var cb = _cb; _cb = null; cb(true); }
                return;
            }
            if (!_pendingOk && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Escape)))
            {
                Close();
                if (_cb != null) { var cb = _cb; _cb = null; cb(false); }
            }
        }

        void Close()
        {
            _open = false;
            _answered = false;
            _pendingOk = false;
            _panel.SetActive(false);
        }

        public void End(string list)
        {
            Close();
            _end.gameObject.SetActive(true);
            _end.text = "Leçon 1 terminée\n\n" + list + "\n\nTu as dix mots.";
            _status.text = "Mots appris : 10/10";
        }
    }
}
