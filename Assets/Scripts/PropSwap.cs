using System.Collections.Generic;
using UnityEngine;

namespace L7it
{
    // The closed shopfronts are roller shutters built out of fourteen flat boxes each: two greys
    // alternating, no texture, no relief. In the plate the whole right side of the street is a black
    // void, and the user's own words for it are that the objects are primitives rather than things.
    //
    // This replaces those boxes with a real one: Poly Haven's rollershutter_door, CC0, 1,104
    // triangles, 3.08 x 2.40 x 0.30 m, with its own 1k albedo, normal and AO. The asset is fetched
    // into Assets/Resources/Props by the native-capture workflow, so Unity imports it like any other
    // asset and it loads here by name.
    //
    // Two things decide the shape of this code.
    //
    // It cannot run from Bootstrap's world stage: EnvArt builds the facades later, from its own
    // hook, once Game.World exists. A swap that ran at the world stage found zero shutters on run
    // 52757097360 and said so - 0 replaced, 0 skipped - which is how this was caught rather than
    // shipped. So the swap waits for the shutters to appear and tries again each frame.
    //
    // And it reads the opening from the slats' transforms, not from their bounds: EnvArt ends with
    // StaticBatchingUtility.Combine, and a statically batched renderer reports the bounds of the
    // whole combined mesh. A transform and a local scale survive batching; bounds do not.
    //
    // A missing asset must never take a doorway out of the street: if the prefab is not there, the
    // slats stay exactly as they are and one warning goes in the log.
    public static class PropSwap
    {
        const string Dir = "Props/";
        public static int Replaced;
        // Where each real door ended up, so a plate can say how far the nearest one is from the
        // camera instead of claiming a shutter is in shot.
        public static readonly List<Vector3> Placed = new List<Vector3>();

        // Returns true once the street has shutters and they have been dealt with, false while the
        // facades are still being built.
        public static bool Run()
        {
            var prefab = Resources.Load<GameObject>(Dir + "rollershutter_door");
            if (prefab == null)
            {
                Debug.LogWarning("[L7it] propswap: no rollershutter_door under Resources/" + Dir
                                 + ", the slat shutters are left as they are");
                return true;
            }

            var groups = new Dictionary<string, List<MeshRenderer>>();
            var all = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                var r = all[i];
                if (r == null || r.sharedMaterial == null) continue;
                if (!r.sharedMaterial.name.StartsWith("EnvShutterSlat")) continue;
                var p = r.transform.position;
                int sd = p.x > 0f ? 1 : -1;
                string key = sd + ":" + Mathf.RoundToInt(p.z * 4f);
                List<MeshRenderer> list;
                if (!groups.TryGetValue(key, out list))
                {
                    list = new List<MeshRenderer>();
                    groups[key] = list;
                }
                list.Add(r);
            }
            if (groups.Count == 0) return false;          // the facades are not up yet

            var mat = ShutterMaterial(Resources.Load<Texture2D>(Dir + "shutter_diff"),
                                      Resources.Load<Texture2D>(Dir + "shutter_nor"),
                                      Resources.Load<Texture2D>(Dir + "shutter_ao"));

            int replaced = 0, skipped = 0, tris = 0;
            foreach (var kv in groups)
            {
                var slats = kv.Value;
                if (slats.Count < 6) { skipped++; continue; }

                float zSum = 0f, xSum = 0f, yMin = float.MaxValue, yMax = float.MinValue, wMax = 0f;
                for (int i = 0; i < slats.Count; i++)
                {
                    var tr = slats[i].transform;
                    var p = tr.position;
                    var s = tr.lossyScale;
                    zSum += p.z;
                    xSum += p.x;
                    yMin = Mathf.Min(yMin, p.y - s.y * 0.5f);
                    yMax = Mathf.Max(yMax, p.y + s.y * 0.5f);
                    wMax = Mathf.Max(wMax, s.z);
                }
                // The builder makes each slat 0.96 of the opening's width, so the opening is the
                // slat's width put back.
                float openW = wMax / 0.96f;
                float openH = yMax - yMin;
                var centre = new Vector3(xSum / slats.Count, (yMin + yMax) * 0.5f, zSum / slats.Count);
                if (openW < 0.8f || openH < 1.2f) { skipped++; continue; }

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
                t.rotation = lb.size.x >= lb.size.z ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;

                // Fit INSIDE the opening in both directions and never over it: a uniform scale that
                // matched the height alone made a 3.4 m door in a 2.5 m shopfront, which is a door
                // painted over its own neighbours.
                var rb = MeshBounds(go);
                float s2 = Mathf.Min(openW / Mathf.Max(0.01f, rb.size.z), openH / Mathf.Max(0.01f, rb.size.y));
                if (s2 < 0.15f)
                {
                    Object.Destroy(go);
                    skipped++;
                    continue;
                }
                t.localScale = Vector3.one * s2;

                // Fit the centre rather than trust the pivot: Poly Haven's origin is not the base of
                // the door, and a door placed by pivot is a door half in the pavement.
                var wb = MeshBounds(go);
                t.position += centre - wb.center;

                var fitted = MeshBounds(go);
                for (int i = 0; i < slats.Count; i++) slats[i].enabled = false;
                var rs = go.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < rs.Length; i++) rs[i].sharedMaterial = mat;

                replaced++;
                Placed.Add(centre);
                tris += CountTris(go);
                Debug.Log("[L7it] propswap shutter at " + centre.ToString("F2")
                          + " opening=" + openW.ToString("F2") + "x" + openH.ToString("F2")
                          + " fitted=" + fitted.size.ToString("F3")
                          + " scale=" + s2.ToString("F3")
                          + " slatsHidden=" + slats.Count
                          + " widthFit=" + (fitted.size.z / Mathf.Max(0.01f, openW)).ToString("F2"));
            }

            Replaced += replaced;
            Debug.Log("[L7it] propswap: " + replaced + " shutters replaced, " + skipped + " groups skipped, "
                      + tris + " triangles, maps diff=" + (mat.GetTexture("_MainTex") != null)
                      + " normal=" + (mat.GetTexture("_BumpMap") != null)
                      + " ao=" + (mat.GetTexture("_OcclusionMap") != null));
            return true;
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

    // The shop awnings are flat slabs: a cream box 1.9 m wide and 6 cm thick, tilted 11 degrees, with
    // alternating green stripe boxes laid on top of it and a cream valance hanging off its outer edge.
    // In the plate that is two green planks on poles, and the user's complaint is exactly that - the
    // objects are primitives rather than things.
    //
    // There is no honest real awning model to put in their place. Quaternius's Market Stalls is CC0
    // and is the closest, and it is low-poly flat-shaded with a corrugated roof: a different wrong
    // shape, not a right one. Kenney's City Kit Commercial is CC0 and has no awning at all, and Poly
    // Haven's model library is furniture and props with none either. So the rule applies: the slab
    // comes out rather than staying as a shape pretending to be canvas.
    //
    // It is culled by geometry, not by material, because the same green is used for other things in
    // the street: a box that is 1.5 to 2.2 m wide, less than 40 cm thick, and sitting between 2.3 and
    // 3.1 m up is an awning panel and nothing else in this build is. The poles and brackets that
    // carried it are 5 cm cubes and go with it.
    public static class AwningCull
    {
        public static int Removed;

        public static void Run()
        {
            var all = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            int removed = 0;
            for (int i = 0; i < all.Length; i++)
            {
                var r = all[i];
                if (r == null || !r.enabled) continue;
                var b = r.bounds;
                if (b.center.y < 2.3f || b.center.y > 3.1f) continue;
                if (b.size.y > 0.40f) continue;
                if (b.size.x < 1.5f || b.size.x > 2.2f) continue;
                if (b.size.z < 0.8f) continue;
                r.enabled = false;
                removed++;
            }
            Removed = removed;
            Debug.Log("[L7it] awningcull: " + removed + " awning panels removed (flat slabs, no honest model to replace them)");
        }
    }

    // Waits for the facades, then swaps once. EnvArt builds after Bootstrap and ends by statically
    // batching, so the swap cannot be a call in the world stage and cannot wait for a fixed frame:
    // it polls, and it stops as soon as there are shutters to deal with.
    public class PropSwapWait : MonoBehaviour
    {
        int _frames;

        void Update()
        {
            _frames++;
            if (_frames < 4) return;
            if (PropSwap.Run())
            {
                Debug.Log("[L7it] propswap: done after " + _frames + " frames, " + PropSwap.Replaced + " shutters");
                AwningCull.Run();
                Destroy(this);
                return;
            }
            if (_frames > 120)
            {
                Debug.LogWarning("[L7it] propswap: gave up after " + _frames + " frames, no slat shutters appeared");
                Destroy(this);
            }
        }
    }
}
