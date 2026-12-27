using UnityEngine;

namespace L7it
{
    // The CC0 animation pack has no standing idle: its only clip with "idle" in the name is a swim
    // tread, so at rest the cast holds a swimmer's arms out to the sides. Until there is a real idle
    // clip, this puts the arms and legs down by aiming the bones themselves, and lets go the moment
    // the character moves so the walk clip owns the skeleton again.
    //
    // Bones are reached through the humanoid avatar rather than by name, because the naming differs
    // between the body pack and the animation pack.
    public class IdlePose : MonoBehaviour
    {
        public bool Applied;

        Animator _anim;
        bool _hasSpeed;
        int _frames;

        void LateUpdate()
        {
            if (_anim == null)
            {
                _anim = GetComponentInChildren<Animator>();
                if (_anim == null) return;
                var ps = _anim.parameters;
                for (int i = 0; i < ps.Length; i++)
                    if (ps[i].name == "speed") { _hasSpeed = true; break; }
            }

            if (++_frames < 6) return;

            // Moving: the walk clip is in charge, leave it alone.
            if (_hasSpeed && _anim.GetFloat("speed") > 0.12f)
            {
                Applied = false;
                return;
            }

            Apply();
            Applied = true;
        }

        public void Apply()
        {
            if (_anim == null) return;
            if (!_anim.isHuman) return;

            Aim(HumanBodyBones.LeftUpperArm, new Vector3(0.30f, -0.94f, 0.10f));
            Aim(HumanBodyBones.RightUpperArm, new Vector3(-0.30f, -0.94f, 0.10f));
            Aim(HumanBodyBones.LeftLowerArm, new Vector3(0.18f, -0.90f, 0.38f));
            Aim(HumanBodyBones.RightLowerArm, new Vector3(-0.18f, -0.90f, 0.38f));
            Aim(HumanBodyBones.LeftUpperLeg, new Vector3(0.06f, -0.99f, 0.05f));
            Aim(HumanBodyBones.RightUpperLeg, new Vector3(-0.06f, -0.99f, 0.05f));
        }

        // Rotate a bone in world space so the direction toward its child points at a target.
        void Aim(HumanBodyBones which, Vector3 targetDir)
        {
            var bone = _anim.GetBoneTransform(which);
            if (bone == null || bone.childCount == 0) return;

            var child = bone.GetChild(0);
            var dir = child.position - bone.position;
            if (dir.sqrMagnitude < 0.0001f) return;

            var delta = Quaternion.FromToRotation(dir.normalized, targetDir.normalized);
            bone.rotation = delta * bone.rotation;
        }
    }
}
