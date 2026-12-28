using UnityEngine;

namespace L7it
{
    // The street crowd: ordinary people with eight different outfits, walking the pavement,
    // crossing at the crossings, and stopping now and then to look into a shop.
    //
    // It installs itself after the scene loads rather than being called from Bootstrap, because
    // Bootstrap is another agent's file and a crowd is not worth a merge conflict.
    public class PedestrianCrowd : MonoBehaviour
    {
        // The speed the walk clip was authored for, in metres per second. Foot sliding is the
        // difference between this number and how fast the body actually travels: a clip that
        // strides 1.25 m/s played on a body moving 1.0 m/s skates, and no amount of arm swing
        // hides it. Every walker moves at a multiple of this and plays its clip at the same
        // multiple, so stride and travel stay locked together. If the animation director authors
        // the clip at a different ground speed, change this one number and the whole crowd follows.
        public const float ClipGroundSpeed = 1.25f;

        // Ten walkers cycling eight outfits: the brief asks for eight, and the street already has
        // the seven residents Bootstrap spawns. More than this and the capture, which renders on
        // software GL, starts paying for skinned meshes nobody is looking at.
        // Eight walkers for eight outfits: every outfit the brief asks for appears exactly once,
        // and the capture on software GL is not asked to carry more skinned bodies than it must.
        // Zero switches the crowd off without touching anything else.
        public static int Count = 8;

        static PedestrianCrowd installed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (installed != null) return;
            var go = new GameObject("Crowd");
            Object.DontDestroyOnLoad(go);
            installed = go.AddComponent<PedestrianCrowd>();
        }

        void Start()
        {
            Spawn();
        }

        void Spawn()
        {
            var looks = Cast3D.Pedestrians;
            if (looks == null || looks.Length == 0) { Debug.LogWarning("[L7it] crowd: no pedestrian looks"); return; }

            var parent = new GameObject("Pedestrians").transform;
            int made = 0;
            for (int i = 0; i < Count; i++)
            {
                var look = looks[i % looks.Length];
                int side = (i % 2 == 0) ? -1 : 1;
                float z = Mathf.Lerp(-52f, 58f, (i + 0.5f) / Count) + Random.Range(-2.5f, 2.5f);
                var pos = new Vector3(side * (World.RoadHalf + 0.75f), World.SidewalkY, z);
                var go = Cast3D.Spawn(look, pos, side > 0 ? 180f : 0f);
                if (go == null) { Debug.LogWarning("[L7it] crowd: could not spawn " + look.id); continue; }
                go.transform.SetParent(parent, true);

                var w = go.AddComponent<CrowdWalker>();
                w.Side = side;
                w.Dir = Random.value > 0.5f ? 1 : -1;
                w.Anim = go.GetComponent<Animator>();
                w.Speed = ClipGroundSpeed * Random.Range(0.88f, 1.12f);
                made++;
            }
            Debug.Log("[L7it] crowd spawned=" + made + " outfits=" + looks.Length + " clipSpeed=" + ClipGroundSpeed);
        }
    }

    // One walker. Three states: along the pavement, across at a crossing, and stopped in front of
    // a shop. The yaw is smoothed rather than snapped, because a body that turns 180 degrees in one
    // frame reads as a sprite flip, not as a person turning round.
    public class CrowdWalker : MonoBehaviour
    {
        public float Speed = 1.25f;
        public int Side = -1;
        public int Dir = 1;
        public Animator Anim;

        public float MinZ = -54f;
        public float MaxZ = 60f;

        // The crossings. The street has none of its own yet, so they are placed where a derb would
        // have them: at the two ends of the visible stretch and in front of the centre.
        static readonly float[] Crossings = { -28f, 2f, 34f };

        const int Walk = 0, Cross = 1, Look = 2;

        int state = Walk;
        float stateTimer;
        float lookCooldown = 4f;
        float targetX;
        float yaw;

        void Start()
        {
            yaw = transform.eulerAngles.y;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            var p = transform.position;
            float targetYaw = yaw;

            if (state == Walk)
            {
                p.z += Dir * Speed * dt;
                if (p.z > MaxZ) Dir = -1;
                if (p.z < MinZ) Dir = 1;
                targetYaw = Dir > 0f ? 0f : 180f;

                lookCooldown -= dt;
                if (lookCooldown <= 0f && Random.value < 0.35f * dt)
                {
                    state = Look;
                    stateTimer = Random.Range(2.5f, 5.5f);
                    targetYaw = Side < 0 ? 270f : 90f;   // turn toward the shopfront
                }
                else if (Random.value < 0.25f * dt)
                {
                    float c = NearestCrossing(p.z);
                    if (Mathf.Abs(p.z - c) < 12f)
                    {
                        state = Cross;
                        targetX = -Side * (World.RoadHalf + 0.75f);
                        Debug.Log("[L7it] crowd crossing at z=" + c.ToString("F1"));
                    }
                }
            }
            else if (state == Cross)
            {
                float c = NearestCrossing(p.z);
                p.z = Mathf.MoveTowards(p.z, c, Speed * dt);
                p.x = Mathf.MoveTowards(p.x, targetX, Speed * dt);
                targetYaw = targetX < p.x ? 270f : 90f;
                if (Mathf.Abs(p.x - targetX) < 0.02f)
                {
                    Side = -Side;
                    state = Walk;
                }
            }
            else
            {
                stateTimer -= dt;
                if (stateTimer <= 0f)
                {
                    state = Walk;
                    lookCooldown = Random.Range(9f, 22f);
                }
            }

            transform.position = p;
            yaw = Mathf.MoveTowardsAngle(yaw, targetYaw, 220f * dt);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            if (Anim != null)
            {
                // 0.42 is the walk blend the rest of the street uses. Standing still sets 0 so the
                // idle takes over, and the clip's playback rate is tied to the travel speed so the
                // feet do not skate.
                Anim.SetFloat("speed", state == Look ? 0f : 0.42f);
                Anim.speed = state == Look ? 1f : Speed / PedestrianCrowd.ClipGroundSpeed;
            }
        }

        static float NearestCrossing(float z)
        {
            float best = Crossings[0];
            float d = Mathf.Abs(z - best);
            for (int i = 1; i < Crossings.Length; i++)
            {
                float dd = Mathf.Abs(z - Crossings[i]);
                if (dd < d) { d = dd; best = Crossings[i]; }
            }
            return best;
        }
    }
}
