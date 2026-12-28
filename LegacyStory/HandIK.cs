using UnityEngine;

namespace L7it
{
    // A hand that holds a thing: the dossier Larbi never lowers, the flower Fatima holds out, the tea
    // glass, the basket handle, the door handle. The prop carries a marker transform; the hand follows
    // it, with rotation aligned so fingers wrap the handle rather than clipping through it.
    [RequireComponent(typeof(Animator))]
    public class HandIK : MonoBehaviour
    {
        public Transform RightTarget;
        public Transform LeftTarget;
        public float RightWeight = 1f;
        public float LeftWeight = 1f;
        public float BlendSpeed = 6f;

        Animator _anim;
        float _rw, _lw;
        bool _ready;

        void Awake()
        {
            _anim = GetComponent<Animator>();
            _ready = _anim != null && _anim.isHuman;
        }

        public void Hold(bool right, Transform target, float weight)
        {
            if (right) { RightTarget = target; RightWeight = weight; }
            else { LeftTarget = target; LeftWeight = weight; }
        }

        void OnAnimatorIK(int layerIndex)
        {
            if (!_ready) return;
            float dt = Time.deltaTime;

            _rw = Mathf.MoveTowards(_rw, RightTarget != null ? Mathf.Clamp01(RightWeight) : 0f, dt * BlendSpeed);
            _lw = Mathf.MoveTowards(_lw, LeftTarget != null ? Mathf.Clamp01(LeftWeight) : 0f, dt * BlendSpeed);

            if (_rw > 0.001f)
            {
                _anim.SetIKPositionWeight(AvatarIKGoal.RightHand, _rw);
                _anim.SetIKRotationWeight(AvatarIKGoal.RightHand, _rw);
                _anim.SetIKPosition(AvatarIKGoal.RightHand, RightTarget.position);
                _anim.SetIKRotation(AvatarIKGoal.RightHand, RightTarget.rotation);
            }
            if (_lw > 0.001f)
            {
                _anim.SetIKPositionWeight(AvatarIKGoal.LeftHand, _lw);
                _anim.SetIKRotationWeight(AvatarIKGoal.LeftHand, _lw);
                _anim.SetIKPosition(AvatarIKGoal.LeftHand, LeftTarget.position);
                _anim.SetIKRotation(AvatarIKGoal.LeftHand, LeftTarget.rotation);
            }
        }
    }
}
