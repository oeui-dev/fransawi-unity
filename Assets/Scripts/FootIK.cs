using UnityEngine;

namespace L7it
{
    // Feet land where the ground is. The clips are in place and the street has pavements, kerbs and
    // a cambered road, so without this the cast walks through the kerb and floats over the flat.
    // Two-bone humanoid IK per foot, plus a pelvis drop so a lower foot can actually reach: that
    // drop is what gives the walk its weight.
    //
    // The log line is the diagnostic for every foot problem in the game, so it carries more than the
    // IK state: it also reports where the two feet actually are in the body's own frame. That is what
    // tells a crossed-leg pose apart from a slide, and it is the number that used to take a zoomed
    // frame and a guess.
    [RequireComponent(typeof(Animator))]
    public class FootIK : MonoBehaviour
    {
        public float AnkleHeight = 0.085f;
        public float MaxStep = 0.42f;
        // A hit is only the foot's ground if it is near the foot. A ray can find a surface most of a
        // metre below the sole - the road under a lifted body, a prop, a step - and chasing that folds
        // the character. Anything further than MaxReach away is not this foot's ground.
        public float MaxReach = 0.30f;
        // The pelvis may crouch, it may not fold. 42 cm on a 1.7 m body is a collapse, not a step.
        public float PelvisDrop = 0.18f;
        public int LastRejected;
        public float CullDistance = 60f;   // the capture camera often stands well back: 26 m culled the whole cast
        public LayerMask GroundMask = ~0;
        public float FallbackGroundY = float.NaN;   // set from the spawner's ground; NaN means "use the root"
        public int LastHitCount;
        public bool LastCrossed;

        public float LogFirstFrame = 60f;           // one early line per character
        public float LogEveryFrames = 300f;         // then one every ~5 s, so a late capture still has it

        static Camera _cam;

        Animator _anim;
        Transform _lFoot, _rFoot;
        float _hips;
        float _weight;
        int _frames;
        bool _saidUnavailable;

        void Awake()
        {
            _anim = GetComponent<Animator>();
            if (float.IsNaN(FallbackGroundY))
            {
                // The root of these bodies sits at the hips, so the root is never the ground. The
                // spawner already knows the ground height, and FootPlant carries it.
                var plant = GetComponent<FootPlant>();
                FallbackGroundY = plant != null ? plant.GroundY : transform.position.y;
            }
            if (_anim != null && _anim.isHuman)
            {
                _lFoot = _anim.GetBoneTransform(HumanBodyBones.LeftFoot);
                _rFoot = _anim.GetBoneTransform(HumanBodyBones.RightFoot);
            }
        }

        bool Ready()
        {
            if (_anim == null || _lFoot == null || _rFoot == null || !_anim.isHuman) return false;
            if (_cam == null) _cam = Camera.main;
            if (_cam != null && (_cam.transform.position - transform.position).sqrMagnitude > CullDistance * CullDistance) return false;
            return true;
        }

        void OnAnimatorIK(int layerIndex)
        {
            _frames++;

            if (!Ready())
            {
                _weight = 0f;
                _hips = 0f;
                // Say it once, so a missing footik line means "FootIK is not on this body" rather than
                // "it is here and culled", which are two very different repairs.
                if (!_saidUnavailable)
                {
                    _saidUnavailable = true;
                    string why = _anim == null ? "no-animator"
                               : (!_anim.isHuman ? "not-humanoid"
                               : (_lFoot == null || _rFoot == null ? "no-foot-bones" : "culled"));
                    string dist = (_cam != null && why == "culled")
                                  ? " dist=" + Vector3.Distance(_cam.transform.position, transform.position).ToString("0.0")
                                  : "";
                    Debug.Log("[L7it] footik " + name + " state=unavailable reason=" + why + dist);
                }
                return;
            }

            _weight = Mathf.MoveTowards(_weight, 1f, Time.deltaTime * 5f);

            // Hits are counted for this frame only, so 0 means "no collider under either sole now",
            // not "no collider since the scene loaded".
            LastHitCount = 0;
            LastRejected = 0;
            float left, right;
            Solve(AvatarIKGoal.LeftFoot, _lFoot, out left);
            Solve(AvatarIKGoal.RightFoot, _rFoot, out right);

            // Both deltas are negative when a foot is above its ground: the pelvis has to come down
            // by the smaller of them so the lower foot can reach without lifting the other one.
            float want = Mathf.Min(0f, Mathf.Min(left, right));
            _hips = Mathf.Lerp(_hips, want, 0.30f);
            _hips = Mathf.Clamp(_hips, -PelvisDrop, 0f);

            var body = _anim.bodyPosition;
            body.y += _hips;
            _anim.bodyPosition = body;

            if (_frames == (int)LogFirstFrame || (_frames > (int)LogFirstFrame && (_frames % (int)LogEveryFrames) == 0))
                LogFeet(left, right);
        }

        void LogFeet(float left, float right)
        {
            // Body-local, so the sign means something: on a humanoid facing +Z the left foot sits at a
            // negative X. Left at a greater X than right means the legs are crossed at the ankles.
            var lp = transform.InverseTransformPoint(_lFoot.position);
            var rp = transform.InverseTransformPoint(_rFoot.position);
            LastCrossed = lp.x > rp.x;

            Debug.Log("[L7it] footik " + name
                      + " hips=" + _hips.ToString("0.000")
                      + " left=" + left.ToString("0.000") + " right=" + right.ToString("0.000")
                      + " weight=" + _weight.ToString("0.00")
                      + " rayhits=" + LastHitCount + " reject=" + LastRejected
                      + " fallbackY=" + FallbackGroundY.ToString("0.000")
                      + " feetLX=" + lp.x.ToString("0.000") + " feetRX=" + rp.x.ToString("0.000")
                      + " feetLY=" + lp.y.ToString("0.000") + " feetRY=" + rp.y.ToString("0.000")
                      + " sepX=" + Mathf.Abs(lp.x - rp.x).ToString("0.000")
                      + " crossed=" + LastCrossed
                      + " state=run");
        }

        void Solve(AvatarIKGoal goal, Transform foot, out float delta)
        {
            delta = 0f;
            var p = foot.position;
            var from = p + Vector3.up * 0.55f;
            RaycastHit hit;
            float groundY;
            bool hitGround = Physics.Raycast(from, Vector3.down, out hit, 1.5f, GroundMask, QueryTriggerInteraction.Ignore);
            if (hitGround)
            {
                // The surface has to be within reach of the sole to be this foot's ground. A body
                // lifted by something hanging below the soles puts the pavement half a metre away,
                // and following it down is what folded the cast.
                if (Mathf.Abs(p.y - hit.point.y) > MaxReach)
                {
                    LastRejected++;
                    hitGround = false;
                }
                else
                {
                    LastHitCount++;
                }
                groundY = hitGround ? hit.point.y : FallbackGroundY;
            }
            else
            {
                // No collider under the sole: fall back to the known ground height rather than doing
                // nothing silently, which is how a foot IK pass can look installed and be inert.
                groundY = FallbackGroundY;
            }

            float target = groundY + AnkleHeight;
            // A real hit may correct by a step; the fallback plane may only fine-tune, so a wrong
            // guess about the ground can never sink a character into the road.
            if (!hitGround)
            {
                // No collider under the sole: do nothing rather than guess. Guessing here sank feet
                // 5 cm into the road on the build that tried it. This stays inert and says so in the
                // log until the street has colliders.
                _anim.SetIKPositionWeight(goal, 0f);
                _anim.SetIKRotationWeight(goal, 0f);
                delta = 0f;
                return;
            }
            delta = Mathf.Clamp(target - p.y, -MaxStep, MaxStep);

            _anim.SetIKPositionWeight(goal, _weight);
            _anim.SetIKRotationWeight(goal, _weight * 0.6f);
            _anim.SetIKPosition(goal, new Vector3(p.x, p.y + delta, p.z));
            var normal = hitGround ? hit.normal : Vector3.up;
            _anim.SetIKRotation(goal, Quaternion.FromToRotation(Vector3.up, normal) * foot.rotation);
        }
    }
}
