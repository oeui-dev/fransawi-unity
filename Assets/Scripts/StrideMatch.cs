using UnityEngine;

namespace L7it
{
    // A 1.333 s walk cycle is authored for about 1.45 m/s. The player walks at 2.2 and runs at 5.4,
    // and the clips were playing at 1x, which is exactly why the feet skated. This ties playback
    // rate to real ground speed, and gives every character its own idle phase so the street is not
    // a chorus line of identical breathing.
    public class StrideMatch : MonoBehaviour
    {
        public float WalkMetresPerSecond = 1.45f;
        public float RunMetresPerSecond = 4.4f;

        Animator _anim;
        bool _hasRun, _hasMoveX, _hasMoveZ;
        Vector3 _last;
        float _v;
        float _age;
        bool _offset;
        float _phase;

        void Awake()
        {
            _anim = GetComponent<Animator>();
            _phase = Random.value;
            _last = transform.position;
            if (_anim != null)
            {
                var ps = _anim.parameters;
                for (int i = 0; i < ps.Length; i++)
                {
                    if (ps[i].name == "run") _hasRun = true;
                    if (ps[i].name == "moveX") _hasMoveX = true;
                    if (ps[i].name == "moveZ") _hasMoveZ = true;
                }
            }
        }

        void Update()
        {
            if (_anim == null || !_anim.isActiveAndEnabled) return;

            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            var p = transform.position;
            var delta = p - _last;
            _v = Mathf.Lerp(_v, delta.magnitude / dt, 0.20f);
            _last = p;
            _age += dt;

            if (!_offset && _age > 0.25f)
            {
                _offset = true;
                var st = _anim.GetCurrentAnimatorStateInfo(0);
                if (st.length > 0.10f)
                {
                    _anim.Play(st.fullPathHash, 0, _phase);
                }
            }

            // Direction of travel in the body's own frame: that is what turns a walk clip into eight
            // directions - forward, back, and the two strafes - once those clips exist.
            if (_hasMoveX || _hasMoveZ)
            {
                var local = transform.InverseTransformDirection(delta / dt);
                float scale = Mathf.Max(0.35f, _v);
                if (_hasMoveX) _anim.SetFloat("moveX", Mathf.Clamp(local.x / scale, -1f, 1f));
                if (_hasMoveZ) _anim.SetFloat("moveZ", Mathf.Clamp(local.z / scale, -1f, 1f));
            }

            float target = 1f;
            if (_v > 0.25f)
            {
                bool run = _hasRun && _anim.GetBool("run");
                float reference = run ? RunMetresPerSecond : WalkMetresPerSecond;
                target = Mathf.Clamp(_v / reference, 0.65f, 1.70f);
            }
            _anim.speed = Mathf.Lerp(_anim.speed, target, 0.12f);
        }
    }
}
