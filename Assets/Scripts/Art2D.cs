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

        public static Texture2D Tex(string path)
        {
            var t = Resources.Load<Texture2D>(Dir + path);
            if (t == null) Debug.LogWarning("[Art2D] missing texture " + path);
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
                var decal = Resources.Load<Shader>("Art2D/Art2DDecal");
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
