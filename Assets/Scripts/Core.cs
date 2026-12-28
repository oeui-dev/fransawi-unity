using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace L7it
{
    public static class Game
    {
        public static World World;
        public static PlayerRig Player;
        public static Hud Hud;
        public static PlayerState State;
        public static readonly List<Interactable> Interactables = new List<Interactable>();
    }

    public static class Mats
    {
        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

        // A photograph drops into a named slot and replaces the placeholder immediately:
        // Resources/Textures/Slots/<slot>.jpg (or .png). Tiling, roughness and normal
        // strength are per slot, so one file is all a new surface needs.
        public static readonly Dictionary<string, float[]> SlotSettings = new Dictionary<string, float[]>
        {
            //            tiling  normal  smooth
            { "wall_plaster", new[] { 1.0f, 1.0f, 0.12f } },
            { "wall_painted", new[] { 1.4f, 0.8f, 0.20f } },
            { "door_wood",    new[] { 1.0f, 1.0f, 0.18f } },
            { "shutter_metal",new[] { 1.0f, 1.2f, 0.34f } },
            { "kerb_paint",   new[] { 2.0f, 0.7f, 0.30f } },
            { "paving",       new[] { 2.4f, 1.0f, 0.16f } },
            { "zellige_tiles",new[] { 1.6f, 1.0f, 0.42f } },
            { "road",         new[] { 3.0f, 1.0f, 0.14f } },
            { "awning_cloth", new[] { 1.2f, 0.6f, 0.10f } },
        };

        static readonly Dictionary<string, Material> PhotoCache = new Dictionary<string, Material>();

        // The build-time fetch writes the surface photographs under its own names (env_plaster,
        // env_asphalt, env_steel...). A slot asks for the surfaces that suit it, in order, and takes
        // the first file that exists. Without this the 4K sets land in the build and nothing loads
        // them, which looks exactly like no textures at all.
        public static readonly Dictionary<string, string[]> SlotFiles = new Dictionary<string, string[]>
        {
            { "wall_plaster",  new[] { "env_plaster", "wall_plaster" } },
            { "wall_painted",  new[] { "env_plaster", "wall_painted", "env_brick" } },   // plaster first: brick at 0.38 saturation turned every painted wall red
            { "door_wood",     new[] { "env_wood", "door_wood" } },
            { "shutter_metal", new[] { "env_steel", "env_metal", "shutter_metal" } },
            { "kerb_paint",    new[] { "env_concrete", "kerb_paint" } },
            { "paving",        new[] { "env_paving", "env_cobble", "paving" } },
            { "zellige_tiles", new[] { "env_tiles", "zellige_tiles" } },
            { "road",          new[] { "env_asphalt", "road" } },
            { "awning_cloth",  new[] { "env_cloth", "awning_cloth" } },
        };

        // Which material name belongs to which slot. Prefix rules keep this short.
        public static string SlotFor(string materialName)
        {
            if (materialName == null) return null;
            if (materialName.StartsWith("Plaster001")) return "wall_painted";
            if (materialName.StartsWith("Plaster")) return "wall_plaster";
            if (materialName.StartsWith("Metal")) return "shutter_metal";
            // The shutters are not named Metal - they are five materials called CorrugatedSteel,
            // three of them tinted variants, and none of them matched a rule, so the shutters were
            // the one surface on the street with no photo on them at all.
            if (materialName.StartsWith("CorrugatedSteel")) return "shutter_metal";
            if (materialName.StartsWith("Wood")) return "door_wood";
            if (materialName.StartsWith("Tiles")) return "zellige_tiles";
            if (materialName.StartsWith("PavingStones")) return "paving";
            if (materialName.StartsWith("Asphalt")) return "road";
            if (materialName.StartsWith("Concrete")) return "kerb_paint";
            if (materialName.StartsWith("Fabric")) return "awning_cloth";
            return null;
        }

        public static Material Photo(string slot)
        {
            if (slot == null) return null;
            if (PhotoCache.TryGetValue(slot, out var cached)) return cached;

            string[] names;
            if (!SlotFiles.TryGetValue(slot, out names)) names = new[] { slot };
            Texture2D tex = null;
            string file = slot;
            for (int i = 0; i < names.Length && tex == null; i++)
            {
                file = names[i];
                tex = Resources.Load<Texture2D>("Textures/Slots/" + file);
                if (tex == null)
                {
                    file = "env_" + names[i];
                    tex = Resources.Load<Texture2D>("Textures/Slots/" + file);
                }
            }
            if (tex == null)
            {
                PhotoCache[slot] = null;
                return null;
            }
            float[] cfg;
            if (!SlotSettings.TryGetValue(slot, out cfg)) cfg = new[] { 1f, 1f, 0.2f };

            var mat = new Material(Shader.Find("Standard"));
            mat.name = "photo_" + slot;
            mat.mainTexture = tex;
            mat.mainTextureScale = new Vector2(cfg[0], cfg[0]);
            mat.SetFloat("_Glossiness", cfg[2]);
            mat.SetFloat("_Metallic", slot == "shutter_metal" ? 0.45f : 0f);
            mat.EnableKeyword("_NORMALMAP");
            var bump = Resources.Load<Texture2D>("Textures/Slots/" + file + "_n");
            if (bump != null)
            {
                mat.SetTexture("_BumpMap", bump);
                mat.SetFloat("_BumpScale", cfg[1]);
            }
            PhotoCache[slot] = mat;
            Debug.Log("[L7it] photo slot " + slot + " <- " + file + " " + tex.width + "x" + tex.height
                      + (bump != null ? " +normal" : " no normal"));
            return mat;
        }

        public static Material Get(string name)
        {
            var slot = SlotFor(name);
            var photo = Photo(slot);
            if (photo != null) return photo;

            if (Cache.TryGetValue(name, out var m) && m != null) return m;
            m = Resources.Load<Material>("Materials/" + name);
            if (m == null)
            {
                Debug.LogWarning("missing material " + name);
                m = new Material(Shader.Find("Standard")) { color = Color.magenta };
            }
            Cache[name] = m;
            return m;
        }

        // A tinted copy of a CC0 material: the texture stays, the colour comes from the palette.
        public static Material Tinted(string name, Color tint)
        {
            string key = name + "|" + tint.r.ToString("F2") + tint.g.ToString("F2") + tint.b.ToString("F2");
            if (Cache.TryGetValue(key, out var t) && t != null) return t;
            var src = Get(name);
            t = new Material(src);
            t.color = tint;
            t.name = key;
            Cache[key] = t;
            return t;
        }

        public static Material Flat(string name, Color c, float smooth = 0.2f, float metal = 0f)
        {
            if (Cache.TryGetValue(name, out var m) && m != null) return m;
            var sh = Shader.Find("Standard");
            m = new Material(sh) { name = name, color = c };
            m.SetFloat("_Glossiness", smooth);
            m.SetFloat("_Metallic", metal);
            Cache[name] = m;
            return m;
        }
    }

    // Small helpers for building the street out of primitive meshes.
    public static class B
    {
        public static GameObject Box(Transform parent, Material mat, Vector3 pos, Vector3 size, Quaternion? rot = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot ?? Quaternion.identity;
            go.transform.localScale = size;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = true;
            return go;
        }

        public static GameObject Cyl(Transform parent, Material mat, Vector3 pos, float radius, float height, Quaternion? rot = null, int axis = 1)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            // cylinder primitive is 2 units tall, 1 unit diameter
            go.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            go.transform.localRotation = rot ?? Quaternion.identity;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = true;
            return go;
        }

        public static GameObject Sphere(Transform parent, Material mat, Vector3 pos, float radius)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = Vector3.one * (radius * 2f);
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = true;
            return go;
        }

        public static GameObject Quad(Transform parent, Material mat, Vector3 pos, Vector3 euler, Vector2 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            // A quad is a single-sided flat panel, and every awning, board, sign and painted word in
            // the street is one. Off meant no flat panel could cast anything; On would be culled the
            // moment the sun went behind it, so TwoSided is the only setting that actually casts.
            r.shadowCastingMode = ShadowCastingMode.TwoSided;
            r.receiveShadows = true;
            return go;
        }
    }

    // World-space text (shop signs, the word on the wall) built on uGUI so no extra packages are needed.
    public static class Sign
    {
        static Font _font;

        public static Font Font
        {
            get
            {
                if (_font != null) return _font;
                _font = Resources.Load<Font>("Fonts/Main");
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                return _font;
            }
        }

        public static GameObject Text(Transform parent, string s, Vector3 pos, Quaternion rot, float height, Color color, float widthMeters = 4f, int fontSize = 90, FontStyle style = FontStyle.Bold)
        {
            var go = new GameObject("Sign_" + s);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 1;

            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(widthMeters * 100f, height * 100f);
            rt.localScale = Vector3.one * 0.01f;

            var tgo = new GameObject("text");
            var trt = tgo.AddComponent<RectTransform>();
            trt.SetParent(rt, false);
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            var txt = tgo.AddComponent<Text>();
            txt.font = Font;
            txt.text = s;
            txt.fontSize = Mathf.Max(10, Mathf.RoundToInt(height * 100f * 0.8f));
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            return go;
        }
    }

    // Event 5: the big man writing a word on the wall at night. He is gone the moment
    // the player gets close, and leaves one trace behind.
    public class ShadowFigure : MonoBehaviour
    {
        public GameObject Body;
        bool _seen;

        void Update()
        {
            var p = Game.Player;
            if (p == null || _seen) return;
            if (Vector3.Distance(p.transform.position, transform.position) < 9f)
            {
                _seen = true;
                if (Game.State != null)
                {
                    Game.State.AddTrace("ombre-joundy", "secret", "Une grande ombre ecrivait un mot sur le mur, la nuit", "Joundy", "evt-5");
                    Game.State.hozn = Mathf.Min(100, Game.State.hozn + 6);
                    Game.State.Save();
                }
                if (Body != null) Destroy(Body);
                Destroy(gameObject);
            }
        }
    }

    public class Interactable : MonoBehaviour
    {
        public string Title;
        public string Body;
        public float Radius = 3.2f;
        public System.Action OnRead;
        public string ReadLabel;
        public string[] Choices;
        public System.Action<int> OnChoice;
    }

    // The golden word on the wall: it stays only if the player reads it aloud.
    // The voice step is a button for now (no microphone in this build).
    public class GoldenWord : MonoBehaviour
    {
        public GameObject WordObject;
        public UnityEngine.UI.Text Word;
        public float WallZ;
        public int Side;

        bool _read;
        bool _fading;
        float _alpha = 1f;
        float _pulse = 1f;

        public void Read()
        {
            _read = true;
            _fading = false;
            if (Word != null) Word.color = new Color(1f, 0.90f, 0.50f, 1f);
            if (Game.State != null)
            {
                Game.State.Use("Bonjour");
                Game.State.AddTrace("lina-photo", "photo", "Lina a photographie le moment ou tu as lu le mot", "Lina", "evt-1");
                Game.State.amal = Mathf.Min(100, Game.State.amal + 5);
                Game.State.Save();
            }
            Debug.Log("[L7it] golden word read aloud, it stays");
        }

        void Update()
        {
            if (Word == null) return;

            if (_read)
            {
                _pulse = 1f + Mathf.Sin(Time.time * 2.2f) * 0.03f;
                transform.localScale = Vector3.one * _pulse;
                Word.color = Color.Lerp(new Color(1f, 0.90f, 0.50f), new Color(1f, 0.97f, 0.80f),
                    0.5f + 0.5f * Mathf.Sin(Time.time * 2.2f));
                return;
            }

            float a = 0.62f + 0.38f * Mathf.Sin(Time.time * 1.7f);
            if (Word != null) Word.color = new Color(1f, 0.82f, 0.26f, a);

            var pl = Game.Player;
            if (pl != null && !_fading && pl.transform.position.z - WallZ > 15f)
            {
                _fading = true;
                if (Game.State != null) Game.State.Fade("Bonjour");
                Debug.Log("[L7it] walked past the golden word without reading it");
            }
            if (_fading)
            {
                _alpha -= Time.deltaTime * 0.5f;
                if (Word != null) Word.color = new Color(1f, 0.82f, 0.26f, Mathf.Max(0f, _alpha * 0.8f));
                if (_alpha <= 0f)
                {
                    if (WordObject != null) Destroy(WordObject);
                    Destroy(gameObject);
                }
            }
        }
    }
}
