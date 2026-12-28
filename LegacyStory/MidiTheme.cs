using System;
using System.Collections.Generic;
using UnityEngine;

namespace L7it
{
    // The writer sends standard MIDI files, so the game reads them directly instead of shipping a
    // rendered waveform: one tiny parser, one sine voice, and the notes stay the writer's notes.
    // The synth is a placeholder on purpose - a sampled pack will replace the voice, not the file.
    public static class MidiTheme
    {
        public const int Rate = 44100;

        struct Note { public float t; public float dur; public int midi; public float vel; }

        static AudioClip _oued16, _oued4, _hassan;

        public static AudioClip Oued16 { get { if (_oued16 == null) _oued16 = Load("Music/oued_theme_16notes", "oued_16"); return _oued16; } }
        public static AudioClip Oued4 { get { if (_oued4 == null) _oued4 = Load("Music/oued_theme_4notes", "oued_4"); return _oued4; } }
        public static AudioClip Hassan { get { if (_hassan == null) _hassan = Load("Music/hassan_theme", "hassan"); return _hassan; } }

        static AudioClip Load(string path, string name)
        {
            var asset = Resources.Load<TextAsset>(path);
            if (asset == null)
            {
                Debug.LogError("[L7it] music missing: Resources/" + path);
                return null;
            }
            var clip = Build(asset.bytes, name);
            if (clip != null)
                Debug.Log("[L7it] music built " + name + " notes=" + NoteCount(asset.bytes)
                          + " length=" + clip.length.ToString("0.00") + "s");
            return clip;
        }

        public static int NoteCount(byte[] d)
        {
            float len;
            var n = Parse(d, out len);
            return n == null ? 0 : n.Count;
        }

        // Format 0, one track, note on/off, one tempo. That is exactly what the writer produces,
        // and anything else is reported rather than half-played.
        static List<Note> Parse(byte[] d, out float length)
        {
            length = 0f;
            if (d == null || d.Length < 22) return null;
            if (d[0] != 'M' || d[1] != 'T' || d[2] != 'h' || d[3] != 'd') { Debug.LogError("[L7it] not a MIDI file"); return null; }

            int div = (d[12] << 8) | d[13];
            if (div <= 0) div = 480;

            int pos = 14;
            if (d[pos] != 'M' || d[pos + 1] != 'T' || d[pos + 2] != 'r' || d[pos + 3] != 'k') { Debug.LogError("[L7it] MIDI has no track"); return null; }
            int len = (d[pos + 4] << 24) | (d[pos + 5] << 16) | (d[pos + 6] << 8) | d[pos + 7];
            pos += 8;
            int end = Mathf.Min(d.Length, pos + len);

            double tempo = 500000.0;   // microseconds per quarter note
            long tick = 0;
            int running = 0;
            var ons = new List<Note>();
            var open = new Dictionary<int, float>();

            while (pos < end)
            {
                int delta = 0, b;
                do { b = d[pos++]; delta = (delta << 7) | (b & 0x7f); } while ((b & 0x80) != 0 && pos < end);
                tick += delta;

                int st = d[pos];
                if (st == 0xff)
                {
                    pos++;
                    int type = d[pos++];
                    int l = 0;
                    do { b = d[pos++]; l = (l << 7) | (b & 0x7f); } while ((b & 0x80) != 0 && pos < end);
                    if (type == 0x51 && l == 3) tempo = (d[pos] << 16) | (d[pos + 1] << 8) | d[pos + 2];
                    pos += l;
                    continue;
                }
                if (st < 0x80) { st = running; }
                else { running = st; pos++; }

                int cmd = st & 0xf0;
                if (cmd == 0x90 || cmd == 0x80)
                {
                    int note = d[pos++];
                    int vel = d[pos++];
                    float t = (float)(tick * (tempo / div) / 1000000.0);
                    if (cmd == 0x90 && vel > 0)
                    {
                        open[note] = t;
                    }
                    else if (open.ContainsKey(note))
                    {
                        float start = open[note];
                        open.Remove(note);
                        ons.Add(new Note { t = start, dur = Mathf.Max(0.05f, t - start), midi = note, vel = vel / 127f });
                    }
                }
                else if (cmd == 0xc0 || cmd == 0xd0) { pos += 1; }
                else { pos += 2; }
            }

            if (ons.Count == 0) { Debug.LogError("[L7it] MIDI parsed but had no notes"); return null; }
            for (int i = 0; i < ons.Count; i++) length = Mathf.Max(length, ons[i].t + ons[i].dur);
            return ons;
        }

        static AudioClip Build(byte[] d, string name)
        {
            float len;
            var notes = Parse(d, out len);
            if (notes == null || notes.Count == 0) return null;

            int samples = Mathf.CeilToInt((len + 0.6f) * Rate);
            var buf = new float[samples];

            for (int i = 0; i < notes.Count; i++)
            {
                var n = notes[i];
                float f = 440f * Mathf.Pow(2f, (n.midi - 69) / 12f);
                int s0 = Mathf.Clamp(Mathf.RoundToInt(n.t * Rate), 0, samples - 1);
                int s1 = Mathf.Clamp(Mathf.RoundToInt((n.t + n.dur) * Rate), 0, samples);
                float amp = 0.22f * Mathf.Max(0.25f, n.vel);
                for (int s = s0; s < s1; s++)
                {
                    float tt = (s - s0) / (float)Rate;
                    float left = (n.t + n.dur) - (s / (float)Rate);
                    float env = Mathf.Min(1f, tt / 0.012f) * Mathf.Min(1f, left / 0.09f);
                    float ph = 2f * Mathf.PI * f * tt;
                    float v = Mathf.Sin(ph) + 0.32f * Mathf.Sin(2f * ph) + 0.12f * Mathf.Sin(3f * ph);
                    buf[s] += v * amp * env;
                }
            }

            for (int s = 0; s < samples; s++) buf[s] = Mathf.Clamp(buf[s], -1f, 1f);

            var clip = AudioClip.Create(name, samples, 1, Rate, false);
            clip.SetData(buf, 0);
            return clip;
        }
    }

    // Holds the one AudioSource the themes play on, starts Oued's theme with the first scene, and
    // swaps 16 notes for 4 with F8 so the mechanic can be heard instead of explained.
    public class ThemePlayer : MonoBehaviour
    {
        public static ThemePlayer I;
        public bool Sixteen = true;

        AudioSource _src;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (I != null) return;
            var go = new GameObject("ThemePlayer");
            DontDestroyOnLoad(go);
            I = go.AddComponent<ThemePlayer>();
        }

        void Awake()
        {
            _src = gameObject.AddComponent<AudioSource>();
            _src.playOnAwake = false;
            _src.loop = true;
            _src.spatialBlend = 0f;
            _src.volume = 0.55f;
        }

        void Start() { Play(Sixteen); }

        public void Play(bool sixteen)
        {
            var clip = sixteen ? MidiTheme.Oued16 : MidiTheme.Oued4;
            if (clip == null) return;
            _src.clip = clip;
            _src.Play();
            Debug.Log("[L7it] theme playing " + (sixteen ? "oued_16" : "oued_4") + " length=" + clip.length.ToString("0.00") + "s");
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F8))
            {
                Sixteen = !Sixteen;
                Play(Sixteen);
                if (Game.Hud != null) Game.Hud.ToastPublic(Sixteen ? "THÈME : 16 NOTES" : "THÈME : 4 NOTES");
            }
            if (Input.GetKeyDown(KeyCode.F9) && !_src.isPlaying)
            {
                var h = MidiTheme.Hassan;
                if (h != null) { _src.clip = h; _src.Play(); Debug.Log("[L7it] theme playing hassan length=" + h.length.ToString("0.00") + "s"); }
            }
        }
    }
}
