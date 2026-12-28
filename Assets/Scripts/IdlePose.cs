using System.Collections.Generic;
using UnityEngine;

namespace L7it
{
    // Two separate jobs, and they are gated differently on purpose.
    //
    // Arms: last resort only. While the pack's real standing idle was not reaching the build, the only
    // clip whose name contained "idle_loop" was a swim tread, so this forced the arms down by aiming the
    // bones. Against a real Idle_Loop that same code made the cast look like it was squatting, so the
    // arm aiming switches itself off the moment the controller holds a real standing idle. It never
    // touches the legs.
    //
    // Hands: always. The rig's bind pose is a spread hand, and a clip that does not animate the fingers
    // leaves them exactly that way, which reads as a claw at gameplay distance and puts two spread hands
    // together into one pale knot at the waist. So the fingers get a relaxed curl whether or not the arm
    // layer is active, unless a playing clip is actually driving those bones, in which case this stays
    // out of the way.
    public class IdlePose : MonoBehaviour
    {
        public bool Applied;
        public bool Disabled;          // arm aiming off: the controller has a real standing idle
        public bool FingersAnimated;   // some clip drives finger bones: the curl backs off
        public float CurlDegrees = 25f;

        Animator _anim;
        bool _hasSpeed;
        bool _checked;
        int _frames;

        // Base rotation per finger bone, captured before we ever touched it, and the rotation we wrote
        // last frame so we can tell our own write from the animator's.
        readonly Dictionary<Transform, Quaternion> _baseRot = new Dictionary<Transform, Quaternion>();
        readonly Dictionary<Transform, Quaternion> _written = new Dictionary<Transform, Quaternion>();
        readonly List<Transform> _fingerBones = new List<Transform>();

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

            if (!_checked) { _checked = true; Disabled = HasRealIdle(_anim); CollectFingerBones(); }
            if (++_frames < 6) return;

            // Moving: the walk clip is in charge of the arms, leave them alone.
            bool moving = _hasSpeed && _anim.GetFloat("speed") > 0.12f;
            if (!Disabled && !moving)
            {
                Apply();
                Applied = true;
            }
            else
            {
                Applied = false;
            }

            CurlFingers(CurlDegrees);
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
        }

        // Index, middle, ring and pinky, three joints each, found by name so it works on any rig that
        // names them the usual way. The thumb is left out: a curled thumb on a hand that is otherwise
        // relaxed reads as a fist, not a hand.
        void CollectFingerBones()
        {
            _fingerBones.Clear();
            var all = GetComponentsInChildren<Transform>();
            for (int i = 0; i < all.Length; i++)
            {
                string n = all[i].name.ToLowerInvariant();
                if (n.Contains("thumb")) continue;
                if (n.Contains("index") || n.Contains("middle") || n.Contains("ring") || n.Contains("pinky"))
                    _fingerBones.Add(all[i]);
            }
        }

        void CurlFingers(float degrees)
        {
            if (_fingerBones.Count == 0) return;
            if (_anim == null || !_anim.isHuman) return;

            for (int i = 0; i < _fingerBones.Count; i++)
            {
                var t = _fingerBones[i];
                if (t == null) continue;

                Quaternion baseRot;
                if (!_baseRot.TryGetValue(t, out baseRot)) { baseRot = t.localRotation; _baseRot[t] = baseRot; }

                // If the bone is not where we left it, a clip is driving it: back off for good.
                Quaternion wrote;
                if (_written.TryGetValue(t, out wrote) && Quaternion.Angle(wrote, t.localRotation) > 1.5f)
                {
                    FingersAnimated = true;
                    _baseRot.Remove(t);
                    continue;
                }

                // Absolute, not relative: the old version multiplied every frame and kept curling.
                var q = baseRot * Quaternion.Euler(degrees, 0f, 0f);
                t.localRotation = q;
                _written[t] = q;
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
