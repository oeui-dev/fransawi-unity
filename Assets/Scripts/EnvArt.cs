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

        // The world is built by Bootstrap, which can finish after AfterSceneLoad fires. Returning
        // here on a null world made every pass in this file do nothing and log nothing - six
        // silent failures in one guard. So the hook now waits, and if it times out it says so
        // with an error rather than a return.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            Debug.Log("[L7it] EnvArt hook: waiting for world");
            var go = new GameObject("EnvArtWait");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<EnvArtWait>();
        }

        internal static void Run()
        {
            try
            {
                var root = new GameObject("EnvArt").transform;
                root.SetParent(Game.World.Root, false);
                BuildDerbMouth(root);
                Wear(root);
                GroundSkin(Game.World.Root);
                Surfaces(Game.World.Root);
                Glass(Game.World.Root);
                Props(root);
                GroundColliders(root);
                EnvArtKit.Build(root);
                Trees(root);
                ShopSigns(root);
                FillBays(root);
                StreetBand(root);
                StreetClause(root);
                PavementGoods(root);
                BarredWindows(root);
                StreetPlates(root);
                ClassroomDressing(root);
                FacadeRelief(root);
                ShuttersAndDado(root);
                CafeInterior(root);
                DarHassan(root);
                Terrace(root);
                CentreFrancais(root);
                Bab(root);
                Corner(root);
                ACAndScooters(root);
                Graffiti(root);
                KerbPaint(root);
                StreetGrit(root);
                GroundDetail(root);
                FacadeSkin(root);
                StreetLife(root);
                Dressing(root);
                StaticBatchingUtility.Combine(root.gameObject);
                Debug.Log("[L7it] EnvArt tones: " + ToneCount + " shared colour materials for the whole street");
                BatchReport();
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
            var dark = Tone("EnvDark", new Color(0.05f, 0.045f, 0.04f), 0.05f, 0f);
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

            // the west wall stops 6 m short of the end and starts again past the turn, so the
            // derb bends west instead of dying in a wall
            float turnN = zEnd + 6.0f, turnS = zEnd + 2.6f;
            AlleyWall(parent, new Vector3(xW - 0.15f, wallY, (faceZ + turnN) * 0.5f), 0.3f, 7.6f, faceZ - turnN, white, washW);
            AlleyWall(parent, new Vector3(xW - 0.15f, wallY, (turnS + (zEnd - 1.0f)) * 0.5f), 0.3f, 7.6f, turnS - zEnd + 1.0f, white, washW);
            AlleyWall(parent, new Vector3(xE + 0.15f, wallY, faceZ - len * 0.5f), 0.3f, 6.8f, len, white, washE);

            // --- the sabat: a room carried over the mouth on a horseshoe arch
            Sabat(parent, (xW + xE) * 0.5f, faceZ, xE - xW, 3.2f, white, washW, wood, dark);

            // --- the fountain inside, on the left wall
            Fountain(parent, xW, faceZ - 6.5f, stone, tile, metal, dark);

            // --- the far end turns west instead of ending in a wall. A derb that ends in a wall
            // is a courtyard; a derb that turns a corner is a street, and fog needs the distance.
            float bEndX = xW - 5.2f;                       // the branch runs 5.2 m west
            float bMidZ = (turnN + turnS) * 0.5f;
            B.Box(parent, cobble, new Vector3((xW + bEndX) * 0.5f, wallY + 0.02f, bMidZ),
                  new Vector3(xW - bEndX, 0.12f, turnN - turnS));
            B.Box(parent, white, new Vector3((xW + bEndX) * 0.5f, wallY + 3.8f, turnN + 0.15f),
                  new Vector3(xW - bEndX + 0.3f, 7.6f, 0.3f));
            B.Box(parent, washE, new Vector3((xW + bEndX) * 0.5f, wallY + 3.4f, turnS - 0.15f),
                  new Vector3(xW - bEndX + 0.3f, 6.8f, 0.3f));
            // the branch climbs six steps to a door, and the light dies before the door
            for (int i = 0; i < 6; i++)
            {
                float x = xW - 2.6f - i * 0.34f;
                B.Box(parent, stone, new Vector3(x, wallY + (i + 1) * 0.19f * 0.5f + 0.06f, bMidZ),
                      new Vector3(0.34f, (i + 1) * 0.19f, turnN - turnS - 0.1f));
            }
            float doorY = wallY + 6 * 0.19f;
            B.Box(parent, stone, new Vector3(bEndX - 0.15f, wallY + 3.6f, bMidZ), new Vector3(0.3f, 7.2f, turnN - turnS + 0.6f));
            B.Box(parent, wood, new Vector3(bEndX + 0.02f, doorY + 1.05f, bMidZ + 0.35f), new Vector3(0.10f, 2.10f, 1.00f));
            B.Box(parent, dark, new Vector3(bEndX + 0.09f, doorY + 1.05f, bMidZ + 0.35f), new Vector3(0.04f, 1.95f, 0.86f));
            B.Box(parent, dark, new Vector3(bEndX + 1.6f, wallY + 3.2f, bMidZ), new Vector3(3.0f, 6.4f, turnN - turnS - 0.1f));
            Bulb(parent, new Vector3(bEndX + 1.9f, wallY + 2.55f, bMidZ));
            // the alley itself still stops, 7 m past the turn and out of sight
            B.Box(parent, stone, new Vector3((xW + xE) * 0.5f, wallY + 3.4f, zEnd - 1.15f), new Vector3(xE - xW, 6.8f, 0.3f));
            B.Box(parent, dark, new Vector3((xW + xE) * 0.5f, wallY + 1.2f, zEnd - 0.95f), new Vector3(xE - xW - 0.2f, 2.4f, 0.06f));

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
            B.Box(parent, Tone("EnvGlass", new Color(0.06f, 0.08f, 0.09f), 0.8f, 0.4f),
                  new Vector3(sx, 5.0f, centre.z + size.z * 0.5f + 0.01f), new Vector3(0.95f, 1.3f, 0.05f));
            B.Box(parent, shut, new Vector3(sx - 0.52f, 5.0f, centre.z + size.z * 0.5f + 0.06f), new Vector3(0.5f, 1.34f, 0.05f));
            B.Box(parent, shut, new Vector3(sx + 0.52f, 5.0f, centre.z + size.z * 0.5f + 0.06f), new Vector3(0.5f, 1.34f, 0.05f));
            if (door)
            {
                float dx = centre.x + size.x * 0.3f;
                B.Box(parent, Tone("EnvDoorDark", new Color(0.09f, 0.07f, 0.06f), 0.1f, 0f),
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
            B.Box(parent, Tone("EnvCable", new Color(0.05f, 0.05f, 0.055f), 0.3f, 0f),
                  new Vector3(centre.x + (thick * 0.5f + 0.03f) * (centre.x < 0f ? 1f : -1f), centre.y + 3.4f, centre.z),
                  new Vector3(0.05f, 0.05f, len));
            B.Box(parent, Tone("EnvCable2", new Color(0.10f, 0.09f, 0.08f), 0.3f, 0f),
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
            var water = B.Quad(parent, Tone("EnvWater", new Color(0.10f, 0.20f, 0.20f), 0.95f, 0.3f),
                               new Vector3(x, 0.90f, z), new Vector3(90f, 0f, 0f), new Vector2(1.6f, 0.44f));
            water.name = "fountain_water";
            // spout and the worn lip
            B.Cyl(parent, metal, new Vector3(xWall + 0.34f, 1.15f, z), 0.035f, 0.28f, Quaternion.Euler(0f, 0f, 90f));
            B.Box(parent, stone, new Vector3(x - 0.30f, 0.90f, z), new Vector3(0.06f, 0.06f, 1.8f));
            // a bucket left on the lip
            B.Cyl(parent, Tone("EnvBucketGrey", new Color(0.62f, 0.63f, 0.60f), 0.3f, 0f),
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
            var wire = Tone("EnvBulbWire", new Color(0.03f, 0.03f, 0.03f), 0.3f, 0f);
            B.Box(parent, wire, new Vector3(p.x, p.y + 0.5f, p.z), new Vector3(3.4f, 0.02f, 0.02f));
            B.Box(parent, wire, new Vector3(p.x, p.y + 0.25f, p.z), new Vector3(0.02f, 0.5f, 0.02f));
            var glass = Tone("EnvBulb", new Color(1f, 0.86f, 0.62f), 0.9f, 0f);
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

        // ---------------------------------------------------------------- a crate that is a crate
        // A produce crate is not a box. It is slats with gaps between them, four corner posts, a rim
        // and a floor, and the gaps are what make it read: light passes through, the slats cast their
        // own thin shadows, and the silhouette is broken. Built as one mesh per crate so a crate is
        // one draw call rather than forty, which matters more on his phone than the triangles do.
        static Mesh SlatCrateMesh(float w, float h, float d, int slats)
        {
            var v = new List<Vector3>();
            var nrm = new List<Vector3>();
            var uv = new List<Vector2>();
            var tri = new List<int>();

            System.Action<Vector3, Vector3> box = (c, sz) =>
            {
                float x0 = c.x - sz.x * 0.5f, x1 = c.x + sz.x * 0.5f;
                float y0 = c.y - sz.y * 0.5f, y1 = c.y + sz.y * 0.5f;
                float z0 = c.z - sz.z * 0.5f, z1 = c.z + sz.z * 0.5f;
                Vector3[] p8 =
                {
                    new Vector3(x0,y0,z0), new Vector3(x1,y0,z0), new Vector3(x1,y1,z0), new Vector3(x0,y1,z0),
                    new Vector3(x0,y0,z1), new Vector3(x1,y0,z1), new Vector3(x1,y1,z1), new Vector3(x0,y1,z1),
                };
                int[][] faces =
                {
                    new[] { 0, 3, 2, 1 }, new[] { 4, 5, 6, 7 },
                    new[] { 0, 1, 5, 4 }, new[] { 3, 7, 6, 2 },
                    new[] { 0, 4, 7, 3 }, new[] { 1, 2, 6, 5 },
                };
                Vector3[] fn =
                {
                    new Vector3(0,0,-1), new Vector3(0,0,1), new Vector3(0,-1,0),
                    new Vector3(0,1,0), new Vector3(-1,0,0), new Vector3(1,0,0),
                };
                for (int f = 0; f < 6; f++)
                {
                    int b = v.Count;
                    for (int k = 0; k < 4; k++)
                    {
                        v.Add(p8[faces[f][k]]);
                        nrm.Add(fn[f]);
                        uv.Add(new Vector2(k == 1 || k == 2 ? 1f : 0f, k >= 2 ? 1f : 0f));
                    }
                    tri.Add(b); tri.Add(b + 1); tri.Add(b + 2);
                    tri.Add(b); tri.Add(b + 2); tri.Add(b + 3);
                }
            };

            const float post = 0.035f, slatT = 0.012f, rimH = 0.045f;
            // four corner posts
            box(new Vector3(-w * 0.5f + post * 0.5f, h * 0.5f, -d * 0.5f + post * 0.5f), new Vector3(post, h, post));
            box(new Vector3(w * 0.5f - post * 0.5f, h * 0.5f, -d * 0.5f + post * 0.5f), new Vector3(post, h, post));
            box(new Vector3(-w * 0.5f + post * 0.5f, h * 0.5f, d * 0.5f - post * 0.5f), new Vector3(post, h, post));
            box(new Vector3(w * 0.5f - post * 0.5f, h * 0.5f, d * 0.5f - post * 0.5f), new Vector3(post, h, post));

            // floor and rim
            box(new Vector3(0f, 0.012f, 0f), new Vector3(w - post, 0.024f, d - post));
            box(new Vector3(0f, h - rimH * 0.5f, -d * 0.5f + slatT * 0.5f), new Vector3(w, rimH, slatT * 1.4f));
            box(new Vector3(0f, h - rimH * 0.5f, d * 0.5f - slatT * 0.5f), new Vector3(w, rimH, slatT * 1.4f));
            box(new Vector3(-w * 0.5f + slatT * 0.5f, h - rimH * 0.5f, 0f), new Vector3(slatT * 1.4f, rimH, d));
            box(new Vector3(w * 0.5f - slatT * 0.5f, h - rimH * 0.5f, 0f), new Vector3(slatT * 1.4f, rimH, d));

            // slats, evenly spaced with a real gap between them
            float usable = h - rimH - 0.04f;
            float pitch = usable / slats;
            float slatH = pitch * 0.66f;
            for (int i = 0; i < slats; i++)
            {
                float y = 0.04f + pitch * (i + 0.5f);
                box(new Vector3(0f, y, -d * 0.5f + slatT * 0.5f), new Vector3(w, slatH, slatT));
                box(new Vector3(0f, y, d * 0.5f - slatT * 0.5f), new Vector3(w, slatH, slatT));
                box(new Vector3(-w * 0.5f + slatT * 0.5f, y, 0f), new Vector3(slatT, slatH, d));
                box(new Vector3(w * 0.5f - slatT * 0.5f, y, 0f), new Vector3(slatT, slatH, d));
            }

            var mesh = new Mesh();
            mesh.name = "slat-crate";
            mesh.SetVertices(v);
            mesh.SetNormals(nrm);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        static void SlatCrate(Transform parent, Vector3 p, Material m, float yaw, float w, float h, float d)
        {
            var go = new GameObject("crate-slat");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = p;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = SlatCrateMesh(w, h, d, 4);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;
        }

        static void Crates(Transform parent, Vector3 p)
        {
            var red = Tone("EnvCrateRed", new Color(0.62f, 0.16f, 0.14f), 0.35f, 0f);
            var blue = Tone("EnvCrateBlue", new Color(0.16f, 0.28f, 0.52f), 0.35f, 0f);
            for (int i = 0; i < 3; i++)
            {
                var m = i == 1 ? blue : red;
                SlatCrate(parent, p + new Vector3(0f, 0.155f + i * 0.315f, 0f), m, i * 4f - 4f, 0.50f, 0.31f, 0.34f);
            }
        }

        static void Bin(Transform parent, Vector3 p, Material metal)
        {
            B.Cyl(parent, metal, p + new Vector3(0f, 0.34f, 0f), 0.24f, 0.68f);
            B.Cyl(parent, Tone("EnvBinLid", new Color(0.30f, 0.32f, 0.30f), 0.4f, 0.3f), p + new Vector3(0f, 0.69f, 0f), 0.25f, 0.04f);
        }

        static void Butane(Transform parent, Vector3 p)
        {
            var orange = Tone("EnvButane", new Color(0.85f, 0.42f, 0.10f), 0.45f, 0.1f);
            B.Cyl(parent, orange, p + new Vector3(0f, 0.22f, 0f), 0.16f, 0.44f);
            B.Cyl(parent, Tone("EnvButaneTop", new Color(0.55f, 0.55f, 0.55f), 0.5f, 0.4f), p + new Vector3(0f, 0.46f, 0f), 0.08f, 0.06f);
        }

        // ---------------------------------------------------------------- wear
        // A derb wall is never one surface. A stone plinth at the bottom, a different wash on
        // the lower metre where the street splashes it, patches where someone repaired it,
        // cracks, cables stapled along it, paper left on it.
        // A crack or a cable drop laid across a sign reads as a rendering bug. Keep the wear off
        // the panels: every sign z is known, so the wear is skipped near them.
        static bool NearSign(int side, float z)
        {
            for (int i = 0; i < ShopPlateZ.Length; i++)
                if (ShopPlateSide[i] == side && Mathf.Abs(ShopPlateZ[i] - z) < 1.6f) return true;
            return false;
        }

        static void Wear(Transform parent)
        {
            var rng = new System.Random(4711);
            var plinth = Mats.Tinted("Concrete046_v1", new Color(0.62f, 0.59f, 0.54f));
            var baseWash = Mats.Tinted("Plaster001_v4", new Color(0.74f, 0.71f, 0.66f));
            var cable = Tone("EnvCableA", new Color(0.045f, 0.045f, 0.05f), 0.3f, 0f);
            var crack = Tone("EnvCrack", new Color(0.10f, 0.09f, 0.085f), 0.1f, 0f);

            var patch = new Material[6];
            Color[] washes =
            {
                new Color(0.98f, 0.97f, 0.93f), new Color(0.80f, 0.74f, 0.64f),
                new Color(0.72f, 0.52f, 0.42f), new Color(0.66f, 0.66f, 0.62f),
                new Color(0.88f, 0.86f, 0.80f), new Color(0.58f, 0.50f, 0.44f),
            };
            for (int i = 0; i < patch.Length; i++)
                patch[i] = Mats.Tinted(i == 5 ? "Bricks097_v0" : "Plaster001_v" + (i + 1), washes[i]);
            Color[] inks =
            {
                new Color(0.86f, 0.83f, 0.72f), new Color(0.72f, 0.74f, 0.78f),
                new Color(0.80f, 0.70f, 0.58f), new Color(0.62f, 0.66f, 0.62f),
            };
            // one material per poster plate, so a wall of torn film posters is fourteen different
            // films rather than one texture repeated. env_poster_0 .. env_poster_13 are used in
            // order if the artist supplies them; SetPosterTexture replaces any of them later.
            var posters = new Material[14];
            for (int i = 0; i < posters.Length; i++)
            {
                var ink = inks[i % inks.Length];
                posters[i] = Tone("EnvPoster" + i, ink, 0.15f, 0f);
                // the artist ships by filename: Art2D/Posters/env_poster_N, or poster_N, or the
                // slot folder. Any of the three fills the plate; none of them leaves it black.
                var t = Resources.Load<Texture2D>("Art2D/Posters/env_poster_" + i);
                if (t == null) t = Resources.Load<Texture2D>("Art2D/Posters/poster_" + i);
                if (t == null) t = Resources.Load<Texture2D>("Textures/Slots/env_poster_" + i);
                if (t != null) { posters[i].mainTexture = t; posters[i].color = Color.white; }
            }
            _posterMats = posters;

            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * (World.FacadeX - 0.05f);
                // stone plinth
                for (float z = World.ZMin + 3f; z < World.ZMax - 3f; z += 6f)
                {
                    // 22 cm proud, not 12: a plinth that projects casts a line, and a plinth that
                    // is flush with the wall is just a colour change
                    B.Box(parent, plinth, new Vector3(s * (World.FacadeX - 0.11f), World.SidewalkY + 0.21f, z + 3f),
                          new Vector3(0.22f, 0.42f, 6.02f));
                    // the shadow gap above it, where the wash meets the stone
                    B.Box(parent, Mats.Flat("EnvShadowGap", new Color(0.22f, 0.21f, 0.19f), 0.10f, 0f),
                          new Vector3(s * (World.FacadeX - 0.005f), World.SidewalkY + 0.44f, z + 3f),
                          new Vector3(0.02f, 0.04f, 6.02f));
                }
                // the lower metre in a different wash, in segments so a lane mouth can be opened
                for (float z = World.ZMin + 2f; z < World.ZMax - 2f; z += 6f)
                {
                    float seg = Mathf.Min(6.02f, World.ZMax - 2f - z);
                    if (seg < 0.4f) continue;
                    B.Box(parent, baseWash, new Vector3(s * (World.FacadeX - 0.015f), World.SidewalkY + 0.62f, z + seg * 0.5f),
                          new Vector3(0.03f, 1.25f, seg));
                    // the wash does not end on a straight line: sheets of it have come away, so
                    // the top edge is broken with a few flaked patches at slightly different heights
                    int flakes = 1 + (int)(z * 7f) % 3;
                    for (int f = 0; f < flakes; f++)
                    {
                        float fz = z + seg * (0.2f + 0.25f * f);
                        float fh = 0.10f + 0.16f * ((f + (int)(z)) % 3);
                        B.Box(parent, baseWash, new Vector3(s * (World.FacadeX - 0.014f), World.SidewalkY + 1.24f + fh * 0.5f, fz),
                              new Vector3(0.03f, fh, seg * 0.22f));
                    }
                }
                // the kerb face: the vertical face of the pavement in its own stone. Without it
                // the bright pavement texture wraps down the step and reads as a pale band lying
                // across the road.
                B.Box(parent, Tone("EnvKerbFace", new Color(0.60f, 0.58f, 0.54f), 0.22f, 0f),
                      new Vector3(s * (World.RoadHalf - 0.03f), World.SidewalkY * 0.5f, 0f),
                      new Vector3(0.06f, World.SidewalkY + 0.03f, World.ZMax - World.ZMin - 2f));
                // the damp line: where the wall takes the water off the pavement, and where the
                // render has been repainted a shade darker than everything above it
                B.Box(parent, Tone("EnvDamp", new Color(0.55f, 0.54f, 0.50f), 0.12f, 0f),
                      new Vector3(s * (World.FacadeX - 0.022f), World.SidewalkY + 0.16f, 0f),
                      new Vector3(0.03f, 0.34f, World.ZMax - World.ZMin - 4f));
                // cables, stapled along, and a drop into a doorway
                B.Box(parent, cable, new Vector3(s * (World.FacadeX - 0.06f), 3.05f, 0f),
                      new Vector3(0.035f, 0.035f, World.ZMax - World.ZMin - 6f));
                B.Box(parent, cable, new Vector3(s * (World.FacadeX - 0.06f), 3.18f, 0f),
                      new Vector3(0.025f, 0.025f, World.ZMax - World.ZMin - 6f));
                for (int i = 0; i < 7; i++)
                {
                    float z = World.ZMin + 8f + (float)rng.NextDouble() * (World.ZMax - World.ZMin - 16f);
                    if (NearSign(s, z)) continue;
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
                if (y > 2.5f && NearSign(side, z)) continue;
                B.Box(parent, patch[rng.Next(patch.Length)], new Vector3(side * (World.FacadeX - 0.012f), y, z),
                      new Vector3(0.03f, h, w));
            }
            for (int i = 0; i < 16; i++)
            {
                int side = rng.Next(2) == 0 ? -1 : 1;
                float z = World.ZMin + 5f + (float)rng.NextDouble() * (World.ZMax - World.ZMin - 10f);
                float y = 1.0f + (float)rng.NextDouble() * 5.5f;
                if (NearSign(side, z)) continue;
                B.Box(parent, crack, new Vector3(side * (World.FacadeX - 0.02f), y, z),
                      new Vector3(0.02f, 1.1f + (float)rng.NextDouble(), 0.035f),
                      Quaternion.Euler(side * (12f + (float)rng.NextDouble() * 16f), 0f, 0f));
            }
            for (int i = 0; i < 14; i++)
            {
                int side = rng.Next(2) == 0 ? -1 : 1;
                float z = World.ZMin + 6f + (float)rng.NextDouble() * (World.ZMax - World.ZMin - 12f);
                float y = 1.2f + (float)rng.NextDouble() * 1.6f;
                int pi = i % _posterMats.Length;
                B.Box(parent, _posterMats[pi], new Vector3(side * (World.FacadeX - 0.02f), y, z), new Vector3(0.02f, 0.62f, 0.44f));
                B.Box(parent, _posterMats[(pi + 7) % _posterMats.Length], new Vector3(side * (World.FacadeX - 0.03f), y - 0.30f, z + 0.18f),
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
            // one repeat per 2.2 m of wall: the film plaster has a limewash boundary in it, and
            // at 1:1 per facade that boundary would repeat as a diagonal across the street
            if (name.StartsWith("Plaster001")) { s.Slot = "plaster"; s.Scale = 0.45f; s.Smooth = 0.12f; s.Bump = 1.0f; }
            else if (name.StartsWith("Plaster007")) { s.Slot = "plaster"; s.Scale = 0.45f; s.Smooth = 0.10f; s.Bump = 0.8f; }
            else if (name.StartsWith("Tiles143")) { s.Slot = "tiles"; s.Scale = 0.80f; s.Smooth = 0.50f; s.Bump = 0.9f; }
            else if (name.StartsWith("Tiles007")) { s.Slot = "tiles"; s.Scale = 0.80f; s.Smooth = 0.58f; s.Bump = 0.9f; }
            else if (name.StartsWith("Asphalt033")) { s.Slot = "asphalt"; s.Scale = 0.18f; s.Smooth = 0.24f; s.Bump = 1.0f; }
            // The road surface is a warm light paving set, not asphalt: a medina lane, and the
            // plate is judged on how the light lands on it. Own prefix so it takes the road slot
            // rather than the PavingStones branch above, which is the pavement.
            // The slot is "roadstone", not "road": SlotTexture tries Art2D/Surfaces/film_<slot> first,
            // and film_road is in the tree at 0.0804 linear, so a slot named "road" never reaches
            // the paving that was fetched for it. The measurement in Surfaces() caught that.
            else if (name.StartsWith("RoadStone")) { s.Slot = "roadstone"; s.Scale = 0.33f; s.Smooth = 0.28f; s.Bump = 1.0f; }
            else if (name.StartsWith("PavingStones")) { s.Slot = "paving"; s.Scale = 0.33f; s.Smooth = 0.30f; s.Bump = 1.0f; }
            else if (name.StartsWith("Cobble")) { s.Slot = "cobble"; s.Scale = 0.55f; s.Smooth = 0.22f; s.Bump = 1.0f; }
            else if (name.StartsWith("Bricks097")) { s.Slot = "brick"; s.Scale = 0.50f; s.Smooth = 0.18f; s.Bump = 1.0f; }
            else if (name.StartsWith("Wood099")) { s.Slot = "wood"; s.Scale = 0.60f; s.Smooth = 0.32f; s.Bump = 0.8f; }
            // crates, table tops and benches want planks running the other way: a second slot
            // rather than a rotation, because a rotated plank has the grain across the board
            else if (name.StartsWith("EnvCrate") || name.StartsWith("EnvBayCrate") || name.StartsWith("EnvCafeFormica"))
            { s.Slot = "woodh"; s.Scale = 0.55f; s.Smooth = 0.30f; s.Bump = 0.7f; }
            else if (name.StartsWith("CorrugatedSteel")) { s.Slot = "steel"; s.Scale = 0.80f; s.Smooth = 0.45f; s.Metal = 0.7f; s.Bump = 1.0f; }
            else if (name.StartsWith("Fabric087")) { s.Slot = "cloth"; s.Scale = 0.60f; s.Smooth = 0.08f; s.Bump = 0.6f; }
            else if (name.StartsWith("Concrete046")) { s.Slot = "concrete"; s.Scale = 0.50f; s.Smooth = 0.20f; s.Bump = 0.9f; }
            // film_paint_flake is on the branch already; it had no slot name pointing at it, so the
            // flaking paint the user asked for was sitting unused. One band at the base of a wall.
            else if (name.StartsWith("PaintFlake")) { s.Slot = "paint"; s.Scale = 0.55f; s.Smooth = 0.18f; s.Bump = 0.7f; }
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

        // A surface can come from the film library instead of a texture pack: a file dropped in
        // as env_<slot>_film wins over env_<slot>, and SetSlotTexture replaces it at runtime.
        static readonly Dictionary<string, Texture2D> _slotOverride = new Dictionary<string, Texture2D>();

        public static void SetSlotTexture(string slot, Texture2D tex)
        {
            if (string.IsNullOrEmpty(slot)) return;
            _slotOverride[slot] = tex;
        }

        static readonly string[] PlasterVariants = { "cream", "warm", "pink" };

        static int NameHashOf(string name)
        {
            int h = 17;
            for (int i = 0; i < name.Length; i++) h = h * 31 + name[i];
            return h < 0 ? -h : h;
        }

        // Surfaces land in Art2D/Surfaces as film_<slot>_<variant>. Every future batch lands
        // there, so the folder is in the chain rather than renamed per batch.
        static Texture2D SlotTexture(string slot, string variant)
        {
            Texture2D t;
            if (_slotOverride.TryGetValue(slot, out t) && t != null) return t;
            if (!string.IsNullOrEmpty(variant))
            {
                t = Resources.Load<Texture2D>("Art2D/Surfaces/film_" + slot + "_" + variant);
                if (t != null) return t;
            }
            t = Resources.Load<Texture2D>("Art2D/Surfaces/film_" + slot);
            if (t != null) return t;
            t = Resources.Load<Texture2D>("Textures/Slots/env_" + slot + "_film");
            if (t != null) return t;
            return Resources.Load<Texture2D>("Textures/Slots/env_" + slot);
        }

        static Texture2D SlotTexture(string slot)
        {
            return SlotTexture(slot, null);
        }

        // Posters are a prop that takes its texture at runtime, so a wall can carry any of his
        // films. env_poster is used at load if it exists; SetPosterTexture replaces it later.
        static Material[] _posterMats;

        public static void SetPosterTexture(Texture2D tex)
        {
            if (_posterMats == null || tex == null) return;
            for (int i = 0; i < _posterMats.Length; i++)
            {
                if (_posterMats[i] == null) continue;
                _posterMats[i].mainTexture = tex;
                _posterMats[i].color = Color.white;
            }
            Debug.Log("[L7it] EnvArt posters: all " + _posterMats.Length + " set");
        }

        public static void SetPosterTexture(int index, Texture2D tex)
        {
            if (_posterMats == null || tex == null) return;
            if (index < 0 || index >= _posterMats.Length || _posterMats[index] == null) return;
            _posterMats[index].mainTexture = tex;
            _posterMats[index].color = Color.white;
            Debug.Log("[L7it] EnvArt poster " + index + " set");
        }

        // ---------------------------------------------------------------- tone palette
        // Ninety-odd flat colour materials is ninety-odd static batches on a phone, and most of
        // them are near-duplicates. Every flat colour goes through here instead: colours are
        // quantised, so two tones within about 4% of each other are the same tone and share one
        // material. Nothing about the art changes; the batches collapse.
        static readonly List<Color> _toneColours = new List<Color>();
        static readonly List<Material> _toneMats = new List<Material>();
        static readonly List<float> _toneSmooth = new List<float>();
        static readonly List<float> _toneMetal = new List<float>();

        static Material Tone(string name, Color c, float smooth = 0.2f, float metal = 0f)
        {
            for (int i = 0; i < _toneColours.Count; i++)
            {
                var t = _toneColours[i];
                if (Mathf.Abs(t.r - c.r) + Mathf.Abs(t.g - c.g) + Mathf.Abs(t.b - c.b) > 0.13f) continue;
                if (Mathf.Abs(_toneSmooth[i] - smooth) > 0.12f) continue;
                if (Mathf.Abs(_toneMetal[i] - metal) > 0.18f) continue;
                return _toneMats[i];
            }
            var m = Mats.Flat(name, c, smooth, metal);
            _toneColours.Add(c);
            _toneMats.Add(m);
            _toneSmooth.Add(smooth);
            _toneMetal.Add(metal);
            return m;
        }

        public static int ToneCount { get { return _toneMats.Count; } }

        // ---------------------------------------------------------------- ground skin
        // Every horizontal surface in the street - road, both pavements, the derb floor - was
        // Concrete046, so one concrete photograph at one tiling ran the whole length of the map.
        // That is what "aucune surface parfaitement propre ou uniforme" is about, and it is a
        // routing bug, not a resolution one: the console already reports env_paving and
        // env_concrete at 4096x4096. This puts asphalt on the road, paving on the pavements and
        // cobble in the derb, then Surfaces textures them by slot as it does everything else.
        static void GroundSkin(Transform root)
        {
            // The road was one 156 m box with one material, and tinting asphalt 82% ochre turned it
            // tan: that is the "flat tan panels" in the ground plate. Three changes, none of which
            // moves the map: a near-neutral asphalt tint, and the road surface rebuilt as eleven
            // segments cycling four tints with alternate UV direction, so no two neighbours repeat.
            var rng = new System.Random(881);
            // Asphalt033 is 0.0847 linear and the old tint (0.62/0.61/0.58, scaled 0.88-1.06)
            // multiplied it down to 0.045-0.054: the road rendered as a flat orange plane no
            // matter what the light did. PavingStones138 is 0.2919 linear on its own, so the tint
            // stays at or below 1.0 and only breaks up the eleven segments - the albedo is doing
            // the work, not a dark surface pushed up.
            Color baseTint = new Color(0.97f, 0.95f, 0.90f);
            var roadM = new Material[4];
            for (int i = 0; i < 4; i++)
            {
                float k = 0.94f + i * 0.02f;
                roadM[i] = Mats.Tinted("RoadStone138_v" + i, new Color(baseTint.r * k, baseTint.g * k, baseTint.b * (k - 0.01f)));
            }
            // Name and tint next to the measured luma, so the plate and the log can be checked
            // against each other by anyone: the material the road actually carries, and what its
            // colour was set to, are two of the four numbers that decide how light the surface is.
            Debug.Log("[L7it] road material " + roadM[0].name
                      + " tint=" + roadM[0].color.r.ToString("F2") + "/" + roadM[0].color.g.ToString("F2") + "/" + roadM[0].color.b.ToString("F2")
                      + " (four tints " + roadM[0].color.r.ToString("F2") + ".." + roadM[3].color.r.ToString("F2") + ", slot roadstone, set PavingStones138)");
            var walk = Mats.Tinted("PavingStones152_v0", new Color(0.80f, 0.77f, 0.71f));
            var derb = Mats.Tinted("Cobble001_v0", new Color(0.80f, 0.73f, 0.62f));

            int r = 0, w = 0, d = 0, seg = 0;
            var rends = root.GetComponentsInChildren<MeshRenderer>(true);
            var roadBounds = new List<Bounds>();
            for (int i = 0; i < rends.Length; i++)
            {
                var b = rends[i].bounds;
                if (b.size.y > 0.30f) continue;
                if (b.size.z < 18f || b.size.x < 0.5f) continue;
                if (b.center.y > 0.40f) continue;
                if (b.center.z < World.ZMin + 1.0f) { rends[i].sharedMaterial = derb; d++; continue; }
                if (Mathf.Abs(b.center.x) < World.RoadHalf * 0.6f && b.size.x > World.RoadHalf)
                {
                    roadBounds.Add(b);
                    rends[i].enabled = false;                 // its collider is a separate object
                    r++;
                    continue;
                }
                rends[i].sharedMaterial = walk; w++;
            }

            // rebuild each road run as segments: same footprint, four tints, alternating direction
            for (int i = 0; i < roadBounds.Count; i++)
            {
                var b = roadBounds[i];
                float z0 = b.min.z, z1 = b.max.z;
                float len = (z1 - z0) / 11f;
                for (int k = 0; k < 11; k++)
                {
                    float zc = z0 + len * (k + 0.5f);
                    var q = B.Box(root, roadM[(k + i) % 4],
                                  new Vector3(b.center.x, 0.001f, zc),
                                  new Vector3(b.size.x, 0.02f, len + 0.12f),
                                  Quaternion.Euler(0f, (k % 2 == 0) ? 0f : 180f, 0f));
                    seg++;
                }
            }

            Debug.Log("[L7it] EnvArt ground skin: asphalt " + r + " runs in " + seg + " segments, paving "
                      + w + ", derb " + d);
        }

        // Mean linear luma of a texture, read off the GPU: a Resources texture is not
        // CPU-readable, so blit it into a linear render target and read that back. Any failure
        // returns -1 rather than throwing, because a measurement must never kill a build.
        public static float MeanLinearLuma(Texture2D tex)
        {
            if (tex == null) return -1f;
            RenderTexture rt = null;
            RenderTexture prev = RenderTexture.active;
            Texture2D read = null;
            try
            {
                rt = RenderTexture.GetTemporary(32, 32, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                Graphics.Blit(tex, rt);
                RenderTexture.active = rt;
                read = new Texture2D(32, 32, TextureFormat.RGBA32, false, true);
                read.ReadPixels(new Rect(0f, 0f, 32f, 32f), 0, 0);
                read.Apply();
                Color[] px = read.GetPixels();
                if (px == null || px.Length == 0) return -1f;
                double sum = 0.0;
                for (int i = 0; i < px.Length; i++)
                    sum += 0.2126 * px[i].r + 0.7152 * px[i].g + 0.0722 * px[i].b;
                return (float)(sum / px.Length);
            }
            catch (System.Exception e)
            {
                Debug.Log("[L7it] road albedo not measured: " + e.Message);
                return -1f;
            }
            finally
            {
                RenderTexture.active = prev;
                if (rt != null) RenderTexture.ReleaseTemporary(rt);
                if (read != null) UnityEngine.Object.Destroy(read);
            }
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
                string variant = null;
                if (spec.Slot == "plaster")
                    variant = PlasterVariants[NameHashOf(m.name) % PlasterVariants.Length];
                var tex = SlotTexture(spec.Slot, variant);
                if (tex == null) { noTex++; Debug.Log("[L7it] EnvArt no slot file: " + spec.Slot + " on " + m.name); continue; }
                if (!m.HasProperty("_MainTex")) continue;
                m.SetTexture("_MainTex", tex);
                var bump = Resources.Load<Texture2D>("Textures/Slots/env_" + spec.Slot + "_n");
                if (bump != null) { m.SetTexture("_BumpMap", bump); m.SetFloat("_BumpScale", spec.Bump); }
                if (m.HasProperty("_Scale")) m.SetFloat("_Scale", spec.Scale);
                if (m.HasProperty("_Grime")) m.SetFloat("_Grime", 0.34f);
                touched++;
            }
            Debug.Log("[L7it] EnvArt surfaces: " + touched + " materials textured, " + noTex + " had no slot file, of " + seen.Count);
            // The road is the surface the plates are judged on, so its albedo is measured here
            // rather than argued about: mean linear luma of the texture the road materials
            // actually got, Rec.709 weights, read back off the GPU.
            // A single luma for the slot is not enough: if only some of the road renderers got the
            // paving and the rest fell back, one number describes a surface that is half one
            // texture and half another, and reads as authoritative anyway. Count the renderers,
            // group them by the texture they actually carry, and measure each group.
            int roadRends = 0;
            var roadGroups = new Dictionary<string, int>();
            for (int i = 0; i < rends.Length; i++)
            {
                var rm = rends[i].sharedMaterial;
                if (rm == null || rm.name == null || !rm.name.StartsWith("RoadStone")) continue;
                roadRends++;
                var rt2 = rm.HasProperty("_MainTex") ? rm.mainTexture : null;
                string key = rt2 == null ? "none" : rt2.name;
                int had;
                roadGroups.TryGetValue(key, out had);
                roadGroups[key] = had + 1;
            }
            Debug.Log("[L7it] road albedo renderers=" + roadRends + " materials=" + roadGroups.Count + " groups=" + roadGroups.Count);
            if (roadRends == 0)
                Debug.Log("[L7it] road albedo slot=roadstone NO RENDERERS: no MeshRenderer carries a RoadStone material");
            foreach (var kv in roadGroups)
            {
                // Measure the texture this group actually carries, not the one the slot meant to give it.
                var gtex = Resources.Load<Texture2D>("Textures/Slots/" + kv.Key);
                if (gtex == null) gtex = SlotTexture("roadstone");
                Debug.Log("[L7it] road albedo group tex=" + kv.Key + " renderers=" + kv.Value
                          + " luma=" + MeanLinearLuma(gtex).ToString("F4") + " (linear Rec.709, measured on the texture that group carries)");
            }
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
            var red = Tone("EnvKerbRed", new Color(0.66f, 0.20f, 0.17f), 0.30f, 0f);
            var white = Tone("EnvKerbWhite", new Color(0.88f, 0.87f, 0.82f), 0.30f, 0f);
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
            var dark = Tone("EnvBollardDark", new Color(0.13f, 0.14f, 0.15f), 0.45f, 0.6f);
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
            // The crates were at RoadHalf + 1.3 = x 3.50, and the facade face is at x 3.00, so the
            // whole stack stood inside the wall: the crate plate framed a plaster panel where the
            // crates should have been, from a camera that was correctly aimed and 2.9 m away. They
            // now stand on the pavement against the wall's street face, which is where a crate left
            // out on a derb actually is. The pavement is only 0.80 m wide, so a 0.50 m crate takes
            // most of it and the stack leans 0.10 m over the kerb.
            Crates(parent, new Vector3(WallX(0.47f), World.SidewalkY, -64f));
            Frames();
            Debug.Log("[L7it] EnvArt dressing done");
        }

        // QA says the street receives no shadow. The street shader is a stock surface shader
        // (surf Standard, addshadow, fullforwardshadows), so it samples shadows like any other.
        // Log the facts instead of guessing: what the quality level says, what the sun says,
        // and what a wall renderer says.
        // What the street actually costs to draw: renderers, distinct materials, and the count
        // per material after static batching. A player cannot report draw calls, so the number
        // that matters is distinct materials - that is the floor on batches - plus any material
        // whose geometry is large enough to split.
        static void BatchReport()
        {
            var rends = Game.World.Root.GetComponentsInChildren<MeshRenderer>(true);
            var seen = new Dictionary<Material, int>();
            int enabledCount = 0;
            long verts = 0;
            for (int i = 0; i < rends.Length; i++)
            {
                var r = rends[i];
                if (!r.enabled) continue;
                enabledCount++;
                var m = r.sharedMaterial;
                if (m == null) continue;
                int n;
                seen.TryGetValue(m, out n);
                seen[m] = n + 1;
                var mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) verts += mf.sharedMesh.vertexCount;
            }
            int split = 0;
            int big = 0;
            foreach (var kv in seen)
            {
                if (kv.Value > 40) big++;
            }
            // 65535 vertices per static batch: a material with more geometry than that splits
            split = Mathf.Max(0, (int)(verts / 65535L) - 1);
            Debug.Log("[L7it] draw facts: renderers=" + enabledCount + " materials=" + seen.Count
                      + " verts=" + verts + " bigMaterials=" + big
                      + " estBatches=" + (seen.Count + split) + " myTones=" + ToneCount);
        }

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
                if (go != null)
                {
                    // the asset name is the id the texture maps are filed under, so pin it here
                    // rather than trusting whatever the FBX importer called it
                    go.name = PropIds[i];
                    models.Add(go);
                }
            }
            Debug.Log("[L7it] EnvArt props: " + models.Count + "/" + PropIds.Length + " models");
            // Which scans import at a real size and which do not. dining_chair_02 arrives 5.8 mm
            // tall, which is a fit factor of 147, and a set with no usable units makes the fit step
            // mandatory rather than convenient. This prints the height each model actually has, so
            // the rule is checkable from the log instead of being a habit in someone's head.
            // Per object, not per band. A notebook is 2.5 cm thick and a pot is 11 cm tall because
            // that is what a notebook and a pot are; a 0.15-4 m band called those broken. What
            // actually matters is the height of the things this project places, so those are the
            // ones with an expectation, and everything else is printed and left alone.
            string[] expectId = { "dining_table", "dining_chair_02", "WoodenTable_01", "WoodenTable_02",
                                  "WoodenTable_03", "WoodenChair_01", "SchoolChair_01", "GreenChair_01",
                                  "cardboard_box_01", "CheeseBox_01", "Shelf_01", "drawer_cabinet" };
            float[] expectH = { 0.75f, 0.90f, 0.75f, 0.75f, 0.75f, 0.90f, 0.85f, 0.85f, 0.35f, 0.09f, 1.80f, 0.85f };
            int checkedN = 0, off = 0, unknown = 0;
            for (int i = 0; i < models.Count; i++)
            {
                var rr = models[i].GetComponentsInChildren<Renderer>();
                if (rr.Length == 0) continue;
                Bounds bb = rr[0].bounds;
                for (int k = 1; k < rr.Length; k++) bb.Encapsulate(rr[k].bounds);
                int e = System.Array.IndexOf(expectId, models[i].name);
                if (e < 0)
                {
                    unknown++;
                    Debug.Log("[L7it] scan height " + models[i].name + " h=" + bb.size.y.ToString("F3")
                              + "m (no expectation, not placed at a fitted size)");
                    continue;
                }
                float want = expectH[e];
                bool ok = bb.size.y > want * 0.65f && bb.size.y < want * 1.35f;
                checkedN++;
                if (!ok) off++;
                Debug.Log("[L7it] scan height " + models[i].name + " h=" + bb.size.y.ToString("F3")
                          + "m expected=" + want.ToString("F2") + "m " + (ok ? "ok" : "OFF - fit before placing"));
            }
            Debug.Log("[L7it] scan heights: " + checkedN + " checked, " + off + " off, "
                      + unknown + " with no expectation");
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
                PropTex.Apply(go, model.name);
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

            // the branch west at the far end: floor, then six steps up to the door
            float turnN = zEnd + 6.0f, turnS = zEnd + 2.6f;
            float bEndX = xW - 5.2f, bMidZ = (turnN + turnS) * 0.5f;
            AddBox(root, new Vector3((xW + bEndX) * 0.5f, floorTop - 0.50f, bMidZ),
                   new Vector3(xW - bEndX, 1f, turnN - turnS));
            for (int i = 0; i < 6; i++)
            {
                float x = xW - 2.6f - i * 0.34f;
                AddBox(root, new Vector3(x, World.SidewalkY + (i + 1) * 0.19f - 0.50f, bMidZ),
                       new Vector3(0.34f, 1f, turnN - turnS - 0.1f));
            }
            float topY = World.SidewalkY + 6 * 0.19f;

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
            var leaf = Tone("EnvLeaf", new Color(0.20f, 0.34f, 0.16f), 0.10f, 0f);
            var leaf2 = Tone("EnvLeaf2", new Color(0.26f, 0.40f, 0.18f), 0.10f, 0f);
            var pit = Tone("EnvPit", new Color(0.16f, 0.14f, 0.12f), 0.05f, 0f);
            // A derb has few trees and they are tall: the crown is above the shopfronts, and
            // it is a crowd of small leaves, not one ball. The old version put 1.5 m spheres at
            // 3.9 m on a trunk standing on the facade line, so each tree was a green ball hanging
            // in the lane at eye level with its trunk buried in the wall.
            float[] zs = { -66f, -38f, -14f, 21f, 48f };
            for (int i = 0; i < zs.Length; i++)
            {
                int side = i % 2 == 0 ? 1 : -1;
                float x = side * (World.FacadeX - 0.95f);
                B.Box(parent, pit, new Vector3(x, World.SidewalkY + 0.01f, zs[i]), new Vector3(0.82f, 0.03f, 0.82f));
                float th = 4.4f + (i % 3) * 0.3f;
                B.Cyl(parent, bark, new Vector3(x, World.SidewalkY + th * 0.5f, zs[i]), 0.10f, th);
                // three limbs, so the crown is carried and not floating
                for (int b = 0; b < 3; b++)
                {
                    float ba = i * 40f + b * 120f;
                    var bd = Quaternion.Euler(0f, ba, 0f) * new Vector3(0f, 0f, 0.5f);
                    B.Cyl(parent, bark, new Vector3(x, World.SidewalkY + th - 0.35f, zs[i]) + bd * 0.6f + Vector3.up * 0.45f,
                          0.045f, 1.1f, Quaternion.Euler(24f, ba, 0f));
                }
                for (int k = 0; k < 11; k++)
                {
                    float a = k * 32.7f + i * 17f;
                    float rr = 0.30f + (k % 4) * 0.20f;
                    var off = Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, rr);
                    float yy = th + 0.30f + (k % 3) * 0.34f - (k % 5 == 0 ? 0.26f : 0f);
                    var blob = B.Sphere(parent, k % 2 == 0 ? leaf : leaf2,
                        new Vector3(x, World.SidewalkY + yy, zs[i]) + off, 0.30f + (k % 3) * 0.06f);
                    blob.transform.localScale = new Vector3(0.72f, 0.52f, 0.72f);
                }
            }
            Debug.Log("[L7it] EnvArt trees: " + zs.Length + " tall, crowns at " + (World.SidewalkY + 4.7f).ToString("0.0") + " m");
        }

        // Shop plates, to the artist's list: twelve shop plates at 5:1, six wall plates, three door
        // plates. Each sign gets its own material named Sign_<plateId>, so SetSignTexture can put a
        // real painted sign on it and a different one on every shop.
        static readonly string[] ShopPlateIds =
        {
            "shop_librairie", "shop_epicerie", "shop_telephone", "shop_quincaillerie",
            "shop_tabac", "shop_pharmacie", "shop_coiffeur", "shop_alimentation", "shop_hanout"
        };
        static readonly float[] ShopPlateZ = { -58f, -44f, -22f, -6f, 12f, 33f, -66f, 20f, 47f };
        static readonly int[] ShopPlateSide = { -1, 1, -1, 1, -1, 1, 1, -1, 1 };

        static readonly string[] WallPlateIds = { "plate_cabinet", "plate_avocat", "plate_ecole", "plate_derb", "plate_pharmacie", "plate_medina" };
        static readonly string[] DoorPlateIds = { "door_rue", "door_eau", "door_sonnette" };

        static readonly Dictionary<string, Material> _signMats = new Dictionary<string, Material>();

        // A plate texture by id. env_<id> is used at load if the artist has dropped it in.
        public static void SetSignTexture(string plateId, Texture2D tex)
        {
            if (string.IsNullOrEmpty(plateId) || tex == null) return;
            Material m;
            if (!_signMats.TryGetValue(plateId, out m) || m == null) return;
            m.mainTexture = tex;
            m.color = Color.white;
            Debug.Log("[L7it] EnvArt sign " + plateId + " set");
        }

        static Material SignPlate(string plateId, Color field)
        {
            Material m;
            if (_signMats.TryGetValue(plateId, out m) && m != null) return m;
            m = Mats.Flat("Sign_" + plateId, field, 0.25f, 0f);
            var t = Resources.Load<Texture2D>("Art2D/Plain/" + plateId);
            if (t == null) t = Resources.Load<Texture2D>("Art2D/Plain/env_" + plateId);
            if (t == null) t = Resources.Load<Texture2D>("Textures/Slots/env_" + plateId);
            if (t != null) { m.mainTexture = t; m.color = Color.white; }
            _signMats[plateId] = m;
            return m;
        }

        static void ShopSigns(Transform parent)
        {
            var white = new Color(0.95f, 0.95f, 0.93f);
            for (int i = 0; i < ShopPlateIds.Length; i++)
            {
                int side = ShopPlateSide[i];
                float z = ShopPlateZ[i];
                var m = SignPlate(ShopPlateIds[i], new Color(0.09f, 0.22f, 0.44f));
                B.Box(parent, m, new Vector3(side * (World.FacadeX - 0.06f), 3.1f, z), new Vector3(0.06f, 0.42f, 1.5f));
                if (m.mainTexture == null)
                    Sign.Text(parent, ShopPlateIds[i].Substring(5).ToUpperInvariant(),
                              new Vector3(side * (World.FacadeX - 0.11f), 3.1f, z),
                              Quaternion.Euler(0f, side > 0 ? 90f : 270f, 0f), 0.2f, white, 1.4f, 64);
            }
            // wall plates: first-floor walls, above the shop line
            for (int i = 0; i < WallPlateIds.Length; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                float z = World.ZMin + 14f + i * 15f;
                var m = SignPlate(WallPlateIds[i], new Color(0.86f, 0.84f, 0.78f));
                B.Box(parent, m, new Vector3(side * (World.FacadeX - 0.05f), 5.6f, z), new Vector3(0.05f, 0.34f, 0.90f));
            }
            // door plates: at the height of a hand, beside a doorway
            for (int i = 0; i < DoorPlateIds.Length; i++)
            {
                int side = i % 2 == 0 ? 1 : -1;
                float z = World.ZMin + 22f + i * 19f;
                var m = SignPlate(DoorPlateIds[i], new Color(0.80f, 0.78f, 0.72f));
                B.Box(parent, m, new Vector3(side * (World.FacadeX - 0.05f), 1.55f, z), new Vector3(0.04f, 0.26f, 1.02f));
            }
            Debug.Log("[L7it] EnvArt sign plates: " + ShopPlateIds.Length + " shop, " + WallPlateIds.Length + " wall, " + DoorPlateIds.Length + " door");
        }

        // Three enamel street plates, 0.55 by 0.183 m at 3.15 m, at z 8, -14 and 22.5 so no two
        // of the same name are in view at once. Art2D/Plain/plate_street_0 .. _2.
        static void StreetPlates(Transform parent)
        {
            var cobalt = new Color(0.09f, 0.19f, 0.45f);
            float[] zs = { 8f, -14f, 22.5f };
            for (int i = 0; i < zs.Length; i++)
            {
                int side = i % 2 == 0 ? 1 : -1;
                var m = SignPlate("plate_street_" + i, cobalt);
                B.Box(parent, m, new Vector3(side * (World.FacadeX - 0.05f), 3.15f, zs[i]), new Vector3(0.04f, 0.183f, 0.55f));
            }
            Debug.Log("[L7it] EnvArt street plates: " + zs.Length);
        }

        // ---------------------------------------------------------------- the two places
        // The cafe and the boulangerie are where the story happens, and the thing that makes
        // either read is a lit inside behind an opening, not a dark rectangle. So: a terrace on
        // the pavement under a green canvas awning, a display window with bread in it and a
        // warm light behind, and terracotta pots along the kerb.
        static void Terrace(Transform parent)
        {
            var green = Tone("EnvAwningGreen", new Color(0.12f, 0.29f, 0.23f), 0.18f, 0f);
            var canvasUnder = Tone("EnvAwningUnder", new Color(0.22f, 0.40f, 0.32f), 0.12f, 0f);
            var wood = Mats.Get("Wood099_v2");
            var iron = Tone("EnvCafeIron", new Color(0.10f, 0.10f, 0.11f), 0.45f, 0.5f);
            var rattan = Tone("EnvRattan", new Color(0.62f, 0.50f, 0.34f), 0.12f, 0f);
            var terra = Tone("EnvTerracotta", new Color(0.66f, 0.38f, 0.26f), 0.12f, 0f);
            var leaf = Tone("EnvPotLeaf", new Color(0.20f, 0.36f, 0.16f), 0.10f, 0f);
            var warm = Tone("EnvShopGlow", new Color(1f, 0.72f, 0.38f), 0.9f, 0f);

            // --- cafe, east side: awning over the pavement
            float zc = -11f;
            // 2.4 m of canvas reaching to x=0.65 in a 3 m half-street was a green beam hanging
            // over the lane with five 5 cm posts under it that nobody could see. A derb awning is
            // narrow, low, braced back to the wall, and it ends in a valance so it has a thickness.
            // 7.2 m of canvas on a 1.32 m deep box ran corner to corner across the whole frame in
            // the cafe beat. The nine StreetBand awnings were clamped to 3.4 m and that fixed the
            // tangle there; this is the same clamp for the same reason.
            float awnOut = World.FacadeX - 1.30f;          // outer edge, 1.3 m off the wall
            float awnLen = 3.4f;
            var awn = B.Box(parent, green, new Vector3(World.FacadeX - 0.68f, 2.62f, zc), new Vector3(1.32f, 0.06f, awnLen));
            awn.transform.localRotation = Quaternion.Euler(0f, 0f, -16f);
            B.Box(parent, green, new Vector3(awnOut, 2.40f, zc), new Vector3(0.05f, 0.26f, awnLen));   // valance
            B.Box(parent, canvasUnder, new Vector3(World.FacadeX - 0.05f, 2.86f, zc), new Vector3(0.06f, 0.20f, awnLen));
            for (int i = 0; i < 4; i++)
            {
                float pz2 = zc - 1.35f + i * 0.9f;
                B.Box(parent, iron, new Vector3(awnOut + 0.04f, 1.20f, pz2), new Vector3(0.07f, 2.42f, 0.07f));
                B.Box(parent, iron, new Vector3(awnOut + 0.04f, 2.30f, pz2), new Vector3(0.05f, 0.05f, 0.05f));
                var brace = B.Box(parent, iron, new Vector3(World.FacadeX - 0.66f, 2.20f, pz2), new Vector3(1.30f, 0.045f, 0.045f));
                brace.transform.localRotation = Quaternion.Euler(0f, 0f, 27f);
            }

            // the lit room behind the open front: a warm panel and a counter silhouette
            B.Box(parent, warm, new Vector3(World.FacadeX - 0.02f, 1.7f, zc), new Vector3(0.04f, 2.6f, 8.6f));
            B.Box(parent, Tone("EnvCafeCounter", new Color(0.30f, 0.20f, 0.13f), 0.25f, 0f),
                  new Vector3(World.FacadeX - 0.45f, 1.0f, zc + 1.2f), new Vector3(0.55f, 1.0f, 3.2f));
            B.Box(parent, Tone("EnvCafeShelf", new Color(0.22f, 0.15f, 0.10f), 0.25f, 0f),
                  new Vector3(World.FacadeX - 0.3f, 2.2f, zc - 2.2f), new Vector3(0.3f, 0.08f, 2.6f));
            ShopLight(parent, new Vector3(World.FacadeX - 0.7f, 2.3f, zc), 7f, 1.9f);

            // terrace furniture: three tables, two chairs each, turned to the street.
            // Real scans, not composed boxes: a cafe chair is the object the camera passes at arm's
            // length in every plate of this street, and a 72-triangle chair reads as a box because
            // it is one. Fitted heights: table 0.72 m (a cafe table top), chair 0.85 m overall.
            for (int t = 0; t < 3; t++)
            {
                float z = zc - 3.4f + t * 3.4f;
                float x = World.FacadeX - 1.55f;
                PlaceScan(parent, "dining_table", new Vector3(x, World.SidewalkY, z), 90f, 0.72f, "cafe table " + t);
                PlaceScan(parent, "dining_chair_02", new Vector3(x - 0.62f, World.SidewalkY, z), 90f, 0.85f, "cafe chair " + t + " a");
                PlaceScan(parent, "dining_chair_02", new Vector3(x + 0.62f, World.SidewalkY, z), 270f, 0.85f, "cafe chair " + t + " b");
            }

            // A car under a tarp at the kerb. The only vehicle scan Poly Haven has is this one, and
            // a covered car on a derb is not a compromise - it is what the street looks like. The
            // taxi stays as it is until a real vehicle scan turns up.
            // It was at RoadHalf + 0.95 = x 3.15, which is 0.15 m past the facade face at x 3.00,
            // and at z -11.5 that is the inside of the cafe: the lit front panel sits at x 2.98.
            // A car parked in a wall is not a camera problem, so this is a position fix, not a shot.
            //
            // It now stands in the lane on the other side of the street, against the kerb opposite
            // the cafe, where the pavement is clear: the terrace furniture is at x 1.45 on the cafe
            // side, so a car at x -1.55 has nothing to sit inside. The road surface is y = 0, not
            // the pavement's 0.16. The 0.65 m offset back from the kerb line is an assumption about
            // the scan's half-width; PlaceScan now prints the bounds, so the next capture replaces
            // it with the measured number. Plate 07 looks straight down the street from z -18, so
            // the car lands in it at 6.5 m.
            PlaceScan(parent, "covered_car", new Vector3(KerbX(-1, 0.65f), 0f, -11.5f),
                      8f, 1.55f, "covered car at the kerb");

            // the chalkboard on the pavement
            var board = Tone("EnvChalkBoard", new Color(0.10f, 0.13f, 0.11f), 0.1f, 0f);
            B.Box(parent, wood, new Vector3(World.FacadeX - 2.05f, 0.85f, zc - 4.6f), new Vector3(0.06f, 0.9f, 0.66f), Quaternion.Euler(0f, 0f, -7f));
            B.Box(parent, board, new Vector3(World.FacadeX - 2.02f, 0.85f, zc - 4.6f), new Vector3(0.03f, 0.74f, 0.52f), Quaternion.Euler(0f, 0f, -7f));

            // --- boulangerie, west side: a display window with bread and light behind it
            float zb = -30f;
            B.Box(parent, warm, new Vector3(-(World.FacadeX - 0.02f), 1.55f, zb), new Vector3(0.04f, 2.1f, 5.6f));
            B.Box(parent, wood, new Vector3(-(World.FacadeX - 0.22f), 0.78f, zb), new Vector3(0.42f, 0.10f, 4.6f));
            B.Box(parent, wood, new Vector3(-(World.FacadeX - 0.22f), 1.42f, zb), new Vector3(0.42f, 0.10f, 4.6f));
            var bread = Tone("EnvBread", new Color(0.72f, 0.50f, 0.24f), 0.20f, 0f);
            for (int i = 0; i < 14; i++)
            {
                float z = zb - 2.1f + (i % 7) * 0.62f;
                float y = i < 7 ? 0.90f : 1.54f;
                var loaf = B.Sphere(parent, bread, new Vector3(-(World.FacadeX - 0.30f), y, z), 0.11f);
                loaf.transform.localScale = new Vector3(0.22f, 0.13f, 0.34f);
            }
            ShopLight(parent, new Vector3(-(World.FacadeX - 0.6f), 2.0f, zb), 6f, 1.7f);
            // the blue crate of bread on the pavement
            var crate = Tone("EnvBreadCrate", new Color(0.16f, 0.28f, 0.52f), 0.35f, 0f);
            B.Box(parent, crate, new Vector3(-(World.FacadeX - 0.9f), World.SidewalkY + 0.15f, zb + 1.9f), new Vector3(0.5f, 0.3f, 0.36f));

            // --- terracotta pots along the kerb, with something growing out of each
            // A single sphere on a pot is a topiary ball, and nine of them down the lane read as
            // a garden centre. A pot plant is a few leaves: small blobs plus upright blades, kept
            // hard against the wall so nothing overhangs the walking surface.
            float[] pz = { -18.5f, -15.2f, -6.4f, -33.5f, -21.4f, 18f };
            for (int i = 0; i < pz.Length; i++)
            {
                int side = i % 2 == 0 ? 1 : -1;
                float x = side * (World.FacadeX - 0.42f);
                B.Cyl(parent, terra, new Vector3(x, World.SidewalkY + 0.21f, pz[i]), 0.22f, 0.42f);
                for (int k = 0; k < 4; k++)
                {
                    float a = k * 90f + i * 30f;
                    var off = Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, 0.13f);
                    var lf = B.Sphere(parent, leaf, new Vector3(x, World.SidewalkY + 0.58f + (k % 2) * 0.10f, pz[i]) + off, 0.15f);
                    lf.transform.localScale = new Vector3(0.36f, 0.26f, 0.36f);
                }
                for (int k = 0; k < 5; k++)
                {
                    float a = k * 72f + i * 22f;
                    var bd = Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, 0.10f);
                    B.Box(parent, leaf, new Vector3(x, World.SidewalkY + 0.78f, pz[i]) + bd,
                          new Vector3(0.05f, 0.42f, 0.09f), Quaternion.Euler(-12f, a, 0f));
                }
            }
            Debug.Log("[L7it] EnvArt terrace + boulangerie + " + pz.Length + " pots");
        }

        // ---------------------------------------------------------------- scanned props, placed
        // The street is full of composed boxes and the frame reads as composed boxes. The project
        // already owns real CC0 scans (Poly Haven, see scripts/fetch-assets.py) and this places
        // them at real size. A scan at the wrong scale is worse than a box, because it looks real
        // and is the wrong size, so every placement is fitted to a target height in metres and
        // logs the factor it used: the fit is the record, and a prop that fits at 0.03 or at 40
        // is a bug the log shows before a plate does.
        // ---------------------------------------------------------------- placement frames
        // Every placement in this file states its frame in the call itself. There is no bare x.
        //
        //   WallX(back)      metres back from the facade face, 0 at the wall, larger into the street
        //   KerbX(side, inward)  metres into the lane from the kerb line, side -1 or +1
        //
        // This is a rule because the same mistake has now been made three times in one day: cafe
        // furniture placed in the lane, a fridge placed in front of the crate it was hiding, and
        // then the crate stack and the covered car placed at RoadHalf + offset, which put all three
        // past the facade face and inside the buildings. Each was found by a plate, days of capture
        // later, because the code said "plus 1.3" and nothing said what it was plus 1.3 OF. Stated
        // as WallX/KerbX the error reads off the line, and Frames() prints the two constants the
        // numbers are relative to so the log can be checked without opening the source.
        static float WallX(float back) { return World.FacadeX - back; }

        static float KerbX(int side, float inward)
        {
            return side * (World.RoadHalf - inward);
        }

        static void Frames()
        {
            Debug.Log("[L7it] placement frames roadHalf=" + World.RoadHalf.ToString("F2")
                      + " facadeX=" + World.FacadeX.ToString("F2")
                      + " sidewalkY=" + World.SidewalkY.ToString("F2")
                      + " pavementWidth=" + (World.FacadeX - World.RoadHalf).ToString("F2"));
        }

        static GameObject PlaceScan(Transform parent, string id, Vector3 pos, float yaw, float targetH, string what)
        {
            var src = Resources.Load<GameObject>("Props/" + id + "/" + id);
            if (src == null)
            {
                Debug.Log("[L7it] scan missing " + id + " for " + what);
                return null;
            }
            var go = Object.Instantiate(src, parent);
            go.name = id;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            var rends = go.GetComponentsInChildren<Renderer>();
            if (rends.Length == 0) return null;
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            float fit = targetH > 0.001f && b.size.y > 0.0001f ? targetH / b.size.y : 1f;
            go.transform.localScale = Vector3.one * fit;

            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            Vector3 shift = new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
            go.transform.position = go.transform.position + shift;

            int tris = 0;
            var mfs = go.GetComponentsInChildren<MeshFilter>();
            for (int i = 0; i < mfs.Length; i++)
                if (mfs[i].sharedMesh != null) tris += mfs[i].sharedMesh.triangles.Length / 3;
            for (int i = 0; i < rends.Length; i++)
            {
                var mr = rends[i] as MeshRenderer;
                if (mr != null)
                {
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    mr.receiveShadows = true;
                }
            }
            PropTex.Apply(go, id);
            // The size is the number that would have caught the crates standing inside the wall and
            // the car parked inside it: a prop whose bounds cross the facade is buried whatever the
            // camera does. Printed in world units, before the fit scale is applied to the height.
            Debug.Log("[L7it] scan placed " + id + " as " + what + " fit=" + fit.ToString("F3")
                      + " height=" + targetH.ToString("F2") + "m tris=" + tris
                      + " renderers=" + rends.Length
                      + " boundsMin=" + b.min.ToString("F2") + " boundsMax=" + b.max.ToString("F2")
                      + " size=" + b.size.ToString("F2") + " at=" + pos.ToString("F2"));
            // A prop whose bounds cross the facade line is inside a building, whatever the camera
            // does. This is the check that would have caught the crate stack and the car on the
            // capture that placed them instead of on the plate three captures later.
            if (Mathf.Max(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x)) > World.FacadeX)
                Debug.LogWarning("[L7it] scan BURIED " + id + " as " + what + ": x "
                                 + b.min.x.ToString("F2") + " to " + b.max.x.ToString("F2")
                                 + " against facade " + World.FacadeX.ToString("F2"));
            return go;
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

        // ---------------------------------------------------------------- facade relief
        // A facade that is one flat box under a directional sun has uniform irradiance by
        // construction, which is why the wall measured 0.088 spread against the photograph's
        // 0.574. Nothing about the light can fix that: the wall needs geometry that projects,
        // recesses or casts. This is that geometry, and all of it is boxes.
        static readonly List<int> _winSide = new List<int>();
        static readonly List<float> _winY = new List<float>();
        static readonly List<float> _winZ = new List<float>();
        static readonly List<float> _winW = new List<float>();
        static readonly List<float> _winH = new List<float>();

        static void FacadeRelief(Transform parent)
        {
            var rends = Game.World.Root.GetComponentsInChildren<MeshRenderer>(true);
            var sill = Tone("EnvSillStone", new Color(0.88f, 0.86f, 0.80f), 0.18f, 0f);
            var jamb = Tone("EnvJambStone", new Color(0.84f, 0.82f, 0.76f), 0.18f, 0f);
            var course = Tone("EnvCourseStone", new Color(0.80f, 0.78f, 0.73f), 0.20f, 0f);
            var pipe = Tone("EnvPipeMetal", new Color(0.42f, 0.42f, 0.40f), 0.40f, 0.55f);
            var bracket = Tone("EnvBandIron", new Color(0.11f, 0.12f, 0.13f), 0.42f, 0.55f);

            // --- window surrounds: a sill that projects, a lintel above, two jambs either side.
            // The opening stays the world's flat box; what changes is that it now sits inside a
            // frame that stands proud, so the sun rakes across four faces instead of one.
            int windows = 0;
            for (int i = 0; i < rends.Length && windows < 420; i++)
            {
                var r = rends[i];
                var m = r.sharedMaterial;
                if (m == null) continue;
                if (m.name != "GlassDark" && m.name != "TramGlass") continue;
                var b = r.bounds;
                if (b.center.y < 3.2f || b.center.y > 13f) continue;
                if (b.size.y < 0.7f || b.size.y > 2.0f) continue;
                if (b.size.z < 0.35f || b.size.z > 2.4f) continue;
                float ax = Mathf.Abs(b.center.x);
                if (ax < World.FacadeX - 0.7f || ax > World.FacadeX + 1.2f) continue;
                int side = b.center.x > 0f ? 1 : -1;
                float w = b.size.z, hh = b.size.y, yc = b.center.y, zc = b.center.z;
                float face = World.FacadeX - 0.05f;
                // sill: 10 cm proud, 9 cm thick, 20 cm wider than the opening
                B.Box(parent, sill, new Vector3(side * (face - 0.05f), yc - hh * 0.5f - 0.05f, zc),
                      new Vector3(0.14f, 0.09f, w + 0.22f));
                // lintel
                B.Box(parent, jamb, new Vector3(side * (face - 0.035f), yc + hh * 0.5f + 0.06f, zc),
                      new Vector3(0.11f, 0.11f, w + 0.26f));
                // jambs
                B.Box(parent, jamb, new Vector3(side * (face - 0.03f), yc, zc - w * 0.5f - 0.06f),
                      new Vector3(0.09f, hh + 0.22f, 0.10f));
                B.Box(parent, jamb, new Vector3(side * (face - 0.03f), yc, zc + w * 0.5f + 0.06f),
                      new Vector3(0.09f, hh + 0.22f, 0.10f));
                _winSide.Add(side); _winY.Add(yc); _winZ.Add(zc); _winW.Add(w); _winH.Add(hh);
                windows++;
            }

            // --- door surrounds and a threshold step: the same raking light as the windows, at
            // the height the player actually walks through
            int doors = 0;
            for (int i = 0; i < rends.Length; i++)
            {
                var r = rends[i];
                var m = r.sharedMaterial;
                if (m == null || m.name != "InteriorDark") continue;
                var b = r.bounds;
                if (b.center.y < 0.9f || b.center.y > 1.6f) continue;
                if (b.size.y < 2.2f || b.size.y > 2.8f) continue;
                if (b.size.z < 0.9f || b.size.z > 1.6f) continue;
                float ax = Mathf.Abs(b.center.x);
                if (ax < World.FacadeX - 0.2f || ax > World.FacadeX + 0.6f) continue;
                int side = b.center.x > 0f ? 1 : -1;
                float w = b.size.z, yc = b.center.y, zc = b.center.z, face = World.FacadeX - 0.04f;
                B.Box(parent, jamb, new Vector3(side * (face - 0.045f), yc, zc - w * 0.5f - 0.07f), new Vector3(0.13f, b.size.y + 0.16f, 0.12f));
                B.Box(parent, jamb, new Vector3(side * (face - 0.045f), yc, zc + w * 0.5f + 0.07f), new Vector3(0.13f, b.size.y + 0.16f, 0.12f));
                B.Box(parent, jamb, new Vector3(side * (face - 0.05f), yc + b.size.y * 0.5f + 0.09f, zc), new Vector3(0.14f, 0.14f, w + 0.40f));
                // the threshold: a step up into the house, 12 cm, standing on the pavement
                B.Box(parent, sill, new Vector3(side * (face - 0.22f), World.SidewalkY + 0.06f, zc),
                      new Vector3(0.44f, 0.12f, w + 0.30f));
                doors++;
            }

            // If the world's glass is a photo material rather than a named flat, the name check
            // above finds nothing. Fall back to geometry: a thin box on the facade line, window
            // sized, above the ground floor. Better a sill on a patch than no relief at all.
            if (windows == 0)
            {
                for (int i = 0; i < rends.Length && windows < 420; i++)
                {
                    var b = rends[i].bounds;
                    if (b.center.y < 3.2f || b.center.y > 13f) continue;
                    if (b.size.y < 0.85f || b.size.y > 1.9f) continue;
                    if (b.size.z < 0.45f || b.size.z > 2.2f) continue;
                    if (b.size.x > 0.35f) continue;
                    float ax = Mathf.Abs(b.center.x);
                    if (ax < World.FacadeX - 0.5f || ax > World.FacadeX + 0.8f) continue;
                    int side = b.center.x > 0f ? 1 : -1;
                    float w = b.size.z, hh = b.size.y, yc = b.center.y, zc = b.center.z;
                    float face = World.FacadeX - 0.05f;
                    B.Box(parent, sill, new Vector3(side * (face - 0.05f), yc - hh * 0.5f - 0.05f, zc), new Vector3(0.14f, 0.09f, w + 0.22f));
                    B.Box(parent, jamb, new Vector3(side * (face - 0.035f), yc + hh * 0.5f + 0.06f, zc), new Vector3(0.11f, 0.11f, w + 0.26f));
                    B.Box(parent, jamb, new Vector3(side * (face - 0.03f), yc, zc - w * 0.5f - 0.06f), new Vector3(0.09f, hh + 0.22f, 0.10f));
                    B.Box(parent, jamb, new Vector3(side * (face - 0.03f), yc, zc + w * 0.5f + 0.06f), new Vector3(0.09f, hh + 0.22f, 0.10f));
                    _winSide.Add(side); _winY.Add(yc); _winZ.Add(zc); _winW.Add(w); _winH.Add(hh);
                    windows++;
                }
                if (windows > 0) Debug.Log("[L7it] EnvArt relief: window scan fell back to geometry, " + windows + " found");
            }

            // --- the string course over the ground floor: one shadow line across the whole
            // street at 3.95 m, in segments so a lane mouth can still open through it
            for (int sd = -1; sd <= 1; sd += 2)
            {
                for (float z = World.ZMin + 2f; z < World.ZMax - 2f; z += 6f)
                {
                    float seg = Mathf.Min(6.02f, World.ZMax - 2f - z);
                    if (seg < 0.4f) continue;
                    B.Box(parent, course, new Vector3(sd * (World.FacadeX - 0.07f), World.SidewalkY + 3.95f, z + seg * 0.5f),
                          new Vector3(0.16f, 0.14f, seg));
                }
            }

            // --- drainpipes: one vertical line on a blank wall changes the whole read of it
            int pipes = 0;
            for (float z = World.ZMin + 7f; z < World.ZMax - 7f; z += 9.5f)
            {
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    float zz = z + (sd > 0 ? 4.2f : 0f);
                    if (NearSign(sd, zz)) continue;
                    B.Cyl(parent, pipe, new Vector3(sd * (World.FacadeX - 0.12f), World.SidewalkY + 3.4f, zz), 0.045f, 6.6f);
                    for (int k = 0; k < 3; k++)
                        B.Box(parent, bracket, new Vector3(sd * (World.FacadeX - 0.075f), World.SidewalkY + 1.2f + k * 2.2f, zz),
                              new Vector3(0.10f, 0.05f, 0.05f));
                    pipes++;
                }
            }

            // --- a cornice per building, under the world's own parapet band, so the skyline steps
            // instead of running level. The parapet is the 0.7 m band at the top of every plot.
            int cornices = 0;
            for (int i = 0; i < rends.Length; i++)
            {
                var r = rends[i];
                var b = r.bounds;
                if (b.size.y < 0.6f || b.size.y > 0.8f) continue;
                if (b.size.z < 2.0f) continue;
                if (b.center.y < 6.0f) continue;
                float ax = Mathf.Abs(b.center.x);
                if (ax < World.FacadeX - 0.1f || ax > World.FacadeX + 0.6f) continue;
                int side = b.center.x > 0f ? 1 : -1;
                B.Box(parent, course, new Vector3(side * (World.FacadeX - 0.09f), b.center.y - 0.46f, b.center.z),
                      new Vector3(0.20f, 0.16f, b.size.z - 0.1f));
                cornices++;
            }

            // --- the drip line under the parapet, and a cornice where the world has none
            for (int sd = -1; sd <= 1; sd += 2)
                B.Box(parent, course, new Vector3(sd * (World.FacadeX - 0.06f), World.SidewalkY + 7.75f, 0f),
                      new Vector3(0.14f, 0.10f, World.ZMax - World.ZMin - 4f));

            Debug.Log("[L7it] EnvArt facade relief: " + windows + " window surrounds, " + doors + " door surrounds, "
                      + pipes + " drainpipes, " + cornices + " cornices, string course, drip line");
        }

        // ---------------------------------------------------------------- shutters and dado
        // Every window in the street was a dark rectangle, and dozens of dark rectangles are what
        // make a row of buildings read as a box rather than a facade. A shutter is two boxes: flat
        // against the wall when open, covering the opening when closed. The tiled dado gives the
        // ground floor a different register from the floors above, which every photograph has.
        static void ShuttersAndDado(Transform parent)
        {
            var shutterA = Tone("EnvShutterMint", new Color(0.243f, 0.376f, 0.290f), 0.28f, 0f);
            var shutterB = Tone("EnvShutterWood", new Color(0.30f, 0.22f, 0.15f), 0.24f, 0f);
            var grille = Tone("EnvBandIron", new Color(0.11f, 0.12f, 0.13f), 0.42f, 0.55f);
            var dadoA = Tone("EnvDadoMint", new Color(0.588f, 0.769f, 0.647f), 0.22f, 0f);
            var dadoB = Tone("EnvDadoBlue", new Color(0.235f, 0.376f, 0.675f), 0.24f, 0f);

            int open = 0, closed = 0, grilled = 0;
            for (int i = 0; i < _winZ.Count; i++)
            {
                int side = _winSide[i];
                float zc = _winZ[i], yc = _winY[i], w = _winW[i], hh = _winH[i];
                float face = World.FacadeX - 0.10f;
                var mat = ((i % 4) == 0) ? shutterB : shutterA;
                int k = i % 3;
                if (k == 0)
                {
                    // open: two leaves flat against the wall either side of the opening
                    B.Box(parent, mat, new Vector3(side * face, yc, zc - w * 0.5f - w * 0.27f), new Vector3(0.04f, hh, w * 0.52f));
                    B.Box(parent, mat, new Vector3(side * face, yc, zc + w * 0.5f + w * 0.27f), new Vector3(0.04f, hh, w * 0.52f));
                    open++;
                }
                else if (k == 1)
                {
                    // closed: the two leaves over the opening, meeting in the middle
                    B.Box(parent, mat, new Vector3(side * (face + 0.01f), yc, zc - w * 0.25f), new Vector3(0.05f, hh, w * 0.5f));
                    B.Box(parent, mat, new Vector3(side * (face + 0.01f), yc, zc + w * 0.25f), new Vector3(0.05f, hh, w * 0.5f));
                    closed++;
                }
                else
                {
                    // a grille: four vertical bars and a cross rail, over the opening
                    for (int b = 0; b < 4; b++)
                        B.Box(parent, grille, new Vector3(side * (face - 0.02f), yc, zc - w * 0.36f + b * (w * 0.24f)),
                              new Vector3(0.03f, hh, 0.025f));
                    B.Box(parent, grille, new Vector3(side * (face - 0.02f), yc, zc), new Vector3(0.03f, 0.03f, w));
                    grilled++;
                }
            }

            // the tiled dado: one building in three, 1.1 m, above the plinth
            int dados = 0;
            for (float z = World.ZMin + 4f; z < World.ZMax - 4f; z += 6f)
            {
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    int k = Mathf.Abs(Mathf.RoundToInt(z)) % 3;
                    if (k != 0) continue;
                    if (NearSign(sd, z + 3f)) continue;
                    var m = ((Mathf.Abs(Mathf.RoundToInt(z)) % 6) == 0) ? dadoB : dadoA;
                    B.Box(parent, m, new Vector3(sd * (World.FacadeX - 0.02f), World.SidewalkY + 0.98f, z + 3f),
                          new Vector3(0.03f, 1.10f, 5.9f));
                    dados++;
                }
            }

            Debug.Log("[L7it] EnvArt shutters: " + open + " open, " + closed + " closed, " + grilled + " grilled, " + dados + " dados");
        }

        // ---------------------------------------------------------------- the classroom
        // The room is the world's - floor, ceiling, walls, blackboard, six desks, Bennis and the
        // students are all built in World.cs. This is dressing only, and the brief is exact:
        // twelve chairs with nine empty, the map of France with a corner coming down, a torn
        // dictionary page on the wall, and the room must look poor. No posters, no charts.
        static GameObject _pageNu, _pagePage;

        static int _pageShown = -1;
        static Material _pageMat;

        // true = the page pinned up, false = the nail and the bare wall. The two states are the
        // artist's assets already: page_ensemble_circled and page_ensemble_plain.
        public static void SetClassroomPage(bool up)
        {
            int want = up ? 1 : 0;
            if (_pageShown == want) return;
            _pageShown = want;
            if (_pageNu != null) _pageNu.SetActive(!up);
            if (_pagePage != null) _pagePage.SetActive(up);
            if (_pageMat != null)
            {
                var t = Resources.Load<Texture2D>("Art2D/Plain/" + (up ? "page_ensemble_circled" : "page_ensemble_plain"));
                if (t != null) { _pageMat.mainTexture = t; _pageMat.color = Color.white; }
            }
            Debug.Log("[L7it] EnvArt page = " + (up ? "page" : "nu"));
        }

        public static GameObject ClassroomPageState(string state)
        {
            if (state == "nu") return _pageNu;
            if (state == "page") return _pagePage;
            return null;
        }

        // Derived from the traces at load: bennis-defendu puts the page up, bennis-livre leaves
        // the nail empty to the end of the game.
        static void ApplyPageState()
        {
            bool up = Game.State != null && Game.State.HasTrace("bennis-defendu");
            if (_pageNu != null) _pageNu.SetActive(!up);
            if (_pagePage != null) _pagePage.SetActive(up);
            Debug.Log("[L7it] EnvArt props: page=" + (up ? "page" : "nu"));
        }

        static void ClassroomDressing(Transform parent)
        {
            if (!World.RoomBuilt) { Debug.Log("[L7it] EnvArt classroom: not built"); return; }
            int side = World.RoomX < 0f ? -1 : 1;
            float y0 = World.SidewalkY;
            float z0 = World.RoomZ0, z1 = World.RoomZ1;
            float cz = (z0 + z1) * 0.5f;
            float rw = z1 - z0;
            float dBack = Mathf.Abs(World.RoomX) - World.FacadeX;      // room depth

            var wood = Mats.Get("Wood099_v2");
            var metal = Mats.Flat("DeskMetal", new Color(0.24f, 0.25f, 0.27f), 0.4f, 0.4f);
            var poor = Tone("EnvClassPlaster", new Color(0.80f, 0.78f, 0.72f), 0.10f, 0f);
            var paper = Tone("EnvClassPaper", new Color(0.90f, 0.89f, 0.83f), 0.12f, 0f);
            var ink = Tone("EnvClassInk", new Color(0.18f, 0.20f, 0.26f), 0.20f, 0f);
            var iron = Tone("EnvBandIron", new Color(0.11f, 0.12f, 0.13f), 0.42f, 0.55f);

            // twelve chairs, nine of them empty: four rows of three, facing the board
            int placed = 0;
            for (int r = 0; r < 4; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    // Seat spacing is a proportion of the room, clamped, so a narrow room cannot push
                    // chairs into its own side walls. Front row 2.10 m in from the facade (x -5.10).
                    float seatStep = Mathf.Min(rw * 0.26f, 1.20f);
                    float cd = 2.10f + r * 1.15f;
                    float czi = cz - seatStep + c * seatStep;
                    BoxR(parent, wood, side, cd, y0 + 0.45f, czi, 0.42f, 0.05f, 0.42f);
                    BoxR(parent, wood, side, cd - 0.18f, y0 + 0.72f, czi, 0.05f, 0.48f, 0.42f);
                    BoxR(parent, metal, side, cd, y0 + 0.22f, czi, 0.34f, 0.44f, 0.34f);
                    placed++;
                }
            }

            // The back wall's inner face is at dBack - 0.20, so anything hung at dBack - 0.10 or
            // dBack - 0.08 was drawn inside the wall and has never been visible: the map, the page,
            // the nail, the sheet and the torn corner were all in there. Same arithmetic as the
            // board. Everything hung on this wall now sits 2 to 6 cm proud of the face, and the
            // numbers below are the face minus the thickness, not a guess.
            float faceD = dBack - 0.525f;     // the lining wall's face; see BuildClassroom, one wall one face

            // the map of France, with one corner come unstuck and hanging
            float mapD = faceD - 0.02f, mapZ = z0 + rw * 0.30f;
            BoxR(parent, paper, side, mapD, y0 + 1.75f, mapZ, 0.03f, 0.85f, 1.15f);
            var flap = B.Box(parent, paper, new Vector3(side * (World.FacadeX + mapD - 0.05f), y0 + 1.36f, mapZ - 0.50f),
                             new Vector3(0.02f, 0.30f, 0.30f));
            flap.transform.localRotation = Quaternion.Euler(0f, 0f, side * 38f);

            // the nail and the paler rectangle are the artist's texture on the wall; the page is
            // geometry, because it can be pinned and it can be missing
            float pageD = faceD - 0.01f, pageZ = z0 + rw * 0.72f;
            var nail = B.Box(parent, iron, new Vector3(side * (World.FacadeX + pageD), y0 + 2.02f, pageZ), new Vector3(0.03f, 0.05f, 0.03f));
            _pageNu = new GameObject("page-nu");
            _pageNu.transform.SetParent(parent, false);
            nail.transform.SetParent(_pageNu.transform, true);
            _pagePage = new GameObject("page-page");
            _pagePage.transform.SetParent(parent, false);
            _pageMat = Tone("EnvPageSheet", new Color(0.93f, 0.92f, 0.87f), 0.10f, 0f);
            var sheet = B.Box(parent, _pageMat, new Vector3(side * (World.FacadeX + pageD - 0.02f), y0 + 1.80f, pageZ),
                              new Vector3(0.02f, 0.42f, 0.30f));
            sheet.transform.SetParent(_pagePage.transform, true);
            var torn = B.Box(parent, paper, new Vector3(side * (World.FacadeX + pageD - 0.03f), y0 + 1.62f, pageZ + 0.10f),
                             new Vector3(0.02f, 0.14f, 0.16f));
            torn.transform.localRotation = Quaternion.Euler(0f, 0f, side * 22f);
            torn.transform.SetParent(_pagePage.transform, true);
            ApplyPageState();

            // a stove and its pipe, coat hooks, a shelf of books, a fan
            BoxR(parent, Tone("EnvClassStove", new Color(0.20f, 0.19f, 0.18f), 0.35f, 0.5f), side, dBack - 0.55f, y0 + 0.42f, z0 + 0.55f, 0.50f, 0.84f, 0.55f);
            BoxR(parent, iron, side, dBack - 0.55f, y0 + 1.55f, z0 + 0.55f, 0.14f, 2.20f, 0.14f);
            BoxR(parent, wood, side, 1.10f, y0 + 1.72f, z1 - 0.55f, 0.06f, 0.10f, 1.10f);
            for (int h = 0; h < 5; h++)
                BoxR(parent, iron, side, 1.14f, y0 + 1.66f, z1 - 0.95f + h * 0.20f, 0.10f, 0.10f, 0.03f);
            BoxR(parent, wood, side, faceD - 0.02f, y0 + 1.35f, cz + rw * 0.16f, 0.30f, 0.05f, 0.90f);
            BoxR(parent, wood, side, faceD - 0.02f, y0 + 0.95f, cz + rw * 0.16f, 0.30f, 0.05f, 0.90f);
            for (int b = 0; b < 7; b++)
                BoxR(parent, ink, side, faceD - 0.02f, y0 + 1.48f, cz + rw * 0.16f - 0.36f + b * 0.10f, 0.22f, 0.22f, 0.06f);
            BoxR(parent, metal, side, dBack * 0.5f, y0 + 3.28f, cz, 0.10f, 0.14f, 0.10f);
            for (int f = 0; f < 3; f++)
            {
                var bl = B.Box(parent, metal, new Vector3(side * (World.FacadeX + dBack * 0.5f), y0 + 3.18f, cz), new Vector3(0.62f, 0.02f, 0.14f));
                bl.transform.localRotation = Quaternion.Euler(0f, f * 60f, 0f);
            }

            Debug.Log("[L7it] EnvArt classroom dressed: " + placed + " chairs, map, page, stove");
        }

        // ---------------------------------------------------------------- the public wall
        // The street wall with Bonjour on it carries the public copy of the clause, painted under
        // the word and covered by limewash. The game opens with one word on that wall and ends
        // with the whole sentence on it, revealed. Two layers and a fade, not a texture swap.
        static Material _streetCover;
        static Material _streetWallMat;

        // The clause painted into the wall: clause_day1 before, clause_act5 for the finish, both
        // with normals so the paint sits in the wall rather than floating on it.
        public static void SetStreetWallClause(Texture2D tex, Texture2D normal)
        {
            if (_streetWallMat == null || tex == null) return;
            _streetWallMat.mainTexture = tex;
            if (normal != null && _streetWallMat.HasProperty("_BumpMap"))
            {
                _streetWallMat.SetTexture("_BumpMap", normal);
                _streetWallMat.SetFloat("_BumpScale", 0.8f);
            }
            Debug.Log("[L7it] EnvArt street clause texture set");
        }

        public static void SetStreetClause(float reveal)   // 0 hidden, 1 the whole sentence
        {
            if (_streetCover == null) return;
            var c = _streetCover.color;
            c.a = Mathf.Clamp01(1f - reveal);
            _streetCover.color = c;
            var r = _streetCover.renderQueue;
            _streetCover.renderQueue = c.a < 0.995f ? 3000 : 2999;
        }

        static void StreetClause(Transform parent)
        {
            float wx = World.WordX;
            float wz = World.WordZ;
            int side = wx < 0f ? -1 : 1;
            // The clause is painted into the wall texture itself (clause_day1 / clause_act5, with
            // normal maps), so there is no panel here and no set text: only the limewash cover,
            // which fades. SetStreetWallClause puts the artist's texture on that one wall.
            var rends = Game.World.Root.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                var b = rends[i].bounds;
                if (Mathf.Abs(b.center.z - wz) > 1.5f) continue;
                if (Mathf.Abs(b.center.x) < World.FacadeX - 0.3f) continue;
                if (b.size.y < 2.0f) continue;
                if (Mathf.Abs(b.center.x) > World.FacadeX + 1.2f) continue;
                _streetWallMat = rends[i].sharedMaterial;
                break;
            }

            // the limewash over it: opaque at load, faded by SetStreetClause
            var cover = new Material(Shader.Find("Standard"));
            cover.name = "EnvStreetCover";
            cover.color = new Color(0.90f, 0.88f, 0.82f, 1f);
            cover.SetFloat("_Glossiness", 0.10f);
            cover.SetFloat("_Metallic", 0f);
            cover.SetFloat("_Mode", 3f);
            cover.SetOverrideTag("RenderType", "Transparent");
            cover.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            cover.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            cover.SetInt("_ZWrite", 0);
            cover.DisableKeyword("_ALPHATEST_ON");
            cover.EnableKeyword("_ALPHABLEND_ON");
            cover.renderQueue = 3000;
            _streetCover = cover;
            // the band the clause occupies, agreed between the artist and the engineer:
            // 0.88 m to 1.60 m, 0.18 m letter height, 2.92 m of the 3.2 m wall
            B.Box(parent, cover, new Vector3(side * (World.FacadeX - 0.155f), World.SidewalkY + 1.24f, wz),
                  new Vector3(0.02f, 0.76f, 2.96f));
            Debug.Log("[L7it] EnvArt street clause built under Bonjour at z=" + wz);
        }

        // ---------------------------------------------------------------- interiors
        // The named places are rooms, not facades. A room is built inside the plot: the plot's
        // back mass is one solid box, so it is switched off and replaced by four boxes that leave
        // the room's volume empty and keep the building solid above, behind and either side.
        static bool IsLandmark(int side, float zc)
        {
            if (side < 0 && zc > -46f && zc < -37f) return true;     // Dar Hassan
            if (side < 0 && zc > -36f && zc < -24f) return true;     // boulangerie
            if (side > 0 && zc > -17f && zc < -5f) return true;      // the cafe
            if (side < 0 && zc > 11f && zc < 24f) return true;       // the centre
            return false;
        }

        static void BoxD(Transform parent, Material m, int side, float d, float y, float z, float dx, float dy, float dz)
        {
            B.Box(parent, m, new Vector3(side * d, y, z), new Vector3(dx, dy, dz));
        }

        // Facade-relative: d is measured from the facade plane, not from the street centre. BoxD
        // places at side * d, and every call site in the classroom and the cafe passes a distance
        // from the facade, so both rooms were built 3.0 m street-side of where they belong - the
        // classroom's first two chair rows stood on the paving in the lane. BoxD is left alone: it
        // has 89 call sites and the ones that look absolute may well be right.
        static void BoxR(Transform parent, Material m, int side, float d, float y, float z, float dx, float dy, float dz)
        {
            B.Box(parent, m, new Vector3(side * (World.FacadeX + d), y, z), new Vector3(dx, dy, dz));
        }

        // Switches off the plot's back mass in this window and puts the building back around the
        // room. Returns the number of mass boxes replaced, so the log line is auditable.
        static int OpenRoom(Transform parent, int side, float z0i, float z1i, float depth, float roomH)
        {
            var rends = Game.World.Root.GetComponentsInChildren<MeshRenderer>(true);
            int cut = 0;
            for (int i = 0; i < rends.Length; i++)
            {
                var b = rends[i].bounds;
                if (b.size.x < 6f || b.size.y < 5f) continue;               // only the plot's mass
                if (b.center.x * side < 0f) continue;
                if (Mathf.Abs(b.center.x) < World.FacadeX) continue;
                if (b.center.z < z0i - 1.5f || b.center.z > z1i + 1.5f) continue;
                if (b.size.z < (z1i - z0i) * 0.5f) continue;

                var m = rends[i].sharedMaterial;
                float d0 = Mathf.Min(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x));
                float d1 = Mathf.Max(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x));
                float top = b.max.y, zb0 = b.min.z, zb1 = b.max.z;
                rends[i].enabled = false;
                var mc = rends[i].GetComponent<Collider>();
                if (mc != null) mc.enabled = false;
                cut++;

                // solid above the room
                BoxD(parent, m, side, (d0 + depth) * 0.5f, (roomH + top) * 0.5f, (z0i + z1i) * 0.5f,
                     depth - d0, top - roomH, z1i - z0i);
                // solid behind the room
                BoxD(parent, m, side, (depth + d1) * 0.5f, (0f + top) * 0.5f, (zb0 + zb1) * 0.5f,
                     d1 - depth, top, zb1 - zb0);
                // solid either side of the room
                if (z0i - zb0 > 0.05f)
                    BoxD(parent, m, side, (d0 + depth) * 0.5f, top * 0.5f, (zb0 + z0i) * 0.5f,
                         depth - d0, top, z0i - zb0);
                if (zb1 - z1i > 0.05f)
                    BoxD(parent, m, side, (d0 + depth) * 0.5f, top * 0.5f, (z1i + zb1) * 0.5f,
                         depth - d0, top, zb1 - z1i);
            }
            return cut;
        }

        // The cafe: Al Amal. He comes in to serve and stays to listen. The television sits high
        // in the corner over the back table, because the news loop has to be readable from that
        // one seat and not from the doorway - that sightline is what keeps the room a room.
        static float _cafeZ = -11f;
        // The sign, to the StoryProp contract: four root objects, one per state, plus the painted
        // board which is its own object and is never deleted. The tôle sits 2 cm in front of it.
        static GameObject _signPaint;
        static GameObject _signGhost;      // the paler paint where the tole hung, shown when it falls
        static GameObject _signNue, _signTole, _signTombee, _signTrophee;

        static int _signShown = -1;

        // The sign has three states, not two: 0 the blank plate, 1 the lettered tole screwed on,
        // 2 the tole fallen with the 1974 paint showing where it hung. Idempotent by the stored
        // state, so ApplyAll on every load cannot stack a second sign or flood the log.
        public static void SetCafeSignState(int state)
        {
            if (state < 0 || state > 2) state = 1;
            if (_signShown == state) return;
            _signShown = state;
            if (_signNue != null) _signNue.SetActive(state == 0);
            if (_signTole != null) _signTole.SetActive(state == 1);
            if (_signTombee != null) _signTombee.SetActive(state == 2);
            if (_signTrophee != null) _signTrophee.SetActive(false);
            if (_signPaint != null) _signPaint.SetActive(true);
            if (_signGhost != null) _signGhost.SetActive(state == 2);
            Debug.Log("[L7it] EnvArt enseigne = " + (state == 0 ? "nue" : (state == 1 ? "tole" : "tombee")));
        }

        // Kept as a thin wrapper so nothing that already calls the bool breaks.
        public static void SetCafeSign(bool lettered)
        {
            SetCafeSignState(lettered ? 1 : 0);
        }

        public static GameObject CafeSignState(string state)
        {
            if (state == "nue") return _signNue;
            if (state == "tole") return _signTole;
            if (state == "tombee") return _signTombee;
            if (state == "trophee") return _signTrophee;
            return null;
        }

        public static GameObject[] CafeSignStates()
        {
            return new GameObject[] { _signNue, _signTole, _signTombee, _signTrophee };
        }

        // Derived from the traces at load, never from a stored flag, so a save reloaded on day
        // 200 shows the right wall. The registry can override any state for a capture.
        static void ApplyPropStates()
        {
            bool fallen = Game.State != null && Game.State.HasTrace("enseigne-tombee");
            if (_signNue != null) _signNue.SetActive(!fallen);
            if (_signTole != null) _signTole.SetActive(false);
            if (_signTombee != null) _signTombee.SetActive(fallen);
            if (_signTrophee != null) _signTrophee.SetActive(false);
            if (_signGhost != null) _signGhost.SetActive(fallen);
            _signShown = fallen ? 2 : 0;
            Debug.Log("[L7it] EnvArt props: enseigne=" + (fallen ? "tombee" : "nue"));
        }

        // One sheet of tôle with four screws, built at a place and parented under its own root so
        // the registry can switch states and the trophy state can be moved indoors.
        static GameObject ToleSheet(Transform parent, string name, int side, float d, float y, float z,
                                    float w, Material face, bool screws, Quaternion rot)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            var sheet = B.Box(parent, face, new Vector3(side * d, y, z), new Vector3(0.035f, 0.62f, w));
            sheet.transform.SetParent(root.transform, true);
            if (screws)
            {
                var sm = Tone("EnvCafeScrew", new Color(0.55f, 0.55f, 0.54f), 0.55f, 0.80f);
                for (int q = 0; q < 4; q++)
                {
                    float sz = z + ((q % 2 == 0) ? -1f : 1f) * (w * 0.5f - 0.18f);
                    float sy = y + ((q < 2) ? 0.24f : -0.24f);
                    var sc = B.Box(parent, sm, new Vector3(side * (d - 0.035f), sy, sz), new Vector3(0.05f, 0.10f, 0.10f));
                    sc.transform.SetParent(root.transform, true);
                }
            }
            root.transform.localRotation = rot;
            return root;
        }

        static void CafeInterior(Transform parent)
        {
            var rends = Game.World.Root.GetComponentsInChildren<MeshRenderer>(true);
            float zc = 0f, rw = 0f;
            bool found = false;
            for (int i = 0; i < rends.Length; i++)
            {
                var b = rends[i].bounds;
                if (rends[i].sharedMaterial == null || rends[i].sharedMaterial.name != "InteriorDark") continue;
                if (b.center.x < World.FacadeX) continue;                   // east side only
                if (b.center.y < 1f || b.center.y > 2.2f) continue;
                if (b.size.y < 3f) continue;
                if (b.center.z < -17f || b.center.z > -5f) continue;
                zc = b.center.z; rw = b.size.z; found = true; _cafeZ = zc;
                rends[i].enabled = false;                       // the painted hole becomes a door
                var rc = rends[i].GetComponent<Collider>();
                if (rc != null) rc.enabled = false;
                break;
            }
            if (!found) { Debug.Log("[L7it] EnvArt cafe: no recess found"); return; }

            int side = 1;
            float depth = 6.0f, roomH = 3.40f;
            float y0 = World.SidewalkY;
            float z0i = zc - rw * 0.5f + 0.25f, z1i = zc + rw * 0.5f - 0.25f;
            int cut = OpenRoom(parent, side, z0i, z1i, depth, roomH);

            var plaster = Mats.Get("Plaster001_v0");
            var floorM = Mats.Get("Tiles143_v0");
            var ceil = Mats.Flat("Ceiling", new Color(0.82f, 0.80f, 0.75f), 0.1f, 0f);
            var wood = Mats.Get("Wood099_v2");
            var formica = Tone("EnvCafeFormica", new Color(0.86f, 0.84f, 0.78f), 0.35f, 0f);
            var chrome = Tone("EnvCafeChrome", new Color(0.62f, 0.63f, 0.64f), 0.55f, 0.75f);
            var plastic = Tone("EnvCafePlastic", new Color(0.90f, 0.89f, 0.83f), 0.30f, 0f);
            var darkw = Tone("EnvCafeDarkWood", new Color(0.28f, 0.19f, 0.12f), 0.25f, 0f);
            var screen = Tone("EnvCafeScreen", new Color(0.72f, 0.80f, 0.86f), 0.9f, 0f);
            var glassM = Tone("EnvCafeGlass", new Color(0.80f, 0.86f, 0.84f), 0.9f, 0.1f);
            var mint = Tone("EnvCafeMint", new Color(0.42f, 0.62f, 0.34f), 0.15f, 0f);
            var tea = Tone("EnvCafeTea", new Color(0.72f, 0.52f, 0.18f), 0.35f, 0f);
            var red = Tone("EnvCafeRed", new Color(0.46f, 0.16f, 0.14f), 0.30f, 0f);
            var bulb = Tone("EnvBulb", new Color(1f, 0.86f, 0.60f), 0.9f, 0f);
            var iron = Tone("EnvBandIron", new Color(0.11f, 0.12f, 0.13f), 0.42f, 0.55f);

            // --- shell: floor, ceiling, back wall, side walls
            BoxR(parent, floorM, side, depth * 0.5f, y0 - 0.05f, zc, depth, 0.10f, z1i - z0i);
            BoxR(parent, ceil, side, depth * 0.5f, y0 + roomH, zc, depth, 0.12f, z1i - z0i);
            BoxR(parent, plaster, side, depth + 0.1f, y0 + roomH * 0.5f, zc, 0.2f, roomH, z1i - z0i);
            BoxR(parent, plaster, side, depth * 0.5f, y0 + roomH * 0.5f, z0i - 0.1f, depth, roomH, 0.2f);
            BoxR(parent, plaster, side, depth * 0.5f, y0 + roomH * 0.5f, z1i + 0.1f, depth, roomH, 0.2f);
            // tiled dado up to a metre, the way a cafe is wiped down
            for (int i = 0; i < 6; i++)
                BoxR(parent, floorM, side, depth + 0.02f, y0 + 0.5f, z0i + (i + 0.5f) * ((z1i - z0i) / 6f),
                     0.03f, 1.0f, (z1i - z0i) / 6f - 0.02f);

            // --- the counter, along the back wall, with the shelf and the machine behind it
            float cw = (z1i - z0i) * 0.62f;
            float cz = zc + (z1i - z0i) * 0.14f;
            BoxR(parent, darkw, side, depth - 0.75f, y0 + 0.52f, cz, 0.62f, 1.04f, cw);
            BoxR(parent, formica, side, depth - 0.75f, y0 + 1.08f, cz, 0.72f, 0.07f, cw + 0.08f);
            BoxR(parent, chrome, side, depth - 1.10f, y0 + 0.30f, cz, 0.06f, 0.60f, 0.06f);
            BoxR(parent, iron, side, depth - 0.55f, y0 + 1.60f, cz, 0.34f, 0.05f, cw * 0.9f);
            for (int g = 0; g < 7; g++)
                BoxR(parent, glassM, side, depth - 0.55f, y0 + 1.70f, cz - cw * 0.40f + g * (cw * 0.13f), 0.09f, 0.14f, 0.09f);
            BoxR(parent, chrome, side, depth - 0.55f, y0 + 1.42f, cz - cw * 0.30f, 0.30f, 0.30f, 0.28f);   // coffee machine
            BoxR(parent, red, side, depth - 0.60f, y0 + 1.55f, cz + cw * 0.30f, 0.26f, 0.20f, 0.24f);
            // a fridge, and a shelf of tea and mint
            BoxR(parent, Tone("EnvCafeFridge", new Color(0.88f, 0.88f, 0.86f), 0.45f, 0.2f), side, depth - 0.45f, y0 + 0.90f, z1i - 0.75f, 0.65f, 1.80f, 0.70f);
            BoxR(parent, mint, side, depth - 0.30f, y0 + 2.10f, z0i + 0.90f, 0.28f, 0.22f, 0.34f);
            BoxR(parent, tea, side, depth - 0.30f, y0 + 2.10f, z0i + 1.30f, 0.24f, 0.26f, 0.24f);

            // --- tables and chairs, turned to the street
            // Four tables spread over the bay by proportion. The bay is 1.67 to 5.25 m wide, so fixed
            // offsets put tables through the back wall at one end of that range and on top of each
            // other at the other.
            float bw = z1i - z0i;
            float[] tz = { z0i + bw * 0.16f, z0i + bw * 0.38f, z0i + bw * 0.62f, z0i + bw * 0.84f };
            for (int t = 0; t < tz.Length; t++)
            {
                float d = 2.35f;
                BoxR(parent, formica, side, d, y0 + 0.72f, tz[t], 0.78f, 0.06f, 0.86f);
                BoxR(parent, chrome, side, d, y0 + 0.36f, tz[t], 0.07f, 0.72f, 0.07f);
                BoxR(parent, chrome, side, d, y0 + 0.03f, tz[t], 0.40f, 0.05f, 0.44f);
                for (int c = 0; c < 2; c++)
                {
                    float cd = d + (c == 0 ? -0.62f : 0.62f);
                    float czi = tz[t] + (c == 0 ? -0.12f : 0.12f);
                    BoxR(parent, plastic, side, cd, y0 + 0.44f, czi, 0.40f, 0.05f, 0.40f);
                    BoxR(parent, plastic, side, cd + (c == 0 ? -0.17f : 0.17f), y0 + 0.70f, czi, 0.05f, 0.52f, 0.40f);
                    BoxR(parent, chrome, side, cd, y0 + 0.21f, czi, 0.30f, 0.42f, 0.30f);
                }
                // a glass of tea on two of the tables
                if (t % 2 == 0)
                {
                    BoxR(parent, glassM, side, d, y0 + 0.82f, tz[t] - 0.16f, 0.06f, 0.12f, 0.06f);
                    BoxR(parent, tea, side, d, y0 + 0.80f, tz[t] - 0.16f, 0.05f, 0.07f, 0.05f);
                }
            }

            // --- the television: high in the corner, over the back table, angled to that seat
            float tvD = Mathf.Min(4.35f, depth - 1.2f), tvZ = z0i + (z1i - z0i) * 0.72f, tvY = y0 + 2.55f;
            BoxR(parent, iron, side, tvD + 0.10f, tvY + 0.28f, tvZ, 0.30f, 0.05f, 0.05f);
            BoxR(parent, iron, side, tvD + 0.18f, tvY, tvZ, 0.05f, 0.62f, 0.05f);
            BoxR(parent, Tone("EnvCafeTVBody", new Color(0.12f, 0.12f, 0.13f), 0.35f, 0.2f), side, tvD, tvY, tvZ, 0.16f, 0.62f, 1.02f);
            BoxR(parent, screen, side, tvD - 0.09f, tvY, tvZ, 0.03f, 0.52f, 0.92f);
            ShopLight(parent, new Vector3(side * (tvD - 0.9f), tvY - 0.15f, tvZ), 3.2f, 0.55f);

            // --- the room's own light, a bulb on a flex over the middle
            BoxR(parent, iron, side, 3.0f, y0 + roomH - 0.35f, zc, 0.03f, 0.70f, 0.03f);
            BoxR(parent, bulb, side, 3.0f, y0 + roomH - 0.80f, zc, 0.16f, 0.20f, 0.16f);
            ShopLight(parent, new Vector3(side * 3.0f, y0 + roomH - 0.95f, zc), 6.0f, 1.5f);

            // --- the chalkboard inside, near the door: the word of the day
            BoxR(parent, Tone("EnvBandSlate", new Color(0.13f, 0.14f, 0.14f), 0.16f, 0f), side, 1.05f, y0 + 1.55f, z0i + 0.95f, 0.06f, 0.95f, 1.30f);
            BoxR(parent, wood, side, 1.02f, y0 + 2.08f, z0i + 0.95f, 0.05f, 0.08f, 1.40f);

            // --- a back door to the passage, and the step down into the street
            BoxR(parent, darkw, side, depth - 0.05f, y0 + 1.10f, z0i + 0.55f, 0.10f, 2.20f, 1.00f);
            BoxR(parent, Mats.Tinted("Concrete046_v0", new Color(0.80f, 0.76f, 0.68f)), side, 0.10f, y0 - 0.02f, zc, 0.20f, 0.06f, rw * 0.9f);

            // --- the sign: the painted board, then the tôle 2 cm in front of it, in four states
            float signW = Mathf.Min(rw - 1.2f, 3.9f);
            var paint = Tone("EnvCafePaint", new Color(0.10f, 0.22f, 0.18f), 0.30f, 0f);
            _signPaint = B.Box(parent, paint, new Vector3(side * (World.FacadeX - 0.10f), y0 + 3.30f, zc),
                               new Vector3(0.08f, 0.72f, signW));
            // the Arabic مقهى الأمل is a painted word on the artist's texture; the date is set here
            Sign.Text(parent, "1974", new Vector3(side * (World.FacadeX - 0.155f), y0 + 3.10f, zc + signW * 0.28f),
                      Quaternion.Euler(0f, side > 0 ? 90f : 270f, 0f), 0.115f, new Color(0.92f, 0.90f, 0.82f), 0.85f);

            var grey = Tone("EnvCafeToleGrey", new Color(0.62f, 0.62f, 0.60f), 0.42f, 0.55f);
            var sheet = Tone("EnvCafeToleSheet", new Color(0.86f, 0.84f, 0.78f), 0.34f, 0.30f);
            float td = World.FacadeX - 0.20f;
            _signNue = ToleSheet(parent, "enseigne-nue", side, td, y0 + 3.30f, zc, signW - 0.12f, grey, true, Quaternion.identity);
            _signTole = ToleSheet(parent, "enseigne-tole", side, td, y0 + 3.30f, zc, signW - 0.12f, sheet, true, Quaternion.identity);
            // fallen: the same sheet on the pavement in front of the shop, tilted
            _signTombee = ToleSheet(parent, "enseigne-tombee", side, World.FacadeX - 1.55f, y0 + 0.035f, zc + 0.55f,
                                    signW - 0.12f, sheet, false, Quaternion.Euler(0f, side * 18f, 0f));
            _signTombee.transform.GetChild(0).localRotation = Quaternion.Euler(78f, 0f, 0f);
            // trophy: the same object indoors, on the cafe's back wall
            _signTrophee = ToleSheet(parent, "enseigne-trophee", side, depth - 0.22f, y0 + 1.95f, z1i - 1.10f,
                                     signW - 0.35f, sheet, true, Quaternion.Euler(0f, 90f, 0f));
            // the ghost: a paler rectangle of the same stone tone where the plate hung, so state 2
            // reads as "it was here and it is not any more" from three metres
            _signGhost = B.Box(parent, Tone("EnvSignGhost", new Color(0.72f, 0.70f, 0.65f), 0.14f, 0f),
                               new Vector3(side * (World.FacadeX - 0.085f), y0 + 3.30f, zc),
                               new Vector3(0.02f, 0.70f, signW - 0.04f));
            ApplyPropStates();

            // colliders: floor and the three walls
            var colRoot = new GameObject("CafeColliders").transform;
            colRoot.SetParent(parent, false);
            AddBox(colRoot, new Vector3(side * depth * 0.5f, y0 - 0.50f, zc), new Vector3(depth, 1f, z1i - z0i));
            AddBox(colRoot, new Vector3(side * (depth + 0.1f), y0 + roomH * 0.5f, zc), new Vector3(0.2f, roomH, z1i - z0i));
            AddBox(colRoot, new Vector3(side * depth * 0.5f, y0 + roomH * 0.5f, z0i - 0.1f), new Vector3(depth, roomH, 0.2f));
            AddBox(colRoot, new Vector3(side * depth * 0.5f, y0 + roomH * 0.5f, z1i + 0.1f), new Vector3(depth, roomH, 0.2f));

            Debug.Log("[L7it] EnvArt cafe interior: z=" + zc + " width=" + rw + ", " + cut + " mass box opened");
        }

        // Dar Hassan. The house is the premise: the inheritance, the papers, and the sentence
        // on the courtyard wall. Three things decide whether it works as a house - the skifa
        // bends so the courtyard cannot be seen from the street, the wall carries two texts with
        // the second smaller and beneath, and the selling question is asked on a slate, not at a
        // notary. So those three are built first and the dressing follows them.
        static float _darZ = -41.5f;
        static GameObject _ensembleChalk;

        // The chalk under the clause. It is a decal on the painted wall, not part of it: one
        // ending washes it away and leaves the clause standing, so it shows, wipes and hides.
        public static void SetEnsembleChalk(int state)   // 0 hidden, 1 chalked, 2 wiped
        {
            if (_ensembleChalk == null) return;
            _ensembleChalk.SetActive(state != 0);
            var r = _ensembleChalk.GetComponent<Renderer>();
            if (r != null && r.sharedMaterial != null)
                r.sharedMaterial.color = state == 2 ? new Color(0.86f, 0.85f, 0.81f, 1f)
                                                    : new Color(0.95f, 0.95f, 0.91f, 1f);
        }

        static void DarHassan(Transform parent)
        {
            var rends = Game.World.Root.GetComponentsInChildren<MeshRenderer>(true);
            float zc = 0f;
            bool found = false;
            for (int i = 0; i < rends.Length; i++)
            {
                var b = rends[i].bounds;
                if (rends[i].sharedMaterial == null || rends[i].sharedMaterial.name != "InteriorDark") continue;
                if (b.center.x > -World.FacadeX) continue;                  // west side only
                if (b.center.z < -46f || b.center.z > -37f) continue;
                if (b.size.y < 2.2f || b.size.y > 2.8f) continue;
                if (b.size.z < 1.1f || b.size.z > 1.6f) continue;
                zc = b.center.z; found = true;
                rends[i].enabled = false;                                   // the painted door opens
                var rc = rends[i].GetComponent<Collider>();
                if (rc != null) rc.enabled = false;
                break;
            }
            if (!found) { Debug.Log("[L7it] EnvArt dar: no door found"); return; }
            _darZ = zc;

            int side = -1;
            float depth = 9.0f, roomH = 3.60f;
            float y0 = World.SidewalkY;
            float halfW = 3.4f;
            float z0i = zc - halfW, z1i = zc + halfW;
            int cut = OpenRoom(parent, side, z0i, z1i, depth, roomH);

            var plaster = Mats.Get("Plaster001_v0");
            var plaster2 = Mats.Get("Plaster007_v1");
            var zellige = Mats.Get("Tiles007_v0");
            var floorM = Mats.Get("Tiles143_v0");
            var ceil = Mats.Flat("Ceiling", new Color(0.82f, 0.80f, 0.75f), 0.1f, 0f);
            var wood = Mats.Get("Wood099_v2");
            var darkw = Tone("EnvDarDarkWood", new Color(0.26f, 0.18f, 0.11f), 0.22f, 0f);
            var white = Tone("EnvDarWhite", new Color(0.90f, 0.88f, 0.83f), 0.12f, 0f);
            var water = Tone("EnvDarWater", new Color(0.24f, 0.38f, 0.38f), 0.92f, 0.3f);
            var iron = Tone("EnvBandIron", new Color(0.11f, 0.12f, 0.13f), 0.42f, 0.55f);
            var bulb = Tone("EnvBulb", new Color(1f, 0.86f, 0.60f), 0.9f, 0f);
            var paper = Tone("EnvDarPaper", new Color(0.93f, 0.91f, 0.84f), 0.15f, 0f);
            var slate = Tone("EnvBandSlate", new Color(0.13f, 0.14f, 0.14f), 0.16f, 0f);
            var leaf = Tone("EnvPotLeaf", new Color(0.20f, 0.36f, 0.16f), 0.10f, 0f);
            var terra = Tone("EnvTerracotta", new Color(0.66f, 0.38f, 0.26f), 0.12f, 0f);

            // --- shell: floor, ceiling, back wall, side walls
            BoxR(parent, floorM, side, depth * 0.5f, y0 - 0.05f, zc, depth, 0.10f, z1i - z0i);
            BoxR(parent, ceil, side, depth * 0.5f, y0 + roomH, zc, depth, 0.12f, z1i - z0i);
            BoxR(parent, plaster, side, depth + 0.1f, y0 + roomH * 0.5f, zc, 0.2f, roomH, z1i - z0i);
            BoxR(parent, plaster2, side, depth * 0.5f, y0 + roomH * 0.5f, z0i - 0.1f, depth, roomH, 0.2f);
            BoxR(parent, plaster2, side, depth * 0.5f, y0 + roomH * 0.5f, z1i + 0.1f, depth, roomH, 0.2f);

            // --- the skifa: in, then a turn. A wall closes the sightline at 2.2 m so the
            // courtyard cannot be seen from the street, and the way through is to the left.
            BoxR(parent, plaster, side, 2.35f, y0 + roomH * 0.5f, zc + 0.95f, 0.25f, roomH, 2.9f);
            BoxR(parent, plaster, side, 1.10f, y0 + roomH * 0.5f, zc + 2.30f, 2.2f, roomH, 0.25f);
            BoxR(parent, zellige, side, 1.10f, y0 + 0.55f, zc + 1.85f, 2.1f, 1.1f, 0.06f);
            BoxR(parent, bulb, side, 1.55f, y0 + 2.55f, zc + 1.30f, 0.14f, 0.18f, 0.14f);
            ShopLight(parent, new Vector3(side * 1.55f, y0 + 2.35f, zc + 1.30f), 3.0f, 0.7f);

            // --- the courtyard: zellige dado, a fountain, a citrus tree, a lantern
            float cz0 = zc - 2.6f, cz1 = zc + 0.6f;                        // courtyard z band
            float cxz = (cz0 + cz1) * 0.5f;
            for (int i = 0; i < 4; i++)
            {
                float zz = cz0 + (i + 0.5f) * ((cz1 - cz0) / 4f);
                BoxR(parent, zellige, side, depth + 0.02f, y0 + 0.62f, zz, 0.04f, 1.24f, (cz1 - cz0) / 4f - 0.02f);
            }
            BoxR(parent, zellige, side, depth - 0.02f, y0 + 0.62f, cz0 - 0.02f, 0.04f, 1.24f, 0.04f);
            // fountain: an octagon read as a round basin with a lip
            B.Cyl(parent, zellige, new Vector3(side * 5.4f, y0 + 0.30f, cxz), 0.72f, 0.60f);
            B.Cyl(parent, white, new Vector3(side * 5.4f, y0 + 0.62f, cxz), 0.80f, 0.08f);
            B.Cyl(parent, water, new Vector3(side * 5.4f, y0 + 0.60f, cxz), 0.66f, 0.04f);
            B.Cyl(parent, white, new Vector3(side * 5.4f, y0 + 0.85f, cxz), 0.09f, 0.55f);
            // a citrus tree in a pot
            B.Cyl(parent, terra, new Vector3(side * 7.6f, y0 + 0.28f, cz0 + 0.75f), 0.34f, 0.56f);
            B.Cyl(parent, darkw, new Vector3(side * 7.6f, y0 + 1.05f, cz0 + 0.75f), 0.08f, 1.10f);
            for (int f = 0; f < 5; f++)
            {
                float a = f * 72f;
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                B.Box(parent, leaf, new Vector3(side * 7.6f, y0 + 1.62f, cz0 + 0.75f) + dir * 0.45f,
                      new Vector3(0.9f, 0.5f, 0.5f), Quaternion.Euler(0f, a, 0f));
            }
            // the lantern over the courtyard
            BoxR(parent, iron, side, 5.4f, y0 + roomH - 0.30f, cxz, 0.03f, 0.60f, 0.03f);
            BoxR(parent, bulb, side, 5.4f, y0 + roomH - 0.70f, cxz, 0.22f, 0.26f, 0.22f);
            ShopLight(parent, new Vector3(side * 5.4f, y0 + roomH - 0.95f, cxz), 7.0f, 1.9f);

            // --- THE WALL: the clause in gold, and Ensemble in smaller chalk beneath it
            // The wall he faces when he straightens up after the bend: the courtyard's back wall,
            // at eye height, 40 cm right of the door axis. The clause itself is painted into the
            // artist's wall texture - this is the surface for it, a shade darker than the limewash.
            // The chalk beneath is the only geometry, because it can be wiped.
            float wallD = depth - 0.16f, wallZ = zc - 0.40f;
            BoxR(parent, Tone("EnvDarPlaque", new Color(0.84f, 0.81f, 0.74f), 0.14f, 0f), side, wallD, y0 + 1.90f, wallZ, 0.05f, 1.00f, 3.40f);
            _ensembleChalk = B.Box(parent, Tone("EnvDarChalk", new Color(0.95f, 0.95f, 0.91f), 0.10f, 0f),
                                   new Vector3(side * (wallD - 0.06f), y0 + 1.30f, wallZ),
                                   new Vector3(0.02f, 0.16f, 0.62f));
            Sign.Text(parent, "Ensemble", new Vector3(side * (wallD - 0.075f), y0 + 1.30f, wallZ),
                      Quaternion.Euler(0f, side > 0 ? 90f : 270f, 0f), 0.105f, new Color(0.30f, 0.30f, 0.28f), 0.70f);

            // --- the slate in the courtyard, where the selling question is asked
            BoxR(parent, slate, side, 4.30f, y0 + 0.85f, cz1 + 0.55f, 0.05f, 0.70f, 0.95f);
            BoxR(parent, wood, side, 4.27f, y0 + 1.24f, cz1 + 0.55f, 0.04f, 0.08f, 1.05f);
            BoxR(parent, wood, side, 4.27f, y0 + 0.48f, cz1 + 0.55f, 0.04f, 0.08f, 1.05f);

            // --- Fatima's salon: a low bench, mattresses, her slate on the wall
            float sy = y0 + 0.30f;
            BoxR(parent, plaster2, side, 3.6f, y0 + 1.8f, z0i + 1.35f, 2.6f, 3.6f, 0.22f);
            for (int b = 0; b < 3; b++)
                BoxR(parent, Tone("EnvDarCushion", new Color(0.56f, 0.22f, 0.20f), 0.10f, 0f), side, 5.0f + b * 0.02f, sy + 0.10f + b * 0.0f, z0i + 0.55f + b * 0.55f, 0.80f, 0.20f, 0.50f);
            BoxR(parent, wood, side, 5.05f, y0 + 0.14f, z0i + 1.10f, 0.90f, 0.28f, 1.70f);
            BoxR(parent, slate, side, 5.02f, y0 + 1.35f, z0i + 1.10f, 0.04f, 0.60f, 0.80f);

            // --- Hassan's room: the desk, the papers, the acte de propriete
            float hz = z1i - 1.45f;
            BoxR(parent, wood, side, 6.10f, y0 + 0.72f, hz, 0.90f, 0.08f, 1.60f);
            BoxR(parent, darkw, side, 6.10f, y0 + 0.36f, hz - 0.68f, 0.82f, 0.70f, 0.10f);
            BoxR(parent, darkw, side, 6.10f, y0 + 0.36f, hz + 0.68f, 0.82f, 0.70f, 0.10f);
            BoxR(parent, darkw, side, 6.55f, y0 + 1.35f, hz, 0.30f, 0.90f, 1.50f);   // shelf above
            for (int k = 0; k < 4; k++)
                BoxR(parent, paper, side, 6.10f, y0 + 0.78f, hz - 0.45f + k * 0.30f, 0.28f, 0.02f, 0.22f);
            BoxR(parent, paper, side, 6.02f, y0 + 0.80f, hz + 0.42f, 0.34f, 0.04f, 0.26f);  // the acte
            BoxR(parent, Tone("EnvDarSeal", new Color(0.42f, 0.24f, 0.14f), 0.20f, 0f), side, 6.00f, y0 + 0.83f, hz + 0.42f, 0.10f, 0.02f, 0.10f);
            // a chair, and the bed
            BoxR(parent, wood, side, 5.10f, y0 + 0.45f, hz, 0.44f, 0.05f, 0.44f);
            BoxR(parent, wood, side, 5.10f, y0 + 0.22f, hz, 0.38f, 0.44f, 0.38f);
            BoxR(parent, white, side, 5.90f, y0 + 0.28f, z1i - 0.80f, 1.90f, 0.34f, 1.10f);
            BoxR(parent, plaster2, side, 5.90f, y0 + 0.62f, z1i - 0.80f, 1.85f, 0.22f, 1.05f);

            // --- the stair to the terrace, up the courtyard wall, with a rail on one side
            int steps = 9;
            float rise = 0.26f, run = 0.30f;
            for (int i = 0; i < steps; i++)
            {
                BoxR(parent, Mats.Tinted("Concrete046_v0", new Color(0.80f, 0.76f, 0.68f)), side,
                     4.10f + i * run, y0 + (i + 1) * rise * 0.5f, cz1 - 0.55f, 0.30f, (i + 1) * rise, 0.95f);
                if (i % 2 == 0)
                    BoxR(parent, iron, side, 4.10f + i * run, y0 + (i + 1) * rise + 0.48f, cz1 - 1.02f, 0.05f, 0.05f, 0.05f);
            }
            BoxR(parent, iron, side, 5.45f, y0 + 1.55f, cz1 - 1.02f, 2.7f, 0.06f, 0.06f);
            BoxR(parent, iron, side, 5.45f, y0 + 2.05f, cz1 - 1.02f, 2.7f, 0.06f, 0.06f);
            // the landing at the top of the flight
            BoxR(parent, Mats.Tinted("Concrete046_v0", new Color(0.80f, 0.76f, 0.68f)), side, 7.9f, y0 + steps * rise - 0.06f, cz1 - 0.55f, 1.6f, 0.12f, 1.10f);

            // --- pots and the door back out
            for (int p = 0; p < 3; p++)
                B.Cyl(parent, terra, new Vector3(side * (3.2f + p * 0.75f), y0 + 0.20f, cz0 + 0.25f), 0.18f, 0.40f);
            BoxR(parent, darkw, side, 0.06f, y0 + 1.10f, zc + 1.30f, 0.10f, 2.20f, 1.20f);

            var colRoot = new GameObject("DarColliders").transform;
            colRoot.SetParent(parent, false);
            AddBox(colRoot, new Vector3(side * depth * 0.5f, y0 - 0.50f, zc), new Vector3(depth, 1f, z1i - z0i));
            AddBox(colRoot, new Vector3(side * (depth + 0.1f), y0 + roomH * 0.5f, zc), new Vector3(0.2f, roomH, z1i - z0i));
            AddBox(colRoot, new Vector3(side * depth * 0.5f, y0 + roomH * 0.5f, z0i - 0.1f), new Vector3(depth, roomH, 0.2f));
            AddBox(colRoot, new Vector3(side * depth * 0.5f, y0 + roomH * 0.5f, z1i + 0.1f), new Vector3(depth, roomH, 0.2f));
            AddBox(colRoot, new Vector3(side * 2.35f, y0 + roomH * 0.5f, zc + 0.95f), new Vector3(0.25f, roomH, 2.9f));

            Debug.Log("[L7it] EnvArt dar: z=" + zc + ", " + cut + " mass box opened, skifa bent at 2.35 m");
        }

        // ---------------------------------------------------------------- the corner
        // A medina street is a chain of corners, and every photograph the user sent is taken at
        // one. So one building's frontage on the east side is opened up and a lane runs east off
        // the street: 25 m, its own frontage both sides, a wall with a door and a tree at the far
        // end so the eye stops before the district we have not built.
        static void Corner(Transform parent)
        {
            float zc = World.ZMax - 7.0f;              // centre of the lane mouth
            float half = 2.0f;                          // half the lane width: 4 m, a derb slot
            float xE = World.FacadeX;
            float laneLen = 25f;
            float y0 = World.SidewalkY;
            var wall = Mats.Tinted("Plaster001_v2", new Color(0.90f, 0.87f, 0.80f));
            var wall2 = Mats.Tinted("Plaster007_v1", new Color(0.85f, 0.80f, 0.71f));
            var stone = Mats.Tinted("Concrete046_v0", new Color(0.80f, 0.76f, 0.68f));
            var wood = Mats.Get("Wood099_v2");
            var glass = Mats.Flat("GlassDark", new Color(0.055f, 0.075f, 0.09f), 0.90f, 0.55f);
            var warm = Tone("EnvBayWarm", new Color(1.00f, 0.70f, 0.36f), 0.85f, 0f);
            var iron = Tone("EnvBandIron", new Color(0.11f, 0.12f, 0.13f), 0.42f, 0.55f);
            var green = Tone("EnvBandGreen", new Color(0.16f, 0.31f, 0.25f), 0.10f, 0f);
            var bulb = Tone("EnvBulb", new Color(1f, 0.86f, 0.60f), 0.9f, 0f);
            var colRoot = new GameObject("CornerColliders").transform;
            colRoot.SetParent(parent, false);

            // --- open the frontage: switch off whatever of the world sits in the lane mouth
            var rends = Game.World.Root.GetComponentsInChildren<MeshRenderer>(true);
            int cut = 0;
            for (int i = 0; i < rends.Length; i++)
            {
                var b = rends[i].bounds;
                if (b.center.x < xE - 1.4f || b.center.x > xE + 3.2f) continue;
                if (b.center.y > 11f) continue;
                if (Mathf.Abs(b.center.z - zc) > half + 0.2f) continue;
                if (b.size.z > 40f) continue;                      // never a street-long piece
                rends[i].enabled = false;
                var col = rends[i].GetComponent<Collider>();
                if (col != null) col.enabled = false;
                cut++;
            }

            // --- the two walls of the lane, running east from the facade line
            float laneMidX = xE + laneLen * 0.5f;
            B.Box(parent, wall2, new Vector3(laneMidX, y0 + 4.6f, zc - half - 0.25f), new Vector3(laneLen, 9.2f, 0.5f));
            B.Box(parent, wall, new Vector3(laneMidX, y0 + 4.6f, zc + half + 0.25f), new Vector3(laneLen, 9.2f, 0.5f));
            B.Box(parent, stone, new Vector3(laneMidX, y0 - 0.10f, zc), new Vector3(laneLen, 0.2f, half * 2f));
            AddBox(colRoot, new Vector3(laneMidX, y0 - 0.50f, zc), new Vector3(laneLen, 1f, half * 2f));
            AddBox(colRoot, new Vector3(laneMidX, y0 + 4.6f, zc - half - 0.25f), new Vector3(laneLen, 9.2f, 0.5f));
            AddBox(colRoot, new Vector3(laneMidX, y0 + 4.6f, zc + half + 0.25f), new Vector3(laneLen, 9.2f, 0.5f));

            // --- corner piers, so the mouth is framed and the cut edge is hidden
            for (int sd = -1; sd <= 1; sd += 2)
            {
                B.Box(parent, stone, new Vector3(xE - 0.10f, y0 + 4.6f, zc + sd * (half + 0.32f)), new Vector3(0.9f, 9.2f, 0.68f));
                B.Box(parent, stone, new Vector3(xE - 0.10f, y0 + 9.32f, zc + sd * (half + 0.32f)), new Vector3(1.05f, 0.22f, 0.8f));
            }

            // --- frontage down both walls: a door, a window with a sill, half of them lit
            for (int i = 0; i < 6; i++)
            {
                float x = xE + 2.4f + i * 4.0f;
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    float wz = zc + sd * (half - 0.03f);
                    float inn = -sd * 0.10f;
                    B.Box(parent, wood, new Vector3(x, y0 + 1.15f, wz + inn), new Vector3(1.05f, 2.30f, 0.08f));
                    B.Box(parent, stone, new Vector3(x, y0 + 2.38f, wz + inn * 2f), new Vector3(1.35f, 0.14f, 0.20f));
                    float wy = y0 + 3.55f + (i % 3) * 1.9f;
                    var wm = (i % 2 == 0) ? glass : warm;
                    B.Box(parent, wm, new Vector3(x + 1.3f, wy, wz + inn), new Vector3(0.85f, 1.15f, 0.06f));
                    B.Box(parent, wood, new Vector3(x + 1.3f, wy, wz + inn * 1.4f), new Vector3(0.95f, 1.25f, 0.04f));
                    B.Box(parent, stone, new Vector3(x + 1.3f, wy - 0.66f, wz + inn * 2.2f), new Vector3(1.05f, 0.10f, 0.22f));
                    if (i % 3 == 1)
                    {
                        var awn = B.Box(parent, green, new Vector3(x + 0.9f, y0 + 2.72f, wz - sd * 0.75f), new Vector3(2.4f, 0.06f, 1.5f));
                        awn.transform.localRotation = Quaternion.Euler(sd * 10f, 0f, 0f);
                    }
                }
                if (i % 2 == 0)
                {
                    B.Box(parent, iron, new Vector3(x + 0.4f, y0 + 3.2f, zc - half + 0.45f), new Vector3(0.05f, 0.05f, 0.7f));
                    B.Box(parent, bulb, new Vector3(x + 0.4f, y0 + 3.05f, zc - half + 0.80f), new Vector3(0.20f, 0.26f, 0.20f));
                }
                B.Box(parent, iron, new Vector3(x + 2.2f, y0 + 4.30f, zc), new Vector3(0.03f, 0.03f, half * 2f));
            }

            // --- the far end: a plain arch over the passage, with the alley carrying on beyond it.
            // A derb closes its view with an arch, not with a monument: the bab is the gateway,
            // this is the ordinary one.
            float xFar = xE + laneLen;
            B.Box(parent, wall, new Vector3(xFar + 0.3f, y0 + 6.2f, zc), new Vector3(0.6f, 6.0f, half * 2f + 1.2f));
            // piers either side of the opening, and the ring over them
            B.Box(parent, stone, new Vector3(xFar + 0.15f, y0 + 1.30f, zc - half + 0.22f), new Vector3(0.7f, 2.60f, 0.44f));
            B.Box(parent, stone, new Vector3(xFar + 0.15f, y0 + 1.30f, zc + half - 0.22f), new Vector3(0.7f, 2.60f, 0.44f));
            float ar = half - 0.44f, aspring = 2.60f;
            for (int v = 0; v < 9; v++)
            {
                float a = Mathf.PI * v / 8f;
                float pz = zc - Mathf.Cos(a) * ar;
                float py = y0 + aspring + Mathf.Sin(a) * ar;
                B.Box(parent, stone, new Vector3(xFar + 0.15f, py, pz),
                      new Vector3(0.70f, 0.34f, 0.40f), Quaternion.Euler(a * Mathf.Rad2Deg - 90f, 0f, 0f));
            }
            // the passage carries on: a dark slot with a bulb at the far end of it
            B.Box(parent, Tone("EnvCornerDark", new Color(0.05f, 0.045f, 0.04f), 0.05f, 0f),
                  new Vector3(xFar + 3.0f, y0 + 1.30f, zc), new Vector3(5.4f, 2.60f, half * 2f - 0.5f));
            B.Box(parent, bulb, new Vector3(xFar + 5.4f, y0 + 2.10f, zc), new Vector3(0.18f, 0.22f, 0.18f));
            ShopLight(parent, new Vector3(xFar + 5.0f, y0 + 2.0f, zc), 4.0f, 0.9f);
            B.Box(parent, bulb, new Vector3(xFar - 0.20f, y0 + 3.30f, zc + half - 0.55f), new Vector3(0.20f, 0.26f, 0.20f));
            AddBox(colRoot, new Vector3(xFar + 0.3f, y0 + 6.2f, zc), new Vector3(0.6f, 6.0f, half * 2f + 1.2f));
            var trunk = Tone("EnvPalmTrunk", new Color(0.44f, 0.36f, 0.26f), 0.1f, 0f);
            var leaf = Tone("EnvPotLeaf", new Color(0.20f, 0.36f, 0.16f), 0.10f, 0f);
            B.Cyl(parent, trunk, new Vector3(xFar - 2.2f, y0 + 1.5f, zc + half - 1.1f), 0.14f, 3.0f);
            for (int f = 0; f < 6; f++)
            {
                float a = f * 60f;
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                B.Box(parent, leaf, new Vector3(xFar - 2.2f, y0 + 3.0f, zc + half - 1.1f) + dir * 0.85f,
                      new Vector3(1.6f, 0.08f, 0.40f), Quaternion.Euler(0f, a, -14f));
            }

            // --- at the mouth: a bollard pair and a name plate on the pier
            B.Cyl(parent, iron, new Vector3(xE - 0.55f, y0 + 0.42f, zc - half + 0.5f), 0.075f, 0.84f);
            B.Cyl(parent, iron, new Vector3(xE - 0.55f, y0 + 0.42f, zc + half - 0.5f), 0.075f, 0.84f);
            B.Box(parent, Mats.Flat("SignBoard", new Color(0.10f, 0.13f, 0.18f), 0.4f, 0f),
                  new Vector3(xE - 0.55f, y0 + 3.05f, zc + half + 0.05f), new Vector3(1.1f, 0.42f, 0.06f));

            Debug.Log("[L7it] EnvArt corner: lane " + laneLen + " m at z=" + zc + ", " + cut + " facade pieces opened");
        }

        // ---------------------------------------------------------------- pavement goods
        // Every shop in the photographs has two or three objects out front - pots, crates, a
        // board, a stool - and the pavement in a street with none of them reads as a set. This
        // is the cheapest realism on the board: it costs boxes and no new materials.
        static void PavementGoods(Transform parent)
        {
            var terra = Tone("EnvTerracotta", new Color(0.66f, 0.38f, 0.26f), 0.12f, 0f);
            var leaf = Tone("EnvPotLeaf", new Color(0.20f, 0.36f, 0.16f), 0.10f, 0f);
            var crateM = Tone("EnvBayCrate", new Color(0.28f, 0.21f, 0.13f), 0.18f, 0f);
            var blueCrate = Tone("EnvCrateBlue", new Color(0.16f, 0.28f, 0.46f), 0.20f, 0f);
            var slate = Tone("EnvBandSlate", new Color(0.13f, 0.14f, 0.14f), 0.16f, 0f);
            var wood = Mats.Get("Wood099_v2");
            var rng = new System.Random(4242);
            int n = 0;
            for (int i = 0; i < _bayZ.Count; i++)
            {
                int side = _baySide[i];
                float zc = _bayZ[i], bw = _bayW[i];
                float d = World.FacadeX - 0.42f;
                // two pots, one either side of the opening
                B.Cyl(parent, terra, new Vector3(side * d, World.SidewalkY + 0.17f, zc - bw * 0.46f), 0.17f, 0.34f);
                B.Box(parent, leaf, new Vector3(side * d, World.SidewalkY + 0.45f, zc - bw * 0.46f), new Vector3(0.34f, 0.34f, 0.34f));
                B.Cyl(parent, terra, new Vector3(side * d, World.SidewalkY + 0.14f, zc + bw * 0.46f), 0.14f, 0.28f);
                B.Box(parent, leaf, new Vector3(side * d, World.SidewalkY + 0.38f, zc + bw * 0.46f), new Vector3(0.28f, 0.28f, 0.28f));
                // crates stacked at the door, in two colours like the photographs
                int crates = 1 + rng.Next(2);
                for (int c = 0; c < crates; c++)
                {
                    var m = (rng.Next(2) == 0) ? crateM : blueCrate;
                    B.Box(parent, m, new Vector3(side * (d - 0.12f), World.SidewalkY + 0.17f + c * 0.34f, zc + bw * 0.30f),
                          new Vector3(0.42f, 0.32f, 0.56f), Quaternion.Euler(0f, rng.Next(-8, 8), 0f));
                }
                // a stool or a board, one in two
                if (i % 2 == 0)
                {
                    var face = B.Box(parent, slate, new Vector3(side * (d - 0.30f), World.SidewalkY + 0.48f, zc - bw * 0.22f),
                                     new Vector3(0.04f, 0.78f, 0.56f));
                    face.transform.localRotation = Quaternion.Euler(0f, 0f, side * 12f);
                    B.Box(parent, wood, new Vector3(side * (d - 0.42f), World.SidewalkY + 0.46f, zc - bw * 0.22f),
                          new Vector3(0.04f, 0.80f, 0.56f), Quaternion.Euler(0f, 0f, -side * 12f));
                }
                else
                {
                    B.Cyl(parent, wood, new Vector3(side * (d - 0.35f), World.SidewalkY + 0.22f, zc + bw * 0.10f), 0.16f, 0.44f);
                }
                n++;
            }
            Debug.Log("[L7it] EnvArt pavement goods at " + n + " bays");
        }

        // Barred ground-floor windows on the wall stretches between the shops: the thing that
        // says the ground floor of an old building rather than a shop.
        static void BarredWindows(Transform parent)
        {
            var frame = Tone("EnvBarFrame", new Color(0.20f, 0.19f, 0.18f), 0.30f, 0.45f);
            var glassM = Mats.Flat("GlassDark", new Color(0.055f, 0.075f, 0.09f), 0.90f, 0.55f);
            var rng = new System.Random(717);
            int n = 0;
            for (float z = World.ZMin + 9f; z < World.ZMax - 9f; z += 11f)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    if (NearSign(s, z)) continue;
                    float x = s * (World.FacadeX - 0.06f);
                    B.Box(parent, glassM, new Vector3(x, World.SidewalkY + 1.55f, z), new Vector3(0.04f, 0.85f, 0.70f));
                    B.Box(parent, frame, new Vector3(s * (World.FacadeX - 0.10f), World.SidewalkY + 1.55f, z - 0.36f), new Vector3(0.06f, 0.92f, 0.06f));
                    B.Box(parent, frame, new Vector3(s * (World.FacadeX - 0.10f), World.SidewalkY + 1.55f, z + 0.36f), new Vector3(0.06f, 0.92f, 0.06f));
                    for (int b = 0; b < 4; b++)
                        B.Box(parent, frame, new Vector3(s * (World.FacadeX - 0.12f), World.SidewalkY + 1.55f, z - 0.24f + b * 0.16f), new Vector3(0.04f, 0.88f, 0.025f));
                    B.Box(parent, frame, new Vector3(s * (World.FacadeX - 0.13f), World.SidewalkY + 1.10f, z), new Vector3(0.10f, 0.07f, 0.86f));
                    n++;
                }
            }
            Debug.Log("[L7it] EnvArt barred windows: " + n);
        }

        // ---------------------------------------------------------------- the band at eye level
        // Between the shop and the first floor the photographs have awnings projecting over the
        // pavement, hanging signs, a chalkboard out front, crates and a bollard line. That band
        // is where a street feels inhabited, and the awnings are also what gives the shopfronts
        // a shadow. Everything here is placed off the closed shopfronts the world already built.
        static void StreetBand(Transform parent)
        {
            var rends = Game.World.Root.GetComponentsInChildren<MeshRenderer>(true);
            var cream = Tone("EnvBandCream", new Color(0.88f, 0.85f, 0.74f), 0.10f, 0f);
            var green = Tone("EnvBandGreen", new Color(0.16f, 0.31f, 0.25f), 0.10f, 0f);
            var iron = Tone("EnvBandIron", new Color(0.11f, 0.12f, 0.13f), 0.42f, 0.55f);
            var slate = Tone("EnvBandSlate", new Color(0.13f, 0.14f, 0.14f), 0.16f, 0f);
            var chalk = Tone("EnvBandChalk", new Color(0.90f, 0.89f, 0.83f), 0.12f, 0f);
            var board = Tone("EnvBandBoard", new Color(0.30f, 0.22f, 0.14f), 0.18f, 0f);

            // where the world already hung an awning, keep clear of it
            var takenZ = new List<float>();
            for (int i = 0; i < rends.Length; i++)
            {
                var b = rends[i].bounds;
                if (b.center.y > 2.55f && b.center.y < 2.95f && b.size.y < 0.16f && b.size.z > 1.2f
                    && Mathf.Abs(b.center.x) > World.FacadeX - 2.4f && Mathf.Abs(b.center.x) < World.FacadeX - 0.3f)
                    takenZ.Add(b.center.z);
            }

            int awnings = 0, signs = 0, boards = 0;
            for (int i = 0; i < rends.Length; i++)
            {
                var b = rends[i].bounds;
                // a closed shopfront: a tall thin panel sitting on the facade plane
                if (b.size.y < 2.4f || b.size.y > 3.2f || b.size.z < 1.5f) continue;
                if (Mathf.Abs(Mathf.Abs(b.center.x) - (World.FacadeX - 0.02f)) > 0.12f) continue;
                if (b.center.y > 2.0f) continue;
                float zc = b.center.z, bw = b.size.z;
                int side = b.center.x > 0f ? 1 : -1;
                int key = Mathf.RoundToInt(zc * 4f);
                // some shutters carry a tag instead of anything else: not every shop is open
                if (key % 4 == 1)
                {
                    int ti = ((key % 6) + 6) % 6;
                    var tag = TagMat(ti);
                    if (tag != null)
                        B.Box(parent, tag, new Vector3(side * (World.FacadeX - 0.075f), 1.15f, zc), new Vector3(0.02f, 0.92f, 1.7f));
                }
                if (key % 3 != 0) continue;                       // not every shop: one in three
                bool clash = false;
                for (int t = 0; t < takenZ.Count; t++)
                    if (Mathf.Abs(takenZ[t] - zc) < bw * 0.5f + 1.6f) { clash = true; break; }
                if (clash) continue;

                // the awning: a striped canvas on two iron arms, sloping out over the pavement
                // Hung off the facade, not floating in front of it: the inner edge of the canvas
                // sits on the wall plane, and the length is the shopfront's own span capped, so a
                // long panel cannot throw a slab across the neighbouring shops' signs.
                float awnLen = Mathf.Min(bw * 0.94f, 3.4f);
                float out1 = World.FacadeX - 0.95f;
                var canvas = B.Box(parent, cream, new Vector3(side * out1, 2.80f, zc), new Vector3(1.9f, 0.06f, awnLen));
                canvas.transform.localRotation = Quaternion.Euler(0f, 0f, side * 11f);
                int stripes = Mathf.Max(4, Mathf.RoundToInt(awnLen / 0.46f));
                for (int st = 0; st < stripes; st += 2)
                {
                    float sz = zc - awnLen * 0.5f + (st + 0.5f) * (awnLen / stripes);
                    var str = B.Box(parent, green, new Vector3(side * out1, 2.805f, sz), new Vector3(1.9f, 0.062f, awnLen / stripes));
                    str.transform.localRotation = Quaternion.Euler(0f, 0f, side * 11f);
                }
                B.Box(parent, cream, new Vector3(side * (World.FacadeX - 1.90f), 2.50f, zc), new Vector3(0.05f, 0.30f, awnLen));
                B.Box(parent, iron, new Vector3(side * (World.FacadeX - 1.88f), 2.66f, zc - awnLen * 0.42f), new Vector3(0.05f, 0.05f, 0.05f));
                B.Box(parent, iron, new Vector3(side * (World.FacadeX - 1.88f), 2.66f, zc + awnLen * 0.42f), new Vector3(0.05f, 0.05f, 0.05f));
                awnings++;

                // a hanging sign on a bracket, perpendicular to the wall
                if (key % 6 == 0)
                {
                    B.Box(parent, iron, new Vector3(side * (World.FacadeX - 0.55f), 3.42f, zc + bw * 0.30f), new Vector3(1.0f, 0.05f, 0.05f));
                    B.Box(parent, board, new Vector3(side * (World.FacadeX - 0.95f), 3.16f, zc + bw * 0.30f), new Vector3(0.06f, 0.46f, 0.72f));
                    B.Box(parent, chalk, new Vector3(side * (World.FacadeX - 0.99f), 3.16f, zc + bw * 0.30f), new Vector3(0.02f, 0.34f, 0.58f));
                    signs++;
                }

                // a chalkboard out on the pavement, leaning on its own legs
                if (key % 4 == 0)
                {
                    float bx = side * (World.FacadeX - 2.15f);
                    var face = B.Box(parent, slate, new Vector3(bx, World.SidewalkY + 0.52f, zc + bw * 0.1f), new Vector3(0.05f, 0.86f, 0.62f));
                    face.transform.localRotation = Quaternion.Euler(0f, 0f, side * 13f);
                    var back = B.Box(parent, board, new Vector3(bx + side * 0.16f, World.SidewalkY + 0.52f, zc + bw * 0.1f), new Vector3(0.04f, 0.88f, 0.62f));
                    back.transform.localRotation = Quaternion.Euler(0f, 0f, -side * 13f);
                    B.Box(parent, chalk, new Vector3(bx - side * 0.01f, World.SidewalkY + 0.86f, zc + bw * 0.1f), new Vector3(0.02f, 0.06f, 0.46f));
                    boards++;
                }
            }

            // bollard line along the kerb, both sides, where the road runs past the shops
            for (float z = World.ZMin + 12f; z < World.ZMax - 8f; z += 5.2f)
            {
                for (int sd = -1; sd <= 1; sd += 2)
                    B.Cyl(parent, iron, new Vector3(sd * (World.RoadHalf + 0.52f), World.SidewalkY + 0.42f, z), 0.075f, 0.84f);
            }

            // the gutter: a darker strip of asphalt where the kerb meets the road
            for (int sd = -1; sd <= 1; sd += 2)
                B.Box(parent, Tone("EnvGutter", new Color(0.20f, 0.20f, 0.20f), 0.18f, 0f),
                      new Vector3(sd * (World.RoadHalf - 0.16f), 0.012f, (World.ZMin + World.ZMax) * 0.5f),
                      new Vector3(0.34f, 0.02f, World.ZMax - World.ZMin - 4f));

            Debug.Log("[L7it] EnvArt band: " + awnings + " awnings, " + signs + " hanging signs, " + boards + " chalkboards");
        }

        // ---------------------------------------------------------------- filled bays
        // The world leaves an open shop as a dark recess, so the street's ground floor read as a
        // row of holes. Every recess is a deep box: find them and fill each one with a filled
        // state, chosen in rotation, so the street has commerce at eye level.
        static readonly List<int> _baySide = new List<int>();
        static readonly List<float> _bayZ = new List<float>();
        static readonly List<float> _bayW = new List<float>();

        static void FillBays(Transform parent)
        {
            var rends = Game.World.Root.GetComponentsInChildren<MeshRenderer>(true);
            // The fallback, before any fill: the world paints every open shop with InteriorDark at
            // 0.045, which reads as a hole rather than as a shop. Warm it and lift it, so a bay is
            // never pure black even for the frame before this pass runs or if it fails.
            for (int i = 0; i < rends.Length; i++)
            {
                var dm = rends[i].sharedMaterial;
                if (dm == null || dm.name != "InteriorDark") continue;
                // 0.115 still read as a black hole from 3 m away in the ground plates, because a
                // bay 8 m wide at that distance fills half the frame. A shop is dim, not black.
                dm.color = new Color(0.185f, 0.150f, 0.118f, 1f);
                if (dm.HasProperty("_Glossiness")) dm.SetFloat("_Glossiness", 0.12f);
                break;
            }
            var warm = Tone("EnvBayWarm", new Color(1.00f, 0.70f, 0.36f), 0.85f, 0f);
            var dim = Tone("EnvBayDim", new Color(0.84f, 0.56f, 0.28f), 0.55f, 0f);
            var wood = Mats.Get("Wood099_v2");
            var loaf = Tone("EnvBayLoaf", new Color(0.74f, 0.52f, 0.24f), 0.14f, 0f);
            var crate = Tone("EnvBayCrate", new Color(0.28f, 0.21f, 0.13f), 0.18f, 0f);
            var glassy = Tone("EnvBayGlass", new Color(0.22f, 0.26f, 0.28f), 0.90f, 0.40f);
            var paper = Tone("EnvBayPaper", new Color(0.93f, 0.92f, 0.86f), 0.20f, 0f);
            var figure = Tone("EnvBayFigure", new Color(0.11f, 0.10f, 0.09f), 0.10f, 0f);
            int filled = 0;
            var done = new HashSet<int>();
            for (int i = 0; i < rends.Length; i++)
            {
                var r = rends[i];
                var m = r.sharedMaterial;
                if (m == null || m.name != "InteriorDark") continue;
                var b = r.bounds;
                if (b.center.y > 3.2f || b.size.y < 1.8f) continue;
                if (b.size.x < 0.8f) continue;                       // only the deep recesses
                if (Mathf.Abs(b.center.x) < World.FacadeX + 0.15f) continue;
                float bw = b.size.z - 0.5f;
                if (bw < 1.2f) continue;
                if (!done.Add(Mathf.RoundToInt(b.center.z * 4f))) continue;

                int side = b.center.x > 0f ? 1 : -1;
                float zc = b.center.z;
                if (IsLandmark(side, zc)) continue;                  // the named places get rooms
                float mouth = Mathf.Abs(b.center.x) - b.size.x * 0.5f;
                float back = Mathf.Abs(b.center.x) + b.size.x * 0.5f - 0.05f;
                int kind = filled % 4;

                if (kind == 0)
                {
                    // a bread shop: a lit back wall, three shelf boards, loaves laid along them
                    B.Box(parent, warm, new Vector3(side * back, 1.55f, zc), new Vector3(0.05f, 2.5f, bw));
                    for (int sh = 0; sh < 3; sh++)
                    {
                        float y = 0.95f + sh * 0.5f;
                        B.Box(parent, wood, new Vector3(side * (back - 0.34f), y, zc), new Vector3(0.62f, 0.06f, bw * 0.92f));
                        for (int lo = 0; lo < 5; lo++)
                        {
                            float lz = zc - bw * 0.36f + lo * (bw * 0.18f);
                            B.Box(parent, loaf, new Vector3(side * (back - 0.34f), y + 0.11f, lz), new Vector3(0.30f, 0.16f, 0.24f));
                        }
                    }
                }
                else if (kind == 1)
                {
                    // a cafe: a dim back wall, a counter, two figures standing at it
                    B.Box(parent, dim, new Vector3(side * back, 1.55f, zc), new Vector3(0.05f, 2.5f, bw));
                    B.Box(parent, wood, new Vector3(side * (mouth + 0.62f), 0.98f, zc), new Vector3(0.72f, 1.02f, bw * 0.7f));
                    B.Box(parent, crate, new Vector3(side * (mouth + 0.30f), 1.55f, zc - bw * 0.22f), new Vector3(0.34f, 1.62f, 0.30f));
                    B.Box(parent, crate, new Vector3(side * (mouth + 0.42f), 1.52f, zc + bw * 0.20f), new Vector3(0.32f, 1.56f, 0.28f));
                    B.Box(parent, figure, new Vector3(side * (mouth + 0.36f), 1.70f, zc - bw * 0.22f), new Vector3(0.26f, 0.24f, 0.24f));
                    B.Box(parent, figure, new Vector3(side * (mouth + 0.48f), 1.68f, zc + bw * 0.20f), new Vector3(0.24f, 0.22f, 0.22f));
                }
                else if (kind == 2)
                {
                    // an office or agency: glass across the mouth with notices taped to it
                    B.Box(parent, dim, new Vector3(side * back, 1.55f, zc), new Vector3(0.05f, 2.5f, bw));
                    B.Box(parent, glassy, new Vector3(side * (mouth + 0.07f), 1.62f, zc), new Vector3(0.05f, 2.6f, bw));
                    B.Box(parent, crate, new Vector3(side * (mouth + 0.10f), 1.62f, zc), new Vector3(0.04f, 2.6f, 0.06f));
                    for (int n = 0; n < 4; n++)
                    {
                        float ny = 1.25f + (n % 2) * 0.62f;
                        float nz = zc - bw * 0.26f + (n / 2) * bw * 0.30f;
                        B.Box(parent, paper, new Vector3(side * (mouth + 0.04f), ny, nz), new Vector3(0.02f, 0.30f, 0.22f));
                    }
                }
                else
                {
                    // a grocer: a lit back wall with crates stacked in the mouth
                    B.Box(parent, warm, new Vector3(side * back, 1.55f, zc), new Vector3(0.05f, 2.5f, bw));
                    for (int c = 0; c < 3; c++)
                    {
                        float y = 0.30f + c * 0.46f;
                        float cz = zc - bw * 0.18f + (c % 2) * bw * 0.30f;
                        B.Box(parent, crate, new Vector3(side * (mouth + 0.55f), y, cz), new Vector3(0.62f, 0.42f, bw * 0.52f));
                    }
                    B.Box(parent, crate, new Vector3(side * (mouth + 0.40f), 1.45f, zc + bw * 0.18f), new Vector3(0.44f, 1.40f, 0.40f));
                }
                _baySide.Add(side);
                _bayZ.Add(zc);
                _bayW.Add(bw);
                filled++;
            }
            Debug.Log("[L7it] EnvArt bays filled: " + filled);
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
            var glass = Tone("EnvCentreGlass", new Color(0.12f, 0.16f, 0.19f), 0.9f, 0.7f);
            var notice = Tone("EnvNotice", new Color(0.93f, 0.92f, 0.86f), 0.2f, 0f);
            var black = Tone("EnvPlaque", new Color(0.07f, 0.07f, 0.08f), 0.4f, 0.2f);
            var iron = Tone("EnvRail", new Color(0.09f, 0.09f, 0.10f), 0.5f, 0.6f);

            // three stone steps up to the door: full depth to the wall, each higher one set
            // back, with a nosing that catches the light on the front edge
            var nose = Tone("EnvStepNose", new Color(0.88f, 0.85f, 0.78f), 0.25f, 0f);
            for (int i = 0; i < 3; i++)
            {
                float w = 1.02f - i * 0.34f;
                float top = World.SidewalkY + (i + 1) * 0.15f;
                B.Box(parent, stone, new Vector3(x - side * (w * 0.5f), top - 0.075f, z), new Vector3(w, 0.15f, 3.4f));
                B.Box(parent, nose, new Vector3(x - side * (w - 0.03f), top + 0.005f, z), new Vector3(0.09f, 0.03f, 3.42f));
            }

            // the tall wooden double door, with its seam and two handles
            B.Box(parent, door, new Vector3(x - side * 0.06f, World.SidewalkY + 1.45f, z), new Vector3(0.10f, 2.9f, 1.9f));
            B.Box(parent, Tone("EnvDoorSeam", new Color(0.06f, 0.05f, 0.04f), 0.2f, 0f),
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
            var terra = Tone("EnvTerracotta", new Color(0.66f, 0.38f, 0.26f), 0.12f, 0f);
            var leaf = Tone("EnvPotLeaf", new Color(0.20f, 0.36f, 0.16f), 0.10f, 0f);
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
            // crenellated parapet along the top, the way the photograph's gateway is finished:
            // nine merlons on a thin band, so the arch reads as a gate and not a portal frame
            B.Box(parent, stoneDark, new Vector3(-1.2f, World.SidewalkY + 6.36f, faceZ + 0.32f), new Vector3(5.30f, 0.14f, 0.70f));
            for (int i = 0; i < 9; i++)
            {
                float px = -3.50f + i * 0.575f;
                B.Box(parent, stone, new Vector3(px, World.SidewalkY + 6.72f, faceZ + 0.30f), new Vector3(0.38f, 0.58f, 0.62f));
            }

            // palms behind the opening, staggered in depth, so the vista closes on greenery
            var trunk = Tone("EnvPalmTrunk", new Color(0.44f, 0.36f, 0.26f), 0.1f, 0f);
            var frond = Tone("EnvPalmFrond", new Color(0.18f, 0.34f, 0.16f), 0.08f, 0f);
            // Three palms stood in the middle of a 2.8 m alley, so their fronds crossed the
            // passage at 5 m and read as a green beam with nothing holding it. They belong behind
            // the gate, outside the alley, with their crowns clear of the parapet - seen over the
            // bab, not hanging in it.
            float[] palmZ = { World.ZMin - 2.4f, World.ZMin - 3.8f, World.ZMin - 2.0f };
            float[] palmX = { -4.30f, -3.35f, 1.65f };
            float[] palmH = { 7.60f, 8.40f, 7.00f };
            for (int p = 0; p < palmZ.Length; p++)
            {
                float px = palmX[p], pz = palmZ[p], ph = palmH[p];
                B.Cyl(parent, trunk, new Vector3(px, ph * 0.5f, pz), 0.15f, ph);
                for (int f = 0; f < 11; f++)
                {
                    float a = f * 32.7f + p * 12f;
                    var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                    B.Box(parent, frond, new Vector3(px, ph - 0.15f, pz) + dir * 0.62f,
                          new Vector3(0.30f, 0.07f, 1.30f), Quaternion.Euler(-38f, a, 0f));
                }
                B.Box(parent, frond, new Vector3(px, ph + 0.10f, pz), new Vector3(0.52f, 0.30f, 0.52f));
            }
            Debug.Log("[L7it] EnvArt bab built over the derb mouth");
        }

        // Air-conditioning units at first-floor level, and scooters at the kerb.
        static void ACAndScooters(Transform parent)
        {
            var white = Tone("EnvACWhite", new Color(0.86f, 0.85f, 0.82f), 0.35f, 0.1f);
            var grille = Tone("EnvACGrille", new Color(0.30f, 0.31f, 0.32f), 0.3f, 0.4f);
            var rng = new System.Random(2024);
            for (float z = World.ZMin + 10f; z < World.ZMax - 10f; z += 8.5f)
            {
                int side = rng.Next(2) == 0 ? -1 : 1;
                float y = 4.2f + (float)rng.NextDouble() * 0.8f;
                B.Box(parent, white, new Vector3(side * (World.FacadeX - 0.32f), y, z), new Vector3(0.55f, 0.6f, 0.9f));
                B.Box(parent, grille, new Vector3(side * (World.FacadeX - 0.60f), y, z), new Vector3(0.04f, 0.48f, 0.78f));
            }

            var body = Tone("EnvScootBody", new Color(0.16f, 0.17f, 0.19f), 0.45f, 0.4f);
            var seat = Tone("EnvScootSeat", new Color(0.06f, 0.06f, 0.07f), 0.2f, 0f);
            var tyre = Tone("EnvTyre", new Color(0.05f, 0.05f, 0.05f), 0.15f, 0f);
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
        // ---------------------------------------------------------------- street grit
        // A clean street is the loudest tell that a place is a level. The user asked for dirt,
        // tyre marks and cracks on the road, worn pavements, and the density of a working street:
        // dishes, AC units, posters, bins, and cables crossing between the buildings. All of it
        // is boxes and cylinders on four shared tones, so it costs almost nothing to batch.
        static void StreetGrit(Transform parent)
        {
            var rng = new System.Random(7781);
            var grit = Tone("EnvGritDark", new Color(0.085f, 0.080f, 0.072f), 0.10f, 0f);
            var soot = Tone("EnvGritSoot", new Color(0.145f, 0.135f, 0.120f), 0.08f, 0f);
            var dust = Tone("EnvGritDust", new Color(0.34f, 0.30f, 0.24f), 0.05f, 0f);
            var paper = Tone("EnvGritPaper", new Color(0.80f, 0.78f, 0.70f), 0.15f, 0f);
            var ink = Tone("EnvGritInk", new Color(0.20f, 0.22f, 0.26f), 0.25f, 0f);
            var galv = Tone("EnvGritGalv", new Color(0.52f, 0.53f, 0.52f), 0.42f, 0.55f);
            var iron = Tone("EnvBandIron", new Color(0.11f, 0.12f, 0.13f), 0.42f, 0.55f);
            var wire = Tone("EnvCable", new Color(0.05f, 0.05f, 0.055f), 0.3f, 0f);
            var dustSheet = Tone("EnvGritDustSheet", new Color(0.72f, 0.68f, 0.58f), 0.10f, 0f);

            // --- the road: two worn wheel tracks, broken, plus patches and cracks
            int tracks = 0;
            for (int lane = 0; lane < 2; lane++)
            {
                float cx = (lane == 0 ? -1f : 1f) * 0.78f;
                for (int t = 0; t < 2; t++)
                {
                    float tx = cx + (t == 0 ? -0.26f : 0.26f);
                    for (float z = World.ZMin + 6f; z < World.ZMax - 6f; z += 7.4f)
                    {
                        float len = 4.6f + (float)rng.NextDouble() * 2.0f;
                        float off = (float)(rng.NextDouble() - 0.5) * 0.16f;
                        B.Box(parent, grit, new Vector3(tx + off, 0.008f, z + len * 0.5f),
                              new Vector3(0.20f, 0.004f, len));
                        tracks++;
                    }
                }
            }
            int patches = 0;
            for (int i = 0; i < 22; i++)
            {
                float z = World.ZMin + 8f + (float)rng.NextDouble() * (World.ZMax - World.ZMin - 16f);
                float x = (float)(rng.NextDouble() - 0.5) * 2f * (World.RoadHalf - 0.25f);
                float w = 0.5f + (float)rng.NextDouble() * 1.7f;
                B.Box(parent, i % 3 == 0 ? dust : soot, new Vector3(x, 0.005f, z), new Vector3(w, 0.003f, w * (0.6f + (float)rng.NextDouble())));
                patches++;
            }
            int cracks = 0;
            for (int i = 0; i < 34; i++)
            {
                float z = World.ZMin + 6f + (float)rng.NextDouble() * (World.ZMax - World.ZMin - 12f);
                float x = (float)(rng.NextDouble() - 0.5) * 2f * (World.RoadHalf - 0.15f);
                float yaw = (float)rng.NextDouble() * 360f;
                float len = 0.4f + (float)rng.NextDouble() * 1.6f;
                B.Box(parent, grit, new Vector3(x, 0.010f, z), new Vector3(0.035f, 0.003f, len),
                      Quaternion.Euler(0f, yaw, 0f));
                cracks++;
            }

            // --- pavements: a worn darker band at the kerb edge, cracks, stains
            int pav = 0;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                float edge = sd * (World.RoadHalf + 0.34f);
                B.Box(parent, soot, new Vector3(edge, World.SidewalkY + 0.002f, (World.ZMin + World.ZMax) * 0.5f),
                      new Vector3(0.62f, 0.004f, World.ZMax - World.ZMin - 6f));
                for (int i = 0; i < 16; i++)
                {
                    float z = World.ZMin + 8f + (float)rng.NextDouble() * (World.ZMax - World.ZMin - 16f);
                    float x = sd * (World.RoadHalf + 0.3f + (float)rng.NextDouble() * (World.FacadeX - World.RoadHalf - 0.6f));
                    B.Box(parent, grit, new Vector3(x, World.SidewalkY + 0.003f, z),
                          new Vector3(0.03f, 0.003f, 0.5f + (float)rng.NextDouble() * 1.1f),
                          Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f));
                    pav++;
                }
            }

            // --- dishes on the facades: small, many, on a bracket, facing the street
            int dishes = 0;
            for (int i = 0; i < 20; i++)
            {
                int sd = i % 2 == 0 ? 1 : -1;
                float z = World.ZMin + 10f + i * ((World.ZMax - World.ZMin - 20f) / 20f) + (float)rng.NextDouble() * 2f;
                float y = 3.6f + (float)rng.NextDouble() * 4.4f;
                float x = sd * (World.FacadeX - 0.10f);
                B.Box(parent, galv, new Vector3(x - sd * 0.22f, y, z), new Vector3(0.44f, 0.05f, 0.05f));
                B.Cyl(parent, dustSheet, new Vector3(x - sd * 0.44f, y + 0.06f, z), 0.34f, 0.05f,
                      Quaternion.Euler(0f, 0f, sd * 62f));
                B.Box(parent, iron, new Vector3(x - sd * 0.30f, y - 0.16f, z), new Vector3(0.03f, 0.34f, 0.03f));
                dishes++;
            }

            // --- AC units at window height, on a bracket, the boxy ones
            int acs = 0;
            for (int i = 0; i < 18; i++)
            {
                int sd = i % 2 == 0 ? -1 : 1;
                float z = World.ZMin + 14f + i * ((World.ZMax - World.ZMin - 28f) / 18f) + (float)rng.NextDouble() * 1.6f;
                float y = 3.0f + (float)rng.NextDouble() * 3.8f;
                float x = sd * (World.FacadeX - 0.26f);
                B.Box(parent, dustSheet, new Vector3(x, y, z), new Vector3(0.46f, 0.54f, 0.80f));
                B.Box(parent, soot, new Vector3(x - sd * 0.24f, y, z), new Vector3(0.03f, 0.42f, 0.62f));
                B.Box(parent, iron, new Vector3(x, y - 0.32f, z - 0.30f), new Vector3(0.50f, 0.04f, 0.04f));
                B.Box(parent, iron, new Vector3(x, y - 0.32f, z + 0.30f), new Vector3(0.50f, 0.04f, 0.04f));
                acs++;
            }

            // --- posters and notices at eye height, torn, some half off the wall
            int notes = 0;
            for (int i = 0; i < 26; i++)
            {
                int sd = i % 2 == 0 ? 1 : -1;
                float z = World.ZMin + 9f + (float)rng.NextDouble() * (World.ZMax - World.ZMin - 18f);
                float y = 1.15f + (float)rng.NextDouble() * 1.5f;
                float w = 0.24f + (float)rng.NextDouble() * 0.34f;
                float h = 0.30f + (float)rng.NextDouble() * 0.42f;
                var q = B.Box(parent, paper, new Vector3(sd * (World.FacadeX - 0.045f), y, z), new Vector3(0.02f, h, w));
                q.transform.localRotation = Quaternion.Euler(0f, 0f, (float)(rng.NextDouble() - 0.5) * 8f);
                B.Box(parent, ink, new Vector3(sd * (World.FacadeX - 0.056f), y + h * 0.18f, z), new Vector3(0.01f, h * 0.16f, w * 0.72f));
                if (i % 4 == 0)
                    B.Box(parent, paper, new Vector3(sd * (World.FacadeX - 0.10f), y - h * 0.55f, z + w * 0.3f),
                          new Vector3(0.16f, h * 0.34f, w * 0.4f), Quaternion.Euler(0f, 0f, sd * 26f));
                notes++;
            }

            // --- bins on the pavement
            int bins = 0;
            for (int i = 0; i < 6; i++)
            {
                int sd = i % 2 == 0 ? -1 : 1;
                float z = World.ZMin + 18f + i * ((World.ZMax - World.ZMin - 36f) / 6f);
                float x = sd * (World.FacadeX - 0.52f);
                B.Cyl(parent, Tone("EnvBinGreen", new Color(0.18f, 0.26f, 0.20f), 0.30f, 0.1f),
                      new Vector3(x, World.SidewalkY + 0.34f, z), 0.24f, 0.68f);
                B.Cyl(parent, Tone("EnvBinLid", new Color(0.30f, 0.32f, 0.30f), 0.4f, 0.3f),
                      new Vector3(x, World.SidewalkY + 0.69f, z), 0.25f, 0.04f);
                bins++;
            }

            // --- cables: many crossings, sagging, at several heights
            int spans = 0;
            for (int i = 0; i < 22; i++)
            {
                float z = World.ZMin + 9f + (float)rng.NextDouble() * (World.ZMax - World.ZMin - 18f);
                float y = 4.4f + (float)rng.NextDouble() * 3.6f;
                float sag = 0.16f + (float)rng.NextDouble() * 0.34f;
                float span = World.FacadeX * 2f;
                for (int k = 0; k < 5; k++)
                {
                    float t0 = k / 5f, t1 = (k + 1) / 5f;
                    float x0 = -World.FacadeX + span * t0, x1 = -World.FacadeX + span * t1;
                    float y0 = y - sag * Mathf.Sin(t0 * Mathf.PI), y1 = y - sag * Mathf.Sin(t1 * Mathf.PI);
                    var mid = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, z + (k % 2 == 0 ? 0.02f : -0.02f));
                    float ang = Mathf.Atan2(y1 - y0, x1 - x0) * Mathf.Rad2Deg;
                    B.Box(parent, wire, mid, new Vector3(span / 5f + 0.02f, 0.022f, 0.022f),
                          Quaternion.Euler(0f, 0f, ang));
                }
                spans++;
            }

            Debug.Log("[L7it] EnvArt street grit: " + tracks + " tyre marks, " + cracks + " road cracks, "
                      + patches + " patches, " + pav + " pavement cracks, " + dishes + " dishes, "
                      + acs + " ac units, " + notes + " posters, " + bins + " bins, " + spans + " cable spans");
        }

        // ---------------------------------------------------------------- ground detail
        // The user's prompt 1 is about the ground: asphalt with tar repairs and manholes, worn
        // white and yellow markings, irregular slabs, chipped red and white kerbs, gutters, and a
        // derb of worn stone down the middle with earth at the sides and a drainage channel. The
        // photo textures themselves are drop-in slot files, not something this file can author -
        // what it can do is put every one of those details into the geometry, which is what the
        // eye actually reads at ground level.
        static void GroundDetail(Transform parent)
        {
            var rng = new System.Random(4412);
            var tar = Tone("EnvTar", new Color(0.055f, 0.052f, 0.050f), 0.14f, 0f);
            var paintW = Tone("EnvPaintWhite", new Color(0.78f, 0.77f, 0.72f), 0.20f, 0f);
            var paintY = Tone("EnvPaintYellow", new Color(0.72f, 0.58f, 0.14f), 0.22f, 0f);
            var paintR = Tone("EnvPaintRed", new Color(0.56f, 0.16f, 0.13f), 0.22f, 0f);
            var metal = Tone("EnvManhole", new Color(0.26f, 0.25f, 0.24f), 0.45f, 0.65f);
            var earth = Tone("EnvDerbEarth", new Color(0.44f, 0.36f, 0.26f), 0.05f, 0f);
            var wornStone = Tone("EnvDerbWorn", new Color(0.62f, 0.58f, 0.51f), 0.18f, 0f);
            var joint = Tone("EnvSlabJoint", new Color(0.13f, 0.12f, 0.11f), 0.10f, 0f);
            var dust = Tone("EnvGritDust", new Color(0.34f, 0.30f, 0.24f), 0.05f, 0f);

            int manholes = 0, marks = 0, repairs = 0, grates = 0;

            // --- manholes and drain grates in the road
            for (int i = 0; i < 12; i++)
            {
                float z = World.ZMin + 12f + i * ((World.ZMax - World.ZMin - 24f) / 12f);
                float x = (float)(rng.NextDouble() - 0.5) * 2f * (World.RoadHalf - 0.7f);
                B.Cyl(parent, metal, new Vector3(x, 0.012f, z), 0.34f, 0.024f);
                B.Cyl(parent, tar, new Vector3(x, 0.010f, z), 0.40f, 0.020f);
                B.Box(parent, metal, new Vector3(x, 0.026f, z), new Vector3(0.52f, 0.010f, 0.05f));
                manholes++;
            }
            for (int sd = -1; sd <= 1; sd += 2)
                for (float z = World.ZMin + 16f; z < World.ZMax - 16f; z += 14f)
                {
                    float x = sd * (World.RoadHalf - 0.16f);
                    B.Box(parent, metal, new Vector3(x, 0.014f, z), new Vector3(0.34f, 0.020f, 0.62f));
                    for (int b = 0; b < 5; b++)
                        B.Box(parent, tar, new Vector3(x, 0.026f, z - 0.24f + b * 0.12f), new Vector3(0.30f, 0.008f, 0.05f));
                    grates++;
                }

            // --- tar repairs: darker, slightly proud, and never square to the road
            for (int i = 0; i < 16; i++)
            {
                float z = World.ZMin + 9f + (float)rng.NextDouble() * (World.ZMax - World.ZMin - 18f);
                float x = (float)(rng.NextDouble() - 0.5) * 2f * (World.RoadHalf - 0.4f);
                float w = 0.35f + (float)rng.NextDouble() * 0.9f;
                float l = 1.0f + (float)rng.NextDouble() * 2.4f;
                B.Box(parent, tar, new Vector3(x, 0.007f, z), new Vector3(w, 0.006f, l),
                      Quaternion.Euler(0f, (float)rng.NextDouble() * 20f - 10f, 0f));
                repairs++;
            }

            // --- worn markings: centre dashes, a zebra, a yellow kerb line, all broken up
            for (float z = World.ZMin + 10f; z < World.ZMax - 10f; z += 6.2f)
            {
                if (rng.NextDouble() < 0.34) continue;                 // erased where the traffic ran
                for (int seg = 0; seg < 3; seg++)
                {
                    if (rng.NextDouble() < 0.28) continue;
                    B.Box(parent, paintW, new Vector3(0f, 0.009f, z + seg * 0.78f),
                          new Vector3(0.11f, 0.004f, 0.62f));
                    marks++;
                }
            }
            float zebraZ = World.ZMin + 40f;
            for (int i = 0; i < 7; i++)
            {
                float x = -1.9f + i * 0.63f;
                B.Box(parent, paintW, new Vector3(x, 0.009f, zebraZ), new Vector3(0.34f, 0.004f, 2.6f));
                marks++;
            }
            for (int sd = -1; sd <= 1; sd += 2)
                for (float z = World.ZMin + 10f; z < World.ZMax - 10f; z += 3.1f)
                {
                    if (rng.NextDouble() < 0.30) continue;
                    B.Box(parent, paintY, new Vector3(sd * (World.RoadHalf - 0.22f), 0.009f, z),
                          new Vector3(0.09f, 0.004f, 2.7f));
                    marks++;
                }

            // --- pavement: irregular slab joints, jittered, so the slabs are not a grid
            int slabs = 0;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                for (float z = World.ZMin + 8f; z < World.ZMax - 8f; z += 1.15f)
                {
                    float zz = z + (float)(rng.NextDouble() - 0.5) * 0.16f;
                    B.Box(parent, joint, new Vector3(sd * (World.RoadHalf + (World.FacadeX - World.RoadHalf) * 0.5f),
                             World.SidewalkY + 0.004f, zz),
                          new Vector3(World.FacadeX - World.RoadHalf - 0.1f, 0.004f, 0.022f));
                    slabs++;
                }
                for (float z = World.ZMin + 8f; z < World.ZMax - 8f; z += 2.3f)
                    B.Box(parent, joint, new Vector3(sd * (World.RoadHalf + 0.55f), World.SidewalkY + 0.004f, z),
                          new Vector3(0.022f, 0.004f, 2.1f));
                // dust banked against the wall, where nothing sweeps
                B.Box(parent, dust, new Vector3(sd * (World.FacadeX - 0.30f), World.SidewalkY + 0.004f,
                        (World.ZMin + World.ZMax) * 0.5f),
                      new Vector3(0.42f, 0.004f, World.ZMax - World.ZMin - 10f));
            }

            // --- the derb: worn stone down the middle, earth at the sides, a rigole, thresholds
            float zMouth = World.ZMin + 1.0f;
            float faceZ = zMouth + 1.4f;
            float zEnd = World.ZMin - 17.0f;
            float xW = -2.6f, xE = 0.2f;
            float cxD = (xW + xE) * 0.5f;
            float dLen = faceZ - zEnd;
            B.Box(parent, wornStone, new Vector3(cxD, World.SidewalkY + 0.086f, faceZ - dLen * 0.5f),
                  new Vector3(1.55f, 0.004f, dLen));
            for (int sd = -1; sd <= 1; sd += 2)
                B.Box(parent, earth, new Vector3(cxD + sd * 0.95f, World.SidewalkY + 0.086f, faceZ - dLen * 0.5f),
                      new Vector3(0.62f, 0.004f, dLen));
            // the rigole: a shallow channel down the east side, with a stone lip
            B.Box(parent, tar, new Vector3(xE - 0.26f, World.SidewalkY + 0.082f, faceZ - dLen * 0.5f),
                  new Vector3(0.18f, 0.006f, dLen));
            B.Box(parent, wornStone, new Vector3(xE - 0.40f, World.SidewalkY + 0.090f, faceZ - dLen * 0.5f),
                  new Vector3(0.10f, 0.014f, dLen));
            // door thresholds, where the alley floor meets a sill
            for (int i = 0; i < 4; i++)
            {
                float z = faceZ - 2.6f - i * 4.1f;
                int sd = i % 2 == 0 ? 1 : -1;
                B.Box(parent, wornStone, new Vector3(cxD + sd * 1.12f, World.SidewalkY + 0.10f, z),
                      new Vector3(0.34f, 0.05f, 1.05f));
                B.Box(parent, joint, new Vector3(cxD + sd * 0.94f, World.SidewalkY + 0.088f, z),
                      new Vector3(0.04f, 0.004f, 1.05f));
            }

            Debug.Log("[L7it] EnvArt ground detail: " + manholes + " manholes, " + grates + " drain grates, "
                      + repairs + " tar repairs, " + marks + " markings, " + slabs + " slab joints, derb rigole + 4 thresholds");
        }

        // ---------------------------------------------------------------- facade skin
        // Prompt 2, the walls: flaking paint at the base, damp streaks, fine cracks, meters and
        // their conduit, and a striped roller shutter on every closed shop. The plaster and the
        // flaking paint are slot files that already resolve; nothing here invents a texture.
        static void FacadeSkin(Transform parent)
        {
            var rng = new System.Random(2027);
            var paintA = Mats.Tinted("PaintFlake_v0", new Color(0.80f, 0.74f, 0.60f));
            var paintB = Mats.Tinted("PaintFlake_v0", new Color(0.62f, 0.55f, 0.46f));
            var damp = Tone("EnvDamp", new Color(0.17f, 0.16f, 0.14f), 0.12f, 0f);
            var crack = Tone("EnvWallCrack", new Color(0.10f, 0.095f, 0.088f), 0.08f, 0f);
            var meter = Tone("EnvMeter", new Color(0.42f, 0.42f, 0.40f), 0.35f, 0.30f);
            var conduit = Tone("EnvConduit", new Color(0.55f, 0.55f, 0.52f), 0.40f, 0.35f);
            var slatA = Tone("EnvShutterSlatA", new Color(0.44f, 0.46f, 0.47f), 0.45f, 0.55f);
            var slatB = Tone("EnvShutterSlatB", new Color(0.33f, 0.35f, 0.36f), 0.42f, 0.55f);
            var iron = Tone("EnvBandIron", new Color(0.11f, 0.12f, 0.13f), 0.42f, 0.55f);

            // --- flaking paint at the base, one run per building, colour alternating
            int bands = 0;
            for (float z = World.ZMin + 4f; z < World.ZMax - 4f; z += 6.4f)
            {
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    if (NearSign(sd, z + 3f)) continue;
                    var m = (Mathf.Abs(Mathf.RoundToInt(z)) % 2 == 0) ? paintA : paintB;
                    B.Box(parent, m, new Vector3(sd * (World.FacadeX - 0.02f), World.SidewalkY + 0.52f, z + 3f),
                          new Vector3(0.02f, 0.92f, 6.1f));
                    bands++;
                }
            }

            // --- damp: vertical streaks where water runs, under sills and beside drainpipes
            int damps = 0;
            for (int i = 0; i < 44; i++)
            {
                int sd = i % 2 == 0 ? 1 : -1;
                float z = World.ZMin + 8f + (float)rng.NextDouble() * (World.ZMax - World.ZMin - 16f);
                float w = 0.18f + (float)rng.NextDouble() * 0.5f;
                float h = 0.9f + (float)rng.NextDouble() * 2.6f;
                B.Box(parent, damp, new Vector3(sd * (World.FacadeX - 0.028f), World.SidewalkY + h * 0.5f + 0.15f, z),
                      new Vector3(0.015f, h, w));
                damps++;
            }

            // --- fine cracks: hairline, mostly vertical, never two the same length
            int cracks = 0;
            for (int i = 0; i < 64; i++)
            {
                int sd = i % 2 == 0 ? 1 : -1;
                float z = World.ZMin + 6f + (float)rng.NextDouble() * (World.ZMax - World.ZMin - 12f);
                float y = 0.4f + (float)rng.NextDouble() * 6.4f;
                float h = 0.25f + (float)rng.NextDouble() * 1.3f;
                B.Box(parent, crack, new Vector3(sd * (World.FacadeX - 0.026f), World.SidewalkY + y, z),
                      new Vector3(0.012f, h, 0.022f), Quaternion.Euler(0f, 0f, (float)(rng.NextDouble() - 0.5) * 16f));
                cracks++;
            }

            // --- meters and their conduit, at the height a meter is actually read
            int meters = 0;
            for (int i = 0; i < 24; i++)
            {
                int sd = i % 2 == 0 ? -1 : 1;
                float z = World.ZMin + 10f + (float)rng.NextDouble() * (World.ZMax - World.ZMin - 20f);
                float y = 1.35f + (float)rng.NextDouble() * 0.5f;
                float x = sd * (World.FacadeX - 0.11f);
                B.Box(parent, meter, new Vector3(x, y, z), new Vector3(0.22f, 0.30f, 0.24f));
                B.Box(parent, crack, new Vector3(x - sd * 0.05f, y, z), new Vector3(0.02f, 0.18f, 0.14f));
                B.Box(parent, conduit, new Vector3(x, y + 1.15f, z), new Vector3(0.05f, 2.00f, 0.05f));
                B.Box(parent, conduit, new Vector3(x + sd * 0.09f, y + 2.12f, z), new Vector3(0.22f, 0.05f, 0.05f));
                meters++;
            }

            // --- striped roller shutters over the closed shops, slat by slat
            var rends = Game.World.Root.GetComponentsInChildren<MeshRenderer>(true);
            int shutters = 0;
            for (int i = 0; i < rends.Length && shutters < 16; i++)
            {
                var b = rends[i].bounds;
                if (b.size.y < 2.4f || b.size.y > 3.2f || b.size.z < 1.5f) continue;
                if (Mathf.Abs(Mathf.Abs(b.center.x) - (World.FacadeX - 0.02f)) > 0.12f) continue;
                if (b.center.y > 2.0f) continue;
                int sd = b.center.x > 0f ? 1 : -1;
                float x = sd * (World.FacadeX - 0.07f);
                int slats = 14;
                float sh = b.size.y / slats;
                for (int sl = 0; sl < slats; sl++)
                    B.Box(parent, sl % 2 == 0 ? slatA : slatB,
                          new Vector3(x, b.center.y - b.size.y * 0.5f + (sl + 0.5f) * sh, b.center.z),
                          new Vector3(0.035f, sh * 0.86f, b.size.z * 0.96f));
                B.Box(parent, iron, new Vector3(x, b.center.y + b.size.y * 0.5f + 0.10f, b.center.z),
                      new Vector3(0.16f, 0.20f, b.size.z * 1.02f));
                shutters++;
            }

            Debug.Log("[L7it] EnvArt facade skin: " + bands + " paint bands, " + damps + " damp streaks, "
                      + cracks + " wall cracks, " + meters + " meters, " + shutters + " roller shutters");
        }

        // ---------------------------------------------------------------- street life
        // Prompt 3. The rule is placement logic, not quantity: a bin beside a cafe, crates in
        // front of a hanout, nothing in the middle of the carriageway. The road here is 4.4 m
        // between kerbs, so a car on each side would leave 0.9 m and the street would be shut.
        // Cars therefore park on ONE side, nose to tail with gaps, and the lane stays clear.
        static void StreetLife(Transform parent)
        {
            var rng = new System.Random(6031);
            var iron = Tone("EnvBandIron", new Color(0.11f, 0.12f, 0.13f), 0.42f, 0.55f);
            var tyre = Tone("EnvTyre", new Color(0.075f, 0.072f, 0.070f), 0.20f, 0f);
            var glassD = Tone("GlassDark", new Color(0.055f, 0.075f, 0.09f), 0.90f, 0.55f);
            var chrome = Tone("EnvChrome", new Color(0.62f, 0.63f, 0.64f), 0.55f, 0.75f);
            var plate = Tone("EnvPlate", new Color(0.86f, 0.85f, 0.80f), 0.30f, 0f);
            var lamp = Tone("EnvLampHead", new Color(0.70f, 0.71f, 0.70f), 0.40f, 0.45f);
            var wood = Mats.Get("Wood099_v2");
            var canvas = Tone("EnvParasol", new Color(0.86f, 0.83f, 0.72f), 0.14f, 0f);
            var terra = Tone("EnvTerracotta", new Color(0.66f, 0.38f, 0.26f), 0.12f, 0f);
            var leaf = Tone("EnvPotLeaf", new Color(0.20f, 0.36f, 0.16f), 0.10f, 0f);
            var cloth = Tone("EnvLaundry", new Color(0.88f, 0.86f, 0.80f), 0.10f, 0f);
            var fur = Tone("EnvCat", new Color(0.24f, 0.19f, 0.15f), 0.10f, 0f);
            var crateM = Tone("EnvBayCrate", new Color(0.28f, 0.21f, 0.13f), 0.18f, 0f);
            var green = Tone("EnvBandGreen", new Color(0.16f, 0.31f, 0.25f), 0.10f, 0f);
            Color[] carCols = {
                new Color(0.88f, 0.88f, 0.86f), new Color(0.72f, 0.73f, 0.74f),
                new Color(0.30f, 0.32f, 0.35f), new Color(0.60f, 0.20f, 0.18f),
                new Color(0.20f, 0.28f, 0.42f), new Color(0.82f, 0.78f, 0.62f)
            };

            int cars = 0, motos = 0, bikes = 0, lamps = 0, signs = 0, benches = 0, carts = 0, cats = 0;

            // --- parked cars: east kerb, nose to tail with gaps, centre and corniche only
            for (float z = World.ZMin + 14f; z < World.ZMax - 12f; z += 7.6f)
            {
                if (rng.NextDouble() < 0.28) continue;                 // gaps, not a car park
                if (Mathf.Abs(z - 17.5f) < 3.5f) continue;             // keep the Centre de francais clear
                if (Mathf.Abs(z + 13.35f) < 4f) continue;              // keep the cafe front clear
                var body = Tone("EnvCar" + (cars % carCols.Length), carCols[cars % carCols.Length], 0.55f, 0.25f);
                float x = World.RoadHalf - 0.98f;
                B.Box(parent, body, new Vector3(x, 0.52f, z), new Vector3(1.74f, 0.62f, 4.05f));
                B.Box(parent, body, new Vector3(x, 1.02f, z - 0.15f), new Vector3(1.60f, 0.52f, 2.10f));
                B.Box(parent, glassD, new Vector3(x, 1.04f, z - 0.15f), new Vector3(1.63f, 0.40f, 2.02f));
                B.Box(parent, chrome, new Vector3(x, 0.46f, z + 2.02f), new Vector3(1.60f, 0.14f, 0.06f));
                B.Box(parent, plate, new Vector3(x, 0.52f, z + 2.06f), new Vector3(0.44f, 0.12f, 0.03f));
                for (int w = 0; w < 4; w++)
                {
                    float dx = (w % 2 == 0 ? -0.78f : 0.78f);
                    float dz = (w < 2 ? 1.32f : -1.32f);
                    B.Cyl(parent, tyre, new Vector3(x + dx, 0.30f, z + dz), 0.30f, 0.20f, Quaternion.Euler(0f, 0f, 90f));
                }
                cars++;
            }

            // --- motos: centre and corniche against the kerb, and in the derb against the walls
            for (int i = 0; i < 12; i++)
            {
                int sd = i % 2 == 0 ? -1 : 1;
                float z = World.ZMin + 16f + i * ((World.ZMax - World.ZMin - 32f) / 12f);
                float x = sd * (World.RoadHalf + 0.42f);
                B.Box(parent, iron, new Vector3(x, 0.62f, z), new Vector3(0.30f, 0.26f, 1.60f));
                B.Box(parent, iron, new Vector3(x, 0.86f, z - 0.45f), new Vector3(0.26f, 0.22f, 0.60f));
                B.Cyl(parent, tyre, new Vector3(x, 0.30f, z + 0.66f), 0.30f, 0.10f, Quaternion.Euler(0f, 0f, 90f));
                B.Cyl(parent, tyre, new Vector3(x, 0.30f, z - 0.66f), 0.30f, 0.10f, Quaternion.Euler(0f, 0f, 90f));
                B.Box(parent, chrome, new Vector3(x, 1.06f, z + 0.66f), new Vector3(0.62f, 0.04f, 0.04f));
                motos++;
            }
            float dxW = -2.6f, dxE = 0.2f;
            for (int i = 0; i < 5; i++)
            {
                float z = World.ZMin - 3.5f - i * 2.6f;
                int sd = i % 2 == 0 ? 1 : -1;
                float x = sd > 0 ? dxE - 0.30f : dxW + 0.30f;
                B.Box(parent, iron, new Vector3(x, 0.55f, z), new Vector3(0.26f, 0.24f, 1.45f), Quaternion.Euler(0f, sd * 74f, 0f));
                B.Cyl(parent, tyre, new Vector3(x, 0.28f, z + 0.60f), 0.28f, 0.09f, Quaternion.Euler(0f, 0f, 90f));
                B.Cyl(parent, tyre, new Vector3(x, 0.28f, z - 0.60f), 0.28f, 0.09f, Quaternion.Euler(0f, 0f, 90f));
                motos++;
            }
            // --- bicycles leaning on the derb walls
            for (int i = 0; i < 4; i++)
            {
                float z = World.ZMin - 5.0f - i * 3.1f;
                int sd = i % 2 == 0 ? -1 : 1;
                float x = sd > 0 ? dxE - 0.26f : dxW + 0.26f;
                B.Cyl(parent, tyre, new Vector3(x, 0.34f, z + 0.52f), 0.34f, 0.045f, Quaternion.Euler(0f, 0f, 90f));
                B.Cyl(parent, tyre, new Vector3(x, 0.34f, z - 0.52f), 0.34f, 0.045f, Quaternion.Euler(0f, 0f, 90f));
                B.Box(parent, chrome, new Vector3(x, 0.62f, z), new Vector3(0.04f, 0.04f, 1.02f), Quaternion.Euler(0f, 0f, sd * 8f));
                B.Box(parent, chrome, new Vector3(x, 0.86f, z + 0.34f), new Vector3(0.42f, 0.035f, 0.035f));
                bikes++;
            }

            // --- street lamps down both kerbs, one every 13 m, centre and corniche
            for (float z = World.ZMin + 20f; z < World.ZMax - 8f; z += 13f)
            {
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    if (((int)Mathf.Round(z) % 2) == 0 && sd < 0) continue;   // staggered, not a mirror
                    float x = sd * (World.RoadHalf + 0.34f);
                    B.Cyl(parent, iron, new Vector3(x, 0.16f + 2.5f, z), 0.075f, 5.0f);
                    B.Box(parent, iron, new Vector3(x - sd * 0.55f, 5.10f, z), new Vector3(1.15f, 0.07f, 0.07f));
                    B.Box(parent, lamp, new Vector3(x - sd * 1.05f, 5.02f, z), new Vector3(0.42f, 0.14f, 0.26f));
                    B.Box(parent, iron, new Vector3(x, 0.16f + 0.12f, z), new Vector3(0.24f, 0.24f, 0.24f));
                    lamps++;
                }
            }

            // --- road signs: a stop, a no-entry, a parking sign, on the same poles as the world
            string[] signKind = { "stop", "noentry", "park", "stop", "park", "noentry" };
            for (int i = 0; i < signKind.Length; i++)
            {
                int sd = i % 2 == 0 ? 1 : -1;
                float z = World.ZMin + 24f + i * 17f;
                float x = sd * (World.RoadHalf + 0.30f);
                B.Cyl(parent, lamp, new Vector3(x, 0.16f + 1.15f, z), 0.04f, 2.3f);
                var face = (signKind[i] == "stop") ? Tone("EnvSignRed", new Color(0.62f, 0.12f, 0.11f), 0.35f, 0f)
                         : (signKind[i] == "noentry") ? Tone("EnvSignRed2", new Color(0.55f, 0.10f, 0.10f), 0.35f, 0f)
                         : Tone("EnvSignBlue", new Color(0.14f, 0.26f, 0.52f), 0.35f, 0f);
                B.Box(parent, face, new Vector3(x, 0.16f + 2.15f, z), new Vector3(0.02f, 0.62f, 0.62f), Quaternion.Euler(0f, sd > 0 ? 90f : 270f, 0f));
                B.Box(parent, plate, new Vector3(x, 0.16f + 2.15f, z), new Vector3(0.03f, 0.50f, 0.10f), Quaternion.Euler(0f, sd > 0 ? 90f : 270f, 0f));
                signs++;
            }

            // --- benches on the promenade only, facing the sea
            for (int i = 0; i < 5; i++)
            {
                float z = 44f + i * 7.0f;
                float x = World.RoadHalf + 0.62f;
                B.Box(parent, wood, new Vector3(x, 0.46f, z), new Vector3(0.52f, 0.07f, 1.90f));
                B.Box(parent, wood, new Vector3(x + 0.24f, 0.78f, z), new Vector3(0.07f, 0.46f, 1.90f));
                B.Box(parent, iron, new Vector3(x, 0.24f, z - 0.78f), new Vector3(0.46f, 0.46f, 0.06f));
                B.Box(parent, iron, new Vector3(x, 0.24f, z + 0.78f), new Vector3(0.46f, 0.46f, 0.06f));
                benches++;
            }

            // --- parasols and extra tables at the cafe, and a bin beside them
            for (int i = 0; i < 2; i++)
            {
                float z = -13.6f + i * 3.0f;
                float x = World.FacadeX - 1.55f;
                B.Cyl(parent, iron, new Vector3(x, 1.30f, z), 0.035f, 2.20f);
                B.Cyl(parent, canvas, new Vector3(x, 2.44f, z), 1.25f, 0.06f);
                B.Cyl(parent, canvas, new Vector3(x, 2.30f, z), 0.22f, 0.26f);
            }
            B.Cyl(parent, green, new Vector3(World.FacadeX - 2.05f, 0.16f + 0.34f, -16.2f), 0.24f, 0.68f);

            // --- vendors with a karossa: a cart, two wheels, a canopy, goods on top
            float[] cartZ = { -24f, 6f, 31f, 52f };
            for (int i = 0; i < cartZ.Length; i++)
            {
                int sd = i % 2 == 0 ? -1 : 1;
                float x = sd * (World.RoadHalf + 0.72f);
                float z = cartZ[i];
                B.Box(parent, wood, new Vector3(x, 0.74f, z), new Vector3(0.86f, 0.10f, 1.55f));
                B.Box(parent, wood, new Vector3(x, 0.98f, z), new Vector3(0.80f, 0.30f, 1.45f));
                B.Cyl(parent, tyre, new Vector3(x + 0.44f, 0.34f, z - 0.42f), 0.34f, 0.07f, Quaternion.Euler(0f, 0f, 90f));
                B.Cyl(parent, tyre, new Vector3(x + 0.44f, 0.34f, z + 0.42f), 0.34f, 0.07f, Quaternion.Euler(0f, 0f, 90f));
                for (int p = 0; p < 4; p++)
                {
                    float px = x + (p % 2 == 0 ? -0.34f : 0.34f);
                    float pz = z + (p < 2 ? -0.60f : 0.60f);
                    B.Cyl(parent, iron, new Vector3(px, 1.52f, pz), 0.022f, 0.92f);
                }
                B.Box(parent, canvas, new Vector3(x, 2.02f, z), new Vector3(1.05f, 0.05f, 1.75f));
                B.Box(parent, terra, new Vector3(x, 1.22f, z - 0.35f), new Vector3(0.34f, 0.22f, 0.40f));
                B.Box(parent, green, new Vector3(x, 1.20f, z + 0.30f), new Vector3(0.40f, 0.18f, 0.46f));
                carts++;
            }

            // --- the derb: karossat, crates, pots by the doors, laundry, and cats
            for (int i = 0; i < 2; i++)
            {
                float z = World.ZMin - 6.5f - i * 5.2f;
                float x = dxW + 0.62f;
                B.Box(parent, wood, new Vector3(x, 0.72f, z), new Vector3(0.70f, 0.09f, 1.20f));
                B.Cyl(parent, tyre, new Vector3(x + 0.38f, 0.34f, z - 0.32f), 0.34f, 0.07f, Quaternion.Euler(0f, 0f, 90f));
                B.Cyl(parent, tyre, new Vector3(x + 0.38f, 0.34f, z + 0.32f), 0.34f, 0.07f, Quaternion.Euler(0f, 0f, 90f));
                B.Box(parent, crateM, new Vector3(x - 0.10f, 0.94f, z), new Vector3(0.50f, 0.30f, 0.80f));
                carts++;
            }
            for (int i = 0; i < 6; i++)
            {
                float z = World.ZMin - 3.0f - i * 2.2f;
                int sd = i % 2 == 0 ? 1 : -1;
                float x = sd > 0 ? dxE - 0.34f : dxW + 0.34f;
                B.Cyl(parent, terra, new Vector3(x, 0.24f + 0.19f, z), 0.19f, 0.38f);
                for (int k = 0; k < 3; k++)
                    B.Box(parent, leaf, new Vector3(x, 0.24f + 0.52f, z),
                          new Vector3(0.05f, 0.34f, 0.07f), Quaternion.Euler(-14f, k * 120f, 0f));
                if (i % 2 == 0)
                {
                    B.Box(parent, crateM, new Vector3(x, 0.24f + 0.16f, z + 0.9f), new Vector3(0.42f, 0.28f, 0.36f));
                    B.Box(parent, crateM, new Vector3(x, 0.24f + 0.44f, z + 0.9f), new Vector3(0.36f, 0.24f, 0.32f));
                }
            }
            for (int i = 0; i < 3; i++)
            {
                float z = World.ZMin - 5.0f - i * 4.0f;
                B.Box(parent, iron, new Vector3((dxW + dxE) * 0.5f, 5.10f, z), new Vector3(2.8f, 0.02f, 0.02f));
                for (int c = 0; c < 5; c++)
                {
                    if (rng.NextDouble() < 0.25) continue;
                    float w = 0.30f + (float)rng.NextDouble() * 0.34f;
                    B.Box(parent, cloth, new Vector3((dxW + dxE) * 0.5f - 1.3f + c * 0.62f, 4.86f, z),
                          new Vector3(w, 0.46f, 0.02f));
                }
            }
            for (int i = 0; i < 4; i++)
            {
                float z = World.ZMin - 4.0f - i * 3.3f;
                int sd = i % 2 == 0 ? -1 : 1;
                float x = sd > 0 ? dxE - 0.20f : dxW + 0.20f;
                B.Box(parent, fur, new Vector3(x, 0.24f + 0.16f, z), new Vector3(0.18f, 0.22f, 0.36f));
                B.Box(parent, fur, new Vector3(x, 0.24f + 0.30f, z + 0.20f), new Vector3(0.14f, 0.14f, 0.14f));
                cats++;
            }

            Debug.Log("[L7it] EnvArt street life: " + cars + " cars, " + motos + " motos, " + bikes
                      + " bikes, " + lamps + " lamps, " + signs + " signs, " + benches + " benches, "
                      + carts + " carts, " + cats + " cats");
        }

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
            if (name == "dar")
                p.FreezeCamera(new Vector3(-(World.FacadeX + 2.9f), World.SidewalkY + 1.60f, _darZ + 1.10f),
                               new Vector3(-(World.FacadeX + 8.6f), World.SidewalkY + 1.90f, _darZ - 1.20f), 60f);
            else if (name == "cafe")
                p.FreezeCamera(new Vector3(World.FacadeX + 0.55f, World.SidewalkY + 1.62f, _cafeZ + 1.9f),
                               new Vector3(World.FacadeX + 4.6f, World.SidewalkY + 1.55f, _cafeZ - 0.5f), 58f);
            else if (name == "corner")
                p.FreezeCamera(new Vector3(-4.6f, World.SidewalkY + 1.68f, World.ZMax - 17f),
                               new Vector3(World.FacadeX + 7f, World.SidewalkY + 2.10f, World.ZMax - 7f), 46f);
            else if (name == "centre")
                p.FreezeCamera(new Vector3(-(World.FacadeX - 5.2f), World.SidewalkY + 1.62f, 17.5f + 3.4f),
                               new Vector3(-(World.FacadeX - 0.2f), World.SidewalkY + 1.35f, 17.5f), 42f);
            else if (name == "facades")
                p.FreezeCamera(new Vector3(-1.9f, World.SidewalkY + 1.62f, 26f),
                               new Vector3(2.4f, World.SidewalkY + 4.60f, 8f), 62f);
            else if (name == "bab")
                p.FreezeCamera(new Vector3(-1.2f, World.SidewalkY + 1.70f, World.ZMin + 11.0f),
                               new Vector3(-1.2f, World.SidewalkY + 3.05f, World.ZMin + 2.4f), 44f);
            else if (name == "derb-inside")
                p.FreezeCamera(new Vector3(-1.15f, 1.60f, zMouth - 1.0f), new Vector3(-2.2f, 1.10f, zMouth - 8.5f), 62f);
            else if (name == "derb-stairs")
                p.FreezeCamera(new Vector3(-1.20f, 1.55f, zMouth - 10.0f), new Vector3(-1.2f, 1.85f, zMouth - 18.5f), 58f);
            else
                p.FreezeCamera(new Vector3(5.6f, 1.75f, zMouth + 20.0f), new Vector3(-1.5f, 2.10f, zMouth - 3.0f), 38f);
            Debug.Log("[L7it] env shot " + name);
        }
    }

    // Waits for the world, then runs the pass. Logs once when it fires, and errors loudly if the
    // world never arrives, so this can never fail silently again.
    public class EnvArtWait : MonoBehaviour
    {
        int _frames;

        void Update()
        {
            _frames++;
            if (Game.World != null && Game.World.Root != null)
            {
                Debug.Log("[L7it] EnvArt hook: world available after " + _frames + " frame(s)");
                Destroy(gameObject);
                EnvArt.Run();
                return;
            }
            if (_frames > 300)
            {
                Debug.LogError("[L7it] EnvArt: Game.World never became available - the facade pass did not run");
                Destroy(gameObject);
            }
        }
    }
}
