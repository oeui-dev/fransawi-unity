using System.Collections.Generic;
using UnityEngine;

namespace L7it
{
    // Environment art: the set pieces of the quarter, built as geometry after the street
    // exists. One file per pass so the lead can fold a set piece in on its own.
    // Nothing here drives anything: it reads World's constants and builds.
    public static class EnvArt
    {
        public const string DerbName = "DERB SIDI MOUSSA";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            try
            {
                if (Game.World == null || Game.World.Root == null) return;
                var root = new GameObject("EnvArt").transform;
                root.SetParent(Game.World.Root, false);
                BuildDerbMouth(root);
                Wear(root);
                Surfaces(Game.World.Root);
                Glass(Game.World.Root);
                Props(root);
                GroundColliders(root);
                EnvArtKit.Build(root);
                Trees(root);
                ShopSigns(root);
                Terrace(root);
                CentreFrancais(root);
                Bab(root);
                ACAndScooters(root);
                Graffiti(root);
                KerbPaint(root);
                Dressing(root);
                StaticBatchingUtility.Combine(root.gameObject);
                ShadowReport();
                ApplyShot();
            }
            catch (System.Exception e)
            {
                Debug.Log("[L7it] EnvArt failed: " + e.Message);
            }
        }

        // ---------------------------------------------------------------- derb mouth
        // The street stops at a corner: two return facades close the end, and the derb
        // slips between them. One sabat carries a room over the mouth, a wall fountain
        // sits inside on the left, and the alley climbs out on stairs at the far end.
        public static void BuildDerbMouth(Transform parent)
        {
            float zMouth = World.ZMin + 1.0f;          // where the derb leaves the street
            float zEnd = World.ZMin - 17.0f;           // the house door at the top of the stairs
            float xW = -2.6f, xE = 0.2f;               // alley walls, 2.8 m apart
            float faceZ = zMouth + 1.4f;               // front face of the return facades
            float wallY = World.SidewalkY;

            var white = Mats.Tinted("Plaster001_v0", new Color(0.93f, 0.92f, 0.88f));
            var washW = Mats.Tinted("Plaster001_v3", Palette.Tint(Palette.WallOchre));
            var washE = Mats.Tinted("Plaster007_v1", Palette.Tint(Palette.WallSalmon));
            var stone = Mats.Tinted("Concrete046_v0", Palette.Tint(Palette.WallCream));
            var wood = Mats.Get("Wood099_v2");
            var tile = Mats.Get("Tiles007_v1");
            var metal = Mats.Get("Metal063_v0");
            var dark = Mats.Flat("EnvDark", new Color(0.05f, 0.045f, 0.04f), 0.05f, 0f);
            var paving = Mats.Tinted("PavingStones152_v0", new Color(0.78f, 0.74f, 0.68f));
            var cobble = Mats.Tinted("Cobble001_v0", new Color(0.78f, 0.76f, 0.72f));

            // the old end wall goes: the derb now carries on past it
            RemoveEndWall(parent);

            // --- the two return facades that close the street end
            Facade(parent, new Vector3(-(World.FacadeX + 2.6f) * 0.5f, wallY, faceZ - 0.8f),
                   new Vector3(World.FacadeX - 2.6f, 8.6f, 1.6f), white, washW, true);
            Facade(parent, new Vector3((World.FacadeX + 0.2f) * 0.5f, wallY, faceZ - 0.8f),
                   new Vector3(World.FacadeX - 0.2f, 9.4f, 1.6f), white, washE, false);

            // --- alley floor, a step up from the street, and the walls either side
            float len = faceZ - zEnd + 1.0f;
            B.Box(parent, cobble, new Vector3((xW + xE) * 0.5f, wallY + 0.02f, faceZ - len * 0.5f),
                  new Vector3(xE - xW, 0.12f, len));
            B.Box(parent, stone, new Vector3((xW + xE) * 0.5f, wallY + 0.06f, faceZ + 0.1f),
                  new Vector3(xE - xW + 0.4f, 0.14f, 0.5f));          // threshold

            AlleyWall(parent, new Vector3(xW - 0.15f, wallY, faceZ - len * 0.5f), 0.3f, 7.6f, len, white, washW);
            AlleyWall(parent, new Vector3(xE + 0.15f, wallY, faceZ - len * 0.5f), 0.3f, 6.8f, len, white, washE);

            // --- the sabat: a room carried over the mouth on a horseshoe arch
            Sabat(parent, (xW + xE) * 0.5f, faceZ, xE - xW, 3.2f, white, washW, wood, dark);

            // --- the fountain inside, on the left wall
            Fountain(parent, xW, faceZ - 6.5f, stone, tile, metal, dark);

            // --- stairs at the end, to a house door
            Stairs(parent, (xW + xE) * 0.5f, xE - xW, zEnd + 4.2f, zEnd, stone, wood, metal, dark);

            // --- the plaque at the mouth, and the bulb
            var plaque = B.Box(parent, Mats.Flat("PlaqueWhite", new Color(0.94f, 0.94f, 0.90f), 0.5f, 0f),
                new Vector3(xW - 0.02f, 2.55f, faceZ + 0.02f), new Vector3(0.06f, 0.34f, 1.15f));
            Sign.Text(parent, DerbName, new Vector3(xW + 0.03f, 2.55f, faceZ + 0.02f),
                Quaternion.Euler(0f, 270f, 0f), 0.17f, new Color(0.08f, 0.20f, 0.34f), 1.3f, 60);

            Bulb(parent, new Vector3((xW + xE) * 0.5f, 4.05f, faceZ - 3.2f));

            // --- clutter at the mouth: crates, a bin, a bottle, a bucket
            Crates(parent, new Vector3(xE - 0.45f, wallY, faceZ - 2.0f));
            Bin(parent, new Vector3(xW + 0.5f, wallY, faceZ - 1.5f), metal);
            Butane(parent, new Vector3(xW + 0.35f, wallY, faceZ - 4.4f));
            B.Cyl(parent, Mats.Flat("Bucket", new Color(0.20f, 0.32f, 0.55f), 0.3f, 0f),
                new Vector3(xE - 0.35f, wallY + 0.16f, faceZ - 4.0f), 0.17f, 0.32f);

            Debug.Log("[L7it] derb mouth built at z=" + zMouth.ToString("0.0") + " to " + zEnd.ToString("0.0"));
        }

        // The end wall World builds across the street is in the way now. Take it out and
        // let the derb run past where it stood.
        static void RemoveEndWall(Transform parent)
        {
            var world = parent.parent;
            if (world == null) return;
            var kill = new List<GameObject>();
            foreach (Transform c in world)
            {
                if (c == parent) continue;
                if (Mathf.Abs(c.localScale.z - 3f) > 0.2f) continue;
                if (Mathf.Abs(c.localPosition.z - (World.ZMin - 1.5f)) > 0.6f) continue;
                if (c.localScale.x < 30f) continue;
                kill.Add(c.gameObject);
            }
            for (int i = 0; i < kill.Count; i++) Object.Destroy(kill[i]);
            Debug.Log("[L7it] end wall removed: " + kill.Count);
        }

        static void Facade(Transform parent, Vector3 centre, Vector3 size, Material white, Material wash, bool door)
        {
            B.Box(parent, white, centre + new Vector3(0f, size.y * 0.5f, 0f), size);
            // wash above chest height, and a parapet band
            B.Box(parent, wash, centre + new Vector3(0f, 1.45f + (size.y - 1.45f) * 0.5f, 0.005f),
                  new Vector3(size.x + 0.02f, size.y - 1.45f, size.z + 0.02f));
            B.Box(parent, Mats.Get("Concrete046_v1"), centre + new Vector3(0f, size.y + 0.06f, 0f),
                  new Vector3(size.x + 0.24f, 0.12f, size.z + 0.24f));
            // one shuttered window and one doorway so the corner reads as a house
            var shut = Mats.Tinted("Wood099_v1", Palette.Tint(Palette.DoorBlue));
            float sx = centre.x + (door ? -size.x * 0.22f : size.x * 0.22f);
            B.Box(parent, Mats.Flat("EnvGlass", new Color(0.06f, 0.08f, 0.09f), 0.8f, 0.4f),
                  new Vector3(sx, 5.0f, centre.z + size.z * 0.5f + 0.01f), new Vector3(0.95f, 1.3f, 0.05f));
            B.Box(parent, shut, new Vector3(sx - 0.52f, 5.0f, centre.z + size.z * 0.5f + 0.06f), new Vector3(0.5f, 1.34f, 0.05f));
            B.Box(parent, shut, new Vector3(sx + 0.52f, 5.0f, centre.z + size.z * 0.5f + 0.06f), new Vector3(0.5f, 1.34f, 0.05f));
            if (door)
            {
                float dx = centre.x + size.x * 0.3f;
                B.Box(parent, Mats.Flat("EnvDoorDark", new Color(0.09f, 0.07f, 0.06f), 0.1f, 0f),
                      new Vector3(dx, 1.15f, centre.z + size.z * 0.5f + 0.01f), new Vector3(1.0f, 2.3f, 0.04f));
                B.Box(parent, Mats.Get("Wood099_v2"), new Vector3(dx, 1.1f, centre.z + size.z * 0.5f + 0.05f), new Vector3(0.92f, 2.2f, 0.06f));
            }
        }

        static void AlleyWall(Transform parent, Vector3 centre, float thick, float height, float len,
                              Material white, Material wash)
        {
            B.Box(parent, white, new Vector3(centre.x, centre.y + height * 0.5f, centre.z),
                  new Vector3(thick, height, len));
            B.Box(parent, wash, new Vector3(centre.x, centre.y + 1.35f + (height - 1.35f) * 0.5f, centre.z),
                  new Vector3(thick + 0.02f, height - 1.35f, len + 0.01f));
            // cables and a patched render band: the fabric is old, the life is today
            B.Box(parent, Mats.Flat("EnvCable", new Color(0.05f, 0.05f, 0.055f), 0.3f, 0f),
                  new Vector3(centre.x + (thick * 0.5f + 0.03f) * (centre.x < 0f ? 1f : -1f), centre.y + 3.4f, centre.z),
                  new Vector3(0.05f, 0.05f, len));
            B.Box(parent, Mats.Flat("EnvCable2", new Color(0.10f, 0.09f, 0.08f), 0.3f, 0f),
                  new Vector3(centre.x + (thick * 0.5f + 0.03f) * (centre.x < 0f ? 1f : -1f), centre.y + 3.55f, centre.z),
                  new Vector3(0.04f, 0.04f, len));
        }

        static void Sabat(Transform parent, float xc, float zFace, float width, float springY,
                          Material white, Material wash, Material wood, Material dark)
        {
            float depth = 1.6f;
            // piers either side of the passage
            B.Box(parent, white, new Vector3(xc - width * 0.5f - 0.25f, springY * 0.5f, zFace - depth * 0.5f),
                  new Vector3(0.5f, springY, depth));
            B.Box(parent, white, new Vector3(xc + width * 0.5f + 0.25f, springY * 0.5f, zFace - depth * 0.5f),
                  new Vector3(0.5f, springY, depth));
            // the horseshoe arch: voussoirs laid round a centre above the springing, wide
            // enough to touch, in a darker stone than the wall so the ring reads as an arch
            var ring = Mats.Tinted("Concrete046_v0", new Color(0.74f, 0.68f, 0.60f));
            float r = width * 0.5f;
            for (int i = 0; i < 13; i++)
            {
                float a = Mathf.PI * i / 12f;
                float px = xc - Mathf.Cos(a) * r;
                float py = springY + Mathf.Sin(a) * r * 0.92f;
                var seg = B.Box(parent, ring, new Vector3(px, py, zFace - depth * 0.5f),
                                new Vector3(0.40f, 0.46f, depth), Quaternion.Euler(0f, 0f, 90f - a * Mathf.Rad2Deg));
                seg.name = "arch" + i;
            }
            // the room carried over it
            float bodyY = springY + r * 0.92f + 0.55f;
            B.Box(parent, wash, new Vector3(xc, bodyY, zFace - depth * 0.5f), new Vector3(width + 1.5f, 2.4f, depth));
            B.Box(parent, white, new Vector3(xc, bodyY - 1.05f, zFace - depth * 0.5f), new Vector3(width + 1.55f, 0.3f, depth + 0.06f));
            B.Box(parent, Mats.Get("Concrete046_v1"), new Vector3(xc, bodyY + 1.25f, zFace - depth * 0.5f),
                  new Vector3(width + 1.7f, 0.14f, depth + 0.1f));
            // a small window on the street face of the room
            B.Box(parent, dark, new Vector3(xc, bodyY + 0.35f, zFace + 0.02f), new Vector3(0.62f, 0.62f, 0.06f));
            B.Box(parent, wood, new Vector3(xc, bodyY - 0.05f, zFace + 0.05f), new Vector3(0.78f, 0.09f, 0.08f));
            B.Box(parent, wood, new Vector3(xc, bodyY + 0.72f, zFace + 0.05f), new Vector3(0.78f, 0.09f, 0.08f));
            // the beam ceiling under the passage
            B.Box(parent, wood, new Vector3(xc, springY + 0.55f, zFace - depth * 0.5f), new Vector3(width, 0.12f, depth));
            for (int i = 0; i < 4; i++)
                B.Box(parent, Mats.Get("Wood099_v1"),
                      new Vector3(xc - width * 0.5f + 0.35f + i * (width - 0.7f) / 3f, springY + 0.62f, zFace - depth * 0.5f),
                      new Vector3(0.12f, 0.14f, depth));
        }

        static void Fountain(Transform parent, float xWall, float z, Material stone, Material tile, Material metal, Material dark)
        {
            float x = xWall + 0.28f;
            // back panel with a tiled face
            B.Box(parent, stone, new Vector3(xWall + 0.09f, 1.15f, z), new Vector3(0.18f, 2.3f, 1.9f));
            B.Box(parent, tile, new Vector3(xWall + 0.20f, 1.25f, z), new Vector3(0.04f, 1.5f, 1.5f));
            B.Box(parent, tile, new Vector3(xWall + 0.21f, 1.62f, z), new Vector3(0.05f, 0.18f, 1.62f));
            // basin
            B.Box(parent, stone, new Vector3(x, 0.44f, z), new Vector3(0.62f, 0.88f, 1.8f));
            B.Box(parent, dark, new Vector3(x, 0.86f, z), new Vector3(0.5f, 0.06f, 1.66f));
            var water = B.Quad(parent, Mats.Flat("EnvWater", new Color(0.10f, 0.20f, 0.20f), 0.95f, 0.3f),
                               new Vector3(x, 0.90f, z), new Vector3(90f, 0f, 0f), new Vector2(1.6f, 0.44f));
            water.name = "fountain_water";
            // spout and the worn lip
            B.Cyl(parent, metal, new Vector3(xWall + 0.34f, 1.15f, z), 0.035f, 0.28f, Quaternion.Euler(0f, 0f, 90f));
            B.Box(parent, stone, new Vector3(x - 0.30f, 0.90f, z), new Vector3(0.06f, 0.06f, 1.8f));
            // a bucket left on the lip
            B.Cyl(parent, Mats.Flat("EnvBucketGrey", new Color(0.62f, 0.63f, 0.60f), 0.3f, 0f),
                  new Vector3(x + 0.18f, 1.06f, z - 0.62f), 0.12f, 0.2f);
        }

        static void Stairs(Transform parent, float xc, float width, float zBottom, float zTop,
                           Material stone, Material wood, Material metal, Material dark)
        {
            int steps = 12;
            float rise = 0.19f, run = (zBottom - zTop) / steps;
            for (int i = 0; i < steps; i++)
            {
                float z = zBottom - (i + 0.5f) * run;
                B.Box(parent, stone, new Vector3(xc, (i + 1) * rise * 0.5f + World.SidewalkY, z),
                      new Vector3(width, (i + 1) * rise, run + 0.02f));
            }
            float topY = steps * rise + World.SidewalkY;
            // landing and the house door the derb ends at
            B.Box(parent, stone, new Vector3(xc, topY - 0.06f, zTop - 0.7f), new Vector3(width, 0.12f, 1.4f));
            B.Box(parent, wood, new Vector3(xc, topY + 1.05f, zTop - 1.25f), new Vector3(1.1f, 2.1f, 0.12f));
            B.Box(parent, dark, new Vector3(xc, topY + 1.05f, zTop - 1.18f), new Vector3(0.95f, 1.95f, 0.04f));
            // the wall the stairs climb to, so the derb ends in a house and not in sky
            B.Box(parent, stone, new Vector3(xc, topY + 3.0f, zTop - 1.55f), new Vector3(width + 0.6f, 6.0f, 0.5f));
            // one handrail, on the left
            for (int i = 0; i < 5; i++)
            {
                float t = i / 4f;
                float z = Mathf.Lerp(zBottom, zTop, t);
                float y = Mathf.Lerp(World.SidewalkY, topY, t);
                B.Box(parent, metal, new Vector3(xc - width * 0.5f + 0.08f, y + 0.5f, z), new Vector3(0.05f, 1.0f, 0.05f));
            }
            B.Box(parent, metal, new Vector3(xc - width * 0.5f + 0.08f, (World.SidewalkY + topY) * 0.5f + 1.0f, (zBottom + zTop) * 0.5f),
                  new Vector3(0.05f, 0.05f, zBottom - zTop));
        }

        static void Bulb(Transform parent, Vector3 p)
        {
            var wire = Mats.Flat("EnvBulbWire", new Color(0.03f, 0.03f, 0.03f), 0.3f, 0f);
            B.Box(parent, wire, new Vector3(p.x, p.y + 0.5f, p.z), new Vector3(3.4f, 0.02f, 0.02f));
            B.Box(parent, wire, new Vector3(p.x, p.y + 0.25f, p.z), new Vector3(0.02f, 0.5f, 0.02f));
            var glass = Mats.Flat("EnvBulb", new Color(1f, 0.86f, 0.62f), 0.9f, 0f);
            B.Sphere(parent, glass, p, 0.055f);
            var lightGo = new GameObject("derb_bulb");
            lightGo.transform.SetParent(parent, false);
            lightGo.transform.localPosition = p;
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.82f, 0.58f);
            light.intensity = 1.6f;
            light.range = 9f;
            light.shadows = LightShadows.None;
        }

        static void Crates(Transform parent, Vector3 p)
        {
            var red = Mats.Flat("EnvCrateRed", new Color(0.62f, 0.16f, 0.14f), 0.35f, 0f);
            var blue = Mats.Flat("EnvCrateBlue", new Color(0.16f, 0.28f, 0.52f), 0.35f, 0f);
            for (int i = 0; i < 3; i++)
            {
                var m = i == 1 ? blue : red;
                B.Box(parent, m, p + new Vector3(0f, 0.16f + i * 0.32f, 0f), new Vector3(0.5f, 0.31f, 0.34f),
                      Quaternion.Euler(0f, i * 4f - 4f, 0f));
            }
        }

        static void Bin(Transform parent, Vector3 p, Material metal)
        {
            B.Cyl(parent, metal, p + new Vector3(0f, 0.34f, 0f), 0.24f, 0.68f);
            B.Cyl(parent, Mats.Flat("EnvBinLid", new Color(0.30f, 0.32f, 0.30f), 0.4f, 0.3f), p + new Vector3(0f, 0.69f, 0f), 0.25f, 0.04f);
        }

        static void Butane(Transform parent, Vector3 p)
        {
            var orange = Mats.Flat("EnvButane", new Color(0.85f, 0.42f, 0.10f), 0.45f, 0.1f);
            B.Cyl(parent, orange, p + new Vector3(0f, 0.22f, 0f), 0.16f, 0.44f);
            B.Cyl(parent, Mats.Flat("EnvButaneTop", new Color(0.55f, 0.55f, 0.55f), 0.5f, 0.4f), p + new Vector3(0f, 0.46f, 0f), 0.08f, 0.06f);
        }

        // ---------------------------------------------------------------- wear
        // A derb wall is never one surface. A stone plinth at the bottom, a different wash on
        // the lower metre where the street splashes it, patches where someone repaired it,
        // cracks, cables stapled along it, paper left on it.
        static void Wear(Transform parent)
        {
            var rng = new System.Random(4711);
            var plinth = Mats.Tinted("Concrete046_v1", new Color(0.62f, 0.59f, 0.54f));
            var baseWash = Mats.Tinted("Plaster001_v4", new Color(0.74f, 0.71f, 0.66f));
            var cable = Mats.Flat("EnvCableA", new Color(0.045f, 0.045f, 0.05f), 0.3f, 0f);
            var crack = Mats.Flat("EnvCrack", new Color(0.10f, 0.09f, 0.085f), 0.1f, 0f);

            var patch = new Material[6];
            Color[] washes =
            {
                new Color(0.98f, 0.97f, 0.93f), new Color(0.80f, 0.74f, 0.64f),
                new Color(0.72f, 0.52f, 0.42f), new Color(0.66f, 0.66f, 0.62f),
                new Color(0.88f, 0.86f, 0.80f), new Color(0.58f, 0.50f, 0.44f),
            };
            for (int i = 0; i < patch.Length; i++)
                patch[i] = Mats.Tinted(i == 5 ? "Bricks097_v0" : "Plaster001_v" + (i + 1), washes[i]);

            var paper = new Material[4];
            Color[] inks =
            {
                new Color(0.86f, 0.83f, 0.72f), new Color(0.72f, 0.74f, 0.78f),
                new Color(0.80f, 0.70f, 0.58f), new Color(0.62f, 0.66f, 0.62f),
            };
            for (int i = 0; i < paper.Length; i++)
                paper[i] = Mats.Flat("EnvPaper" + i, inks[i], 0.15f, 0f);

            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * (World.FacadeX - 0.05f);
                // stone plinth
                for (float z = World.ZMin + 3f; z < World.ZMax - 3f; z += 6f)
                    B.Box(parent, plinth, new Vector3(x, World.SidewalkY + 0.21f, z + 3f),
                          new Vector3(0.12f, 0.42f, 6.02f));
                // the lower metre in a different wash
                B.Box(parent, baseWash, new Vector3(s * (World.FacadeX - 0.015f), World.SidewalkY + 0.62f, 0f),
                      new Vector3(0.03f, 1.25f, World.ZMax - World.ZMin - 4f));
                // cables, stapled along, and a drop into a doorway
                B.Box(parent, cable, new Vector3(s * (World.FacadeX - 0.06f), 3.05f, 0f),
                      new Vector3(0.035f, 0.035f, World.ZMax - World.ZMin - 6f));
                B.Box(parent, cable, new Vector3(s * (World.FacadeX - 0.06f), 3.18f, 0f),
                      new Vector3(0.025f, 0.025f, World.ZMax - World.ZMin - 6f));
                for (int i = 0; i < 7; i++)
                {
                    float z = World.ZMin + 8f + (float)rng.NextDouble() * (World.ZMax - World.ZMin - 16f);
                    B.Box(parent, cable, new Vector3(s * (World.FacadeX - 0.06f), 1.55f, z),
                          new Vector3(0.03f, 3.0f, 0.03f));
                }
            }

            // repairs, cracks, paper
            for (int i = 0; i < 40; i++)
            {
                int side = rng.Next(2) == 0 ? -1 : 1;
                float z = World.ZMin + 4f + (float)rng.NextDouble() * (World.ZMax - World.ZMin - 8f);
                float y = 0.7f + (float)rng.NextDouble() * 6.4f;
                float w = 0.5f + (float)rng.NextDouble() * 1.9f;
                float h = 0.4f + (float)rng.NextDouble() * 1.5f;
                B.Box(parent, patch[rng.Next(patch.Length)], new Vector3(side * (World.FacadeX - 0.012f), y, z),
                      new Vector3(0.03f, h, w));
            }
            for (int i = 0; i < 16; i++)
            {
                int side = rng.Next(2) == 0 ? -1 : 1;
                float z = World.ZMin + 5f + (float)rng.NextDouble() * (World.ZMax - World.ZMin - 10f);
                float y = 1.0f + (float)rng.NextDouble() * 5.5f;
                B.Box(parent, crack, new Vector3(side * (World.FacadeX - 0.02f), y, z),
                      new Vector3(0.02f, 1.1f + (float)rng.NextDouble(), 0.035f),
                      Quaternion.Euler(side * (12f + (float)rng.NextDouble() * 16f), 0f, 0f));
            }
            for (int i = 0; i < 14; i++)
            {
                int side = rng.Next(2) == 0 ? -1 : 1;
                float z = World.ZMin + 6f + (float)rng.NextDouble() * (World.ZMax - World.ZMin - 12f);
                float y = 1.2f + (float)rng.NextDouble() * 1.6f;
                var m = paper[rng.Next(paper.Length)];
                B.Box(parent, m, new Vector3(side * (World.FacadeX - 0.02f), y, z), new Vector3(0.02f, 0.62f, 0.44f));
                B.Box(parent, paper[rng.Next(paper.Length)], new Vector3(side * (World.FacadeX - 0.03f), y - 0.30f, z + 0.18f),
                      new Vector3(0.02f, 0.26f, 0.30f), Quaternion.Euler(0f, 0f, side * 6f));
            }
            Debug.Log("[L7it] EnvArt wear: plinth, base wash, 40 patches, 16 cracks, 14 posters, cables");
        }

        // ---------------------------------------------------------------- surfaces
        // The street is built from primitives with flat CC0 materials. This pass puts a real
        // 1K scan on every one of them through the world-UV shader, so texel density stays the
        // same on a 2 m prop and a 12 m facade, and the tint the world chose survives.
        struct SurfSpec
        {
            public string Slot;
            public float Scale, Smooth, Metal, Bump;
        }

        static SurfSpec SpecFor(string name)
        {
            var s = new SurfSpec();
            if (string.IsNullOrEmpty(name)) return s;
            if (name.StartsWith("Plaster001")) { s.Slot = "plaster"; s.Scale = 0.50f; s.Smooth = 0.12f; s.Bump = 1.0f; }
            else if (name.StartsWith("Plaster007")) { s.Slot = "plaster"; s.Scale = 0.40f; s.Smooth = 0.10f; s.Bump = 0.8f; }
            else if (name.StartsWith("Tiles143")) { s.Slot = "tiles"; s.Scale = 0.80f; s.Smooth = 0.50f; s.Bump = 0.9f; }
            else if (name.StartsWith("Tiles007")) { s.Slot = "tiles"; s.Scale = 0.80f; s.Smooth = 0.58f; s.Bump = 0.9f; }
            else if (name.StartsWith("Asphalt033")) { s.Slot = "asphalt"; s.Scale = 0.18f; s.Smooth = 0.24f; s.Bump = 1.0f; }
            else if (name.StartsWith("PavingStones")) { s.Slot = "paving"; s.Scale = 0.33f; s.Smooth = 0.30f; s.Bump = 1.0f; }
            else if (name.StartsWith("Cobble")) { s.Slot = "cobble"; s.Scale = 0.55f; s.Smooth = 0.22f; s.Bump = 1.0f; }
            else if (name.StartsWith("Bricks097")) { s.Slot = "brick"; s.Scale = 0.50f; s.Smooth = 0.18f; s.Bump = 1.0f; }
            else if (name.StartsWith("Wood099")) { s.Slot = "wood"; s.Scale = 0.60f; s.Smooth = 0.32f; s.Bump = 0.8f; }
            else if (name.StartsWith("CorrugatedSteel")) { s.Slot = "steel"; s.Scale = 0.80f; s.Smooth = 0.45f; s.Metal = 0.7f; s.Bump = 1.0f; }
            else if (name.StartsWith("Fabric087")) { s.Slot = "cloth"; s.Scale = 0.60f; s.Smooth = 0.08f; s.Bump = 0.6f; }
            else if (name.StartsWith("Concrete046")) { s.Slot = "concrete"; s.Scale = 0.50f; s.Smooth = 0.20f; s.Bump = 0.9f; }
            else if (name.StartsWith("Metal063")) { s.Slot = "metal"; s.Scale = 0.70f; s.Smooth = 0.40f; s.Metal = 0.6f; s.Bump = 0.7f; }
            return s;
        }

        // The materials already carry the tint the world chose for each facade, and they are
        // already on the world-UV shader. So the texture goes underneath the tint rather than
        // replacing the material: nothing about colour, scale or batching changes.
        // A window is not a hole. Give the glass a dark tint and let the skybox sit in it.
        static void Glass(Transform root)
        {
            var rends = root.GetComponentsInChildren<MeshRenderer>(true);
            var seen = new HashSet<Material>();
            int n = 0;
            for (int i = 0; i < rends.Length; i++)
            {
                var m = rends[i].sharedMaterial;
                if (m == null || !seen.Add(m)) continue;
                if (m.name != "GlassDark" && m.name != "EnvGlass" && m.name != "TramGlass") continue;
                m.color = new Color(0.16f, 0.20f, 0.24f, 1f);
                m.SetFloat("_Glossiness", 0.95f);
                m.SetFloat("_Metallic", 0.85f);
                n++;
            }
            Debug.Log("[L7it] EnvArt glass: " + n);
        }

        public static void Surfaces(Transform root)
        {
            var seen = new HashSet<Material>();
            var rends = root.GetComponentsInChildren<MeshRenderer>(true);
            int touched = 0, noTex = 0;
            for (int i = 0; i < rends.Length; i++)
            {
                var m = rends[i].sharedMaterial;
                if (m == null || !seen.Add(m)) continue;
                var spec = SpecFor(m.name);
                if (spec.Slot == null) continue;
                var tex = Resources.Load<Texture2D>("Textures/Slots/env_" + spec.Slot);
                if (tex == null) { noTex++; continue; }
                if (!m.HasProperty("_MainTex")) continue;
                m.SetTexture("_MainTex", tex);
                var bump = Resources.Load<Texture2D>("Textures/Slots/env_" + spec.Slot + "_n");
                if (bump != null) { m.SetTexture("_BumpMap", bump); m.SetFloat("_BumpScale", spec.Bump); }
                if (m.HasProperty("_Scale")) m.SetFloat("_Scale", spec.Scale);
                if (m.HasProperty("_Grime")) m.SetFloat("_Grime", 0.34f);
                touched++;
            }
            Debug.Log("[L7it] EnvArt surfaces: " + touched + " materials textured, " + noTex + " had no slot file, of " + seen.Count);
        }

        // ---------------------------------------------------------------- graffiti
        // One CC0 spray set, cut out on thin plates at hand height. Where a wall is repainted
        // every year, the tag under it is older than the paint.
        static Material GraffitiMat()
        {
            var tex = Resources.Load<Texture2D>("Textures/Slots/env_graffiti");
            if (tex == null) return null;
            var mat = new Material(Shader.Find("Standard"));
            mat.name = "EnvGraffiti";
            mat.mainTexture = tex;
            mat.SetFloat("_Glossiness", 0.08f);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Mode", 1f);
            mat.SetOverrideTag("RenderType", "TransparentCutout");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
            mat.SetInt("_ZWrite", 1);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.SetFloat("_Cutoff", 0.45f);
            mat.renderQueue = 2450;
            return mat;
        }

        static void Graffiti(Transform parent)
        {
            var mats = new Material[6];
            int n = 0;
            for (int i = 0; i < mats.Length; i++)
            {
                mats[i] = TagMat(i);
                if (mats[i] != null) n++;
            }
            if (n == 0) return;
            var rng = new System.Random(991);
            float[] zs = { -63f, -47f, -33f, -12f, 9f, 26f, 41f, 58f };
            for (int i = 0; i < zs.Length; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                float w = 0.9f + (float)rng.NextDouble() * 0.9f;
                float h = w * 0.72f;
                float y = 0.75f + (float)rng.NextDouble() * 0.9f;
                B.Box(parent, mats[rng.Next(mats.Length)], new Vector3(side * (World.FacadeX - 0.02f), y, zs[i]),
                      new Vector3(0.04f, h, w));
            }
            // the mouth and the alley itself
            float faceZ = World.ZMin + 1.0f + 1.4f;
            B.Box(parent, mats[0], new Vector3(-5.2f, 1.05f, faceZ + 0.02f), new Vector3(1.3f, 0.95f, 0.04f));
            B.Box(parent, mats[1], new Vector3(3.4f, 0.95f, faceZ + 0.02f), new Vector3(1.1f, 0.8f, 0.04f));
            B.Box(parent, mats[2], new Vector3(-2.58f, 1.25f, faceZ - 6.0f), new Vector3(0.04f, 0.95f, 1.3f));
            B.Box(parent, mats[3], new Vector3(0.22f, 1.00f, faceZ - 11.0f), new Vector3(0.04f, 0.85f, 1.15f));
            Debug.Log("[L7it] EnvArt graffiti: " + (zs.Length + 4) + " tags from " + n + " cells");
        }

        static Material TagMat(int i)
        {
            var tex = Resources.Load<Texture2D>("Textures/Slots/env_tag" + i);
            if (tex == null) return null;
            var mat = new Material(Shader.Find("Standard"));
            mat.name = "EnvTag" + i;
            mat.mainTexture = tex;
            mat.SetFloat("_Glossiness", 0.06f);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Mode", 1f);
            mat.SetOverrideTag("RenderType", "TransparentCutout");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
            mat.SetInt("_ZWrite", 1);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.SetFloat("_Cutoff", 0.4f);
            mat.renderQueue = 2450;
            return mat;
        }

        // ---------------------------------------------------------------- kerb paint
        static void KerbPaint(Transform parent)
        {
            var red = Mats.Flat("EnvKerbRed", new Color(0.66f, 0.20f, 0.17f), 0.30f, 0f);
            var white = Mats.Flat("EnvKerbWhite", new Color(0.88f, 0.87f, 0.82f), 0.30f, 0f);
            float x = World.RoadHalf + 0.09f;
            int n = 0;
            for (float z = World.ZMin + 3f; z < World.ZMin + 56f; z += 2.6f)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    var m = (n % 2 == 0) ? red : white;
                    B.Box(parent, m, new Vector3(s * x, World.SidewalkY * 0.5f + 0.005f, z),
                          new Vector3(0.20f, World.SidewalkY + 0.02f, 1.3f));
                    n++;
                }
            }
            Debug.Log("[L7it] EnvArt kerb paint: " + n);
        }

        // ---------------------------------------------------------------- dressing
        static void Dressing(Transform parent)
        {
            var metal = Mats.Get("Metal063_v0");
            var dark = Mats.Flat("EnvBollardDark", new Color(0.13f, 0.14f, 0.15f), 0.45f, 0.6f);
            // bollards where the derb meets the road
            for (int i = 0; i < 4; i++)
            {
                float z = World.ZMin + 2.2f + i * 2.4f;
                B.Cyl(parent, dark, new Vector3(World.RoadHalf + 0.55f, World.SidewalkY + 0.45f, z), 0.09f, 0.9f);
                B.Cyl(parent, metal, new Vector3(World.RoadHalf + 0.55f, World.SidewalkY + 0.93f, z), 0.10f, 0.06f);
            }
            // rubble in the corners: what a wall leaves behind
            var stone = Mats.Tinted("Concrete046_v0", new Color(0.72f, 0.69f, 0.64f));
            float[] rz = { -71f, -55f, -38f, -19f, 3f, 22f, 44f };
            for (int i = 0; i < rz.Length; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                var baseP = new Vector3(side * (World.FacadeX - 0.55f), World.SidewalkY, rz[i]);
                for (int k = 0; k < 5; k++)
                {
                    float dx = ((k * 37) % 11) * 0.06f - 0.3f;
                    float dz = ((k * 53) % 13) * 0.07f - 0.4f;
                    float s = 0.14f + ((k * 29) % 7) * 0.04f;
                    B.Box(parent, stone, baseP + new Vector3(dx, s * 0.5f, dz),
                          new Vector3(s * 1.6f, s, s * 1.4f), Quaternion.Euler(0f, k * 23f, 0f));
                }
            }
            // two more bins down the street, and a crate left out
            Bin(parent, new Vector3(World.RoadHalf + 1.1f, World.SidewalkY, -52f), metal);
            Bin(parent, new Vector3(-(World.RoadHalf + 1.2f), World.SidewalkY, -26f), metal);
            Crates(parent, new Vector3(World.RoadHalf + 1.3f, World.SidewalkY, -64f));
            Debug.Log("[L7it] EnvArt dressing done");
        }

        // QA says the street receives no shadow. The street shader is a stock surface shader
        // (surf Standard, addshadow, fullforwardshadows), so it samples shadows like any other.
        // Log the facts instead of guessing: what the quality level says, what the sun says,
        // and what a wall renderer says.
        static void ShadowReport()
        {
            var sun = FindSun();
            var rends = Game.World.Root.GetComponentsInChildren<MeshRenderer>(true);
            int receiving = 0;
            for (int i = 0; i < rends.Length; i++) if (rends[i].receiveShadows) receiving++;
            string shaderName = rends.Length > 0 && rends[0].sharedMaterial != null && rends[0].sharedMaterial.shader != null
                ? rends[0].sharedMaterial.shader.name : "none";
            Debug.Log("[L7it] shadow facts: quality=" + QualitySettings.shadows
                      + " distance=" + QualitySettings.shadowDistance
                      + " cascades=" + QualitySettings.shadowCascades
                      + " sun=" + (sun == null ? "none" : sun.shadows + "/" + sun.shadowStrength.ToString("0.00"))
                      + " receiveShadows=" + receiving + "/" + rends.Length
                      + " firstShader=" + shaderName
                      + " ambient=" + RenderSettings.ambientMode + " " + RenderSettings.ambientIntensity.ToString("0.00"));
        }

        static Light FindSun()
        {
            var lights = Object.FindObjectsOfType<Light>();
            for (int i = 0; i < lights.Length; i++)
                if (lights[i].type == LightType.Directional) return lights[i];
            return null;
        }

        // ---------------------------------------------------------------- props
        // Real CC0 scans, fetched at build time into Resources, dressed along the walls the way
        // a street is actually dressed: things put down next to a door and left there.
        static readonly string[] PropIds =
        {
            "WoodenChair_01", "WoodenTable_01", "folding_wooden_stool", "brass_pot_01",
            "brass_pot_02", "ceramic_pot", "Lantern_01", "brass_diya_lantern",
            "cardboard_box_01", "CheeseBox_01", "Shelf_01", "CoffeeTable_01",
            "SchoolChair_01", "GreenChair_01", "dining_chair_02", "dining_table",
            "drawer_cabinet", "carved_wooden_plate", "bleach_bottle", "binder_notebook",
            "crystalline_iceplant", "boombox", "WoodenTable_02", "WoodenTable_03",
        };

        static void Props(Transform parent)
        {
            var models = new List<GameObject>();
            for (int i = 0; i < PropIds.Length; i++)
            {
                var go = Resources.Load<GameObject>("Props/" + PropIds[i] + "/" + PropIds[i]);
                if (go != null) models.Add(go);
            }
            Debug.Log("[L7it] EnvArt props: " + models.Count + "/" + PropIds.Length + " models");
            if (models.Count == 0) return;

            var rng = new System.Random(1207);
            var group = new GameObject("Props").transform;
            group.SetParent(parent, false);
            int placed = 0;
            for (int i = 0; i < 150; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                float z = World.ZMin + 5f + (float)rng.NextDouble() * 104f;
                float x = side * (World.FacadeX - 0.75f - (float)rng.NextDouble() * 0.7f);
                var model = models[rng.Next(models.Count)];
                var go = Object.Instantiate(model, group);
                go.name = model.name;
                go.transform.localPosition = new Vector3(x, World.SidewalkY, z);
                float yaw = side > 0
                    ? 180f + ((float)rng.NextDouble() - 0.5f) * 70f
                    : ((float)rng.NextDouble() - 0.5f) * 70f;
                go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                float s = 0.95f + (float)rng.NextDouble() * 0.2f;
                go.transform.localScale = new Vector3(s, s, s);
                var rends = go.GetComponentsInChildren<MeshRenderer>();
                for (int r = 0; r < rends.Length; r++)
                {
                    rends[r].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    rends[r].receiveShadows = true;
                }
                placed++;
            }
            Debug.Log("[L7it] EnvArt props placed: " + placed);
        }

        // ---------------------------------------------------------------- ground colliders
        // Foot IK raycasts down from the soles and found nothing, because every primitive in
        // the street destroys its collider. These are the walkable surfaces, as boxes: the
        // road, both pavements, the kerb lips, the derb floor, its threshold and every step.
        // Layer 0 (Default) so any raycast mask that includes the default layer finds them.
        static void GroundColliders(Transform parent)
        {
            var root = new GameObject("GroundColliders").transform;
            root.SetParent(parent, false);
            float midZ = (World.ZMin + World.ZMax) * 0.5f;
            float len = World.ZMax - World.ZMin;
            float walkW = World.FacadeX - World.RoadHalf;

            // road: top at y = 0.00
            AddBox(root, new Vector3(0f, -0.50f, midZ), new Vector3(World.RoadHalf * 2f, 1f, len));
            // pavements: top at y = 0.16
            for (int s = -1; s <= 1; s += 2)
            {
                AddBox(root, new Vector3(s * (World.RoadHalf + walkW * 0.5f), World.SidewalkY - 0.50f, midZ),
                       new Vector3(walkW, 1f, len));
                // kerb lip: top at 0.19
                AddBox(root, new Vector3(s * (World.RoadHalf + 0.09f), 0.19f - 0.50f, midZ),
                       new Vector3(0.18f, 1f, len));
            }

            // the derb: floor at 0.24, threshold at 0.30, then the steps
            float zMouth = World.ZMin + 1.0f;
            float faceZ = zMouth + 1.4f;
            float zEnd = World.ZMin - 17.0f;
            float xW = -2.6f, xE = 0.2f;
            float floorTop = World.SidewalkY + 0.08f;
            float derbLen = faceZ - zEnd + 1.0f;
            AddBox(root, new Vector3((xW + xE) * 0.5f, floorTop - 0.50f, faceZ - derbLen * 0.5f),
                   new Vector3(xE - xW, 1f, derbLen));
            AddBox(root, new Vector3((xW + xE) * 0.5f, 0.30f - 0.50f, faceZ + 0.1f),
                   new Vector3(xE - xW + 0.4f, 1f, 0.5f));

            int steps = 12;
            float rise = 0.19f, run = (4.2f) / steps;
            float zBottom = zEnd + 4.2f;
            for (int i = 0; i < steps; i++)
            {
                float top = World.SidewalkY + (i + 1) * rise;
                float z = zBottom - (i + 0.5f) * run;
                AddBox(root, new Vector3((xW + xE) * 0.5f, top - 0.50f, z),
                       new Vector3(xE - xW, 1f, run + 0.02f));
            }
            float topY = World.SidewalkY + steps * rise;
            AddBox(root, new Vector3((xW + xE) * 0.5f, topY - 0.50f, zEnd - 0.7f), new Vector3(xE - xW, 1f, 1.4f));

            Debug.Log("[L7it] EnvArt ground colliders: road 0.00, pavement 0.16, kerb 0.19, derb 0.24, threshold 0.30, stairs 0.19 steps from " + topY.ToString("0.00") + ", layer 0");
        }

        static void AddBox(Transform parent, Vector3 centre, Vector3 size)
        {
            var go = new GameObject("col");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = centre;
            go.layer = 0;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size;
        }

        // ---------------------------------------------------------------- trees and signs
        // Two things the reference photograph has that break the facades: trees growing out of
        // the pavement, and small ordinary blue shop signs.
        static void Trees(Transform parent)
        {
            var bark = Mats.Tinted("Wood099_v2", new Color(0.42f, 0.34f, 0.26f));
            var leaf = Mats.Flat("EnvLeaf", new Color(0.20f, 0.34f, 0.16f), 0.10f, 0f);
            var leaf2 = Mats.Flat("EnvLeaf2", new Color(0.26f, 0.40f, 0.18f), 0.10f, 0f);
            var pit = Mats.Flat("EnvPit", new Color(0.16f, 0.14f, 0.12f), 0.05f, 0f);
            float[] zs = { -66f, -52f, -31f, -14f, 4f, 21f, 38f, 55f };
            for (int i = 0; i < zs.Length; i++)
            {
                int side = i % 2 == 0 ? 1 : -1;
                float x = side * (World.RoadHalf + 0.85f);
                B.Box(parent, pit, new Vector3(x, World.SidewalkY + 0.01f, zs[i]), new Vector3(0.9f, 0.03f, 0.9f));
                float th = 3.4f + (i % 3) * 0.6f;
                B.Cyl(parent, bark, new Vector3(x, World.SidewalkY + th * 0.5f, zs[i]), 0.13f, th);
                for (int k = 0; k < 5; k++)
                {
                    float a = k * 72f;
                    var off = Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, 0.55f);
                    var blob = B.Sphere(parent, k % 2 == 0 ? leaf : leaf2,
                        new Vector3(x, World.SidewalkY + th + 0.35f + (k % 2) * 0.3f, zs[i]) + off, 0.85f);
                    blob.transform.localScale = new Vector3(1.5f, 1.0f, 1.5f);
                }
            }
            Debug.Log("[L7it] EnvArt trees: " + zs.Length);
        }

        static void ShopSigns(Transform parent)
        {
            var blue = Mats.Flat("EnvSignBlue", new Color(0.09f, 0.22f, 0.44f), 0.25f, 0f);
            var white = new Color(0.95f, 0.95f, 0.93f);
            string[] names = { "LIBRAIRIE", "EPICERIE", "TELECOM", "QUINCAILLERIE", "SNACK", "PHARMACIE" };
            float[] zs = { -58f, -44f, -22f, -6f, 12f, 33f };
            for (int i = 0; i < names.Length; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                float x = side * (World.FacadeX - 0.06f);
                B.Box(parent, blue, new Vector3(x, 3.1f, zs[i]), new Vector3(0.06f, 0.42f, 1.5f));
                Sign.Text(parent, names[i], new Vector3(side * (World.FacadeX - 0.11f), 3.1f, zs[i]),
                          Quaternion.Euler(0f, side > 0 ? 90f : 270f, 0f), 0.2f, white, 1.4f, 64);
            }
            Debug.Log("[L7it] EnvArt shop signs: " + names.Length);
        }

        // ---------------------------------------------------------------- the two places
        // The cafe and the boulangerie are where the story happens, and the thing that makes
        // either read is a lit inside behind an opening, not a dark rectangle. So: a terrace on
        // the pavement under a green canvas awning, a display window with bread in it and a
        // warm light behind, and terracotta pots along the kerb.
        static void Terrace(Transform parent)
        {
            var green = Mats.Flat("EnvAwningGreen", new Color(0.12f, 0.29f, 0.23f), 0.18f, 0f);
            var canvasUnder = Mats.Flat("EnvAwningUnder", new Color(0.22f, 0.40f, 0.32f), 0.12f, 0f);
            var wood = Mats.Get("Wood099_v2");
            var iron = Mats.Flat("EnvCafeIron", new Color(0.10f, 0.10f, 0.11f), 0.45f, 0.5f);
            var rattan = Mats.Flat("EnvRattan", new Color(0.62f, 0.50f, 0.34f), 0.12f, 0f);
            var terra = Mats.Flat("EnvTerracotta", new Color(0.66f, 0.38f, 0.26f), 0.12f, 0f);
            var leaf = Mats.Flat("EnvPotLeaf", new Color(0.20f, 0.36f, 0.16f), 0.10f, 0f);
            var warm = Mats.Flat("EnvShopGlow", new Color(1f, 0.72f, 0.38f), 0.9f, 0f);

            // --- cafe, east side: awning over the pavement
            float zc = -11f;
            var awn = B.Box(parent, green, new Vector3(World.FacadeX - 1.15f, 2.92f, zc), new Vector3(2.4f, 0.07f, 9.2f));
            awn.transform.localRotation = Quaternion.Euler(0f, 0f, -9f);
            B.Box(parent, canvasUnder, new Vector3(World.FacadeX - 2.25f, 2.62f, zc), new Vector3(0.06f, 0.34f, 9.2f));
            for (int i = 0; i < 5; i++)
                B.Box(parent, iron, new Vector3(World.FacadeX - 2.3f, 1.9f, zc - 4f + i * 2f), new Vector3(0.05f, 1.6f, 0.05f));

            // the lit room behind the open front: a warm panel and a counter silhouette
            B.Box(parent, warm, new Vector3(World.FacadeX - 0.02f, 1.7f, zc), new Vector3(0.04f, 2.6f, 8.6f));
            B.Box(parent, Mats.Flat("EnvCafeCounter", new Color(0.30f, 0.20f, 0.13f), 0.25f, 0f),
                  new Vector3(World.FacadeX - 0.45f, 1.0f, zc + 1.2f), new Vector3(0.55f, 1.0f, 3.2f));
            B.Box(parent, Mats.Flat("EnvCafeShelf", new Color(0.22f, 0.15f, 0.10f), 0.25f, 0f),
                  new Vector3(World.FacadeX - 0.3f, 2.2f, zc - 2.2f), new Vector3(0.3f, 0.08f, 2.6f));
            ShopLight(parent, new Vector3(World.FacadeX - 0.7f, 2.3f, zc), 7f, 1.9f);

            // terrace furniture: three round tables, two chairs each, turned to the street
            for (int t = 0; t < 3; t++)
            {
                float z = zc - 3.4f + t * 3.4f;
                float x = World.FacadeX - 1.55f;
                B.Cyl(parent, rattan, new Vector3(x, 0.72f, z), 0.36f, 0.05f);
                B.Cyl(parent, iron, new Vector3(x, 0.36f, z), 0.045f, 0.72f);
                B.Cyl(parent, iron, new Vector3(x, 0.03f, z), 0.22f, 0.05f);
                Chair(parent, rattan, iron, new Vector3(x - 0.62f, 0f, z), 90f);
                Chair(parent, rattan, iron, new Vector3(x + 0.62f, 0f, z), 270f);
            }

            // the chalkboard on the pavement
            var board = Mats.Flat("EnvChalkBoard", new Color(0.10f, 0.13f, 0.11f), 0.1f, 0f);
            B.Box(parent, wood, new Vector3(World.FacadeX - 2.05f, 0.85f, zc - 4.6f), new Vector3(0.06f, 0.9f, 0.66f), Quaternion.Euler(0f, 0f, -7f));
            B.Box(parent, board, new Vector3(World.FacadeX - 2.02f, 0.85f, zc - 4.6f), new Vector3(0.03f, 0.74f, 0.52f), Quaternion.Euler(0f, 0f, -7f));

            // --- boulangerie, west side: a display window with bread and light behind it
            float zb = -30f;
            B.Box(parent, warm, new Vector3(-(World.FacadeX - 0.02f), 1.55f, zb), new Vector3(0.04f, 2.1f, 5.6f));
            B.Box(parent, wood, new Vector3(-(World.FacadeX - 0.22f), 0.78f, zb), new Vector3(0.42f, 0.10f, 4.6f));
            B.Box(parent, wood, new Vector3(-(World.FacadeX - 0.22f), 1.42f, zb), new Vector3(0.42f, 0.10f, 4.6f));
            var bread = Mats.Flat("EnvBread", new Color(0.72f, 0.50f, 0.24f), 0.20f, 0f);
            for (int i = 0; i < 14; i++)
            {
                float z = zb - 2.1f + (i % 7) * 0.62f;
                float y = i < 7 ? 0.90f : 1.54f;
                var loaf = B.Sphere(parent, bread, new Vector3(-(World.FacadeX - 0.30f), y, z), 0.11f);
                loaf.transform.localScale = new Vector3(0.22f, 0.13f, 0.34f);
            }
            ShopLight(parent, new Vector3(-(World.FacadeX - 0.6f), 2.0f, zb), 6f, 1.7f);
            // the blue crate of bread on the pavement
            var crate = Mats.Flat("EnvBreadCrate", new Color(0.16f, 0.28f, 0.52f), 0.35f, 0f);
            B.Box(parent, crate, new Vector3(-(World.FacadeX - 0.9f), World.SidewalkY + 0.15f, zb + 1.9f), new Vector3(0.5f, 0.3f, 0.36f));

            // --- terracotta pots along the kerb, with something growing out of each
            float[] pz = { -18.5f, -15.2f, -6.4f, -3.2f, -33.5f, -26.6f, -21.4f, 6f, 18f };
            for (int i = 0; i < pz.Length; i++)
            {
                int side = i % 3 == 0 ? 1 : (i % 3 == 1 ? -1 : 1);
                float x = side * (World.FacadeX - 0.55f);
                B.Cyl(parent, terra, new Vector3(x, World.SidewalkY + 0.22f, pz[i]), 0.24f, 0.44f);
                var bush = B.Sphere(parent, leaf, new Vector3(x, World.SidewalkY + 0.72f, pz[i]), 0.34f);
                bush.transform.localScale = new Vector3(0.9f, 1.2f, 0.9f);
            }
            Debug.Log("[L7it] EnvArt terrace + boulangerie + " + pz.Length + " pots");
        }

        static void Chair(Transform parent, Material seatMat, Material frameMat, Vector3 pos, float yaw)
        {
            var go = new GameObject("chair");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var t = go.transform;
            B.Box(t, seatMat, new Vector3(0f, 0.45f, 0f), new Vector3(0.44f, 0.05f, 0.44f));
            B.Box(t, seatMat, new Vector3(0f, 0.72f, -0.21f), new Vector3(0.44f, 0.5f, 0.05f));
            for (int i = 0; i < 4; i++)
            {
                float dx = (i % 2 == 0 ? -0.18f : 0.18f);
                float dz = (i < 2 ? -0.18f : 0.18f);
                B.Box(t, frameMat, new Vector3(dx, 0.22f, dz), new Vector3(0.04f, 0.44f, 0.04f));
            }
        }

        static void ShopLight(Transform parent, Vector3 p, float range, float intensity)
        {
            var go = new GameObject("shoplight");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = p;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.74f, 0.45f);
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        // ---------------------------------------------------------------- the centre, the bab
        // The Centre de francais is the destination of the first act, and the stone bab is the
        // vista that closes the street. Both come straight from his photographs.
        static void CentreFrancais(Transform parent)
        {
            float z = 17.5f;
            int side = -1;
            float x = side * (World.FacadeX - 0.1f);
            var stone = Mats.Tinted("Concrete046_v1", new Color(0.80f, 0.76f, 0.68f));
            var door = Mats.Tinted("Wood099_v0", new Color(0.45f, 0.30f, 0.18f));
            var glass = Mats.Flat("EnvCentreGlass", new Color(0.12f, 0.16f, 0.19f), 0.9f, 0.7f);
            var notice = Mats.Flat("EnvNotice", new Color(0.93f, 0.92f, 0.86f), 0.2f, 0f);
            var black = Mats.Flat("EnvPlaque", new Color(0.07f, 0.07f, 0.08f), 0.4f, 0.2f);
            var iron = Mats.Flat("EnvRail", new Color(0.09f, 0.09f, 0.10f), 0.5f, 0.6f);

            // three stone steps up to the door: full depth to the wall, each higher one set
            // back, with a nosing that catches the light on the front edge
            var nose = Mats.Flat("EnvStepNose", new Color(0.88f, 0.85f, 0.78f), 0.25f, 0f);
            for (int i = 0; i < 3; i++)
            {
                float w = 1.02f - i * 0.34f;
                float top = World.SidewalkY + (i + 1) * 0.15f;
                B.Box(parent, stone, new Vector3(x - side * (w * 0.5f), top - 0.075f, z), new Vector3(w, 0.15f, 3.4f));
                B.Box(parent, nose, new Vector3(x - side * (w - 0.03f), top + 0.005f, z), new Vector3(0.09f, 0.03f, 3.42f));
            }

            // the tall wooden double door, with its seam and two handles
            B.Box(parent, door, new Vector3(x - side * 0.06f, World.SidewalkY + 1.45f, z), new Vector3(0.10f, 2.9f, 1.9f));
            B.Box(parent, Mats.Flat("EnvDoorSeam", new Color(0.06f, 0.05f, 0.04f), 0.2f, 0f),
                  new Vector3(x - side * 0.10f, World.SidewalkY + 1.45f, z), new Vector3(0.03f, 2.9f, 0.04f));
            for (int i = 0; i < 2; i++)
                B.Box(parent, iron, new Vector3(x - side * 0.12f, World.SidewalkY + 1.35f, z + (i == 0 ? -0.18f : 0.18f)),
                      new Vector3(0.05f, 0.5f, 0.05f));

            // glass either side, with notices taped inside
            for (int i = 0; i < 2; i++)
            {
                float zz = z + (i == 0 ? -1.75f : 1.75f);
                B.Box(parent, glass, new Vector3(x - side * 0.02f, World.SidewalkY + 1.5f, zz), new Vector3(0.06f, 2.4f, 1.4f));
                for (int k = 0; k < 3; k++)
                    B.Box(parent, notice, new Vector3(x + side * 0.02f, World.SidewalkY + 1.5f + (k - 1) * 0.5f, zz + (k % 2) * 0.2f),
                          new Vector3(0.02f, 0.28f, 0.21f));
            }

            // the black plaque with white lettering
            B.Box(parent, black, new Vector3(x - side * 0.04f, World.SidewalkY + 3.35f, z + 1.3f), new Vector3(0.06f, 0.62f, 1.5f));
            Sign.Text(parent, "CENTRE DE FRANCAIS", new Vector3(x - side * 0.09f, World.SidewalkY + 3.35f, z + 1.3f),
                      Quaternion.Euler(0f, side > 0 ? 90f : 270f, 0f), 0.16f, new Color(0.96f, 0.96f, 0.94f), 1.5f, 54);

            // iron handrail on the wall, one bracket at each end
            B.Box(parent, iron, new Vector3(x - side * 0.55f, World.SidewalkY + 1.05f, z - 1.0f), new Vector3(0.05f, 0.05f, 2.6f));
            B.Box(parent, iron, new Vector3(x - side * 0.3f, World.SidewalkY + 1.0f, z - 2.2f), new Vector3(0.5f, 0.04f, 0.04f));
            B.Box(parent, iron, new Vector3(x - side * 0.3f, World.SidewalkY + 1.0f, z + 0.2f), new Vector3(0.5f, 0.04f, 0.04f));

            // pots either side of the steps
            var terra = Mats.Flat("EnvTerracotta", new Color(0.66f, 0.38f, 0.26f), 0.12f, 0f);
            var leaf = Mats.Flat("EnvPotLeaf", new Color(0.20f, 0.36f, 0.16f), 0.10f, 0f);
            for (int i = 0; i < 2; i++)
            {
                float zz = z + (i == 0 ? -2.6f : 2.6f);
                B.Cyl(parent, terra, new Vector3(x - side * 0.55f, World.SidewalkY + 0.26f, zz), 0.26f, 0.52f);
                var bush = B.Sphere(parent, leaf, new Vector3(x - side * 0.55f, World.SidewalkY + 0.82f, zz), 0.36f);
                bush.transform.localScale = new Vector3(0.9f, 1.25f, 0.9f);
            }
            Debug.Log("[L7it] EnvArt centre de francais built at z=" + z);
        }

        // The bab: a stone face over the derb mouth, pointed horseshoe arch, palms behind.
        static void Bab(Transform parent)
        {
            float zMouth = World.ZMin + 1.0f;
            float faceZ = zMouth + 1.4f;
            var stone = Mats.Tinted("Concrete046_v0", new Color(0.86f, 0.78f, 0.62f));
            var stoneDark = Mats.Tinted("Concrete046_v1", new Color(0.70f, 0.62f, 0.50f));

            // piers either side of the opening, standing proud of the return facades
            B.Box(parent, stone, new Vector3(-3.15f, World.SidewalkY + 3.1f, faceZ + 0.30f), new Vector3(1.1f, 6.2f, 0.62f));
            B.Box(parent, stone, new Vector3(0.75f, World.SidewalkY + 3.1f, faceZ + 0.30f), new Vector3(1.1f, 6.2f, 0.62f));
            // spandrel over the arch, and a cornice
            B.Box(parent, stone, new Vector3(-1.2f, World.SidewalkY + 5.35f, faceZ + 0.30f), new Vector3(5.0f, 1.5f, 0.62f));
            B.Box(parent, stoneDark, new Vector3(-1.2f, World.SidewalkY + 6.18f, faceZ + 0.34f), new Vector3(5.2f, 0.22f, 0.72f));
            // the pointed horseshoe ring
            float r = 1.4f, spring = 3.0f;
            for (int i = 0; i < 15; i++)
            {
                float a = Mathf.PI * i / 14f;
                float px = -1.2f - Mathf.Cos(a) * r;
                float py = World.SidewalkY + spring + Mathf.Sin(a) * r * 1.05f;
                B.Box(parent, stoneDark, new Vector3(px, py, faceZ + 0.30f),
                      new Vector3(0.40f, 0.46f, 0.64f), Quaternion.Euler(0f, 0f, 90f - a * Mathf.Rad2Deg));
            }
            // palms seen through the opening, so the vista has something to close on
            var trunk = Mats.Flat("EnvPalmTrunk", new Color(0.44f, 0.36f, 0.26f), 0.1f, 0f);
            var frond = Mats.Flat("EnvPalmFrond", new Color(0.18f, 0.34f, 0.16f), 0.08f, 0f);
            B.Cyl(parent, trunk, new Vector3(-1.2f, 2.6f, World.ZMin - 6f), 0.16f, 5.2f);
            for (int f = 0; f < 8; f++)
            {
                float a = f * 45f;
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                B.Box(parent, frond, new Vector3(-1.2f, 5.2f, World.ZMin - 6f) + dir * 1.1f + Vector3.up * 0.2f,
                      new Vector3(0.44f, 0.10f, 2.0f), Quaternion.Euler(-16f, a, 0f));
            }
            Debug.Log("[L7it] EnvArt bab built over the derb mouth");
        }

        // Air-conditioning units at first-floor level, and scooters at the kerb.
        static void ACAndScooters(Transform parent)
        {
            var white = Mats.Flat("EnvACWhite", new Color(0.86f, 0.85f, 0.82f), 0.35f, 0.1f);
            var grille = Mats.Flat("EnvACGrille", new Color(0.30f, 0.31f, 0.32f), 0.3f, 0.4f);
            var rng = new System.Random(2024);
            for (float z = World.ZMin + 10f; z < World.ZMax - 10f; z += 8.5f)
            {
                int side = rng.Next(2) == 0 ? -1 : 1;
                float y = 4.2f + (float)rng.NextDouble() * 0.8f;
                B.Box(parent, white, new Vector3(side * (World.FacadeX - 0.32f), y, z), new Vector3(0.55f, 0.6f, 0.9f));
                B.Box(parent, grille, new Vector3(side * (World.FacadeX - 0.60f), y, z), new Vector3(0.04f, 0.48f, 0.78f));
            }

            var body = Mats.Flat("EnvScootBody", new Color(0.16f, 0.17f, 0.19f), 0.45f, 0.4f);
            var seat = Mats.Flat("EnvScootSeat", new Color(0.06f, 0.06f, 0.07f), 0.2f, 0f);
            var tyre = Mats.Flat("EnvTyre", new Color(0.05f, 0.05f, 0.05f), 0.15f, 0f);
            float[] zs = { -70f, -60f, -41f, -25f, -8f, 9f, 30f, 47f, 62f };
            for (int i = 0; i < zs.Length; i++)
            {
                int side = i % 2 == 0 ? 1 : -1;
                float x = side * (World.RoadHalf + 0.65f);
                var go = new GameObject("scooter");
                go.transform.SetParent(parent, false);
                go.transform.localPosition = new Vector3(x, World.SidewalkY, zs[i]);
                go.transform.localRotation = Quaternion.Euler(0f, side > 0 ? 96f : 264f, 0f);
                var t = go.transform;
                B.Cyl(t, tyre, new Vector3(0f, 0.26f, 0.62f), 0.26f, 0.09f);
                B.Cyl(t, tyre, new Vector3(0f, 0.26f, -0.62f), 0.26f, 0.09f);
                B.Box(t, body, new Vector3(0f, 0.52f, 0f), new Vector3(0.26f, 0.34f, 1.1f));
                B.Box(t, seat, new Vector3(0f, 0.76f, -0.18f), new Vector3(0.28f, 0.12f, 0.6f));
                B.Box(t, body, new Vector3(0f, 0.92f, 0.55f), new Vector3(0.06f, 0.62f, 0.06f));
                B.Box(t, body, new Vector3(0f, 1.20f, 0.55f), new Vector3(0.62f, 0.05f, 0.05f));
            }
            Debug.Log("[L7it] EnvArt ac units + " + zs.Length + " scooters");
        }

        // ---------------------------------------------------------------- frames
        // ?env=derb-mouth | derb-inside | derb-stairs puts the camera there and hides the HUD.
        static void ApplyShot()
        {
            string url = Application.absoluteURL;
            if (string.IsNullOrEmpty(url) || url.IndexOf("env=") < 0) return;
            string name = url.Substring(url.IndexOf("env=") + 4);
            int amp = name.IndexOf('&');
            if (amp >= 0) name = name.Substring(0, amp);

            var p = Game.Player;
            if (p == null || p.Cam == null) return;
            if (Game.Hud != null) Game.Hud.gameObject.SetActive(false);

            float zMouth = World.ZMin + 1.0f;
            if (name == "derb-inside")
                p.FreezeCamera(new Vector3(-1.15f, 1.60f, zMouth - 1.0f), new Vector3(-2.2f, 1.10f, zMouth - 8.5f), 62f);
            else if (name == "derb-stairs")
                p.FreezeCamera(new Vector3(-1.20f, 1.55f, zMouth - 10.0f), new Vector3(-1.2f, 1.85f, zMouth - 18.5f), 58f);
            else
                p.FreezeCamera(new Vector3(5.6f, 1.75f, zMouth + 20.0f), new Vector3(-1.5f, 2.10f, zMouth - 3.0f), 38f);
            Debug.Log("[L7it] env shot " + name);
        }
    }
}
