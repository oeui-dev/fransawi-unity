using System.Collections.Generic;
using UnityEngine;

namespace L7it
{
    // A declared opening in a plot's mass: a lane, a doorway, a shopfront.
    //
    // The street is built as a row of solid blocks with a thin facade layer on the street side.
    // Nothing can be walked into, because the mass behind the facade is one box. This declares a
    // hole by position and size before the street is built; BuildPlot then builds the mass around
    // it and leaves a room volume behind, so a doorway is a declaration rather than a rebuild.
    public class PlotOpening
    {
        public int side;
        public float z0, z1;      // along the street
        public float height;      // clear height of the hole
        public float depth;       // how far the volume goes back from the facade
        public string id;
        public bool warm;         // warm light spilling out of it

        public float mid { get { return (z0 + z1) * 0.5f; } }
        public float width { get { return z1 - z0; } }
    }

    public static class Openings
    {
        public static readonly List<PlotOpening> All = new List<PlotOpening>();

        public static void Reset() { All.Clear(); }

        public static PlotOpening Declare(int side, float z0, float z1, float height, float depth, string id, bool warm)
        {
            var o = new PlotOpening();
            o.side = side;
            o.z0 = Mathf.Min(z0, z1);
            o.z1 = Mathf.Max(z0, z1);
            o.height = height;
            o.depth = depth;
            o.id = id;
            o.warm = warm;
            All.Add(o);
            Debug.Log("[L7it] opening " + id + " side=" + side
                + " z=" + o.z0.ToString("F1") + ".." + o.z1.ToString("F1")
                + " w=" + o.width.ToString("F1") + " h=" + height.ToString("F2")
                + " depth=" + depth.ToString("F1") + " warm=" + warm);
            return o;
        }

        // The opening a plot owns, if one is declared inside it.
        public static PlotOpening Overlapping(int side, float z0, float z1)
        {
            for (int i = 0; i < All.Count; i++)
            {
                var o = All[i];
                if (o.side != side) continue;
                if (o.z1 <= z0 + 0.01f || o.z0 >= z1 - 0.01f) continue;
                return o;
            }
            return null;
        }

        // The mass, built around the hole instead of through it: a pier before, a pier after, a
        // lintel above. Everything else about the plot is unchanged.
        public static void BuildMassAround(Transform root, Material wall, int side, float z0, float z1,
            float h, float depth, float reveal, PlotOpening o)
        {
            float massDepth = depth - reveal;
            float cx = side * (World.FacadeX + reveal + massDepth * 0.5f);
            float a = Mathf.Max(z0, o.z0);
            float b = Mathf.Min(z1, o.z1);

            if (a > z0 + 0.01f)
                B.Box(root, wall, new Vector3(cx, h * 0.5f, (z0 + a) * 0.5f), new Vector3(massDepth, h, a - z0));
            if (b < z1 - 0.01f)
                B.Box(root, wall, new Vector3(cx, h * 0.5f, (b + z1) * 0.5f), new Vector3(massDepth, h, z1 - b));
            float lintel = h - o.height;
            if (lintel > 0.01f)
                B.Box(root, wall, new Vector3(cx, o.height + lintel * 0.5f, (a + b) * 0.5f),
                    new Vector3(massDepth, lintel, b - a));

            // The facade layer around the same hole: two piers and a head, in the same 0.42 m band.
            float fx = side * (World.FacadeX + reveal * 0.5f);
            if (a > z0 + 0.01f)
                B.Box(root, wall, new Vector3(fx, 1.95f, (z0 + a) * 0.5f), new Vector3(reveal, 3.9f, a - z0));
            if (b < z1 - 0.01f)
                B.Box(root, wall, new Vector3(fx, 1.95f, (b + z1) * 0.5f), new Vector3(reveal, 3.9f, z1 - b));
            float head = 3.9f - o.height;
            if (head > 0.01f)
                B.Box(root, wall, new Vector3(fx, o.height + head * 0.5f, (a + b) * 0.5f),
                    new Vector3(reveal, head, b - a));
        }

        // The volume behind the hole: floor, ceiling, back wall, two side walls, and the light.
        // It is deliberately plain. Dressing belongs to whoever owns that interior; this only
        // guarantees that the doorway opens onto something with a floor rather than onto a solid box.
        public static void BuildRoom(Transform root, Material wall, int side, PlotOpening o, float depth, float reveal)
        {
            var tiles = Mats.Flat("DerbFloor", new Color(0.30f, 0.26f, 0.21f), 0.78f, 0f);
            var ceil = Mats.Flat("DerbCeil", new Color(0.24f, 0.20f, 0.17f), 0.9f, 0f);

            float x0 = side * (World.FacadeX + reveal);          // inside face of the facade layer
            float x1 = side * (World.FacadeX + depth - 0.35f);   // back wall
            float cx = (x0 + x1) * 0.5f;
            float span = Mathf.Abs(x1 - x0);

            // floor: a slab so the room reads as a floor and not as the street's ground bleeding in
            B.Box(root, tiles, new Vector3(cx, 0.02f, o.mid), new Vector3(span, 0.06f, o.width));
            // ceiling: the underside of the mass above the hole
            B.Box(root, ceil, new Vector3(cx, o.height + 0.02f, o.mid), new Vector3(span, 0.06f, o.width));
            // back wall
            B.Box(root, wall, new Vector3(x1, o.height * 0.5f, o.mid), new Vector3(0.35f, o.height, o.width));
            // side walls, from the facade back to the back wall
            B.Box(root, wall, new Vector3(cx, o.height * 0.5f, o.z0 + 0.15f), new Vector3(span, o.height, 0.3f));
            B.Box(root, wall, new Vector3(cx, o.height * 0.5f, o.z1 - 0.15f), new Vector3(span, o.height, 0.3f));

            // door reveal: a concrete band on the street side of the hole, so the cut edge reads
            float fx = side * (World.FacadeX - 0.02f);
            B.Box(root, Mats.Flat("DerbReveal", new Color(0.62f, 0.58f, 0.52f), 0.8f, 0f),
                new Vector3(fx, o.height + 0.06f, o.mid), new Vector3(0.1f, 0.14f, o.width + 0.3f));

            if (o.warm)
            {
                var lampGo = new GameObject("Warm " + o.id);
                lampGo.transform.SetParent(root, false);
                lampGo.transform.position = new Vector3(cx + side * 0.6f, o.height - 0.45f, o.mid);
                var lamp = lampGo.AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.color = new Color(1f, 0.80f, 0.58f);
                lamp.intensity = 2.4f;
                lamp.range = Mathf.Max(7f, o.width * 1.3f);
                lamp.shadows = LightShadows.None;   // a lamp in a passage, not a shadow study
                Debug.Log("[L7it] opening light " + o.id + " at " + lampGo.transform.position.ToString("F1"));
            }
        }
    }
}
