using UnityEngine;

namespace L7it
{
    // Head and eyes lead the body. The mesh has no blendshape face yet, so this does what a rig can
    // do today: look-at on the humanoid (head, and eyes if the rig has eye bones), a gaze that drifts
    // in small saccades instead of freezing, and a blink that closes whatever eye geometry the
    // character artist ships. When a head with shapes arrives, LipSync takes over the mouth and this
    // keeps the eyes and the head.
    [RequireComponent(typeof(Animator))]
    public class FaceRig : MonoBehaviour
    {
        public Transform LookTarget;
        public float LookRange = 9f;
        public float LookWeight = 1f;
        public float BlinkIntervalMin = 2.4f;
        public float BlinkIntervalMax = 6.5f;
        public float BlinkTime = 0.09f;

        static Camera _cam;

        Animator _anim;
        bool _ready;
        Transform[] _eyes = new Transform[0];
        Vector3[] _eyeScale = new Vector3[0];
        float _blinkNext, _blinkLeft;
        Vector3 _gazeOffset;
        float _saccadeT, _saccadeNext;
        float _seed;

        void Awake()
        {
            _anim = GetComponent<Animator>();
            _seed = Random.value;
            _blinkNext = Random.Range(BlinkIntervalMin, BlinkIntervalMax);
            _saccadeNext = 0.6f;

            var found = new System.Collections.Generic.List<Transform>();
            foreach (var t in GetComponentsInChildren<Transform>())
            {
                string n = t.name.ToLowerInvariant();
                if (n.Contains("eye") && !n.Contains("eyebrow")) found.Add(t);
            }
            _eyes = found.ToArray();
            _eyeScale = new Vector3[_eyes.Length];
            for (int i = 0; i < _eyes.Length; i++) _eyeScale[i] = _eyes[i].localScale;

            _ready = _anim != null && _anim.isHuman;
        }

        void Update()
        {
            float dt = Time.deltaTime;

            _blinkNext -= dt;
            if (_blinkNext <= 0f && _blinkLeft <= 0f)
            {
                _blinkLeft = BlinkTime;
                _blinkNext = Random.Range(BlinkIntervalMin, BlinkIntervalMax);
                if (Random.value < 0.18f) _blinkNext = 0.22f;   // the second blink of a double blink
            }
            if (_blinkLeft > 0f)
            {
                _blinkLeft -= dt;
                float k = Mathf.Clamp01(_blinkLeft / BlinkTime);
                float close = Mathf.Sin(k * Mathf.PI);
                for (int i = 0; i < _eyes.Length; i++)
                {
                    if (_eyes[i] == null) continue;
                    var s = _eyeScale[i];
                    _eyes[i].localScale = new Vector3(s.x, s.y * (1f - 0.88f * close), s.z);
                }
            }

            _saccadeT += dt;
            if (_saccadeT >= _saccadeNext)
            {
                _saccadeT = 0f;
                _saccadeNext = Random.Range(0.5f, 1.8f);
                _gazeOffset = new Vector3(Random.Range(-0.09f, 0.09f), Random.Range(-0.05f, 0.05f), Random.Range(-0.09f, 0.09f));
            }
        }

        void OnAnimatorIK(int layerIndex)
        {
            if (!_ready) return;

            Vector3 pos;
            float weight;
            if (LookTarget != null)
            {
                pos = LookTarget.position;
                weight = 1f;
            }
            else
            {
                if (_cam == null) _cam = Camera.main;
                if (_cam == null) return;
                float d = Vector3.Distance(_cam.transform.position, transform.position);
                if (d > LookRange) { _anim.SetLookAtWeight(0f); return; }
                pos = _cam.transform.position;
                weight = Mathf.Clamp01(1f - d / LookRange) * 0.8f;
            }

            _anim.SetLookAtPosition(pos + _gazeOffset);
            _anim.SetLookAtWeight(weight * LookWeight, 0.20f, 0.55f, 0.85f, 0.6f);
        }

        // The dialogue system calls this so a character looks at whoever is talking, and away again
        // when the line is over. Passing null goes back to looking at the player.
        public void LookAt(Transform t) { LookTarget = t; }
    }
}
