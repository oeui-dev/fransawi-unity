using System.Collections.Generic;
using UnityEngine;

namespace L7it
{
    // One idle clip for the whole cast would read as a chorus line, and the brief forbids it. This
    // layers a different body on top of the shared clip for every character: its own breathing rate,
    // its own weight shift, its own head wander, its own small restlessness. Applied in LateUpdate,
    // on top of the pose the animator wrote this frame, so nothing accumulates or drifts.
    public class IdleLife : MonoBehaviour
    {
        // One idle clip, thirteen people. These are the degrees of difference: how far a spine folds,
        // how much weight moves, where the head rests, how still the body is. Data, not code, so the
        // character artist's intent can be typed straight in.
        struct Profile
        {
            public float Hunch;        // spine forward, degrees
            public float Lean;         // side lean amplitude, degrees
            public float HeadTilt;     // head roll, degrees
            public float Restless;     // multiplier on head wander
            public float ArmClose;     // degrees the upper arms come in
            public float BreathScale;  // multiplier on breath period
            public float ShoulderDrop; // clavicles down and forward, degrees (mehdi)
            public float ShoulderBack; // clavicles back, degrees (bennis)
            public float HandPocket;   // 0..1, hands tucked into pockets (omar)
        }

        // Numbers from the character artist, in degrees, per character. Its three corrections to my
        // first pass are in: Fatima folds like a woman of seventy who carries flowers all day, Larbi
        // stays certain rather than beaten, and Bennis sets his shoulders back instead of leaning.
        static readonly string[] Names =
        {
            "oued", "salma", "fatima", "karim", "hassan", "nadia", "amina",
            "bennis", "larbi", "joundy", "omar", "mehdi", "lina", "zineb"
        };

        static readonly Profile[] Profiles =
        {
            new Profile { Hunch =  1.0f, Lean = 0.5f, HeadTilt =  0.5f, Restless = 0.80f, ArmClose =  4f, BreathScale = 1.00f },                                  // oued
            new Profile { Hunch = -1.0f, Lean = 0.8f, HeadTilt = -2.0f, Restless = 0.45f, ArmClose =  9f, BreathScale = 1.10f },                                  // salma
            new Profile { Hunch =  5.5f, Lean = 1.2f, HeadTilt =  1.5f, Restless = 0.15f, ArmClose =  4f, BreathScale = 1.20f },                                  // fatima
            new Profile { Hunch = -1.5f, Lean = 2.2f, HeadTilt = -2.0f, Restless = 0.60f, ArmClose =  6f, BreathScale = 1.00f },                                  // karim
            new Profile { Hunch =  5.0f, Lean = 0.6f, HeadTilt =  2.0f, Restless = 0.20f, ArmClose =  5f, BreathScale = 1.30f },                                  // hassan
            new Profile { Hunch =  1.5f, Lean = 1.0f, HeadTilt = -1.5f, Restless = 0.30f, ArmClose =  6f, BreathScale = 1.00f },                                  // nadia
            new Profile { Hunch =  2.0f, Lean = 0.8f, HeadTilt =  0.5f, Restless = 0.50f, ArmClose =  5f, BreathScale = 1.00f },                                  // amina
            new Profile { Hunch =  3.5f, Lean = 0.4f, HeadTilt = -1.0f, Restless = 0.35f, ArmClose =  8f, BreathScale = 1.05f, ShoulderBack = 3.0f },               // bennis
            new Profile { Hunch =  2.5f, Lean = 0.4f, HeadTilt = -3.0f, Restless = 0.30f, ArmClose =  7f, BreathScale = 1.00f },                                  // larbi
            new Profile { Hunch =  0.5f, Lean = 1.6f, HeadTilt =  0.0f, Restless = 1.75f, ArmClose =  2f, BreathScale = 0.80f },                                  // joundy
            new Profile { Hunch =  1.0f, Lean = 1.8f, HeadTilt =  2.5f, Restless = 1.20f, ArmClose =  3f, BreathScale = 1.15f, HandPocket = 1.0f },                // omar
            new Profile { Hunch =  4.5f, Lean = 0.3f, HeadTilt =  3.0f, Restless = 1.40f, ArmClose = 10f, BreathScale = 1.40f, ShoulderDrop = 2.5f },               // mehdi
            new Profile { Hunch =  1.5f, Lean = 1.4f, HeadTilt =  1.0f, Restless = 1.10f, ArmClose =  3f, BreathScale = 1.05f },                                  // lina
            new Profile { Hunch =  3.0f, Lean = 1.0f, HeadTilt =  1.5f, Restless = 0.40f, ArmClose =  5f, BreathScale = 1.10f },                                  // zineb
        };

        Profile _profile;

        public float Weight = 1f;
        public float BreathMin = 3.1f, BreathMax = 4.9f;
        public float SwayMin = 6.0f, SwayMax = 11.0f;

        Animator _anim;
        Transform _spine, _chest, _head, _neck, _armL, _armR, _foreL, _foreR, _handL, _handR, _clavL, _clavR;
        Transform[][] _fingerL, _fingerR;
        bool _hasSpeed;
        float _breathPeriod = 3.8f, _swayPeriod = 8f, _headPeriod = 9f;
        float _t, _seed, _restless;

        void Awake()
        {
            _anim = GetComponent<Animator>();
            _seed = Random.value * 10f;
            if (_anim == null) return;

            var ps = _anim.parameters;
            for (int i = 0; i < ps.Length; i++) if (ps[i].name == "speed") { _hasSpeed = true; break; }

            if (!_anim.isHuman) return;
            _spine = _anim.GetBoneTransform(HumanBodyBones.Spine);
            _chest = _anim.GetBoneTransform(HumanBodyBones.Chest);
            _neck = _anim.GetBoneTransform(HumanBodyBones.Neck);
            _head = _anim.GetBoneTransform(HumanBodyBones.Head);
            _armL = _anim.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            _armR = _anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
            _foreL = _anim.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            _foreR = _anim.GetBoneTransform(HumanBodyBones.RightLowerArm);
            _handL = _anim.GetBoneTransform(HumanBodyBones.LeftHand);
            _handR = _anim.GetBoneTransform(HumanBodyBones.RightHand);
            _clavL = _anim.GetBoneTransform(HumanBodyBones.LeftShoulder);
            _clavR = _anim.GetBoneTransform(HumanBodyBones.RightShoulder);
            _fingerL = CollectFingers(true);
            _fingerR = CollectFingers(false);

            // Per-character timing, seeded from the instance so two characters never share a rhythm.
            float r = Mathf.Repeat(_seed * 7.31f, 1f);
            _breathPeriod = Mathf.Lerp(BreathMin, BreathMax, r);
            _swayPeriod = Mathf.Lerp(SwayMin, SwayMax, Mathf.Repeat(r * 3.7f, 1f));
            _headPeriod = Mathf.Lerp(6.5f, 13f, Mathf.Repeat(r * 5.1f, 1f));
            _restless = Mathf.Lerp(0.6f, 1.35f, Mathf.Repeat(r * 9.3f, 1f));

            // Then the character's own body on top of that rhythm.
            _profile = ProfileFor(name);
            _restless *= _profile.Restless;
            _breathPeriod *= Mathf.Max(0.5f, _profile.BreathScale);
        }

        // Every finger chain on one hand: three joints each, found by name so it works on any rig that
        // names them the usual way.
        Transform[][] CollectFingers(bool left)
        {
            var found = new List<Transform[]>();
            string side = left ? ".l" : ".r";
            string[] names = { "index", "middle", "ring", "pinky", "thumb" };
            var all = GetComponentsInChildren<Transform>();
            for (int n = 0; n < names.Length; n++)
            {
                var chain = new List<Transform>();
                for (int i = 0; i < all.Length; i++)
                {
                    string t = all[i].name.ToLowerInvariant();
                    if (!t.Contains(names[n])) continue;
                    if (t.EndsWith(side) || t.Contains(side + "_") || t.Contains(side + "0") || t.Contains(side + "1") || t.Contains(side + "2")) chain.Add(all[i]);
                }
                if (chain.Count > 0) found.Add(chain.ToArray());
            }
            return found.ToArray();
        }

        static void Curl(Transform[][] chains, float degrees)
        {
            if (chains == null) return;
            for (int c = 0; c < chains.Length; c++)
            {
                var chain = chains[c];
                for (int j = 0; j < chain.Length && j < 3; j++)
                    if (chain[j] != null) chain[j].rotation = chain[j].rotation * Quaternion.Euler(degrees, 0f, 0f);
            }
        }

        static Profile ProfileFor(string objectName)
        {
            string n = (objectName ?? "").ToLowerInvariant();
            for (int i = 0; i < Names.Length; i++)
                if (n.Contains(Names[i])) return Profiles[i];
            return Profiles[0];
        }

        void LateUpdate()
        {
            if (_anim == null || _spine == null) return;

            _t += Time.deltaTime;

            float idle = 1f;
            if (_hasSpeed) idle = Mathf.Clamp01(1f - _anim.GetFloat("speed") * 5f);
            if (idle < 0.01f) return;

            float k = idle * Weight;
            float breath = Mathf.Sin((_t / _breathPeriod) * Mathf.PI * 2f);
            float sway = Mathf.Sin((_t / _swayPeriod) * Mathf.PI * 2f + _seed);
            float head = Mathf.Sin((_t / _headPeriod) * Mathf.PI * 2f + _seed * 1.7f);
            float quick = Mathf.Sin(_t * 2.3f + _seed * 3.1f) * 0.25f;
            float hunch = _profile.Hunch;
            float close = k * (_profile.ArmClose / 7f);

            // Chest rises on the breath, spine takes a slow weight shift, head wanders and comes back.
            _chest.rotation = _chest.rotation * Quaternion.Euler(-1.1f * breath * k + hunch * 0.45f * k, 0f, 0.35f * sway * k);
            _spine.rotation = _spine.rotation * Quaternion.Euler(0.5f * breath * k + hunch * 0.55f * k,
                                                                0.9f * sway * k,
                                                                (_profile.Lean + 0.7f) * sway * k);
            if (_head != null)
                _head.rotation = _head.rotation * Quaternion.Euler(
                    1.4f * head * k * _restless + quick * k,
                    6.5f * head * k * _restless,
                    _profile.HeadTilt + 1.2f * sway * k);
            // The pack's idle holds the arms a little wide; bring them in toward the body and soften
            // the elbows, so the rest pose reads relaxed rather than "standing to attention".
            if (_armL != null) _armL.rotation = _armL.rotation * Quaternion.Euler(0f, 0f, -7f * close);
            if (_armR != null) _armR.rotation = _armR.rotation * Quaternion.Euler(0f, 0f, 7f * close);
            if (_foreL != null) _foreL.rotation = _foreL.rotation * Quaternion.Euler(-5f * close, 0f, 0f);
            if (_foreR != null) _foreR.rotation = _foreR.rotation * Quaternion.Euler(-5f * close, 0f, 0f);

            // A bind-pose hand is a spread hand, and two spread hands next to each other read as one
            // lump at the pelvis. Curl the three finger joints so the hand closes into a relaxed one.
            Curl(_fingerL, 25f * k);
            Curl(_fingerR, 25f * k);

            // Shoulders and pockets: the two things the character artist asked for that a spine cannot do.
            float drop = _profile.ShoulderDrop * k;
            float back = _profile.ShoulderBack * k;
            if (_clavL != null) _clavL.rotation = _clavL.rotation * Quaternion.Euler(drop * 0.6f - back * 0.6f, 0f, -drop * 0.4f);
            if (_clavR != null) _clavR.rotation = _clavR.rotation * Quaternion.Euler(drop * 0.6f - back * 0.6f, 0f, drop * 0.4f);

            float pocket = _profile.HandPocket * k;
            if (pocket > 0.001f && _armL != null && _armR != null)
            {
                _armL.rotation = _armL.rotation * Quaternion.Euler(-12f * pocket, 0f, 0f);
                _armR.rotation = _armR.rotation * Quaternion.Euler(-12f * pocket, 0f, 0f);
                if (_foreL != null) _foreL.rotation = _foreL.rotation * Quaternion.Euler(-55f * pocket, 0f, 0f);
                if (_foreR != null) _foreR.rotation = _foreR.rotation * Quaternion.Euler(-55f * pocket, 0f, 0f);
                if (_handL != null) _handL.rotation = _handL.rotation * Quaternion.Euler(0f, 10f * pocket, 0f);
                if (_handR != null) _handR.rotation = _handR.rotation * Quaternion.Euler(0f, -10f * pocket, 0f);
            }

            if (_neck != null)
                _neck.rotation = _neck.rotation * Quaternion.Euler(0.6f * breath * k, 2.2f * head * k, 0f);
        }
    }
}
