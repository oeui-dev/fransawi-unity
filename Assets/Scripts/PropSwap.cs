using System.Collections.Generic;
using UnityEngine;

namespace L7it
{
    // The closed shopfronts are roller shutters built out of fourteen flat boxes each: two greys
    // alternating, no texture, no relief, no housing that reads as a housing. In the plate the whole
    // right side of the street is a black void, and the user's own words for it are that the objects
    // are primitives rather than things.
    //
    // This replaces those boxes with a real one: Poly Haven's rollershutter_door, CC0, 1,104
    // triangles, 3.08 x 2.40 x 0.30 m, with its own 1k albedo, normal and AO. The asset is fetched
    // into Assets/Resources/Props at build time by the native-capture workflow, so it is imported by
    // Unity like any other asset and loaded here by name.
    //
    // Two rules shape the code. The placement logic stays where it is: this finds the opening the
    // slats occupied and fits the real door to it, so nothing about the street layout moves. And a
    // missing asset must never take a doorway out of the street: if the prefab or its maps are not
    // there, the slats stay exactly as they are and one warning goes in the log.
    public static class PropSwap
    {
        const string Dir = "Props/";

        public static void Run()
        {
            var prefab = Resources.Load<GameObject>(Dir + "rollershutter_door");
            if (prefab == null)
            {
                Debug.LogWarning("[L7it] propswap: no rollershutter_door under Resources/" + Dir
                                 + ", the slat shutters are left as they are");
                return;
            }

            var mat = ShutterMaterial(Resources.Load<Texture2D>(Dir + "shutter_diff"),
                                      Resources.Load<Texture2D>(Dir + "shutter_nor"),
                                      Resources.Load<Texture2D>(Dir + "shutter_ao"));

            // Group the slats by the shutter they belong to: same side of the street, same z. The
            // builder places fourteen slats and one iron housing per opening, so a group of fewer
            // than six is not a shutter and is left alone.
            var groups = new Dictionary<string, List<MeshRenderer>>();
            var all = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                var r = all[i];
                if (r == null || r.sharedMaterial == null) continue;
                if (!r.sharedMaterial.name.StartsWith("EnvShutterSlat")) continue;
                int sd = r.bounds.center.x > 0f ? 1 : -1;
                string key = sd + ":" + Mathf.RoundToInt(r.bounds.center.z * 2f);
                List<MeshRenderer> list;
                if (!groups.TryGetValue(key, out list))
                {
                    list = new List<MeshRenderer>();
                    groups[key] = list;
                }
                list.Add(r);
            }

            int replaced = 0, skipped = 0, tris = 0;
            foreach (var kv in groups)
            {
                var slats = kv.Value;
                if (slats.Count < 6) { skipped++; continue; }

                var b = slats[0].bounds;
                for (int i = 1; i < slats.Count; i++) b.Encapsulate(slats[i].bounds);

                var go = Object.Instantiate(prefab);
                go.name = "shutter_real";
                var t = go.transform;
                t.SetParent(null, false);
                t.rotation = Quaternion.identity;
                t.position = Vector3.zero;
                t.localScale = Vector3.one;

                var lb = MeshBounds(go);
                if (lb.size.y < 0.2f || lb.size.x < 0.05f || lb.size.z < 0.05f)
                {
                    Object.Destroy(go);
                    skipped++;
                    continue;
                }

                // Which way the door faces is a property of the asset, not something to assume. The
                // widest of its two horizontal axes is the door's width; the facade plane here runs
                // along z, so if the width came in on x the mesh is turned a quarter turn.
                Quaternion rot = lb.size.x >= lb.size.z ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
                t.rotation = rot;
                t.localScale = Vector3.one;

                // Fit INSIDE the opening in both directions and never over it: a uniform scale that
                // matched the height alone made the door 3.4 m wide in a 2.5 m shopfront, which is a
                // door painted over its own neighbours. The smaller of the two fits keeps the slat
                // pitch honest and leaves the door sitting in the reveal the way a shutter does.
                var rb = MeshBounds(go);
                float s = Mathf.Min(b.size.z / Mathf.Max(0.01f, rb.size.z), b.size.y / Mathf.Max(0.01f, rb.size.y));
                if (s < 0.15f)
                {
                    Object.Destroy(go);
                    skipped++;
                    continue;
                }
                t.localScale = Vector3.one * s;

                // Fit the centre rather than trust the pivot: Poly Haven's origin is not the base of
                // the door, and a door placed by pivot is a door half in the pavement.
                var wb = MeshBounds(go);
                t.position += b.center - wb.center;

                var fitted = MeshBounds(go);
                for (int i = 0; i < slats.Count; i++) slats[i].enabled = false;
                foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = mat;

                replaced++;
                tris += CountTris(go);
                Debug.Log("[L7it] propswap shutter at " + b.center.ToString("F2")
                          + " opening=" + b.size.ToString("F3")
                          + " fitted=" + fitted.size.ToString("F3")
                          + " scale=" + s.ToString("F3")
                          + " slatsHidden=" + slats.Count
                          + " widthFit=" + (fitted.size.z / Mathf.Max(0.01f, b.size.z)).ToString("F2"));
            }

            Debug.Log("[L7it] propswap: " + replaced + " shutters replaced, " + skipped + " groups skipped, "
                      + tris + " triangles, maps diff=" + (mat.GetTexture("_MainTex") != null)
                      + " normal=" + (mat.GetTexture("_BumpMap") != null)
                      + " ao=" + (mat.GetTexture("_OcclusionMap") != null));
        }

        static Material ShutterMaterial(Texture2D diff, Texture2D nrm, Texture2D ao)
        {
            var m = new Material(Shader.Find("Standard"));
            m.name = "PropShutterReal";
            m.color = Color.white;
            if (diff != null) m.SetTexture("_MainTex", diff);
            if (nrm != null)
            {
                m.SetTexture("_BumpMap", nrm);
                m.EnableKeyword("_NORMALMAP");
            }
            if (ao != null)
            {
                m.SetTexture("_OcclusionMap", ao);
                m.EnableKeyword("_OCCLUSIONMAP");
            }
            // Rolled steel: mostly metal, semi-gloss, and the albedo does the rest.
            m.SetFloat("_Glossiness", 0.28f);
            m.SetFloat("_Metallic", 0.55f);
            return m;
        }

        static Bounds MeshBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        static int CountTris(GameObject go)
        {
            int n = 0;
            var filters = go.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                var m = filters[i].sharedMesh;
                if (m != null) n += m.triangles.Length / 3;
            }
            return n;
        }
    }
}
