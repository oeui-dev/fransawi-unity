using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace L7it
{
    public static class People
    {
        static GameObject _prefab;
        static RuntimeAnimatorController _ctrl;

        public static GameObject Spawn(Vector3 pos, float yaw, Color shirt, Color pants, Color cap)
        {
            if (_prefab == null) _prefab = Resources.Load<GameObject>("Models/Character/body");
            if (_prefab == null) { Debug.LogError("[L7it] character model missing at Resources/Models/Character/body"); return null; }

            var go = Object.Instantiate(_prefab);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.name = "Person";

            var baseMat = Resources.Load<Material>("Materials/Char");
            Material mat;
            if (baseMat != null) mat = new Material(baseMat);
            else { mat = new Material(Shader.Find("Standard")); mat.color = new Color(0.25f, 0.26f, 0.3f); }
            mat.SetColor("_ClothColor", shirt);
            mat.SetColor("_PantsColor", pants);
            mat.SetColor("_CapColor", cap);

            // GetComponentInChildren returns the FIRST skinned mesh, which in this FBX is the
            // eyebrows: 0.031 m tall. Every band below was therefore computed off a 3 cm box and
            // landed above the top of a 1.8 m head. Take the body, and take its height off the up
            // axis, because the mesh is Z-up and b.size.y is its depth.
            var smr = CharacterArt.MainBody(go);
            if (smr != null)
            {
                int up = CharacterArt.UpAxisFromTransform(smr);
                var b = smr.localBounds;
                float lo = b.min[up], hi = b.max[up];
                float rawH = hi - lo;
                if (rawH < 0.6f || rawH > 2.5f)
                    Debug.LogWarning("[L7it] body height " + rawH.ToString("F2") + " m on " + go.name
                                     + " with up axis " + up + " - the up axis is probably wrong");
                float h = Mathf.Clamp(rawH, 0.5f, 2.5f);
                float sole = -lo;
                var foot = go.GetComponent<CharacterFoot>();
                if (foot == null) foot = go.AddComponent<CharacterFoot>();
                foot.Offset = sole;              // the one writer for this body's sole
                go.transform.position = pos + Vector3.up * sole;
                var plant = go.AddComponent<FootPlant>();
                plant.GroundY = pos.y;
                mat.SetFloat("_PantsY", lo + 0.50f * h);
                mat.SetFloat("_CollarY", lo + 0.79f * h);
                mat.SetFloat("_CapY", lo + 0.925f * h);
                mat.SetFloat("_Radius", 0.16f * h);
                Debug.Log("[L7it] char bounds up=" + up + " " + lo.ToString("F2") + ".." + hi.ToString("F2")
                          + " h=" + h.ToString("F2") + " foot=" + sole.ToString("F3")
                          + " pants=" + (lo + 0.50f * h).ToString("F2")
                          + " collar=" + (lo + 0.79f * h).ToString("F2")
                          + " cap=" + (lo + 0.925f * h).ToString("F2"));
            }
            else
            {
                // No readable body. The painted clothing bands still have to exist, because the
                // three heights are only set inside the branch above: a null MainBody leaves them
                // at their shader defaults, the shirt and trouser bands collapse to nothing, and
                // the figure renders as bare skin. 08-cross-0 was a nude pedestrian in a public
                // crossing plate for exactly this reason, and nothing in the log said so.
                // The fallback is a 1.75 m adult, which is right for the crowd prefab, and the
                // error line names the instance so the next console points at the figure instead
                // of leaving it to be found in a plate.
                const float hf = 1.75f;
                mat.SetFloat("_PantsY", 0.50f * hf);
                mat.SetFloat("_CollarY", 0.79f * hf);
                mat.SetFloat("_CapY", 0.925f * hf);
                mat.SetFloat("_Radius", 0.16f * hf);
                Debug.LogError("[L7it] char bounds MISSING for " + go.name + " at "
                               + pos.x.ToString("F1") + "," + pos.y.ToString("F1") + "," + pos.z.ToString("F1")
                               + " - MainBody returned null, so the clothing bands are the 1.75 m fallback."
                               + " A figure with no char bounds line in this build is the one that renders nude.");
            }
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
            }

            if (_ctrl == null) _ctrl = Resources.Load<RuntimeAnimatorController>("Oued");
            var anim = go.GetComponent<Animator>();
            if (anim == null) anim = go.AddComponent<Animator>();
            if (_ctrl != null) anim.runtimeAnimatorController = _ctrl;
            else Debug.LogError("[L7it] animator controller missing at Resources/Oued");
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            Cast3D.YCheck("people", go, pos, go.GetComponent<FootPlant>());
            return go;
        }
    }

    public static class Cars
    {
        static readonly Dictionary<string, GameObject> Cache = new Dictionary<string, GameObject>();
        public static readonly Color[] Paints =
        {
            new Color(0.86f, 0.86f, 0.84f), new Color(0.72f, 0.12f, 0.10f),
            new Color(0.14f, 0.16f, 0.20f), new Color(0.30f, 0.36f, 0.42f),
            new Color(0.85f, 0.72f, 0.35f), new Color(0.55f, 0.57f, 0.55f),
        };

        public static GameObject Load(string name)
        {
            if (Cache.TryGetValue(name, out var g) && g != null) return g;
            g = Resources.Load<GameObject>("Models/Cars/" + name);
            if (g == null) { Debug.LogWarning("[L7it] car missing " + name); return null; }
            Cache[name] = g;
            return g;
        }

        public static GameObject Spawn(Transform parent, string name, Vector3 pos, float yaw, Color paint)
        {
            var prefab = Load(name);
            if (prefab == null) return null;
            var go = Object.Instantiate(prefab, parent);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            var body = Mats.Flat("CarPaint" + paint.ToString(), paint, 0.78f, 0.25f);
            var glass = Mats.Flat("CarGlass", new Color(0.07f, 0.09f, 0.11f), 0.92f, 0.4f);
            var tyre = Mats.Flat("CarTyre", new Color(0.045f, 0.045f, 0.05f), 0.18f, 0f);
            var lamp = Mats.Flat("CarLamp", new Color(0.85f, 0.85f, 0.78f), 0.9f, 0.2f);
            var red = Mats.Flat("CarLampRed", new Color(0.55f, 0.06f, 0.05f), 0.9f, 0.2f);

            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                string n = r.gameObject.name.ToLower();
                Material m = body;
                // The near wheel came out as a flat white disc: the mesh's name matched none of
                // these, so it fell through to the body paint. Rim names belong here too.
                if (n.Contains("wheel") || n.Contains("tyre") || n.Contains("tire") || n.Contains("rim")) m = tyre;
                else if (n.Contains("glass") || n.Contains("window")) m = glass;
                else if (n.Contains("head")) m = lamp;
                else if (n.Contains("tail") || n.Contains("backlight")) m = red;
                r.sharedMaterial = m;
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
            }
            // The model's pivot is not its wheels. Placed at the ground point it floats - wheels off
            // the kerb, nothing under the tyres - and that is what the red car in the plates shows.
            // Measure the car and put its lowest point on the ground instead of trusting the pivot.
            // Same fault as the orange plank in 05: a prop placed by its origin rather than its base.
            float lowest = float.MaxValue;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
                if (r.bounds.min.y < lowest) lowest = r.bounds.min.y;
            if (lowest < float.MaxValue && !float.IsNaN(lowest))
            {
                go.transform.position += new Vector3(0f, pos.y - lowest, 0f);
                Debug.Log("[L7it] car " + name + " grounded by " + (pos.y - lowest).ToString("F3") + " m");
            }
            return go;
        }

        public static void SpawnParked(Transform parent, string name, Vector3 pos, float yaw)
        {
            Spawn(parent, name, pos, yaw, Paints[Random.Range(0, Paints.Length)]);
        }
    }

    public class Pedestrian : MonoBehaviour
    {
        public float Speed = 1.1f;
        public float MinZ, MaxZ;
        public int Dir = 1;
        public Animator Anim;

        void Update()
        {
            var p = transform.position;
            p.z += Dir * Speed * Time.deltaTime;
            if (p.z > MaxZ) { Dir = -1; }
            if (p.z < MinZ) { Dir = 1; }
            transform.position = p;
            transform.rotation = Quaternion.Euler(0f, Dir > 0 ? 0f : 180f, 0f);
            if (Anim != null) Anim.SetFloat("speed", 0.42f);
        }
    }

    public class Traffic : MonoBehaviour
    {
        public float Speed = 4.2f;
        public float ZMin, ZMax;
        public int Dir = 1;
        public float Lane;

        void Update()
        {
            var p = transform.position;
            p.z += Dir * Speed * Time.deltaTime;
            if (Dir > 0 && p.z > ZMax) p.z = ZMin;
            if (Dir < 0 && p.z < ZMin) p.z = ZMax;
            p.x = Lane;
            transform.position = p;
            transform.rotation = Quaternion.Euler(0f, Dir > 0 ? 0f : 180f, 0f);
        }
    }

    public class Pigeon : MonoBehaviour
    {
        public Vector3 Home;
        public float Timer;
        public bool Flying;
        public Transform LeftWing, RightWing;
        public Transform Body;
        public float Flap;

        public void Scatter(Vector3 from)
        {
            if (Flying) return;
            Flying = true;
            Timer = 0f;
            var away = (transform.position - from);
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = Random.insideUnitSphere;
            away.Normalize();
            StartCoroutine(Fly(away));
        }

        System.Collections.IEnumerator Fly(Vector3 away)
        {
            var start = transform.position;
            var end = start + away * Random.Range(18f, 30f) + Vector3.up * Random.Range(9f, 16f);
            transform.rotation = Quaternion.LookRotation(away, Vector3.up);
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 0.55f;
                transform.position = Vector3.Lerp(start, end, t) + Vector3.up * Mathf.Sin(t * 3.1f) * 0.6f;
                Flap = Mathf.Sin(Time.time * 42f) * 55f;
                if (LeftWing != null) LeftWing.localRotation = Quaternion.Euler(0f, 0f, -Flap);
                if (RightWing != null) RightWing.localRotation = Quaternion.Euler(0f, 0f, Flap);
                yield return null;
            }
            Destroy(gameObject);
        }

        void Update()
        {
            if (Flying) return;
            // pecking idle
            if (Body != null)
            {
                float bob = Mathf.Sin(Time.time * 3.1f + Home.x) * 0.012f;
                Body.localPosition = new Vector3(0f, bob, 0f);
                Body.localRotation = Quaternion.Euler(Mathf.Max(0f, Mathf.Sin(Time.time * 1.7f + Home.z)) * 26f, 0f, 0f);
            }
            var player = Game.Player;
            if (player != null)
            {
                var d = player.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude < 3.6f) Scatter(player.transform.position);
            }
        }
    }
}
