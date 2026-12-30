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

    // The shop awnings were flat slabs: a cream box 1.9 m wide and 6 cm thick tilted 11 degrees,
    // alternating green stripe boxes laid on top, and a cream valance off the outer edge. In the frame
    // that is two green planks on poles, and there is no honest model to swap in - Quaternius's Market
    // Stalls is CC0 but low-poly and flat-shaded, Kenney's City Kit Commercial has no awning, and Poly
    // Haven's library is furniture and props. So the slab comes out, and a cloth awning is authored in
    // its place: a canvas with sag between its edges, a hem, and a valance with weight in it.
    //
    // The panels are found by geometry rather than material, because the same green is used elsewhere
    // in the street: a MeshRenderer 1.5 to 2.2 m wide, under 0.40 m thick, centred between 2.3 and 3.1
    // m up is an awning panel and nothing else in this build is. Everything green left inside the same
    // volume - the orphan vertical board that survived the first cull - goes with it.
    //
    // The canvas is generated as a surface, not assembled from boxes: a grid bent into a catenary in
    // both directions, doubled with opposite winding so it is visible from the street underneath, and
    // a valance strip hanging from the outer edge with a scalloped hem. It is the same idea as the
    // garment shells on the cast, applied to the street.
    public static class AwningCull
    {
        public static int Culled;
        public static int Built;

        public static void Run()
        {
            var all = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            var panels = new List<MeshRenderer>();
            for (int i = 0; i < all.Length; i++)
            {
                var r = all[i];
                if (r == null || !r.enabled) continue;
                var b = r.bounds;
                if (b.center.y < 2.3f || b.center.y > 3.1f) continue;
                if (b.size.y > 0.40f) continue;
                if (b.size.x < 1.5f || b.size.x > 2.2f) continue;
                if (b.size.z < 0.8f) continue;
                panels.Add(r);
            }
            if (panels.Count == 0)
            {
                Debug.Log("[L7it] awningcull: no awning panels found");
                return;
            }

            var mat = Cloth();
            int culled = 0, built = 0;
            for (int i = 0; i < panels.Count; i++)
            {
                var b = panels[i].bounds;

                // Everything green inside the awning's own volume goes, including the vertical board
                // that was left standing when only the flat panels were taken.
                for (int k = 0; k < all.Length; k++)
                {
                    var o = all[k];
                    if (o == null || !o.enabled || o.sharedMaterial == null) continue;
                    var n = o.sharedMaterial.name;
                    if (!n.StartsWith("EnvBandGreen") && !n.StartsWith("EnvAwningGreen")) continue;
                    var ob = o.bounds;
                    if (Mathf.Abs(ob.center.z - b.center.z) > b.size.z * 0.5f + 0.6f) continue;
                    if (Mathf.Abs(ob.center.x - b.center.x) > 1.4f) continue;
                    if (ob.center.y < b.center.y - 1.1f || ob.center.y > b.center.y + 0.6f) continue;
                    o.enabled = false;
                    culled++;
                }

                panels[i].enabled = false;
                culled++;
                if (Build(b, mat)) built++;
            }

            Culled = culled;
            Built = built;
            Debug.Log("[L7it] awningcull: " + culled + " slab pieces removed, " + built
                      + " cloth awnings built (sag, hem, valance)");
            DumpNear(20.5f);
        }

        static Material Cloth()
        {
            var m = new Material(Shader.Find("Standard"));
            m.name = "AwningCloth";
            m.color = new Color(0.12f, 0.29f, 0.23f);
            m.SetFloat("_Glossiness", 0.16f);
            m.SetFloat("_Metallic", 0f);
            return m;
        }

        // A canvas hung from the wall: inner edge high on the facade, outer edge lower, sagging in the
        // middle of both spans, with a valance along the street edge.
        //
        // The two faces are separate vertices, not one set of triangles drawn both ways. RecalculateNormals
        // averages the normals of every triangle that shares a vertex, so a surface with both windings on
        // the same vertices gets a normal of zero and renders black - which is exactly what run 52826968292
        // produced: correct shape, no light. Each face now owns its own copy of the grid.
        static bool Build(Bounds b, Material mat)
        {
            float len = Mathf.Max(1.2f, b.size.z);
            float zc = b.center.z;
            float xIn = b.center.x - b.size.x * 0.5f;
            float xOut = b.center.x + b.size.x * 0.5f;
            float yIn = b.center.y + 0.12f;
            float yOut = b.center.y - 0.14f;

            int N = 10;
            int M = Mathf.Clamp(Mathf.RoundToInt(len / 0.35f), 6, 24);
            int gv = (N + 1) * (M + 1);

            var pts = new Vector3[gv];
            for (int i = 0; i <= N; i++)
            {
                float t = (float)i / N;
                float x = Mathf.Lerp(xIn, xOut, t);
                float yBase = Mathf.Lerp(yIn, yOut, t);
                for (int j = 0; j <= M; j++)
                {
                    float s = (float)j / M;
                    float z = zc - len * 0.5f + s * len;
                    float sag = 0.055f * Mathf.Sin(Mathf.PI * t) + 0.035f * Mathf.Sin(Mathf.PI * s);
                    pts[i * (M + 1) + j] = new Vector3(x, yBase - sag, z);
                }
            }

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int k = 0; k < gv * 2; k++)
            {
                int g = k % gv;
                verts.Add(pts[g]);
                uvs.Add(new Vector2((g / (M + 1)) / (float)N, (g % (M + 1)) / (float)M * len));
            }
            int off = gv;

            for (int i = 0; i < N; i++)
            {
                for (int j = 0; j < M; j++)
                {
                    int a = i * (M + 1) + j, bb = a + 1, c = a + (M + 1), d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(bb);
                    tris.Add(bb); tris.Add(c); tris.Add(d);
                    tris.Add(off + bb); tris.Add(off + c); tris.Add(off + a);
                    tris.Add(off + d); tris.Add(off + c); tris.Add(off + bb);
                }
            }

            // The valance: a strip hanging off the street edge, scalloped at the bottom so the hem reads
            // as cloth with weight instead of a cut edge. Own vertices on each face, same reason.
            float edgeX = xOut + (xOut > 0f ? -0.035f : 0.035f);
            int vstart = verts.Count;
            for (int side = 0; side < 2; side++)
            {
                for (int j = 0; j <= M; j++)
                {
                    float s = (float)j / M;
                    float z = zc - len * 0.5f + s * len;
                    float wave = 0.025f * Mathf.Sin(s * Mathf.PI * 3f);
                    verts.Add(new Vector3(xOut, yOut - 0.02f, z));
                    uvs.Add(new Vector2(0f, s * len));
                    verts.Add(new Vector3(edgeX, yOut - 0.30f - wave, z));
                    uvs.Add(new Vector2(1f, s * len));
                }
            }
            int voff = vstart + (M + 1) * 2;
            for (int j = 0; j < M; j++)
            {
                int t0 = vstart + j * 2, t1 = t0 + 2;
                tris.Add(t0); tris.Add(t0 + 1); tris.Add(t1);
                tris.Add(t1); tris.Add(t0 + 1); tris.Add(t1 + 1);
                int b0 = voff + j * 2, b1 = b0 + 2;
                tris.Add(b1); tris.Add(b0 + 1); tris.Add(b0);
                tris.Add(b1 + 1); tris.Add(b0 + 1); tris.Add(b1);
            }

            var mesh = new Mesh();
            mesh.name = "awning_cloth";
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var go = new GameObject("awning_cloth");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;
            return true;
        }

        // What is still standing in the stall's own volume, with its material name and size, so the next
        // change is made from the log rather than from a guess about which green box is which.
        public static void DumpNear(float z)
        {
            var all = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            int n = 0;
            for (int i = 0; i < all.Length; i++)
            {
                var r = all[i];
                if (r == null || !r.enabled) continue;
                var b = r.bounds;
                if (Mathf.Abs(b.center.z - z) > 2.5f) continue;
                if (b.center.x < 1.5f || b.center.x > 12f) continue;
                if (b.center.y < 0.5f || b.center.y > 4.5f) continue;
                Debug.Log("[L7it] stallnear " + r.name + " mat=" + (r.sharedMaterial == null ? "none" : r.sharedMaterial.name)
                          + " centre=(" + b.center.x.ToString("F1") + ", " + b.center.y.ToString("F1") + ", " + b.center.z.ToString("F1")
                          + ") size=(" + b.size.x.ToString("F2") + ", " + b.size.y.ToString("F2") + ", " + b.size.z.ToString("F2") + ")");
                n++;
                if (n >= 40) break;
            }
            Debug.Log("[L7it] stallnear total=" + n);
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
