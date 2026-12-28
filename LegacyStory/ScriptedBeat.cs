using System.Collections.Generic;
using UnityEngine;

namespace L7it
{
    // The scenes the story agent wrote need specific, timed performances that no stock clip has:
    // Larbi never looking at Oued until the question, Fatima holding out the flower, the baker lifting
    // his head when Oued says "je voudrais". Each is a short timeline over the humanoid rig - head
    // direction, spine lean, a hand that holds or offers - eased in and out, so it reads as intention
    // rather than a pose switch.
    [RequireComponent(typeof(Animator))]
    public class ScriptedBeat : MonoBehaviour
    {
        class Step
        {
            public float Dur = 1f;
            public float Yaw, Pitch;       // head direction, degrees from the body forward
            public float Lean;             // spine lean forward, degrees
            public float HandWeight;       // right hand IK
            public Vector3 Hand;           // right hand target, local to the character
            public float OfferWeight;      // left hand IK
            public Vector3 Offer;          // left hand target, local to the character
            public float LookWeight = 1f;
        }

        readonly List<Step> _steps = new List<Step>();
        int _index;
        float _t;
        bool _playing;

        Animator _anim;
        float _yaw, _pitch, _lean, _handW, _offerW;
        Vector3 _handPos, _offerPos;
        float _lookW;
        bool _hasHead;

        void Awake()
        {
            _anim = GetComponent<Animator>();
            _hasHead = _anim != null && _anim.isHuman;
        }

        public bool Playing { get { return _playing; } }

        public void Play(string beat, Transform worldTarget)
        {
            if (!_hasHead) return;
            _steps.Clear();
            Build(beat, worldTarget);
            _index = 0;
            _t = 0f;
            _playing = _steps.Count > 0;
        }

        public void Stop()
        {
            _playing = false;
            _steps.Clear();
        }

        static Step S(float dur, float yaw, float pitch, float lean, float handW, float offerW, float lookW)
        {
            var s = new Step();
            s.Dur = dur; s.Yaw = yaw; s.Pitch = pitch; s.Lean = lean;
            s.HandWeight = handW; s.OfferWeight = offerW; s.LookWeight = lookW;
            s.Hand = new Vector3(-0.18f, 1.15f, 0.34f);   // dossier held at the chest, never lowered
            s.Offer = new Vector3(0.22f, 1.05f, 0.42f);   // flower held out
            return s;
        }

        void Build(string beat, Transform target)
        {
            switch (beat)
            {
                // Larbi: never sits, never lowers the dossier, never looks at Oued until the question.
                case "larbi_stand":
                    _steps.Add(S(1.2f, 0f, -4f, 3f, 1f, 0f, 0.9f));
                    _steps.Add(S(2.0f, -8f, -2f, 4f, 1f, 0f, 0.9f));
                    break;
                case "larbi_look_chairs":
                    _steps.Add(S(1.4f, -32f, 6f, 4f, 1f, 0f, 1f));
                    _steps.Add(S(2.2f, -34f, 4f, 4f, 1f, 0f, 1f));
                    _steps.Add(S(1.4f, -4f, -2f, 3f, 1f, 0f, 0.9f));
                    break;
                case "larbi_look_board":
                    _steps.Add(S(1.6f, 22f, 12f, 2f, 1f, 0f, 1f));
                    _steps.Add(S(3.0f, 24f, 10f, 2f, 1f, 0f, 1f));
                    _steps.Add(S(1.4f, 0f, -2f, 3f, 1f, 0f, 0.9f));
                    break;
                case "larbi_look_map":
                    _steps.Add(S(1.6f, -46f, 8f, 3f, 1f, 0f, 1f));
                    _steps.Add(S(3.4f, -48f, 6f, 3f, 1f, 0f, 1f));
                    _steps.Add(S(1.6f, 0f, -2f, 3f, 1f, 0f, 0.9f));
                    break;
                // The whole scene: the head comes round to Oued for the first time, and stays.
                case "larbi_turn_to_player":
                    _steps.Add(S(1.8f, 0f, -6f, 4f, 1f, 0f, 0.9f));
                    _steps.Add(S(6.0f, 0f, 0f, 0f, 1f, 0f, 1f));
                    break;

                // Fatima: seated, wiping, the shrug, and holding the flower out.
                case "fatima_seated_wiping":
                    _steps.Add(S(1.0f, -10f, -8f, 12f, 0f, 0f, 0.7f));
                    _steps.Add(S(1.6f, -14f, -10f, 16f, 0f, 0f, 0.6f));
                    _steps.Add(S(1.2f, -8f, -6f, 12f, 0f, 0f, 0.7f));
                    break;
                case "fatima_shrug":
                    _steps.Add(S(0.5f, 0f, 4f, 0f, 0f, 0f, 0.9f));
                    _steps.Add(S(0.9f, 0f, 2f, -3f, 0f, 0f, 0.8f));
                    _steps.Add(S(0.6f, 0f, 0f, 1f, 0f, 0f, 0.9f));
                    break;
                case "fatima_offer_flower":
                    _steps.Add(S(0.9f, 0f, -4f, 4f, 0f, 1f, 1f));
                    _steps.Add(S(2.4f, 0f, -2f, 6f, 0f, 1f, 1f));
                    _steps.Add(S(1.2f, 0f, 0f, 2f, 0f, 0.3f, 0.9f));
                    break;

                // The baker lifts his head: the only reward scene 3 has.
                case "baker_lift_head":
                    _steps.Add(S(0.8f, 0f, -12f, 10f, 0f, 0f, 0.8f));
                    _steps.Add(S(1.6f, 0f, 2f, 2f, 0f, 0f, 1f));
                    _steps.Add(S(2.0f, 0f, 4f, 0f, 0f, 0f, 1f));
                    break;
            }
        }

        void Update()
        {
            if (!_playing) return;
            var step = _steps[_index];
            _t += Time.deltaTime;
            float k = step.Dur > 0.01f ? Mathf.Clamp01(_t / step.Dur) : 1f;
            float ease = k * k * (3f - 2f * k);

            _yaw = Mathf.Lerp(_yaw, step.Yaw, ease * 0.35f);
            _pitch = Mathf.Lerp(_pitch, step.Pitch, ease * 0.35f);
            _lean = Mathf.Lerp(_lean, step.Lean, ease * 0.35f);
            _lookW = Mathf.Lerp(_lookW, step.LookWeight, ease * 0.35f);
            _handW = Mathf.Lerp(_handW, step.HandWeight, ease * 0.35f);
            _offerW = Mathf.Lerp(_offerW, step.OfferWeight, ease * 0.35f);
            _handPos = Vector3.Lerp(_handPos, transform.TransformPoint(step.Hand), ease * 0.35f);
            _offerPos = Vector3.Lerp(_offerPos, transform.TransformPoint(step.Offer), ease * 0.35f);

            if (k >= 1f)
            {
                _index++;
                _t = 0f;
                if (_index >= _steps.Count) { _playing = false; _index = 0; }
            }
        }

        void OnAnimatorIK(int layerIndex)
        {
            if (!_hasHead) return;

            var fwd = transform.forward;
            var dir = Quaternion.Euler(_pitch, _yaw, 0f) * fwd;
            _anim.SetLookAtPosition(transform.position + Vector3.up * 1.5f + dir * 6f);
            _anim.SetLookAtWeight(Mathf.Clamp01(_lookW), 0.15f, 0.85f, 0.9f, 0.7f);

            if (_handW > 0.01f)
            {
                _anim.SetIKPositionWeight(AvatarIKGoal.RightHand, Mathf.Clamp01(_handW));
                _anim.SetIKRotationWeight(AvatarIKGoal.RightHand, Mathf.Clamp01(_handW) * 0.5f);
                _anim.SetIKPosition(AvatarIKGoal.RightHand, _handPos);
            }
            if (_offerW > 0.01f)
            {
                _anim.SetIKPositionWeight(AvatarIKGoal.LeftHand, Mathf.Clamp01(_offerW));
                _anim.SetIKRotationWeight(AvatarIKGoal.LeftHand, Mathf.Clamp01(_offerW) * 0.5f);
                _anim.SetIKPosition(AvatarIKGoal.LeftHand, _offerPos);
            }
        }
    }
}
