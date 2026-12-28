using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace L7it
{
    // The street kit: six meshes, four materials, instanced. Variety comes from placement,
    // scale and colour, never from new geometry. Budget per the engineer: 1500 tris a prop,
    // shadows off except the railing, cull at 40 m, uniform scale.
    public static class EnvArtKit
    {
        public const float CullDistance = 40f;

        public static Material Iron, Plaster, Terracotta, Galv;
        public static Mesh Railing, Dish, Tank, Antenna, Rebar, Laundry;

        static bool _built;

        public static void Build(Transform parent)
        {
            if (_built) return;
            _built = true;

            Iron = Inst("KitIron", new Color(0.055f, 0.055f, 0.06f), 0.55f, 0.65f);
            Plaster = Inst("KitPlaster", new Color(0.86f, 0.84f, 0.79f), 0.10f, 0f);
            Terracotta = Inst("KitTerracotta", new Color(0.72f, 0.46f, 0.34f), 0.14f, 0f);
            Galv = Inst("KitGalv", new Color(0.58f, 0.60f, 0.60f), 0.35f, 0.45f);

            Railing = BuildRailing();
            Dish = BuildDish();
            Tank = BuildTank();
            Antenna = BuildAntenna();
            Rebar = BuildRebar();
            Laundry = BuildLaundry();

            var group = new GameObject("Kit").transform;
            group.SetParent(parent, false);
            int placed = 0;
            placed += PlaceRailings(group);
            placed += PlaceRooftop(group);
            BuildCables(parent);
            Debug.Log("[L7it] EnvArtKit placed " + placed + " instances");
        }

        static Material Inst(string name, Color c, float smooth, float metal)
        {
            var sh = Shader.Find("Standard");
            var m = new Material(sh) { name = name, color = c };
            m.SetFloat("_Glossiness", smooth);
            m.SetFloat("_Metallic", metal);
            m.enableInstancing = true;
            return m;
        }

        // ---------------------------------------------------------------- meshes
        class MeshBuilder
        {
            readonly List<Vector3> _v = new List<Vector3>();
            readonly List<Vector3> _n = new List<Vector3>();
            readonly List<Vector2> _uv = new List<Vector2>();
            readonly List<int> _t = new List<int>();

            static readonly Vector3[] FaceNormals =
            {
                Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back
            };

            public void Box(Vector3 centre, Vector3 size)
            {
                Box(centre, size, Quaternion.identity);
            }

            public void Box(Vector3 centre, Vector3 size, Quaternion rot)
            {
                Vector3 h = size * 0.5f;
                for (int f = 0; f < 6; f++)
                {
                    Vector3 n = FaceNormals[f];
                    Vector3 u = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up;
                    Vector3 w = Vector3.Cross(n, u);
                    Vector3 c = centre + rot * Vector3.Scale(n, h);
                    Vector3 du = rot * (u * (Mathf.Abs(Vector3.Dot(u, size)) * 0.5f));
                    Vector3 dw = rot * (w * (Mathf.Abs(Vector3.Dot(w, size)) * 0.5f));
                    int b = _v.Count;
                    _v.Add(c - du - dw); _v.Add(c + du - dw); _v.Add(c + du + dw); _v.Add(c - du + dw);
                    for (int i = 0; i < 4; i++) { _n.Add(rot * n); }
                    _uv.Add(new Vector2(0, 0)); _uv.Add(new Vector2(1, 0)); _uv.Add(new Vector2(1, 1)); _uv.Add(new Vector2(0, 1));
                    _t.Add(b); _t.Add(b + 1); _t.Add(b + 2);
                    _t.Add(b); _t.Add(b + 2); _t.Add(b + 3);
                }
            }

            public void Cyl(Vector3 centre, float radius, float height, int sides)
            {
                for (int i = 0; i < sides; i++)
                {
                    float a0 = Mathf.PI * 2f * i / sides;
                    float a1 = Mathf.PI * 2f * (i + 1) / sides;
                    Vector3 p0 = new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius);
                    Vector3 p1 = new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius);
                    Vector3 n = (p0 + p1).normalized;
                    int b = _v.Count;
                    Vector3 up = Vector3.up * height * 0.5f;
                    _v.Add(centre + p0 - up); _v.Add(centre + p1 - up); _v.Add(centre + p1 + up); _v.Add(centre + p0 + up);
                    for (int k = 0; k < 4; k++) _n.Add(n);
                    _uv.Add(new Vector2(0, 0)); _uv.Add(new Vector2(1, 0)); _uv.Add(new Vector2(1, 1)); _uv.Add(new Vector2(0, 1));
                    _t.Add(b); _t.Add(b + 1); _t.Add(b + 2);
                    _t.Add(b); _t.Add(b + 2); _t.Add(b + 3);
                }
            }

            public Mesh Build(string name)
            {
                var m = new Mesh { name = name };
                m.SetVertices(_v); m.SetNormals(_n); m.SetUVs(0, _uv); m.SetTriangles(_t, 0);
                m.RecalculateBounds();
                return m;
            }
        }

        // one railing: posts, verticals, top and mid rail, brackets - 13 boxes, 156 tris
        static Mesh BuildRailing()
        {
            var b = new MeshBuilder();
            float w = 1.6f, h = 0.95f;
            b.Box(new Vector3(0f, h, 0f), new Vector3(w, 0.05f, 0.05f));            // top rail
            b.Box(new Vector3(0f, h * 0.55f, 0f), new Vector3(w, 0.03f, 0.03f));    // mid rail
            b.Box(new Vector3(0f, 0.04f, 0f), new Vector3(w, 0.04f, 0.04f));        // bottom rail
            for (int i = 0; i <= 8; i++)
            {
                float x = -w * 0.5f + w * i / 8f;
                b.Box(new Vector3(x, h * 0.5f, 0f), new Vector3(0.022f, h, 0.022f));
            }
            b.Box(new Vector3(-w * 0.5f, 0.05f, -0.18f), new Vector3(0.04f, 0.04f, 0.36f));  // bracket
            b.Box(new Vector3(w * 0.5f, 0.05f, -0.18f), new Vector3(0.04f, 0.04f, 0.36f));
            return b.Build("KitRailing");
        }

        static Mesh BuildDish()
        {
            var b = new MeshBuilder();
            b.Box(new Vector3(0f, -0.25f, 0f), new Vector3(0.05f, 0.5f, 0.05f));   // mast
            b.Cyl(new Vector3(0f, 0.12f, 0f), 0.34f, 0.10f, 12);                    // dish body
            b.Box(new Vector3(0f, 0.10f, 0.22f), new Vector3(0.04f, 0.04f, 0.30f)); // arm
            return b.Build("KitDish");
        }

        static Mesh BuildTank()
        {
            var b = new MeshBuilder();
            b.Cyl(new Vector3(0f, 0.45f, 0f), 0.42f, 0.9f, 12);
            b.Cyl(new Vector3(0f, 0.93f, 0f), 0.44f, 0.06f, 12);
            b.Box(new Vector3(0.36f, 0.30f, 0f), new Vector3(0.06f, 0.6f, 0.06f));
            return b.Build("KitTank");
        }

        static Mesh BuildAntenna()
        {
            var b = new MeshBuilder();
            b.Box(new Vector3(0f, 1.1f, 0f), new Vector3(0.04f, 2.2f, 0.04f));
            for (int i = 0; i < 3; i++)
                b.Box(new Vector3(0f, 1.5f + i * 0.35f, 0f), new Vector3(0.5f - i * 0.1f, 0.02f, 0.02f));
            return b.Build("KitAntenna");
        }

        static Mesh BuildRebar()
        {
            var b = new MeshBuilder();
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1f : 1f) * 0.05f;
                float z = (i < 2 ? -1f : 1f) * 0.05f;
                b.Box(new Vector3(x, 0.25f, z), new Vector3(0.025f, 0.5f, 0.025f), Quaternion.Euler(i * 4f, 0f, i * 3f));
            }
            return b.Build("KitRebar");
        }

        static Mesh BuildLaundry()
        {
            var b = new MeshBuilder();
            b.Box(new Vector3(0f, 0f, 0f), new Vector3(2.4f, 0.015f, 0.015f));
            for (int i = 0; i < 3; i++)
                b.Box(new Vector3(-0.7f + i * 0.7f, -0.32f, 0f), new Vector3(0.44f, 0.6f, 0.02f));
            return b.Build("KitLaundry");
        }


        // ---------------------------------------------------------------- overhead
        // Loose strands across the street, several to a crossing, badly bundled - the thing
        // the photograph has that nothing else in our build does.
        static Mesh BuildCrossing(System.Random rng)
        {
            var b = new MeshBuilder();
            int strands = 4 + rng.Next(3);
            for (int s = 0; s < strands; s++)
            {
                float y0 = 6.6f + (float)rng.NextDouble() * 1.6f;
                float sag = 0.5f + (float)rng.NextDouble() * 0.7f;
                float zOff = ((float)rng.NextDouble() - 0.5f) * 0.5f;
                int seg = 9;
                Vector3 prev = Vector3.zero;
                for (int i = 0; i <= seg; i++)
                {
                    float t = i / (float)seg;
                    float x = -World.FacadeX + t * World.FacadeX * 2f;
                    float y = y0 - Mathf.Sin(t * Mathf.PI) * sag;
                    var p = new Vector3(x, y, zOff);
                    if (i > 0)
                    {
                        Vector3 mid = (prev + p) * 0.5f;
                        Vector3 d = p - prev;
                        float len = d.magnitude;
                        var rot = Quaternion.LookRotation(d.normalized, Vector3.up);
                        b.Box(mid, new Vector3(0.035f, 0.035f, len), rot);
                    }
                    prev = p;
                }
            }
            return b.Build("KitCables");
        }

        public static int BuildCables(Transform parent)
        {
            var rng = new System.Random(5150);
            var group = new GameObject("Cables").transform;
            group.SetParent(parent, false);
            int n = 0;
            for (float z = World.ZMin + 8f; z < World.ZMax - 8f; z += 11f + (float)rng.NextDouble() * 6f)
            {
                var go = new GameObject("cables");
                go.transform.SetParent(group, false);
                go.transform.localPosition = new Vector3(0f, 0f, z);
                go.AddComponent<MeshFilter>().sharedMesh = BuildCrossing(rng);
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = Iron;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                n++;
            }
            Debug.Log("[L7it] EnvArtKit cable crossings: " + n);
            return n;
        }

        // ---------------------------------------------------------------- placement
        static GameObject Place(Transform parent, Mesh mesh, Material mat, Vector3 pos, float yaw, float scale, bool shadows)
        {
            var go = new GameObject(mesh.name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = new Vector3(scale, scale, scale);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            go.AddComponent<KitCull>().Radius = CullDistance * scale;
            return go;
        }

        // balconies: the railing sits on the slab edge, both sides of the street, three floor
        // heights, every few metres. This is the thing that makes a facade read as built.
        static int PlaceRailings(Transform parent)
        {
            int n = 0;
            var rng = new System.Random(33);
            float[] heights = { 3.9f + 3.15f, 3.9f + 3.15f * 2f, 3.9f + 3.15f * 3f };
            for (float z = World.ZMin + 6f; z < World.ZMax - 6f; z += 4.2f)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    if (rng.NextDouble() < 0.35) continue;
                    float h = heights[rng.Next(heights.Length)];
                    float x = s * (World.FacadeX - 0.62f);
                    // slab under the railing, then the railing on its edge
                    B.Box(parent, Mats.Flat("KitSlab", new Color(0.84f, 0.82f, 0.77f), 0.15f, 0f),
                          new Vector3(s * (World.FacadeX - 0.5f), h, z), new Vector3(1.1f, 0.10f, 2.2f));
                    Place(parent, Railing, Iron, new Vector3(s * (World.FacadeX - 1.0f), h + 0.05f, z),
                          s > 0 ? 90f : -90f, 1f + (float)rng.NextDouble() * 0.15f, true);
                    n++;
                }
            }
            return n;
        }

        // rooftops: dishes, tanks, antennae along the parapet line, plus rebar stubs and
        // laundry. Heights follow the plot module the world uses, so they land on parapets.
        static int PlaceRooftop(Transform parent)
        {
            int n = 0;
            var rng = new System.Random(77);
            float[] heights = { 7.8f, 10.95f, 14.1f, 17.25f, 20.4f };
            for (float z = World.ZMin + 5f; z < World.ZMax - 5f; z += 3.6f)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    float h = heights[rng.Next(heights.Length)] + 0.75f;
                    float x = s * (World.FacadeX + 1.6f);
                    double k = rng.NextDouble();
                    if (k < 0.30)
                        Place(parent, Dish, Galv, new Vector3(x - s * 0.4f, h + 0.6f, z), s > 0 ? 250f : 290f, 0.9f + (float)rng.NextDouble() * 0.4f, false);
                    else if (k < 0.50)
                        Place(parent, Tank, Plaster, new Vector3(x, h + 0.45f, z), (float)rng.NextDouble() * 360f, 1f, false);
                    else if (k < 0.72)
                        Place(parent, Antenna, Galv, new Vector3(x, h + 1.1f, z), (float)rng.NextDouble() * 360f, 1f, false);
                    else if (k < 0.86)
                        Place(parent, Rebar, Galv, new Vector3(x - s * 0.2f, h + 0.25f, z), (float)rng.NextDouble() * 360f, 1f, false);
                    else
                        Place(parent, Laundry, Plaster, new Vector3(s * (World.FacadeX - 1.2f), h - 1.6f, z), 0f, 1f, false);
                    n++;
                }
            }
            return n;
        }
    }

    // A prop that switches itself off past the cull distance. One comparison per prop per
    // frame is cheaper than the draw call it saves.
    public class KitCull : MonoBehaviour
    {
        public float Radius = 40f;
        Renderer _r;
        float _next;
        static Transform _cam;

        void Awake()
        {
            _r = GetComponent<Renderer>();
        }

        void Update()
        {
            if (_r == null) return;
            if (Time.time < _next) return;
            _next = Time.time + 0.2f;
            if (_cam == null && Camera.main != null) _cam = Camera.main.transform;
            if (_cam == null) return;
            float d = Vector3.Distance(_cam.position, transform.position);
            bool on = d < Radius;
            if (_r.enabled != on) _r.enabled = on;
        }
    }
}
