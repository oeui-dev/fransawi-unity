using System.Collections.Generic;
using UnityEngine;

namespace L7it
{
    // Five ambient zones, one loop each, built from the films. Mono on purpose: a stereo bed
    // spatialised is a phase mess, so each source sits at a point and the ear does the rest.
    //
    // Levels are relative to each other, not a loudness correction: every bed measures -23.1 LUFS.
    // The cafe is deliberately low until its foley lands - it reads as a room with people in it,
    // not as a cafe with glasses and a machine.
    public static class Ambience
    {
        public const float StreetDay = 0.55f;
        public const float StreetEvening = 0.45f;
        public const float Cafe = 0.30f;       // raised when the glasses and the machine exist
        public const float Courtyard = 0.40f;
        public const float Night = 0.35f;
        public const float Fade = 2.0f;

        static readonly Dictionary<string, AudioSource> _src = new Dictionary<string, AudioSource>();
        static readonly Dictionary<string, float> _gain = new Dictionary<string, float>
        {
            { "street_day", StreetDay }, { "street_evening", StreetEvening },
            { "cafe", Cafe }, { "courtyard", Courtyard }, { "night", Night },
        };
        static readonly Dictionary<string, float> _target = new Dictionary<string, float>();
        static string _zone = "";

        public static string Zone { get { return _zone; } }

        public static void Build(Transform parent)
        {
            foreach (var k in _gain.Keys)
            {
                var clip = Resources.Load<AudioClip>("Audio/Ambience/amb_" + k);
                if (clip == null) { Debug.LogWarning("[L7it] ambience missing: amb_" + k); continue; }
                var go = new GameObject("amb_" + k);
                go.transform.SetParent(parent, false);
                var a = go.AddComponent<AudioSource>();
                a.clip = clip;
                a.loop = true;
                a.spatialBlend = 0.65f;      // a point in the street, not headphones
                a.rolloffMode = AudioRolloffMode.Linear;
                a.minDistance = 6f;
                a.maxDistance = 45f;
                a.volume = 0f;
                a.playOnAwake = false;
                a.Play();
                _src[k] = a;
                _target[k] = 0f;
            }
            Debug.Log("[L7it] ambience built, beds=" + _src.Count);
        }

        // Idempotent: asking for the zone already playing does nothing, so a scene can call it
        // every frame without restarting a fade.
        public static void SetZone(string zone)
        {
            if (zone == _zone || !_gain.ContainsKey(zone)) return;
            _zone = zone;
            foreach (var k in _gain.Keys) _target[k] = (k == zone) ? _gain[k] : 0f;
            Debug.Log("[L7it] ambience zone=" + zone + " gain=" + _gain[zone].ToString("F2"));
        }

        // The hour picks the street bed; indoors overrides it.
        public static void Tick(string hour, string indoor)
        {
            if (!string.IsNullOrEmpty(indoor)) { SetZone(indoor); return; }
            if (hour == "soir") SetZone("street_evening");
            else if (hour == "nuit") SetZone("night");
            else SetZone("street_day");
        }

        public static void Mix(float dt)
        {
            foreach (var kv in _src)
            {
                if (kv.Value == null) continue;
                float t = _target.ContainsKey(kv.Key) ? _target[kv.Key] : 0f;
                kv.Value.volume = Mathf.MoveTowards(kv.Value.volume, t, dt / Fade);
            }
        }
    }
}
