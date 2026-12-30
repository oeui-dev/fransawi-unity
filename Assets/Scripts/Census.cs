using UnityEngine;

namespace L7it
{
    // Answers two questions about one point of the 05 plate from the build itself, because the source
    // names nothing there and a guess has cost this project a run before.
    //
    // 1. A pure black disc about 1.2 m across sits on the paving at roughly (0.7, -44.3): hard edge,
    //    no penumbra, and nothing above it to cast it. It is the most conspicuous lie in a frame that
    //    is otherwise a street. Every renderer whose bounds cover that point in plan is logged.
    //
    // 2. The figure behind the red counter reads unclothed at a glance. Two explanations are on the
    //    table and they need different fixes: he has no garments at all, or he has garments whose
    //    cloth is the same tone as his skin under this light. Every character within three metres of
    //    the point is logged with each part's material colour beside the skin tint that look was
    //    given, so the two numbers answer it instead of another theory.
    public static class Census
    {
        static readonly Vector3 Point = new Vector3(0.7f, 0f, -44.3f);

        public static void Run()
        {
            var p = new Vector3(Point.x, World.SidewalkY, Point.z);
            var all = Object.FindObjectsOfType<Renderer>();

            // The window reaches below the pavement on purpose. The first census started at 0.11 m
            // above the kerb and returned total=0 for a disc that is plainly in the frame, because a
            // patch lying on the road at y 0.00 was under the window's floor. A measurement that can
            // only see what it already expected is not a measurement.
            int n = 0;
            for (int i = 0; i < all.Length; i++)
            {
                var r = all[i];
                if (r == null) continue;
                var b = r.bounds;
                if (p.x < b.min.x || p.x > b.max.x || p.z < b.min.z || p.z > b.max.z) continue;
                if (b.max.y < p.y - 0.40f || b.min.y > p.y + 1.2f) continue;
                Debug.Log("[L7it] census underfoot " + r.gameObject.name
                          + " mat=" + (r.sharedMaterial != null ? r.sharedMaterial.name : "null")
                          + " size=" + b.size.ToString("0.00") + " centre=" + b.center.ToString("0.00")
                          + " parent=" + (r.transform.parent != null ? r.transform.parent.name : "none"));
                n++;
            }
            Debug.Log("[L7it] census underfoot total=" + n + " at " + p.ToString("0.00"));

            // One dump per character, not one per skinned renderer: the first census printed the
            // whole root once for every mesh inside the radius and turned a 3 MB log into 25 MB of
            // the same figure repeated. And a capped part list, because a figure parented under the
            // street root would otherwise dump five thousand parts.
            var seen = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < all.Length; i++)
            {
                var r = all[i];
                if (!(r is SkinnedMeshRenderer)) continue;
                float dx = r.bounds.center.x - p.x, dz = r.bounds.center.z - p.z;
                if (dx * dx + dz * dz > 25f) continue;
                var root = r.transform.root;
                if (!seen.Add(root.name)) continue;
                var rs = root.GetComponentsInChildren<Renderer>(true);
                string id = root.name.StartsWith("Cast_") ? root.name.Substring(5) : root.name;
                Color st = Color.magenta;
                bool haveSt = CharacterArt.SkinTints.TryGetValue(id, out st);
                Debug.Log("[L7it] census figure " + root.name + " at " + root.position.ToString("0.00")
                          + " renderers=" + rs.Length
                          + " skinTint=" + (haveSt ? Fmt(st) : "none"));
                for (int k = 0; k < rs.Length && k < 16; k++)
                {
                    var rr = rs[k];
                    Color c = rr.sharedMaterial != null ? rr.sharedMaterial.color : Color.magenta;
                    Debug.Log("[L7it] census part " + root.name + " " + rr.gameObject.name
                              + " mat=" + (rr.sharedMaterial != null ? rr.sharedMaterial.name : "null")
                              + " colour=" + Fmt(c) + (rr.enabled ? "" : " DISABLED"));
                }
            }
        }

        static string Fmt(Color c)
        {
            return c.r.ToString("0.000") + "," + c.g.ToString("0.000") + "," + c.b.ToString("0.000");
        }
    }
}
