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

        // The room behind the hole. An opening without this is a passage: the mass is built around
        // the hole and BuildRoom lines it. An opening with this is a room: the mass is carved over
        // this volume, so the hole opens onto a space that has the room's width and depth and not a
        // door-width slot through the block. Every interior in the street is declared this way.
        public bool hasRoom;
        public float roomZ0, roomZ1;   // the room's own extent along the street
        public float roomH;            // the room's clear height
        public float roomDepth;        // the room's depth back from the facade layer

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

        // A doorway that opens onto a room. The hole is door-sized; the volume behind it is the
        // room, so the mass is carved once, at the room's size, and the room's walls are the cut.
        public static PlotOpening DeclareRoom(int side, float z0, float z1, float height, string id, bool warm,
            float roomZ0, float roomZ1, float roomH, float roomDepth)
        {
            var o = Declare(side, z0, z1, height, roomDepth, id, warm);
            o.hasRoom = true;
            o.roomZ0 = Mathf.Min(roomZ0, roomZ1);
            o.roomZ1 = Mathf.Max(roomZ0, roomZ1);
            o.roomH = roomH;
            o.roomDepth = roomDepth;
            Debug.Log("[L7it] room " + id + " z=" + o.roomZ0.ToString("F1") + ".." + o.roomZ1.ToString("F1")
                + " w=" + (o.roomZ1 - o.roomZ0).ToString("F1") + " h=" + roomH.ToString("F2")
                + " depth=" + roomDepth.ToString("F1") + " behind door z=" + o.z0.ToString("F1") + ".." + o.z1.ToString("F1"));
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

            // The volume the hole opens onto. A passage is the hole itself; a room is the room.
            float vz0 = o.hasRoom ? o.roomZ0 : a;
            float vz1 = o.hasRoom ? o.roomZ1 : b;
            float vh = o.hasRoom ? o.roomH : o.height;
            float vDepth = o.hasRoom ? o.roomDepth : depth;
            float vx1 = side * (World.FacadeX + vDepth);       // inside face of the room's back wall

            if (vz0 > z0 + 0.01f)
                B.Box(root, wall, new Vector3(cx, h * 0.5f, (z0 + vz0) * 0.5f), new Vector3(massDepth, h, vz0 - z0));
            if (vz1 < z1 - 0.01f)
                B.Box(root, wall, new Vector3(cx, h * 0.5f, (vz1 + z1) * 0.5f), new Vector3(massDepth, h, z1 - vz1));

            // Above the volume: the storeys over the room, from its ceiling to the eaves.
            float over = h - vh;
            if (over > 0.01f)
                B.Box(root, wall, new Vector3(cx, vh + over * 0.5f, (vz0 + vz1) * 0.5f),
                    new Vector3(massDepth, over, vz1 - vz0));

            // Behind the volume: the rest of the block, from the room's back wall to the plot's depth.
            float behind = depth - vDepth;
            if (behind > 0.01f)
            {
                float bx = side * (World.FacadeX + vDepth + behind * 0.5f);
                B.Box(root, wall, new Vector3(bx, h * 0.5f, (vz0 + vz1) * 0.5f), new Vector3(behind, h, vz1 - vz0));
            }

            // Over the door itself: from the door head up to the room's ceiling, in the room's span.
            float head = vh - o.height;
            if (head > 0.01f && b > a + 0.01f)
            {
                float hd = Mathf.Abs(World.FacadeX + vDepth - (World.FacadeX + reveal)) ;
                float hcx = side * (World.FacadeX + reveal + hd * 0.5f);
                B.Box(root, wall, new Vector3(hcx, o.height + head * 0.5f, (a + b) * 0.5f),
                    new Vector3(hd, head, b - a));
            }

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

            // A room is lined to its own rect; a passage is lined to the hole and runs to the plot's depth.
            float rz0 = o.hasRoom ? o.roomZ0 : o.z0;
            float rz1 = o.hasRoom ? o.roomZ1 : o.z1;
            float rh = o.hasRoom ? o.roomH : o.height;
            float rdepth = o.hasRoom ? o.roomDepth : depth;
            float mid = (rz0 + rz1) * 0.5f;

            float x0 = side * (World.FacadeX + reveal);          // inside face of the facade layer
            float x1 = side * (World.FacadeX + rdepth - 0.35f);  // back wall
            float cx = (x0 + x1) * 0.5f;
            float span = Mathf.Abs(x1 - x0);

            // floor: a slab so the room reads as a floor and not as the street's ground bleeding in
            B.Box(root, tiles, new Vector3(cx, 0.02f, mid), new Vector3(span, 0.06f, rz1 - rz0));
            // ceiling: the underside of the mass above
            B.Box(root, ceil, new Vector3(cx, rh + 0.02f, mid), new Vector3(span, 0.06f, rz1 - rz0));
            // back wall
            B.Box(root, wall, new Vector3(x1, rh * 0.5f, mid), new Vector3(0.35f, rh, rz1 - rz0));
            // side walls, from the facade back to the back wall
            B.Box(root, wall, new Vector3(cx, rh * 0.5f, rz0 + 0.15f), new Vector3(span, rh, 0.3f));
            B.Box(root, wall, new Vector3(cx, rh * 0.5f, rz1 - 0.15f), new Vector3(span, rh, 0.3f));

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
