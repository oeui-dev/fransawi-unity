using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace L7it
{
    public class World : MonoBehaviour
    {
        // Street runs along Z. Road is 10.4 m wide, sidewalks 3.2 m, facades at +-8.4 m.
        public const float RoadHalf = 2.2f;   // derb: 4.4 m of walking surface, not a road
        public const float FacadeX = 3.0f;    // derb: 6 m wall to wall, not 16.8
        public const float SidewalkY = 0.16f;
        // The neighbourhood sits where the medina meets the centre: ochre medina at the north
        // end, white Art Deco centre in the middle, the corniche and the sea at the south end.
        public const float MedinaEnd = -20f;
        public const float CentreStart = 40f;

        // The derb mouth, on the left-hand frontage between the medina end and Dar Hassan.
        public const float DerbZ0 = -61f;
        public const float DerbZ1 = -55f;
        public static Palette.Zone ZoneAt(float z)
        {
            if (z < MedinaEnd) return Palette.Zone.Medina;
            if (z > CentreStart) return Palette.Zone.Corniche;
            return Palette.Zone.Centre;
        }

        public const float ZMin = -78f;
        public const float ZMax = 78f;

        // The spawn sits in the middle of the road, not against the left facade. It was left at
        // x = -3.2 from the 16.8 m street; when the street became the 6 m derb (FacadeX = 3.0)
        // that put the player 20 cm INSIDE the wall, and the camera - clamped to the walkable
        // width - could only look at him from the street side. That is the black dome at spawn.
        // Same z, same zone, same beats, same time of day: only x moves, to the centre.
        public Vector3 SpawnPoint = new Vector3(0f, 0.2f, -45f);

        // The classroom behind the centre door. The player can walk in through it.
        public static float RoomZ0 = 0f, RoomZ1 = 0f, RoomX = -15.4f;
        public static float WordZ = -38f, WordX = -(FacadeX - 1.0f);
        // The three beats of day 1, so a capture run (and the player) can reach them.
        public static Vector3 BeatMatin, BeatApresMidi, BeatSoir;
        public static float BeatMatinYaw = 90f;
        public static bool RoomBuilt;
        // The classroom doorway: declared as an opening so the mass behind the facade is built around
        // it, and reused by the facade collider so the gap and the door are the same hole in the same
        // place. NaN means no doorway was declared and the facade wall stays continuous.
        public static float ClassDoorZ = float.NaN;
        public const float ClassDoorW = 1.70f;
        public static float ClassRoomZ0 = float.NaN, ClassRoomZ1 = float.NaN;
        public const float ClassRoomH = 3.4f;
        public const float ClassRoomD = 6.4f;
        public Transform Root;

        static readonly string[] WallMats =
        {
            "Plaster001_v0", "Plaster001_v1", "Plaster001_v2", "Plaster001_v3",
            "Plaster001_v4", "Plaster001_v5", "Plaster001_v6",
            "Plaster007_v0", "Plaster007_v1", "Plaster007_v2",
        };
        static readonly string[] TileMats = { "Tiles007_v0", "Tiles007_v1", "Tiles143_v0" };
        static readonly string[] ShutterMats = { "CorrugatedSteel009_v0", "CorrugatedSteel009_v1", "CorrugatedSteel009_v2" };
        static readonly string[] WoodMats = { "Wood099_v0", "Wood099_v1", "Wood099_v2" };
        static readonly string[] AwningMats = { "Fabric087_v0", "Fabric087_v1", "Fabric087_v2", "Fabric087_v3" };

        Material _road, _walk, _kerb, _concrete, _glass, _frame, _dark, _metal;
        System.Random _rng;

        float R(float a, float b) => a + (float)_rng.NextDouble() * (b - a);
        int Ri(int a, int b) => _rng.Next(a, b);
        T Pick<T>(T[] arr) => arr[_rng.Next(arr.Length)];

        public void Build()
        {
            _rng = new System.Random(20261227);
            Root = new GameObject("Street").transform;
            Root.SetParent(transform, false);
            // Root is the static-batch root: World.Build ends with StaticBatchingUtility.Combine(Root)
            // and everything under it is baked into one mesh. Characters must never be parented
            // here - see the six SetParent(transform, true) calls in the beats and the one for
            // Fatima. They live under this transform instead, inside the world and outside the batch.

            _road = Mats.Tinted("Concrete046_v1", Palette.Tint(Palette.WallOchre));   // no lane paint in a derb
            _walk = Mats.Get("PavingStones152_v0");   // paving underfoot; concrete here was a workaround for the old timber paving
            _kerb = Mats.Get("Concrete046_v0");
            _concrete = Mats.Get("Concrete046_v1");
            _metal = Mats.Get("Metal063_v0");
            _glass = Mats.Flat("GlassDark", new Color(0.055f, 0.075f, 0.09f), 0.9f, 0.55f);
            _frame = Mats.Flat("FrameWhite", new Color(0.86f, 0.85f, 0.81f), 0.35f, 0f);
            _dark = Mats.Flat("InteriorDark", new Color(0.045f, 0.04f, 0.038f), 0.05f, 0f);

            BuildLighting();
            BuildGround();

            // Openings are declared by position and size before the street is built: BuildPlot
            // then builds the mass around the hole and leaves a room volume behind it.
            Openings.Reset();
            _centreClaimed = false;
            // The derb mouth: a covered passage into the lane, on the left, clear of the landmarks.
            Openings.Declare(-1, DerbZ0, DerbZ1, 3.6f, 13f, "derb", true);

            BuildSide(-1);
            BuildSide(1);
            BuildEnds();
            BuildOverhead();
            BuildProps();
            BuildFatima();
            BuildShadow();
            BuildDay1Evening();
            if (false) BuildParkedCars();    // no parked cars in a 4.4 m derb: kept, not deleted
            BuildSkyline();
            BuildMedinaGate();
            BuildCorniche();
            if (false) BuildTram();          // a tram is a Casablanca object: kept, not deleted
            BuildReflectionProbe();
            // The street's edge, on the street's own plane: after the blocks, before the snapshot.
            BuildFacadeColliders();

            // The geometry is photographed one line before the batch swallows it. After Combine every
            // MeshFilter under Root hands back no mesh, so a probe that walks the scene graph measures
            // the cast and the shop signs and calls the result "the street" - which is exactly what
            // happened on 31 Dec. The snapshot keeps the mesh and the world matrix of each one.
            NativeShoot.SnapshotWorld(Root);
            StaticBatchingUtility.Combine(Root.gameObject);
            Debug.Log("[L7it] world built, renderers=" + Root.GetComponentsInChildren<MeshRenderer>().Length);
        }

        // The skyline anchor: the Koutoubia, square shaft, banded tilework, arched openings and
        // the gold finial with its three balls, standing beyond the end of the street so the
        // player always knows where he is. Plus palms, because the avenue has them.
        void BuildSkyline()
        {
            var stone = Mats.Tinted("Concrete046_v0", Palette.Tint(Palette.StoneMinaret));
            var band = Mats.Flat("MinaretBand", Palette.TileGreen, 0.4f, 0f);
            var gold = Mats.Flat("MinaretGold", Palette.Gold, 0.75f, 0.85f);
            var dark = Mats.Flat("MinaretArch", new Color(0.10f, 0.08f, 0.07f), 0.1f, 0f);

            var tower = new GameObject("Minaret");
            tower.transform.SetParent(Root, false);
            tower.transform.localPosition = new Vector3(26f, 0f, ZMax + 62f);

            float w = 7.4f, h = 34f;
            B.Box(tower.transform, stone, new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, w));
            // the banded top: three courses of green tile
            for (int i = 0; i < 3; i++)
                B.Box(tower.transform, band, new Vector3(0f, h - 2.2f - i * 1.1f, 0f), new Vector3(w + 0.12f, 0.42f, w + 0.12f));
            // arched openings, two per face on the upper shaft
            for (int f = 0; f < 4; f++)
            {
                var rot = Quaternion.Euler(0f, f * 90f, 0f);
                for (int i = 0; i < 2; i++)
                {
                    var off = rot * new Vector3(0f, 0f, w * 0.5f + 0.02f);
                    B.Box(tower.transform, dark, off + new Vector3(0f, h - 6.5f - i * 4.2f, 0f), new Vector3(1.5f, 2.6f, 0.12f), rot);
                }
            }
            // the lantern and the finial
            B.Box(tower.transform, stone, new Vector3(0f, h + 1.6f, 0f), new Vector3(w * 0.62f, 3.2f, w * 0.62f));
            B.Box(tower.transform, band, new Vector3(0f, h + 3.3f, 0f), new Vector3(w * 0.66f, 0.4f, w * 0.66f));
            B.Cyl(tower.transform, gold, new Vector3(0f, h + 4.2f, 0f), 0.10f, 1.6f);
            for (int i = 0; i < 3; i++)
                B.Sphere(tower.transform, gold, new Vector3(0f, h + 5.1f + i * 0.52f, 0f), 0.46f - i * 0.10f);

            // palms along the avenue
            var trunk = Mats.Flat("PalmTrunk", new Color(0.42f, 0.34f, 0.24f), 0.1f, 0f);
            var frond = Mats.Flat("PalmFrond", new Color(0.20f, 0.36f, 0.18f), 0.08f, 0f);
            float[] zs = { ZMin + 12f, ZMin + 34f, ZMax - 40f, ZMax - 18f };
            for (int i = 0; i < zs.Length; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                float x = side * (RoadHalf + 0.55f);
                float th = 5.2f + (i % 3) * 0.7f;
                B.Cyl(Root, trunk, new Vector3(x, th * 0.5f, zs[i]), 0.16f, th);
                for (int f = 0; f < 7; f++)
                {
                    float a = f * (360f / 7f);
                    var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                    var p = new Vector3(x, th, zs[i]) + dir * 1.1f + Vector3.up * 0.35f;
                    B.Box(Root, frond, p, new Vector3(0.42f, 0.10f, 2.1f), Quaternion.Euler(-18f, a, 0f));
                }
            }
            Debug.Log("[L7it] skyline: minaret + " + zs.Length + " palms");
        }

        // The seam: the tram line leaves the Art Deco centre through a gate in the medina wall.
        void BuildMedinaGate()
        {
            var stone = Mats.Tinted("Concrete046_v0", Palette.Tint(Palette.WallOchre));
            var tile = Mats.Flat("GateTile", Palette.ZellijGreen, 0.45f, 0f);
            float z = MedinaEnd;
            var gate = new GameObject("MedinaGate");
            gate.transform.SetParent(Root, false);
            gate.transform.localPosition = new Vector3(0f, 0f, z);

            // two piers and a horseshoe arch head over the road
            B.Box(gate.transform, stone, new Vector3(-(RoadHalf + 0.6f), 3.4f, 0f), new Vector3(1.5f, 6.8f, 1.6f));
            B.Box(gate.transform, stone, new Vector3(RoadHalf + 0.6f, 3.4f, 0f), new Vector3(1.5f, 6.8f, 1.6f));
            // bases under the piers, so the gate reads as grounded from any angle
            B.Box(gate.transform, stone, new Vector3(-(RoadHalf + 0.6f), 0.22f, 0f), new Vector3(2.0f, 0.44f, 2.1f));
            B.Box(gate.transform, stone, new Vector3(RoadHalf + 0.6f, 0.22f, 0f), new Vector3(2.0f, 0.44f, 2.1f));
            B.Box(gate.transform, stone, new Vector3(0f, 7.2f, 0f), new Vector3(RoadHalf * 2f + 2.7f, 1.6f, 1.7f));
            B.Box(gate.transform, tile, new Vector3(0f, 8.15f, 0f), new Vector3(RoadHalf * 2f + 2.9f, 0.35f, 1.85f));
            for (int i = 0; i < 5; i++)
                B.Box(gate.transform, tile, new Vector3(-RoadHalf - 0.4f + i * (RoadHalf * 0.5f), 6.3f, 0.86f), new Vector3(0.7f, 0.7f, 0.06f));
            Debug.Log("[L7it] medina gate at z=" + z);
        }

        // The corniche: the street ends at water, a seawall and a promenade, not at a wall.
        void BuildCorniche()
        {
            var sea = Mats.Flat("Sea", Palette.OceanBlue, 0.85f, 0.1f);
            var wallMat = Mats.Tinted("Concrete046_v0", Palette.Tint(Palette.WallCream));

            B.Box(Root, sea, new Vector3(0f, -0.35f, ZMax + 34f), new Vector3(120f, 0.2f, 68f));
            B.Box(Root, wallMat, new Vector3(0f, 0.55f, ZMax + 3.5f), new Vector3(52f, 1.3f, 1.2f));
            for (int i = -3; i <= 3; i++)
                B.Box(Root, wallMat, new Vector3(i * 7f, 0.75f, ZMax + 3.5f), new Vector3(1.4f, 1.7f, 1.5f));
            Debug.Log("[L7it] corniche: sea plane at z=" + (ZMax + 34f));
        }

        // The tram: rails in the road and one car standing at the centre stop.
        void BuildTram()
        {
            var rail = Mats.Flat("TramRail", new Color(0.34f, 0.35f, 0.36f), 0.6f, 0.8f);
            float midZ = (ZMax + ZMin) * 0.5f;
            B.Box(Root, rail, new Vector3(-1.55f, 0.02f, midZ), new Vector3(0.10f, 0.04f, ZMax - ZMin - 8f));
            B.Box(Root, rail, new Vector3(1.55f, 0.02f, midZ), new Vector3(0.10f, 0.04f, ZMax - ZMin - 8f));

            var body = Mats.Flat("TramRed", Palette.TramRed, 0.35f, 0.2f);
            var white = Mats.Flat("TramWhite", Palette.TramWhite, 0.4f, 0.1f);
            var glass = Mats.Flat("TramGlass", new Color(0.10f, 0.14f, 0.18f), 0.85f, 0.3f);

            var tram = new GameObject("Tram");
            tram.transform.SetParent(Root, false);
            tram.transform.localPosition = new Vector3(0f, 0f, 18f);
            B.Box(tram.transform, body, new Vector3(0f, 1.75f, 0f), new Vector3(2.6f, 2.9f, 15f));
            B.Box(tram.transform, white, new Vector3(0f, 2.55f, 0f), new Vector3(2.66f, 0.55f, 15.05f));
            for (int i = 0; i < 7; i++)
            {
                B.Box(tram.transform, glass, new Vector3(-1.32f, 1.95f, -6f + i * 2f), new Vector3(0.06f, 1.1f, 1.5f));
                B.Box(tram.transform, glass, new Vector3(1.32f, 1.95f, -6f + i * 2f), new Vector3(0.06f, 1.1f, 1.5f));
            }
            B.Box(tram.transform, glass, new Vector3(0f, 1.95f, 7.52f), new Vector3(2.3f, 1.2f, 0.08f));
            // catenary
            var wire = Mats.Flat("Catenary", new Color(0.22f, 0.22f, 0.23f), 0.5f, 0.6f);
            B.Box(tram.transform, wire, new Vector3(0f, 6.2f, 0f), new Vector3(0.05f, 0.05f, ZMax - ZMin - 10f));
            Debug.Log("[L7it] tram + rails built");
        }

        void BuildLighting()
        {
            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(transform, false);
            sunGo.transform.rotation = Quaternion.Euler(24f, 62f, 0f);   // low, off-axis: long shadows across the street
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.955f, 0.88f);
            sun.intensity = 1.45f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.82f;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.35f;

            var sky = Resources.Load<Material>("Sky");
            if (sky != null) RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 0.14f;   // the lighting agent's value: at 0.9 the shadows were there and invisible
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Palette.SkyHaze;
            RenderSettings.fogStartDistance = 70f;
            RenderSettings.fogEndDistance = 230f;
            DynamicGI.UpdateEnvironment();
        }

        // The world is built from B.Box, which strips the primitive's collider. That left the whole
        // street without a surface to hit: FootIK's rays found nothing, so both feet planted at a
        // fixed height and every clip floated one foot and buried the other on a slope.
        //
        // The facade layer is the exception and it is now Solid: every wall panel drawn on the visible
        // plane at fx carries a collider the size of the panel it drew, so the street's edge is where
        // the picture says it is. Before this the only left-side wall collider was the Dar's at
        // x -9.10, six metres behind a facade with no collider at all, and the shell probe fired 2,304
        // rays from the lane and 555 of them hit nothing. Openings stay open because the colliders are
        // per panel: a doorway is a gap in the panels, not a hole cut in one.
        GameObject Solid(Transform parent, Material mat, Vector3 pos, Vector3 size)
        {
            var go = B.Box(parent, mat, pos, size);
            go.AddComponent<BoxCollider>();   // local size 1 x scale = the box that was drawn
            return go;
        }

        // The facade's collider, on the facade's own plane, cut around the openings that are declared
        // and around the classroom door.
        //
        // The facade layer is drawn with B.Box, which strips the primitive's collider, and the mass
        // behind it is one box at x +-10.2 whose street face is the pale wall in every plate. So the
        // street's edge had no collision at all: the shell probe fired 2,304 rays from the lane on
        // 31 Dec and 555 of them hit nothing, and a player could walk through the wall that fills half
        // the frame. Converting the drawn facade panels to Solid was not enough - those are the thin
        // window bands at +-3.2, not the wall - so the wall is built here, as collider-only objects on
        // the facade plane, in the segments between openings rather than as one slab with holes cut in
        // it. Invisible, so it changes no pixel, and with no MeshFilter it never enters the snapshot.
        void BuildFacadeColliders()
        {
            float h = 6.0f;
            // The wall is built between the declared openings and nothing else, so the only hole in it
            // is a hole that is also a hole in the render. The classroom doorway is declared in
            // BuildPlot (Openings.Declare) before the mass is built, so the mass has a door through it
            // and the collider gap here is the same door: geometry and collision agree, and the player
            // walks into a room rather than through a wall. The 1 Jan version cut this gap without
            // declaring anything, which put a hole in the collider in front of a solid drawn wall.
            for (int side = -1; side <= 1; side += 2)
            {
                var mine = new List<PlotOpening>();
                for (int i = 0; i < Openings.All.Count; i++)
                    if (Openings.All[i].side == side) mine.Add(Openings.All[i]);
                mine.Sort((a, b) => a.z0.CompareTo(b.z0));

                float cursor = ZMin;
                int seg = 0;
                for (int i = 0; i <= mine.Count; i++)
                {
                    float segEnd = i < mine.Count ? mine[i].z0 : ZMax;
                    if (segEnd > cursor + 0.05f) FacadeWall(side, cursor, segEnd, h, seg++);
                    if (i < mine.Count) cursor = Mathf.Max(cursor, mine[i].z1);
                }
                string gaps = mine.Count == 0 ? " (continuous wall, no declared opening)"
                    : " gaps=" + mine.Count + " at " + string.Join(", ",
                        mine.ConvertAll(o => o.id + " " + o.z0.ToString("F1") + ".." + o.z1.ToString("F1")).ToArray());
                Debug.Log("[L7it] facade colliders side=" + side + " segments=" + seg + gaps);
            }
        }

        void FacadeWall(int side, float z0, float z1, float h, int idx)
        {
            var go = new GameObject("FacadeCollider" + side + "_" + idx);
            go.transform.SetParent(Root, false);
            go.transform.localPosition = new Vector3(side * (FacadeX - 0.02f), h * 0.5f, (z0 + z1) * 0.5f);
            var bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.08f, h, Mathf.Max(0.1f, z1 - z0));
        }

        void BuildGround()
        {
            float len = ZMax - ZMin;
            float midZ = (ZMax + ZMin) * 0.5f;

            Solid(Root, _road, new Vector3(0f, -0.05f, midZ), new Vector3(RoadHalf * 2f, 0.1f, len));

            for (int s = -1; s <= 1; s += 2)
            {
                float w = FacadeX - RoadHalf;
                Solid(Root, _walk, new Vector3(s * (RoadHalf + w * 0.5f), SidewalkY * 0.5f, midZ),
                    new Vector3(w, SidewalkY, len));
                // kerb edge
                Solid(Root, _kerb, new Vector3(s * (RoadHalf + 0.09f), SidewalkY * 0.5f + 0.005f, midZ),
                    new Vector3(0.18f, SidewalkY + 0.03f, len));
            }

            // painted centre line, dashed
            var paint = Mats.Flat("RoadPaint", new Color(0.82f, 0.80f, 0.74f), 0.35f, 0f);
            for (float z = ZMin + 2f; z < ZMax - 2f; z += 6f)
                B.Box(Root, paint, new Vector3(0f, 0.011f, z), new Vector3(0.14f, 0.02f, 3f));
        }

        void BuildSide(int side)
        {
            float z = ZMin;
            while (z < ZMax - 4f)
            {
                float w = R(6.5f, 11.5f);
                if (z + w > ZMax) w = ZMax - z;
                BuildPlot(side, z, w, LandmarkAt(side, z + w * 0.5f));
                z += w;
            }
        }

        // The three places the first chapter needs, on fixed stretches of the street.
        static bool _centreClaimed;

        static string LandmarkAt(int side, float zc)
        {
            if (side < 0 && zc > -46f && zc < -37f) return "dar";
            if (side < 0 && zc > -36f && zc < -24f) return "boulangerie";
            if (side > 0 && zc > -17f && zc < -5f) return "cafe";
            // The centre is one building, not a stretch: the first plot whose centre falls in the band
            // claims it. Two plots used to answer to "centre", which is how one classroom got two
            // doorways and one door leaf.
            if (side < 0 && zc > 11f && zc < 24f && !_centreClaimed)
            {
                _centreClaimed = true;
                return "centre";
            }
            return null;
        }

        void BuildPlot(int side, float z0, float w, string landmark)
        {
            float floors = Ri(3, 6);
            float floorH = 3.15f;
            float groundH = 3.9f;
            float h = groundH + (floors - 1) * floorH + 0.75f;
            float depth = 14f;
            string wallId = Pick(WallMats);
            var wall = Mats.Tinted(wallId, Palette.Tint(Palette.WallFor(ZoneAt(z0 + w * 0.5f), _rng)));

            // The classroom doorway is declared here, before the mass, because the mass is what has to
            // be built around it: a door cut into a solid box after the box exists is a hole into the
            // box, which is what the 1 Jan gap was. Same mechanism as the derb mouth, door-sized.
            if (side < 0 && landmark == "centre")
            {
                float dz = z0 + w * 0.5f;
                // The door is the hole; the room is the volume behind it. Declaring the room here,
                // before the mass, is what makes the mass be carved at the room's size instead of
                // leaving a door-width slot through the block with the classroom buried beside it.
                ClassRoomZ0 = z0 + 1.6f;
                ClassRoomZ1 = z0 + w - 1.2f;
                Openings.DeclareRoom(side, dz - ClassDoorW * 0.5f, dz + ClassDoorW * 0.5f, 2.35f,
                                     "classroom-door", false,
                                     ClassRoomZ0, ClassRoomZ1, ClassRoomH, ClassRoomD);
                ClassDoorZ = dz;
            }

            // Back mass behind the facade layer (the facade itself is built with real window openings).
            const float reveal = 0.42f;
            var opening = Openings.Overlapping(side, z0, z0 + w);
            if (opening == null)
                B.Box(Root, wall, new Vector3(side * (FacadeX + reveal + (depth - reveal) * 0.5f), h * 0.5f, z0 + w * 0.5f),
                    new Vector3(depth - reveal, h, w));
            else
                Openings.BuildMassAround(Root, wall, side, z0, z0 + w, h, depth, reveal, opening);

            float fx = side * (FacadeX + reveal * 0.5f);   // centre of the 0.42 m facade layer

            // Ground floor
            if (landmark == "dar") BuildDar(side, z0, w, groundH, wall);
            else if (landmark == "boulangerie") BuildBoulangerie(side, z0, w, groundH, wall);
            else if (landmark == "cafe") BuildCafe(side, z0, w, groundH, wall);
            else if (landmark == "centre") BuildCentre(side, z0, w, groundH, wall);
            else if (opening == null)
            {
                // Two or three narrow bays per building, with a pier between them, instead of one
                // shopfront the full width. The photographs give bays of 2.5 to 3.5 m and two or
                // three per building; a 9 m shopfront is why the street read as a wall with holes.
                // Same code path, invoked more than once, with a pier - and the filled-bay system
                // can only fill the bays the world builds, so this is what gives it real shopfronts.
                int bays = w >= 8.6f ? 3 : 2;
                float bayW = w / bays;
                const float pier = 0.55f;
                for (int b = 0; b < bays; b++)
                {
                    float bz0 = z0 + b * bayW + pier * 0.5f;
                    float bw = bayW - pier;
                    BuildGroundFloor(side, bz0, bw, groundH, wall);
                    if (b < bays - 1)
                        Solid(Root, wall, new Vector3(fx, groundH * 0.5f, z0 + (b + 1) * bayW),
                            new Vector3(reveal, groundH, pier));
                }
                Debug.Log("[L7it] bays side=" + side + " z=" + z0.ToString("F1") + " w=" + w.ToString("F1")
                    + " bays=" + bays + " bayW=" + bayW.ToString("F2"));
            }

            // Upper floors with openings
            int slots = Mathf.Max(1, Mathf.FloorToInt(w / 3.1f));
            float slotW = w / slots;
            float winW = slotW * 0.54f;
            float winH = 1.55f;

            for (int f = 1; f < floors; f++)
            {
                float y0 = groundH + (f - 1) * floorH;
                float wy0 = y0 + 0.80f;
                float wy1 = wy0 + winH;
                float y1 = y0 + floorH;

                // spandrel under the windows and lintel above them
                Solid(Root, wall, new Vector3(fx, (y0 + wy0) * 0.5f, z0 + w * 0.5f),
                    new Vector3(reveal, wy0 - y0, w));
                Solid(Root, wall, new Vector3(fx, (wy1 + y1) * 0.5f, z0 + w * 0.5f),
                    new Vector3(reveal, y1 - wy1, w));

                // piers between the openings
                float cursor = z0;
                for (int i = 0; i < slots; i++)
                {
                    float zc = z0 + (i + 0.5f) * slotW;
                    float a = zc - winW * 0.5f;
                    float b = zc + winW * 0.5f;
                    if (a > cursor + 0.001f)
                        Solid(Root, wall, new Vector3(fx, (wy0 + wy1) * 0.5f, (cursor + a) * 0.5f),
                            new Vector3(reveal, winH, a - cursor));
                    cursor = b;

                    // window: a reveal, then the glass at the BACK of it. A proud frame catches
                    // raking light on four faces; a reveal gives a deep shadow inside the opening
                    // that a frame cannot, because the sun never reaches it. A flat facade has
                    // uniform irradiance by construction, which is why the wall's tonal spread has
                    // not moved from 0.088 across every lighting experiment.
                    const float revD = 0.30f;                      // 30 cm deep, in the 40 cm the spec allows
                    float revX = side * (FacadeX + reveal + revD * 0.5f);
                    // two jambs, each catching a different amount of sky - this is the point
                    Solid(Root, wall, new Vector3(revX, wy0 + winH * 0.5f, zc - winW * 0.5f - 0.04f),
                        new Vector3(revD, winH, 0.08f));
                    Solid(Root, wall, new Vector3(revX, wy0 + winH * 0.5f, zc + winW * 0.5f + 0.04f),
                        new Vector3(revD, winH, 0.08f));
                    // the head, in shadow all day
                    Solid(Root, wall, new Vector3(revX, wy1 + 0.04f, zc), new Vector3(revD, 0.08f, winW + 0.16f));
                    // the sill, catching the sky and throwing it back up at the head
                    B.Box(Root, _concrete, new Vector3(revX, wy0 - 0.03f, zc), new Vector3(revD, 0.07f, winW + 0.16f));

                    // glass at the back of the reveal, not in the wall plane
                    var glassPos = new Vector3(side * (FacadeX + reveal + revD - 0.03f), wy0 + winH * 0.5f, zc);
                    B.Box(Root, _glass, glassPos, new Vector3(0.04f, winH, winW));

                    float fxp = side * (FacadeX + 0.02f);
                    B.Box(Root, _frame, new Vector3(fxp, wy1 - 0.04f, zc), new Vector3(0.09f, 0.08f, winW + 0.14f));
                    B.Box(Root, _frame, new Vector3(fxp, wy0 + 0.04f, zc), new Vector3(0.09f, 0.08f, winW + 0.14f));
                    B.Box(Root, _frame, new Vector3(fxp, wy0 + winH * 0.5f, zc - winW * 0.5f), new Vector3(0.09f, winH, 0.08f));
                    B.Box(Root, _frame, new Vector3(fxp, wy0 + winH * 0.5f, zc + winW * 0.5f), new Vector3(0.09f, winH, 0.08f));
                    B.Box(Root, _concrete, new Vector3(side * (FacadeX - 0.09f), wy0 - 0.03f, zc),
                        new Vector3(0.26f, 0.09f, winW + 0.3f));

                    if (_rng.NextDouble() < 0.75)
                    {
                        var shutMat = Mats.Tinted(_rng.NextDouble() < 0.5 ? Pick(WoodMats) : Pick(ShutterMats), Palette.Tint(Palette.Door(_rng)));
                        float sx = side * (FacadeX - 0.07f);
                        float sw = winW * 0.5f;
                        bool closed = _rng.NextDouble() < 0.35;
                        if (closed)
                        {
                            B.Box(Root, shutMat, new Vector3(sx, wy0 + winH * 0.5f, zc - sw * 0.5f), new Vector3(0.06f, winH, sw));
                            B.Box(Root, shutMat, new Vector3(sx, wy0 + winH * 0.5f, zc + sw * 0.5f), new Vector3(0.06f, winH, sw));
                        }
                        else
                        {
                            B.Box(Root, shutMat, new Vector3(sx, wy0 + winH * 0.5f, zc - winW * 0.5f - sw * 0.5f + 0.02f), new Vector3(0.06f, winH, sw));
                            B.Box(Root, shutMat, new Vector3(sx, wy0 + winH * 0.5f, zc + winW * 0.5f + sw * 0.5f - 0.02f), new Vector3(0.06f, winH, sw));
                        }
                    }

                    // balcony on some floors
                    if (_rng.NextDouble() < 0.22)
                    {
                        float by = wy0 - 0.05f;
                        B.Box(Root, _concrete, new Vector3(side * (FacadeX - 0.55f), by, zc),
                            new Vector3(1.1f, 0.12f, winW + 0.7f));
                        var rail = Mats.Get(Pick(ShutterMats));
                        B.Box(Root, rail, new Vector3(side * (FacadeX - 1.05f), by + 0.5f, zc),
                            new Vector3(0.05f, 0.05f, winW + 0.7f));
                        for (float rz = zc - (winW + 0.6f) * 0.5f; rz <= zc + (winW + 0.6f) * 0.5f; rz += 0.22f)
                            B.Box(Root, rail, new Vector3(side * (FacadeX - 1.05f), by + 0.25f, rz),
                                new Vector3(0.03f, 0.5f, 0.03f));
                    }
                }
                if (cursor < z0 + w - 0.001f)
                    Solid(Root, wall, new Vector3(fx, (wy0 + wy1) * 0.5f, (cursor + z0 + w) * 0.5f),
                        new Vector3(reveal, winH, z0 + w - cursor));

                // floor band
                B.Box(Root, _concrete, new Vector3(side * (FacadeX - 0.05f), y0 - 0.06f, z0 + w * 0.5f),
                    new Vector3(0.16f, 0.14f, w));
            }

            // parapet
            Solid(Root, wall, new Vector3(fx, h - 0.35f, z0 + w * 0.5f), new Vector3(reveal, 0.7f, w));
            B.Box(Root, _concrete, new Vector3(side * (FacadeX - 0.08f), h - 0.02f, z0 + w * 0.5f),
                new Vector3(0.22f, 0.1f, w));

            // air conditioners, dishes, lamps
            for (int k = 0; k < Ri(1, 4); k++)
            {
                float y = groundH + R(0.4f, Mathf.Max(0.6f, h - groundH - 1f));
                float z = z0 + R(0.6f, w - 0.6f);
                B.Box(Root, _frame, new Vector3(side * (FacadeX - 0.24f), y, z), new Vector3(0.45f, 0.55f, 0.75f));
                B.Box(Root, _metal, new Vector3(side * (FacadeX - 0.47f), y, z), new Vector3(0.04f, 0.42f, 0.6f));
            }
            for (int k = 0; k < Ri(0, 3); k++)
            {
                float y = groundH + R(0.5f, 2.4f);
                float z = z0 + R(0.8f, w - 0.8f);
                var dish = B.Sphere(Root, _frame, new Vector3(side * (FacadeX - 0.3f), y, z), 0.33f);
                dish.transform.localScale = new Vector3(0.12f, 0.66f, 0.66f);
                dish.transform.localRotation = Quaternion.Euler(0f, 0f, side * -28f);
            }

            // The volume behind the hole: floor, ceiling, three walls and the warm light.
            if (opening != null) Openings.BuildRoom(Root, wall, side, opening, depth, reveal);
        }

        // A roller shutter as geometry: fourteen slats with a step between them, built into one
        // mesh so it stays a single draw call. Thickness along x, height along y, width along z,
        // centred on the origin, so the caller positions it exactly where the flat box used to be.
        static void ShutterPanel(Transform parent, Material m, float x, float y, float z, float height, float width)
        {
            const int slats = 14;
            var v = new List<Vector3>();
            var nrm = new List<Vector3>();
            var uv = new List<Vector2>();
            var tri = new List<int>();
            float pitch = height / slats;

            for (int i = 0; i < slats; i++)
            {
                float cy = -height * 0.5f + pitch * (i + 0.5f);
                float th = (i % 2 == 0) ? 0.075f : 0.055f;
                float sh = pitch * 1.08f;
                float x0 = -th * 0.5f, x1 = th * 0.5f;
                float y0 = cy - sh * 0.5f, y1 = cy + sh * 0.5f;
                float z0 = -width * 0.5f, z1 = width * 0.5f;
                Vector3[] p8 =
                {
                    new Vector3(x0,y0,z0), new Vector3(x1,y0,z0), new Vector3(x1,y1,z0), new Vector3(x0,y1,z0),
                    new Vector3(x0,y0,z1), new Vector3(x1,y0,z1), new Vector3(x1,y1,z1), new Vector3(x0,y1,z1),
                };
                int[][] faces =
                {
                    new[] { 0, 3, 2, 1 }, new[] { 4, 5, 6, 7 }, new[] { 0, 1, 5, 4 },
                    new[] { 3, 7, 6, 2 }, new[] { 0, 4, 7, 3 }, new[] { 1, 2, 6, 5 },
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
            }

            var mesh = new Mesh();
            mesh.name = "shutter-slats";
            mesh.SetVertices(v);
            mesh.SetNormals(nrm);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateBounds();

            var go = new GameObject("shutter-slats");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, z);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;
        }

        void BuildGroundFloor(int side, float z0, float w, float groundH, Material wall)
        {
            int kind = _rng.Next(0, 10);
            float fx = side * (FacadeX + 0.21f);

            if (kind < 4)
            {
                // closed shop with a rolling shutter
                float sw = w - 1.1f;
                B.Box(Root, _dark, new Vector3(side * (FacadeX + 0.3f), 1.35f, z0 + w * 0.5f), new Vector3(0.1f, 2.7f, sw));
                var shut = Mats.Get(Pick(ShutterMats));
                // A roller shutter is a stack of slats, not a flat panel: the profile is what makes
                // it catch light in horizontal bands and cast its own thin shadow. One mesh, one
                // draw call, 14 slats.
                ShutterPanel(Root, shut, side * (FacadeX - 0.02f), 1.42f, z0 + w * 0.5f, 2.75f, sw);
                // Where the shutters are, so a plate can be aimed at one instead of guessing which
                // bay drew a closed shop.
                Debug.Log("[L7it] shutter bay side=" + side + " z=" + (z0 + w * 0.5f).ToString("F1")
                          + " w=" + sw.ToString("F1"));
                B.Box(Root, _frame, new Vector3(side * (FacadeX - 0.06f), 2.85f, z0 + w * 0.5f), new Vector3(0.14f, 0.22f, sw + 0.2f));
                Solid(Root, wall, new Vector3(fx, (2.95f + groundH) * 0.5f, z0 + w * 0.5f), new Vector3(0.42f, groundH - 2.95f, w));
                Solid(Root, wall, new Vector3(fx, 1.45f, z0 + 0.5f), new Vector3(0.42f, 2.9f, 1.0f));
                Solid(Root, wall, new Vector3(fx, 1.45f, z0 + w - 0.5f), new Vector3(0.42f, 2.9f, 1.0f));
            }
            else if (kind < 7)
            {
                // open shop: recess, counter, awning, sign
                B.Box(Root, _dark, new Vector3(side * (FacadeX + 1.1f), 1.5f, z0 + w * 0.5f), new Vector3(1.6f, 3.0f, w - 1.4f));
                Solid(Root, wall, new Vector3(fx, (3.05f + groundH) * 0.5f, z0 + w * 0.5f), new Vector3(0.42f, groundH - 3.05f, w));
                Solid(Root, wall, new Vector3(fx, 1.52f, z0 + 0.6f), new Vector3(0.42f, 3.05f, 1.2f));
                Solid(Root, wall, new Vector3(fx, 1.52f, z0 + w - 0.6f), new Vector3(0.42f, 3.05f, 1.2f));
                B.Box(Root, Mats.Get(Pick(WoodMats)), new Vector3(side * (FacadeX - 0.45f), 0.95f, z0 + w * 0.5f), new Vector3(0.75f, 0.1f, w - 2.2f));
                B.Box(Root, _concrete, new Vector3(side * (FacadeX - 0.45f), 0.45f, z0 + w * 0.5f), new Vector3(0.7f, 0.9f, w - 2.2f));
                var awn = Mats.Tinted(Pick(AwningMats), Palette.Tint(Palette.Awning(_rng)));
                var awnGo = B.Box(Root, awn, new Vector3(side * (FacadeX - 0.85f), 2.72f, z0 + w * 0.5f), new Vector3(1.7f, 0.06f, w - 1.6f));
                awnGo.transform.localRotation = Quaternion.Euler(0f, 0f, side * 9f);
                B.Box(Root, awn, new Vector3(side * (FacadeX - 1.66f), 2.42f, z0 + w * 0.5f), new Vector3(0.05f, 0.34f, w - 1.6f));
                B.Box(Root, Mats.Flat("SignBoard", new Color(0.10f, 0.13f, 0.18f), 0.4f, 0f),
                    new Vector3(side * (FacadeX - 0.07f), 3.45f, z0 + w * 0.5f), new Vector3(0.1f, 0.62f, w - 1.2f));
            }
            else
            {
                // doorway
                B.Box(Root, _dark, new Vector3(side * (FacadeX + 0.2f), 1.2f, z0 + w * 0.5f), new Vector3(0.1f, 2.4f, 1.25f));
                B.Box(Root, Mats.Get(Pick(WoodMats)), new Vector3(side * (FacadeX - 0.03f), 1.15f, z0 + w * 0.5f), new Vector3(0.08f, 2.3f, 1.15f));
                B.Box(Root, _concrete, new Vector3(side * (FacadeX - 0.05f), 2.45f, z0 + w * 0.5f), new Vector3(0.2f, 0.16f, 1.5f));
                Solid(Root, wall, new Vector3(fx, 1.5f, z0 + 0.7f), new Vector3(0.42f, 3.0f, 1.4f));
                Solid(Root, wall, new Vector3(fx, 1.5f, z0 + w - 0.7f), new Vector3(0.42f, 3.0f, 1.4f));
                Solid(Root, wall, new Vector3(fx, (3.0f + groundH) * 0.5f, z0 + w * 0.5f), new Vector3(0.42f, groundH - 3.0f, w));
                // tiled base band on the ground floor
                var tile = Mats.Get(Pick(TileMats));
                B.Box(Root, tile, new Vector3(side * (FacadeX - 0.03f), 0.6f, z0 + w * 0.5f), new Vector3(0.07f, 1.2f, w - 0.1f));
            }
        }

        void BuildEnds()
        {
            var wall = Mats.Get("Plaster007_v0");
            B.Box(Root, wall, new Vector3(0f, 11f, ZMin - 1.5f), new Vector3(40f, 22f, 3f));
            B.Box(Root, wall, new Vector3(0f, 11f, ZMax + 1.5f), new Vector3(40f, 22f, 3f));
        }

        void BuildOverhead()
        {
            // power and phone cables strung across the street
            var cableMat = Mats.Flat("Cable", new Color(0.03f, 0.03f, 0.035f), 0.3f, 0f);
            for (float z = ZMin + 8f; z < ZMax - 8f; z += R(14f, 22f))
            {
                for (int k = 0; k < 3; k++)
                {
                    float y = R(6.2f, 8.6f);
                    float off = R(-0.5f, 0.5f);
                    B.Box(Root, cableMat, new Vector3(0f, y + k * 0.18f, z + off),
                        new Vector3(FacadeX * 2f + 1f, 0.035f, 0.035f));
                }
            }
            // laundry lines
            for (int i = 0; i < 6; i++)
            {
                float z = R(ZMin + 15f, ZMax - 15f);
                int side = _rng.Next(0, 2) == 0 ? -1 : 1;
                float y = R(4.6f, 7.2f);
                var lineMat = Mats.Flat("Line", new Color(0.75f, 0.74f, 0.7f), 0.2f, 0f);
                B.Box(Root, lineMat, new Vector3(side * (FacadeX - 1.1f), y, z), new Vector3(2.2f, 0.02f, 0.02f));
                for (int c = 0; c < 4; c++)
                {
                    var cloth = Mats.Flat("Cloth" + c, new Color(R(0.5f, 0.95f), R(0.4f, 0.9f), R(0.5f, 0.95f)), 0.1f, 0f);
                    B.Box(Root, cloth, new Vector3(side * (FacadeX - 0.5f - c * 0.5f), y - 0.35f, z), new Vector3(0.4f, 0.62f, 0.03f));
                }
            }
        }

        void BuildBoulangerie(int side, float z0, float w, float groundH, Material wall)
        {
            B.Box(Root, wall, new Vector3(side * (FacadeX + 0.21f), (3.2f + groundH) * 0.5f, z0 + w * 0.5f), new Vector3(0.42f, groundH - 3.2f, w));
            float fx = side * (FacadeX - 0.02f);
            var wood = Mats.Get("Wood099_v2");
            var board = Mats.Flat("SignCream", new Color(0.93f, 0.90f, 0.80f), 0.3f, 0f);

            // shop window and door
            B.Box(Root, _glass, new Vector3(side * (FacadeX + 0.34f), 1.6f, z0 + w * 0.62f), new Vector3(0.04f, 1.9f, 3.2f));
            B.Box(Root, wood, new Vector3(side * (FacadeX - 0.03f), 1.15f, z0 + 1.5f), new Vector3(0.08f, 2.3f, 1.1f));
            B.Box(Root, _frame, new Vector3(fx, 2.62f, z0 + w * 0.62f), new Vector3(0.1f, 0.14f, 3.5f));
            B.Box(Root, _frame, new Vector3(fx, 0.62f, z0 + w * 0.62f), new Vector3(0.12f, 0.1f, 3.5f));

            // sign board
            B.Box(Root, board, new Vector3(side * (FacadeX - 0.12f), 3.15f, z0 + w * 0.5f), new Vector3(0.12f, 0.85f, w - 0.6f));
            var t = Sign.Text(Root, "BOULANGERIE", new Vector3(side * (FacadeX - 0.20f), 3.15f, z0 + w * 0.5f),
                Quaternion.Euler(0f, side > 0 ? 90f : 270f, 0f), 0.44f, new Color(0.12f, 0.10f, 0.09f), Mathf.Max(2.6f, w - 0.9f), 90);
            t.transform.localRotation = Quaternion.Euler(0f, side > 0 ? 90f : 270f, 0f);

            // Event 3: Omar and the bakery. je veux sounds like a demand; je voudrais is the door.
            var omarGo = new GameObject("OmarBakery");
            omarGo.transform.SetParent(Root, false);
            omarGo.transform.localPosition = new Vector3(side * (FacadeX - 1.6f), 1.2f, z0 + w * 0.35f);
            var omar = omarGo.AddComponent<Interactable>();
            omar.Title = Scenes.Boulangerie.Title;
            omar.Body = Scenes.Boulangerie.Body;
            omar.Radius = 3.4f;
            omar.Choices = Scenes.Boulangerie.Choices;
            omar.OnChoice = (i) =>
            {
                if (Game.State == null) return;
                if (i == 0)
                {
                    Game.State.AddTrace("croissant-poli", "mot", "« il voudrait un croissant, s'il vous plait » - accepte", "Le boulanger", "evt-3");
                    Game.State.confiance = Mathf.Min(100, Game.State.confiance + 5);
                    Game.State.parole = Mathf.Min(100, Game.State.parole + 2);
                }
                else if (i == 1)
                {
                    Game.State.AddTrace("croissant-rebelle", "mot", "« il a faim, alors il crie » - le boulanger rit", "Le boulanger", "evt-3");
                    Game.State.dahk = Mathf.Min(100, Game.State.dahk + 6);
                }
                else
                {
                    Game.State.AddTrace("croissant-drole", "mot", "« Omar a oublie la politesse a la maison » - deux croissants", "Le boulanger", "evt-3");
                    Game.State.dahk = Mathf.Min(100, Game.State.dahk + 8);
                }
                Game.State.motivation = Mathf.Min(100, Game.State.motivation + 2);
                Game.State.Save();
                if (Game.Hud != null) Game.Hud.ToastPublic(Scenes.Boulangerie.Outcomes[i]);
            };
            Game.Interactables.Add(omar);

            // awning over the window
            var awn = Mats.Tinted("Fabric087_v2", Palette.Tint(Palette.AwningCream));
            var a = B.Box(Root, awn, new Vector3(side * (FacadeX - 0.8f), 2.9f, z0 + w * 0.62f), new Vector3(1.6f, 0.05f, 3.8f));
            a.transform.localRotation = Quaternion.Euler(0f, 0f, side * 12f);

        }

        // Dar jeddek: the house the grandfather left, and the golden word on its wall.
        void BuildDar(int side, float z0, float w, float groundH, Material wall)
        {
            var wood = Mats.Get("Wood099_v2");
            var board = Mats.Flat("SignDar", new Color(0.20f, 0.17f, 0.14f), 0.35f, 0f);
            float fx = side * (FacadeX - 0.02f);

            B.Box(Root, wall, new Vector3(side * (FacadeX + 0.21f), (3.4f + groundH) * 0.5f, z0 + w * 0.5f), new Vector3(0.42f, groundH - 3.4f, w));

            B.Box(Root, _dark, new Vector3(side * (FacadeX + 0.2f), 1.25f, z0 + 1.6f), new Vector3(0.1f, 2.5f, 1.35f));
            B.Box(Root, wood, new Vector3(side * (FacadeX - 0.03f), 1.2f, z0 + 1.6f), new Vector3(0.08f, 2.4f, 1.25f));
            B.Box(Root, _concrete, new Vector3(side * (FacadeX - 0.05f), 2.55f, z0 + 1.6f), new Vector3(0.22f, 0.18f, 1.7f));
            B.Box(Root, _concrete, new Vector3(side * (FacadeX - 0.3f), SidewalkY + 0.05f, z0 + 1.6f), new Vector3(0.6f, 0.12f, 1.7f));
            B.Box(Root, _metal, new Vector3(side * (FacadeX - 0.12f), 1.15f, z0 + 1.05f), new Vector3(0.05f, 0.14f, 0.05f));
            B.Box(Root, board, new Vector3(side * (FacadeX - 0.08f), 2.05f, z0 + 2.75f), new Vector3(0.05f, 0.3f, 0.9f));
            B.Box(Root, Mats.Get("Tiles007_v0"), new Vector3(side * (FacadeX - 0.03f), 0.55f, z0 + w - 1.6f), new Vector3(0.07f, 1.1f, 3.2f));

            // THE WALL: one word in gold, "Bonjour", a few steps from the door
            float wz = z0 + w - 1.9f;
            var gold = new Color(1f, 0.82f, 0.26f);
            var word = Sign.Text(Root, "Bonjour", new Vector3(side * (FacadeX - 0.12f), 2.05f, wz),
                Quaternion.Euler(0f, side > 0 ? 90f : 270f, 0f), 0.8f, gold, 3.2f);
            var glow = new GameObject("GoldenWord");
            glow.transform.SetParent(Root, false);
            glow.transform.localPosition = new Vector3(side * (FacadeX - 0.9f), 1.2f, wz);
            word.transform.SetParent(glow.transform, true);
            WordZ = wz;
            WordX = side * (FacadeX - 1.2f);
            var gw = glow.AddComponent<GoldenWord>();
            gw.WordObject = word;
            gw.Word = word.GetComponentInChildren<UnityEngine.UI.Text>();
            gw.WallZ = wz;
            gw.Side = side;

            // The lower layer: the whole clause, painted in the wall's own value so it reads at
            // nothing until readability 4, and then in gold at dawn. The words are the writer's;
            // StreetWallClause.ClauseText carries them and an empty string is logged, not left silent.
            // Four lines at 0.152 m on the artist's 2048 x 608 panel: 3.2 m by 0.95 m at 640 px/m,
            // band top 1.60 m, line pitch 152 px, line centres 76, 228, 380 and 532 px from the top.
            var clause = Sign.Text(Root, StreetWallClause.Sentence, new Vector3(side * (FacadeX - 0.10f), 0.65f, wz),
                Quaternion.Euler(0f, side > 0 ? 90f : 270f, 0f), 0.152f,
                new Color(0.56f, 0.49f, 0.43f, 1f), 3.2f, 26);
            var wc = glow.AddComponent<StreetWallClause>();
            wc.text = clause.GetComponentInChildren<UnityEngine.UI.Text>();
            wc.SetLevel(0);
            wc.Verify();

            var inter = glow.AddComponent<Interactable>();
            inter.Title = Scenes.Bonjour.Title;
            inter.Body = Scenes.Bonjour.Body;
            inter.Radius = 3.6f;
            inter.Choices = Scenes.Bonjour.Choices;
            inter.OnChoice = (i) =>
            {
                gw.Read();
                if (Game.State == null) return;
                Game.State.AddTrace("lina-photo", "photo", "Lina a photographie le garcon qui parle aux murs", "Lina", "evt-1");
                if (i == 0) { Game.State.amal = Mathf.Min(100, Game.State.amal + 6); Game.State.dahk = Mathf.Min(100, Game.State.dahk + 4); }
                if (i == 1) { Game.State.hozn = Mathf.Min(100, Game.State.hozn + 6); }
                if (i == 2) { Game.State.amal = Mathf.Min(100, Game.State.amal + 2); Game.State.hozn = Mathf.Min(100, Game.State.hozn + 2); }
                Game.State.Save();
                if (Game.Hud != null) Game.Hud.ToastPublic(Scenes.Bonjour.Outcomes[i]);
            };
            Game.Interactables.Add(inter);
        }

        void BuildCafe(int side, float z0, float w, float groundH, Material wall)
        {
            B.Box(Root, wall, new Vector3(side * (FacadeX + 0.21f), (3.6f + groundH) * 0.5f, z0 + w * 0.5f), new Vector3(0.42f, groundH - 3.6f, w));
            var board = Mats.Flat("SignCafe", new Color(0.09f, 0.22f, 0.18f), 0.35f, 0f);
            var awn = Mats.Tinted("Fabric087_v1", Palette.Tint(Palette.AwningRed));

            B.Box(Root, _dark, new Vector3(side * (FacadeX + 1.0f), 1.7f, z0 + w * 0.5f), new Vector3(1.4f, 3.2f, w - 2f));
            B.Box(Root, board, new Vector3(side * (FacadeX - 0.1f), 3.35f, z0 + w * 0.5f), new Vector3(0.12f, 0.7f, w - 1.2f));
            var t = Sign.Text(Root, "CAFE", new Vector3(side * (FacadeX - 0.18f), 3.35f, z0 + w * 0.5f),
                Quaternion.Euler(0f, side > 0 ? 90f : 270f, 0f), 0.55f, new Color(0.95f, 0.92f, 0.82f), 4f, 110);
            t.transform.localRotation = Quaternion.Euler(0f, side > 0 ? 90f : 270f, 0f);

            var a = B.Box(Root, awn, new Vector3(side * (FacadeX - 1.3f), 3.0f, z0 + w * 0.5f), new Vector3(2.6f, 0.06f, w - 1.4f));
            a.transform.localRotation = Quaternion.Euler(0f, 0f, side * 8f);
            B.Box(Root, awn, new Vector3(side * (FacadeX - 2.5f), 2.62f, z0 + w * 0.5f), new Vector3(0.05f, 0.4f, w - 1.4f));

            // tables and chairs on the pavement
            var tableMat = Mats.Get("Wood099_v1");
            var chairMat = Mats.Flat("ChairMetal", new Color(0.28f, 0.30f, 0.28f), 0.4f, 0.3f);
            for (int i = 0; i < 4; i++)
            {
                float z = z0 + 1.6f + i * 2.1f;
                float x = side * (FacadeX - 1.9f);
                B.Cyl(Root, tableMat, new Vector3(x, SidewalkY + 0.72f, z), 0.42f, 0.05f);
                B.Cyl(Root, chairMat, new Vector3(x, SidewalkY + 0.36f, z), 0.04f, 0.72f);
                for (int c = -1; c <= 1; c += 2)
                {
                    B.Box(Root, chairMat, new Vector3(x + c * 0.7f, SidewalkY + 0.22f, z), new Vector3(0.42f, 0.06f, 0.42f));
                    B.Box(Root, chairMat, new Vector3(x + c * 0.88f, SidewalkY + 0.5f, z), new Vector3(0.06f, 0.5f, 0.42f));
                }
            }
        }

        void BuildCentre(int side, float z0, float w, float groundH, Material wall)
        {
            B.Box(Root, wall, new Vector3(side * (FacadeX + 0.21f), (3.75f + groundH) * 0.5f, z0 + w * 0.5f), new Vector3(0.42f, groundH - 3.75f, w));
            var door = Mats.Get("Wood099_v2");
            var board = Mats.Flat("SignCentre", new Color(0.86f, 0.84f, 0.76f), 0.3f, 0f);

            // The door stands open, against the reveal, so the doorway is a doorway and not a closed
            // panel: the room behind it is furnished and there is no other way to see that it exists.
            // Leaf 1.55 wide, hinged at the jamb, swung 78 degrees into the room.
            float dzDoor = z0 + w * 0.5f;
            float hingeZ = dzDoor - ClassDoorW * 0.5f;
            var leaf = B.Box(Root, door, new Vector3(side * (FacadeX + 0.10f), 1.24f, hingeZ + 0.80f),
                             new Vector3(0.06f, 2.48f, 1.55f));
            leaf.transform.localRotation = Quaternion.Euler(0f, side * 78f, 0f);
            B.Box(Root, _frame, new Vector3(side * (FacadeX - 0.05f), 2.68f, dzDoor), new Vector3(0.18f, 0.18f, 2.1f));
            B.Box(Root, _glass, new Vector3(side * (FacadeX + 0.34f), 1.6f, z0 + 1.6f), new Vector3(0.04f, 1.6f, 1.6f));
            B.Box(Root, _glass, new Vector3(side * (FacadeX + 0.34f), 1.6f, z0 + w - 1.6f), new Vector3(0.04f, 1.6f, 1.6f));

            B.Box(Root, board, new Vector3(side * (FacadeX - 0.12f), 3.35f, z0 + w * 0.5f), new Vector3(0.12f, 0.8f, w - 1.4f));
            var t = Sign.Text(Root, "CENTRE DE FRANÇAIS", new Vector3(side * (FacadeX - 0.2f), 3.35f, z0 + w * 0.5f),
                Quaternion.Euler(0f, side > 0 ? 90f : 270f, 0f), 0.5f, new Color(0.10f, 0.24f, 0.20f), 9f, 80);
            t.transform.localRotation = Quaternion.Euler(0f, side > 0 ? 90f : 270f, 0f);

            BuildClassroom(side, z0, w);

            // steps
            for (int i = 0; i < 3; i++)
                B.Box(Root, _concrete, new Vector3(side * (FacadeX - 0.35f - i * 0.3f), SidewalkY + 0.06f + i * 0.0f, z0 + w * 0.5f),
                    new Vector3(0.35f, 0.16f + i * 0.0f, 2.4f));

            var oserGo = new GameObject("WallOser");
            oserGo.transform.SetParent(Root, false);
            oserGo.transform.localPosition = new Vector3(side * (FacadeX - 1.0f), 1.2f, z0 + 1.2f);
            var oser = oserGo.AddComponent<Interactable>();
            oser.Title = Scenes.Oser.Title;
            oser.Body = Scenes.Oser.Body;
            oser.Radius = 3.4f;
            oser.Choices = Scenes.Oser.Choices;
            oser.OnChoice = (i) =>
            {
                if (Game.State == null) return;
                Game.State.Use("oser");
                if (i == 0) { Game.State.AddTrace("oser-fort", "mot", "oser dit devant les gens", "Omar", "evt-6"); Game.State.amal = Mathf.Min(100, Game.State.amal + 5); }
                if (i == 1) { Game.State.AddTrace("oser-bas", "mot", "oser dit tout bas", "Omar", "evt-6"); Game.State.hozn = Mathf.Min(100, Game.State.hozn + 4); }
                if (i == 2) { Game.State.AddTrace("oser-carnet", "erreur", "oser ecrit dans le carnet des fautes", "Le carnet", "evt-6"); }
                Game.State.Save();
                if (Game.Hud != null) Game.Hud.ToastPublic(Scenes.Oser.Outcomes[i]);
            };
            Game.Interactables.Add(oser);

            var marker = new GameObject("CentreDoor");
            marker.transform.SetParent(Root, false);
            marker.transform.localPosition = new Vector3(side * (FacadeX - 1.1f), 1.2f, z0 + w * 0.5f);
            var inter = marker.AddComponent<Interactable>();
            inter.Title = "CENTRE DE FRANÇAIS";
            inter.Body = "La porte du centre de français est ouverte.\n\nFatima : « Ici, une erreur n'est pas une honte. C'est une preuve que tu essaies. »";
            inter.Radius = 3.4f;
            Game.Interactables.Add(inter);
        }

        // Day 1, morning: the inside of the centre. Built inside the plot so the door
        // is a real door and the street and the room are one space.
        void BuildClassroom(int side, float z0, float w)
        {
            if (side > 0) return;
            float depth = ClassRoomD;
            float xIn = side * (FacadeX + depth);      // back wall
            // The room's rect is the one that was declared to the mass, so the walls the street sees
            // cut and the walls the room draws are the same walls.
            float z0i = ClassRoomZ0, z1i = ClassRoomZ1;
            float cx = side * (FacadeX + depth * 0.5f);
            float cz = (z0i + z1i) * 0.5f;
            float rw = z1i - z0i;
            float h = 3.4f;

            RoomZ0 = z0i;
            RoomZ1 = z1i;
            RoomX = xIn;
            RoomBuilt = true;

            var floor = Mats.Get("Tiles143_v0");
            var wallMat = Mats.Get("Plaster001_v0");
            var ceil = Mats.Flat("Ceiling", new Color(0.82f, 0.80f, 0.75f), 0.1f, 0f);

            B.Box(Root, floor, new Vector3(cx, SidewalkY - 0.05f, cz), new Vector3(depth, 0.1f, rw));
            B.Box(Root, ceil, new Vector3(cx, h, cz), new Vector3(depth, 0.12f, rw));
            // No back wall here. Openings.BuildRoom already lines the room I carved, and its back
            // wall stands at xIn + side * 0.35 with a thickness of 0.35, so its face toward the room
            // is at xIn + side * 0.525. Two walls fifteen centimetres apart meant every prop hung on
            // "the back wall" was hung on the wrong one and buried: the board, the map, the page.
            // One wall, one face, one number, and everything hangs off WallFace.
            float wallFace = xIn - side * 0.525f;
            B.Box(Root, wallMat, new Vector3(cx, h * 0.5f, z0i - 0.1f), new Vector3(depth, h, 0.2f));
            B.Box(Root, wallMat, new Vector3(cx, h * 0.5f, z1i + 0.1f), new Vector3(depth, h, 0.2f));

            // blackboard
            var board = Mats.Flat("Board", new Color(0.10f, 0.16f, 0.13f), 0.35f, 0f);
            // The back wall is at xIn + side*-0.1 with a thickness of 0.2, so its inner face is at
            // xIn + side*-0.2. The board was at xIn + side*-0.16, four centimetres behind that face,
            // and its whole 6 cm body was inside the wall: drawn, and invisible since the room was
            // built. Every plate showed a bare wall for that reason and no other.
            B.Box(Root, board, new Vector3(wallFace - side * 0.04f, 1.75f, cz), new Vector3(0.06f, 1.5f, rw * 0.72f));
            B.Box(Root, _frame, new Vector3(wallFace - side * 0.03f, 1.75f, cz), new Vector3(0.04f, 1.6f, rw * 0.76f));
            var os = Sign.Text(Root, "OSER", new Vector3(wallFace - side * 0.08f, 1.95f, cz),
                Quaternion.Euler(0f, side > 0 ? 90f : 270f, 0f), 0.55f, new Color(0.92f, 0.92f, 0.88f), 2.4f);

            // desks and chairs
            var wood = Mats.Get("Wood099_v0");
            var metal = Mats.Flat("DeskMetal", new Color(0.24f, 0.25f, 0.27f), 0.4f, 0.4f);
            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 2; c++)
                {
                    float dx = side * (FacadeX + 1.9f + r * 1.5f);
                    float dz = cz - rw * 0.26f + c * rw * 0.52f;
                    B.Box(Root, wood, new Vector3(dx, SidewalkY + 0.74f, dz), new Vector3(0.62f, 0.06f, 1.05f));
                    B.Box(Root, metal, new Vector3(dx, SidewalkY + 0.37f, dz), new Vector3(0.08f, 0.7f, 0.08f));
                    B.Box(Root, metal, new Vector3(dx + side * 0.5f, SidewalkY + 0.24f, dz), new Vector3(0.4f, 0.05f, 0.42f));
                }
            }

            // Bennis at the board, 0.65 m off the back wall (x -8.75)
            var bennis = Cast3D.Spawn("bennis", new Vector3(xIn - side * 0.65f, SidewalkY, cz + 0.4f), side > 0 ? 270f : 90f);
            if (bennis != null)
            {
                bennis.transform.SetParent(transform, true);
                var an = bennis.GetComponent<Animator>();
                if (an != null) an.SetFloat("speed", 0.15f);
            }

            // Seat positions are the chairs' positions, not separate numbers: the same clamp the
            // dressing uses, so a body and its chair cannot drift apart on a narrow room.
            float seatStep = Mathf.Min(rw * 0.26f, 1.20f);
            float frontD = 2.10f;      // front row 2.10 m in from the facade, x -5.10

            // Salma in the front row, nearest the door
            // One seat off the door line, not on it: the inside plate looks down the door's own z and
            // a body standing exactly there fills the lens. The camera moved too; both, so neither
            // can put a head in the frame again.
            var salma = Cast3D.Spawn("salma", new Vector3(xIn - side * (depth - frontD), SidewalkY,
                Mathf.Clamp(ClassDoorZ + seatStep, z0i + 0.45f, z1i - 0.45f)), side > 0 ? 270f : 90f);
            if (salma != null) salma.transform.SetParent(transform, true);

            // two other students: one in the front row on the left, one in the second row on the right
            for (int i = 0; i < 2; i++)
            {
                var st = Cast3D.Spawn(i == 0 ? "mehdi" : "karim",
                    new Vector3(xIn - side * (depth - frontD - i * 1.15f), SidewalkY,
                        cz + (i == 0 ? -seatStep : seatStep)), side > 0 ? 270f : 90f);
                if (st != null) st.transform.SetParent(transform, true);
            }

            // Stand in the aisle between the desks, facing the board and Bennis. The old
            // point sat in the back wall, which is why the morning frame was a wall.
            // The room is only built for one side of the street, so warping inside it landed in
            // the building mass. The beat now starts at the centre door, facing in, which is a
            // frame worth showing whether or not the interior exists on this plot.
            BeatMatin = new Vector3(side * (FacadeX - 1.7f), SidewalkY + 0.05f, z0 + w * 0.5f);
            BeatMatinYaw = side > 0 ? 90f : 270f;   // face INTO the centre; camera stays on the pavement
            BuildDay1Afternoon(side, z0, w);
            var marker = new GameObject("Classe");
            marker.transform.SetParent(Root, false);
            marker.transform.localPosition = new Vector3(cx, 1.2f, cz);
            var inter = marker.AddComponent<Interactable>();
            inter.Title = "Jour 1 — Matin: le centre";
            inter.Body = Scenes.Jour1.Matin;
            inter.Radius = 6.0f;   // wide enough that the prompt shows from the doorstep
            inter.Choices = Scenes.Jour1.MatinChoices;
            inter.OnChoice = (i) =>
            {
                if (Game.State == null) return;
                if (i == 0) { Game.State.AddTrace("pourquoi-travail", "mot", "« Pour le travail »", "Bennis", "evt-4"); }
                if (i == 1) { Game.State.AddTrace("pourquoi-voyager", "mot", "« Pour voyager »", "Bennis", "evt-4"); }
                if (i == 2)
                {
                    Game.State.AddTrace("pourquoi-grand-père", "secret", "« Pour mon grand-père » - Bennis efface sa phrase", "Bennis", "evt-4");
                    Game.State.AddClue("bennis-hassan", "Bennis a connu ton grand-père", "Bennis est un professeur severe", "Bennis était l'eleve de Hassan");
                    Game.State.hozn = Mathf.Min(100, Game.State.hozn + 5);
                }
                Game.State.Use("oser");
                Game.State.parole = Mathf.Min(100, Game.State.parole + 3);
                Game.State.phase = 1;
                Game.State.Save();
                if (Game.Hud != null) Game.Hud.ToastPublic(Scenes.Jour1.MatinOutcomes[i]);
            };
            Game.Interactables.Add(inter);
        }

        // Day 1, afternoon: Omar at the washbasin, Lina with her camera.
        void BuildDay1Afternoon(int side, float z0, float w)
        {
            float x = side * (FacadeX - 1.5f);
            float z = z0 + 1.0f;

            var stone = Mats.Get("Concrete046_v1");
            B.Box(Root, stone, new Vector3(x, SidewalkY + 0.85f, z), new Vector3(0.6f, 0.16f, 1.0f));
            B.Box(Root, stone, new Vector3(x, SidewalkY + 0.42f, z), new Vector3(0.35f, 0.85f, 0.35f));
            B.Cyl(Root, _metal, new Vector3(x, SidewalkY + 1.02f, z), 0.03f, 0.22f);
            B.Box(Root, _glass, new Vector3(x, SidewalkY + 1.12f, z + 0.32f), new Vector3(0.3f, 0.06f, 0.2f));

            var omar = Cast3D.Spawn("omar", new Vector3(x - 0.15f, SidewalkY, z - 0.55f), side > 0 ? 200f : 340f);
            if (omar != null)
            {
                omar.transform.SetParent(transform, true);
                var oa = omar.GetComponent<Animator>();
                if (oa != null) oa.SetFloat("speed", 0.9f);   // mid-stride at the basin, not a statue
            }

            BeatApresMidi = new Vector3(x - 0.9f, SidewalkY + 0.05f, z - 0.1f);
            // a derb is 6 m wall to wall, so an offset of 1.9 m from the facade lands inside the
            // opposite wall on one side of the street: keep every actor inside the walking surface
            float linaX = Mathf.Clamp(x - 1.9f, -(FacadeX - 0.6f), FacadeX - 0.6f);
            var lina = Cast3D.Spawn("lina", new Vector3(linaX, SidewalkY, z + 1.4f), side > 0 ? 150f : 30f);
            if (lina != null) lina.transform.SetParent(transform, true);

            var marker = new GameObject("Jour1ApresMidi");
            marker.transform.SetParent(Root, false);
            marker.transform.localPosition = new Vector3(x - 0.6f, 1.2f, z - 0.3f);
            var inter = marker.AddComponent<Interactable>();
            inter.Title = Scenes.Jour1.TitreApresMidi;
            inter.Body = Scenes.Jour1.ApresMidi;
            inter.Radius = 3.2f;
            inter.Choices = Scenes.Jour1.ApresMidiChoices;
            inter.OnChoice = (i) =>
            {
                if (Game.State == null) return;
                if (i == 0) { Game.State.dahk = Mathf.Min(100, Game.State.dahk + 6); Game.State.AddTrace("rire-omar", "photo", "Lina a photographie ton rire devant le lavabo", "Lina", "evt-1b"); }
                if (i == 1) { Game.State.confiance = Mathf.Min(100, Game.State.confiance + 4); Game.State.AddTrace("omar-serviette", "mot", "Omar s'est souvenu que tu l'as aide", "Omar", "evt-1b"); }
                if (i == 2) { Game.State.DeclinePhoto("omar-lavabo", "l'image était a lui"); Game.State.AddTrace("photo-refusee-omar", "photo", "Tu n'as pas pris la photo d'Omar couvert de savon", "Omar", "evt-1b"); }
                Game.State.phase = 2;
                Game.State.Save();
                if (Game.Hud != null) Game.Hud.ToastPublic(Scenes.Jour1.ApresMidiOutcomes[i]);
            };
            Game.Interactables.Add(inter);
        }

        // Day 1, evening: Salma in front of the wall, and the day closes.
        void BuildDay1Evening()
        {
            float x = WordX + 0.9f;
            float z = WordZ + 1.6f;

            BeatSoir = new Vector3(x - 0.2f, SidewalkY + 0.05f, z + 0.6f);
            var salma = Cast3D.Spawn("salma", new Vector3(x, SidewalkY, z), 90f);
            if (salma != null) salma.transform.SetParent(transform, true);

            var marker = new GameObject("Jour1Soir");
            marker.transform.SetParent(Root, false);
            marker.transform.localPosition = new Vector3(x - 0.4f, 1.2f, z);
            var inter = marker.AddComponent<Interactable>();
            inter.Title = Scenes.Jour1.TitreSoir;
            inter.Body = Scenes.Jour1.Soir;
            inter.Radius = 3.2f;
            inter.OnRead = () =>
            {
                if (Game.State == null) return;
                Game.State.AddTrace("salma-mur", "mot", "Salma: « C'était vivant. Horrible, c'est quand on se tait. »", "Salma", "evt-1c");
                Game.State.Rel("salma").respect += 3;
                Game.State.Rel("salma").tendresse += 2;
                Game.State.AdvancePhase();
                Game.State.Save();
                if (Game.Hud != null) Game.Hud.ToastPublic("Jour 1 termine. Demain, la classe.");
            };
            inter.ReadLabel = "PARLER";
            Game.Interactables.Add(inter);
        }

        void BuildProps()
        {
            var binMat = Mats.Flat("BinGreen", new Color(0.16f, 0.30f, 0.20f), 0.4f, 0.2f);
            var potMat = Mats.Get("Tiles143_v0");
            var leaf = Mats.Flat("Leaf", new Color(0.20f, 0.36f, 0.18f), 0.1f, 0f);

            for (float z = ZMin + 6f; z < ZMax - 6f; z += R(9f, 16f))
            {
                int side = _rng.Next(0, 2) == 0 ? -1 : 1;
                float x = side * (FacadeX - 1.2f);
                int kind = _rng.Next(0, 4);
                if (kind == 0)
                {
                    B.Cyl(Root, binMat, new Vector3(x, SidewalkY + 0.45f, z), 0.28f, 0.9f);
                }
                else if (kind == 1)
                {
                    B.Cyl(Root, potMat, new Vector3(x, SidewalkY + 0.3f, z), 0.32f, 0.6f);
                    B.Sphere(Root, leaf, new Vector3(x, SidewalkY + 0.95f, z), 0.45f);
                }
                else if (kind == 2)
                {
                    // bollards along the kerb
                    for (int i = 0; i < 3; i++)
                        B.Cyl(Root, _metal, new Vector3(side * (RoadHalf + 0.55f), SidewalkY + 0.35f, z + i * 0.9f), 0.07f, 0.7f);
                }
                else
                {
                    var crate = Mats.Get("Wood099_v0");
                    B.Box(Root, crate, new Vector3(x, SidewalkY + 0.28f, z), new Vector3(0.6f, 0.55f, 0.6f));
                    B.Box(Root, crate, new Vector3(x + 0.1f, SidewalkY + 0.8f, z + 0.1f), new Vector3(0.5f, 0.45f, 0.5f));
                }
            }

            // street lamps
            var lampHead = Mats.Flat("LampHead", new Color(0.20f, 0.20f, 0.21f), 0.5f, 0.5f);
            for (float z = ZMin + 12f; z < ZMax - 12f; z += 26f)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * (RoadHalf + 0.75f);
                    B.Cyl(Root, _metal, new Vector3(x, SidewalkY + 3.2f, z), 0.06f, 6.4f);
                    B.Box(Root, lampHead, new Vector3(x - s * 0.5f, SidewalkY + 6.35f, z), new Vector3(1.1f, 0.12f, 0.3f));
                }
            }
        }

        // Fatima sells flowers in front of the house. She is the grandmother; the
        // player meets her here before he knows who she is.
        void BuildFatima()
        {
            var parent = new GameObject("FatimaStall").transform;
            parent.SetParent(Root, false);
            float x = FacadeX - 1.5f;
            float z = -43f;

            var wood = Mats.Get("Wood099_v1");
            var cloth = Mats.Get("Fabric087_v3");
            var leaf = Mats.Flat("LeafFatima", new Color(0.20f, 0.38f, 0.20f), 0.1f, 0f);

            B.Box(parent, wood, new Vector3(x, SidewalkY + 0.72f, z), new Vector3(0.9f, 0.08f, 2.6f));
            B.Box(parent, wood, new Vector3(x, SidewalkY + 0.36f, z), new Vector3(0.8f, 0.7f, 2.5f));
            var umb = B.Box(parent, cloth, new Vector3(x - 0.2f, SidewalkY + 2.3f, z), new Vector3(1.8f, 0.05f, 2.9f));
            umb.transform.localRotation = Quaternion.Euler(0f, 0f, 6f);
            B.Cyl(parent, _metal, new Vector3(x, SidewalkY + 1.3f, z), 0.035f, 2.2f);

            var colours = new[] {
                new Color(0.80f, 0.18f, 0.20f), new Color(0.92f, 0.72f, 0.16f),
                new Color(0.85f, 0.42f, 0.60f), new Color(0.92f, 0.90f, 0.85f),
            };
            for (int i = 0; i < 6; i++)
            {
                float pz = z - 1.0f + i * 0.4f;
                B.Cyl(parent, Mats.Get("Tiles143_v0"), new Vector3(x - 0.1f, SidewalkY + 0.86f, pz), 0.12f, 0.22f);
                B.Sphere(parent, leaf, new Vector3(x - 0.1f, SidewalkY + 1.02f, pz), 0.11f);
                B.Sphere(parent, Mats.Flat("Flower" + (i % colours.Length), colours[i % colours.Length], 0.15f, 0f),
                    new Vector3(x - 0.1f, SidewalkY + 1.14f, pz), 0.075f);
            }

            var go = Cast3D.Spawn("fatima", new Vector3(x - 0.55f, SidewalkY, z + 0.2f), 250f);
            if (go != null)
            {
                // Not the stall either: the stall is under Root, and Root is the static-batch
                // root that Combine() bakes. Parented here, every renderer this character owns - the
                // eyebrows, the hair holder, the clothes - is folded into one unreadable
                // "Combined Mesh (root: Street)" and FootPlant can never measure her feet.
                go.transform.SetParent(transform, true);
                var marker = new GameObject("Fatima");
                marker.transform.SetParent(parent, false);
                marker.transform.localPosition = new Vector3(x - 0.9f, 1.2f, z + 0.2f);
                var inter = marker.AddComponent<Interactable>();
                inter.Title = Scenes.Fleurs.Title;
                inter.Body = Scenes.Fleurs.Body;
                inter.Radius = 3.4f;
                inter.Choices = Scenes.Fleurs.Choices;
                inter.OnChoice = (i) =>
                {
                    Cast.Help("fatima");
                    if (Game.State == null) return;
                    string what = i == 0 ? "fleur rouge : l'amour" : i == 1 ? "fleur blanche : la paix" : "fleur jaune : l'amitie";
                    Game.State.AddTrace("fleur-fatima", "fleur", "Fleur de Fatima - " + what, "Fatima", "evt-2");
                    if (i == 0) Game.State.amal = Mathf.Min(100, Game.State.amal + 4);
                    if (i == 1) Game.State.hozn = Mathf.Min(100, Game.State.hozn + 4);
                    if (i == 2) Game.State.dahk = Mathf.Min(100, Game.State.dahk + 4);
                    Game.State.Save();
                    if (Game.Hud != null) Game.Hud.ToastPublic(Scenes.Fleurs.Outcomes[i]);
                };
                Game.Interactables.Add(inter);
            }
        }

        // Event 5: a big man writing a word on the wall at night, gone when you get close.
        void BuildShadow()
        {
            float x = -(FacadeX - 1.0f);
            float z = -24f;

            // NOT under Root: Root is combined into one static batch at the end of Build(), and a
            // mesh baked into that batch keeps drawing after its object is destroyed - which is why
            // the silhouette stayed on the wall after the trace fired.
            var dyn = transform.Find("Dynamic");
            if (dyn == null)
            {
                var holder = new GameObject("Dynamic");
                holder.transform.SetParent(transform, false);
                dyn = holder.transform;
            }
            var fig = new GameObject("ShadowWriter");
            fig.transform.SetParent(dyn, false);
            fig.transform.localPosition = new Vector3(x, SidewalkY, z);
            var dark = Mats.Flat("ShadowDark", new Color(0.02f, 0.02f, 0.03f), 0.05f, 0f);
            B.Box(fig.transform, dark, new Vector3(0f, 1.0f, 0f), new Vector3(0.62f, 2.0f, 0.4f));
            B.Box(fig.transform, dark, new Vector3(0f, 2.12f, 0f), new Vector3(0.3f, 0.3f, 0.3f));
            B.Box(fig.transform, dark, new Vector3(0.45f, 1.55f, 0.05f), new Vector3(0.7f, 0.16f, 0.16f));
            fig.AddComponent<ShadowFigure>();

            var print = new GameObject("BootPrint");
            print.transform.SetParent(Root, false);
            print.transform.localPosition = new Vector3(x + 0.1f, SidewalkY + 0.01f, z + 0.5f);
            B.Box(print.transform, Mats.Flat("PrintDark", new Color(0.10f, 0.09f, 0.08f), 0.2f, 0f),
                Vector3.zero, new Vector3(0.16f, 0.01f, 0.32f));
            var inter = print.AddComponent<Interactable>();
            inter.Title = "Empreinte de botte";
            inter.Body = "Une empreinte de botte, encore humide, et une odeur de cafe.\n\nQuelqu'un ecrit les mots sur les murs la nuit.";
            inter.Radius = 2.6f;
            inter.OnRead = () =>
            {
                if (Game.State == null) return;
                Game.State.AddTrace("empreinte", "secret", "Une empreinte de botte devant le mur", "Zn9a", "evt-5");
                Game.State.Save();
            };
            inter.ReadLabel = "REGARDER";
            Game.Interactables.Add(inter);
        }

        void BuildParkedCars()
        {
            var names = new[] { "NormalCar1", "NormalCar2", "Taxi", "SUV" };
            int i = 0;
            for (float z = ZMin + 10f; z < ZMax - 10f; z += R(12f, 24f))
            {
                int side = i % 2 == 0 ? -1 : 1;
                float x = side * (RoadHalf - 1.15f);
                Cars.SpawnParked(Root, names[i % names.Length], new Vector3(x, 0f, z), side > 0 ? 180f : 0f);
                i++;
            }
        }

        void BuildReflectionProbe()
        {
            var go = new GameObject("ReflectionProbe");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 4f, 0f);
            var probe = go.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.size = new Vector3(30f, 24f, 170f);
            probe.resolution = 128;
            probe.hdr = true;
            probe.clearFlags = ReflectionProbeClearFlags.Skybox;
            probe.RenderProbe();
        }
    }
}
