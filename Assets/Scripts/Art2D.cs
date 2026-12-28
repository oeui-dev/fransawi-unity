using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace L7it
{
    // 2D art for the quarter: painted shop signs, film posters, the cafe television and
    // the HUD skin. Everything is loaded from Resources/Art2D and placed on the street
    // that World already built, so nothing here needs a scene edit.
    public static class Art2D
    {
        public const string Dir = "Art2D/";

        // Every pass reports what it matched, whether it matched nothing or a hundred.
        // The capture rig keeps only lines that begin with [L7it], so the prefix carries
        // both: a line that is filtered out is a line that never happened, and that is how
        // a pass can match nothing for a whole night without anyone noticing.
        public static int Say(string pass, int n, string detail)
        {
            Debug.Log("[L7it] [Art2D] " + pass + ": matched " + n
                      + (string.IsNullOrEmpty(detail) ? "" : "  (" + detail + ")"));
            return n;
        }

        public static Texture2D Tex(string path)
        {
            var t = Resources.Load<Texture2D>(Dir + path);
            if (t == null) Debug.LogWarning("[L7it] [Art2D] missing texture " + path);
            return t;
        }

        public static Material Make(Texture2D tex, float smooth, bool emissive, bool transparent, bool repeat)
        {
            if (tex == null) return null;
            tex.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            var sh = Shader.Find("Standard");
            if (sh == null) return null;
            var m = new Material(sh);
            m.name = "art2d_" + tex.name;
            m.mainTexture = tex;
            m.SetFloat("_Glossiness", smooth);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Cull", 0f);                       // a sign is read from the street, not the wall
            if (emissive)
            {
                m.EnableKeyword("_EMISSION");
                m.SetTexture("_EmissionMap", tex);
                m.SetColor("_EmissionColor", new Color(0.62f, 0.62f, 0.62f));
            }
            if (transparent)
            {
                // A Standard material built at runtime loses its transparent variant in a built
                // player: the texture's transparent pixels then draw as a solid black box, which
                // is exactly what the poster wall showed. The decal shader ships in Resources, so
                // the build always has it, and it clips instead of trusting the blend mode.
                var decal = LoadDecal();
                if (decal != null)
                {
                    m.shader = decal;
                    m.SetTexture("_MainTex", tex);
                    m.SetFloat("_Cutoff", 0.03f);
                    m.SetFloat("_AmbientFloor", 0.35f);
                    m.renderQueue = 3000;
                    return m;
                }
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetFloat("_Mode", 3f);
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.DisableKeyword("_ALPHATEST_ON");
                m.EnableKeyword("_ALPHABLEND_ON");
                m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                m.renderQueue = 3000;
            }
            return m;
        }

        // The decal shader has been shipped under two different folders on two branches, so the
        // load tries both instead of trusting one path: a path cannot be on the wrong branch if
        // the code carries both. The first successful load is logged once, and if neither works
        // every shader asset whose name mentions Art2DDecal is dumped with whether the player can
        // actually support it - an asset that exists but is unsupported loads as null, which is
        // how a black slab happens with no error anywhere.
        static Shader _decal;
        static bool _decalTried;

        public static Shader LoadDecal()
        {
            if (_decalTried) return _decal;
            _decalTried = true;
            string[] paths = { "Art2D/Art2DDecal", "Shaders/Art2DDecal" };
            for (int i = 0; i < paths.Length; i++)
            {
                var s = Resources.Load<Shader>(paths[i]);
                if (s != null)
                {
                    Debug.Log("[L7it] [Art2D] decal shader loaded from Resources/" + paths[i] + " supported=" + s.isSupported);
                    _decal = s;
                    return _decal;
                }
                Debug.Log("[L7it] [Art2D] decal shader NOT at Resources/" + paths[i]);
            }
            // the asset declares itself as "Art2D/Decal", so the shader name is a third way in
            var byName = Shader.Find("Art2D/Decal");
            if (byName != null)
            {
                Debug.Log("[L7it] [Art2D] decal shader found by name Art2D/Decal supported=" + byName.isSupported);
                _decal = byName;
                return _decal;
            }
            Debug.Log("[L7it] [Art2D] decal shader NOT found by name Art2D/Decal");
            var all = Resources.FindObjectsOfTypeAll<Shader>();
            int found = 0;
            for (int i = 0; i < all.Length; i++)
            {
                var s = all[i];
                if (s == null || s.name == null || s.name.IndexOf("Art2DDecal") < 0) continue;
                found++;
                Debug.Log("[L7it] [Art2D] shader asset '" + s.name + "' isSupported=" + s.isSupported
                          + " passCount=" + s.passCount);
            }
            Debug.Log("[L7it] [Art2D] decal shader MISSING on both paths, Art2DDecal assets found=" + found
                      + "; alpha decals will fall back to Standard and draw black");
            return null;
        }

        public static Material SignMat(string path)
        {
            return Make(Tex(path), 0.10f, false, false, false);
        }

        public static GameObject Quad(Transform parent, Material mat, Vector3 pos, float yaw, float w, float h)
        {
            if (mat == null) return null;
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            go.name = "art2d";
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = new Vector3(w, h, 1f);
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        // Yaw that turns a quad's face toward the middle of the street.
        public static float StreetYaw(float x)
        {
            return x > 0f ? 90f : 270f;
        }

        public static string MaterialName(Renderer r)
        {
            if (r == null || r.sharedMaterial == null) return "";
            return r.sharedMaterial.name;
        }

        public static List<T> All<T>() where T : Object
        {
            var list = new List<T>();
            var found = Object.FindObjectsByType<T>(FindObjectsSortMode.None);
            for (int i = 0; i < found.Length; i++) list.Add(found[i]);
            return list;
        }
    }
}
