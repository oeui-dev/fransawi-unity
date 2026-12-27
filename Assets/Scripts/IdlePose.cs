using UnityEngine;

namespace L7it
{
    // Last resort, and nothing more.
    //
    // While the pack's real standing idle was not reaching the build, the only clip whose name
    // contained "idle_loop" was a swim tread, so this forced the arms and legs down by aiming the
    // bones. Against a real Idle_Loop that same code is what made the cast look like it was
    // squatting, so it now switches itself off the moment the controller holds a real standing
    // idle, and it never touches the legs again.
    public class IdlePose : MonoBehaviour
    {
        public bool Applied;
        public bool Disabled;

        Animator _anim;
        bool _hasSpeed;
        bool _checked;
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

            if (!_checked) { _checked = true; Disabled = HasRealIdle(_anim); }
            if (Disabled) { Applied = false; return; }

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

        static bool HasRealIdle(Animator a)
        {
            if (a == null || a.runtimeAnimatorController == null) return false;
            var clips = a.runtimeAnimatorController.animationClips;
            if (clips == null) return false;
            for (int i = 0; i < clips.Length; i++)
            {
                var c = clips[i];
                if (c == null) continue;
                string n = c.name.ToLowerInvariant();
                if (n.Contains("idle") && !n.Contains("swim") && !n.Contains("crouch")
                    && !n.Contains("sitting") && !n.Contains("pistol") && c.length > 0.3f)
                    return true;
            }
            return false;
        }

        public void Apply()
        {
            if (_anim == null) return;
            if (!_anim.isHuman) return;

            // Arms hang. The old targets pointed both forearms forward and inward, which brought the two
            // hands together in front of the pelvis where they read as one lump and interpenetrated.
            Aim(HumanBodyBones.LeftUpperArm, new Vector3(0.16f, -0.98f, 0.04f));
            Aim(HumanBodyBones.RightUpperArm, new Vector3(-0.16f, -0.98f, 0.04f));
            Aim(HumanBodyBones.LeftLowerArm, new Vector3(0.10f, -0.97f, 0.10f));
            Aim(HumanBodyBones.RightLowerArm, new Vector3(-0.10f, -0.97f, 0.10f));

            // A bind-pose hand is a spread hand. Close the fingers so the hand reads relaxed.
            CurlFingers(25f);
        }

        // Three joints on each finger, found by name so it works on any rig that names them the usual way.
        void CurlFingers(float degrees)
        {
            var all = GetComponentsInChildren<Transform>();
            for (int i = 0; i < all.Length; i++)
            {
                string n = all[i].name.ToLowerInvariant();
                if (!(n.Contains("index") || n.Contains("middle") || n.Contains("ring")
                      || n.Contains("pinky") || n.Contains("thumb"))) continue;
                all[i].rotation = all[i].rotation * Quaternion.Euler(degrees, 0f, 0f);
            }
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
