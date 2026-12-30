using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace L7it
{
    // The capture has needed a browser until now, and the browser is what has been failing: build 55,
    // part 218 and part 219 all finished the CPU side of the boot (five stages, 1.66 s, every line
    // printed) and then never completed a frame, because the first draw compiles every shader
    // variant synchronously under a software rasteriser and nothing answers the debugger again -
    // Runtime.evaluate times out, the screenshot times out, the plate times out at 300 s.
    //
    // A native player has no debugger to answer. It owns its window, it renders into a RenderTexture
    // and it writes the PNG itself, so the only thing between the boot and the file is the frame.
    // The first plate it shoots is 05-ground-centre at hero, on purpose: that is the frame the
    // lighting prediction was made against, so if native and browser disagree on brightness the
    // disagreement shows up on the first frame rather than after a change that gets credited for it.
    //
    // Every file it writes carries the plate, the preset and the renderer in its name, so a
    // screenshot can never later be mistaken for something it is not.
    public class NativeShoot : MonoBehaviour
    {
        public static string OutDir;
        public static bool Active { get { return !string.IsNullOrEmpty(OutDir); } }

        const int W = 1280;
        const int H = 720;

        // The command line is the only channel a player has. `-l7itShoot <dir>` turns the capture on;
        // nothing else about the build changes, so the same binary is the game.
        public static void Parse()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-l7itShoot" && i + 1 < args.Length) OutDir = args[i + 1];
            }
            if (!Active) return;
            try { Directory.CreateDirectory(OutDir); }
            catch (Exception e)
            {
                Debug.LogError("[L7it] native shoot cannot create " + OutDir + ": " + e.Message);
                OutDir = null;
                return;
            }
            Debug.Log("[L7it] native shoot dir=" + OutDir + " screen=" + Screen.width + "x" + Screen.height
                      + " gfx=" + SystemInfo.graphicsDeviceType + " device=" + SystemInfo.graphicsDeviceName);
        }

        public void Begin()
        {
            StartCoroutine(Run());
        }

        static string PresetName()
        {
            return Bootstrap.CapturePreset == 2 ? "hero"
                 : Bootstrap.CapturePreset == 3 ? "lean"
                 : Bootstrap.CapturePreset == 1 ? "fast" : "none";
        }

        // A renderer name goes into a filename, so it has to survive one: "llvmpipe (LLVM 15.0.7,
        // 256 bits)" becomes "llvmpipe-LLVM-15.0.7-256-bits", and nothing else in the name changes.
        static string Safe(string s)
        {
            if (string.IsNullOrEmpty(s)) return "unknown";
            var b = new StringBuilder();
            bool dash = false;
            for (int i = 0; i < s.Length && b.Length < 40; i++)
            {
                char c = s[i];
                if (char.IsLetterOrDigit(c) || c == '.' || c == '_') { b.Append(c); dash = false; }
                else if (!dash) { b.Append('-'); dash = true; }
            }
            var r = b.ToString().Trim('-');
            return r.Length == 0 ? "unknown" : r;
        }

        // The first draw is the expensive one and it happens on the first rendered frame, so the wait
        // is counted in frames, not in seconds. Thirty frames of a scene that draws in 200 ms is six
        // seconds; thirty frames of a scene that wedges is thirty frames that never arrive, which is
        // the same answer the browser gave and is worth knowing here too.
        IEnumerator Run()
        {
            Debug.Log("[L7it] native shoot waiting for the first frames, preset=" + PresetName()
                      + " renderer=" + Safe(SystemInfo.graphicsDeviceName));
            float t0 = Time.realtimeSinceStartup;
            for (int i = 0; i < 30; i++)
            {
                yield return new WaitForEndOfFrame();
                if (i == 0 || i == 9 || i == 29)
                {
                    Debug.Log("[L7it] native frame " + i + " at " + Time.realtimeSinceStartup.ToString("F2")
                              + " s dt=" + Time.deltaTime.ToString("F3"));
                }
            }
            Debug.Log("[L7it] native first thirty frames done at " + (Time.realtimeSinceStartup - t0).ToString("F2") + " s");

            // 05-ground-centre, the pose the lighting prediction was made on. GroundShot is the same
            // field the F5 key and window.l7itPose(1) set, so this is the same camera the browser
            // plate uses, not a second definition of it. The HUD comes off because a ground plate is
            // judged on the road, not on the interface.
            var rig = Game.Player;
            if (rig == null)
            {
                Debug.LogError("[L7it] native shoot: Game.Player is null, the street never got a rig");
            }
            else
            {
                rig.GroundShot = 1;
                if (Game.Hud != null) Game.Hud.gameObject.SetActive(false);
                Debug.Log("[L7it] native pose 05-ground-centre ground=" + rig.GroundShot
                          + " hud=" + (Game.Hud != null ? Game.Hud.gameObject.activeSelf.ToString() : "none"));
            }
            for (int i = 0; i < 5; i++) yield return new WaitForEndOfFrame();
            // Said out loud, because the first native run booted, started this coroutine and then
            // ended without a PNG and without a word about why. The next reading says whether the
            // frames arrived, whether there is a camera to render with, and whether the shot got as
            // far as its own first line.
            Debug.Log("[L7it] native frames settled, camera=" + (Camera.main != null)
                      + " rtSupported=" + SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGB32)
                      + " active=" + RenderTexture.active);
            yield return Shot("05-ground-centre", 35);

            // The same frame again sixty frames later. One PNG proves the pipeline; two prove the
            // frame keeps coming, because a scene that draws once and then stalls reads identically
            // in a single still.
            for (int f = 0; f < 60; f++) yield return new WaitForEndOfFrame();
            yield return Shot("05-ground-centre", 95);

            // Then the camera the game actually boots on, so there is one frame of the street as a
            // player sees it and not only the diagnostic pose.
            if (rig != null)
            {
                rig.GroundShot = 0;
                if (Game.Hud != null) Game.Hud.gameObject.SetActive(true);
                for (int i = 0; i < 5; i++) yield return new WaitForEndOfFrame();
                yield return Shot("00-boot", 100);
            }

            Debug.Log("[L7it] native shoot done at " + Time.realtimeSinceStartup.ToString("F2") + " s");
            yield return null;
            Application.Quit(0);
        }

        IEnumerator Shot(string plate, int frame)
        {
            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogError("[L7it] native shoot " + plate + ": no Camera.main, nothing to render");
                yield break;
            }
            string preset = PresetName();
            string renderer = Safe(SystemInfo.graphicsDeviceName);
            float t0 = Time.realtimeSinceStartup;
            Debug.Log("[L7it] shot start " + plate + " frame=" + frame + " cam=" + cam.name
                      + " enabled=" + cam.enabled + " targetTex=" + (cam.targetTexture != null));
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 1;
            rt.Create();
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = prev;
            float tRender = Time.realtimeSinceStartup - t0;

            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = null;

            var png = tex.EncodeToPNG();
            var name = plate + "_" + preset + "_" + renderer + "_f" + frame;
            var path = Path.Combine(OutDir, name + ".png");
            try { File.WriteAllBytes(path, png); }
            catch (Exception e) { Debug.LogError("[L7it] native shoot " + name + " write failed: " + e.Message); }

            // The mean luminance is the cheapest honest answer to "is this frame black", which is what
            // a wedge or a missing camera actually produces. A PNG that exists and is black has cost
            // a run and taught nothing; this one line makes that visible without opening the file.
            var px = tex.GetPixels();
            double sum = 0;
            for (int i = 0; i < px.Length; i += 37) sum += px[i].grayscale;
            double mean = px.Length > 0 ? sum / Math.Ceiling(px.Length / 37.0) : 0;

            Debug.Log("[L7it] plate " + plate + " preset=" + preset + " renderer=" + renderer
                      + " frame=" + frame + " bytes=" + png.Length
                      + " render=" + tRender.ToString("F2") + " s mean=" + mean.ToString("F3")
                      + " file=" + name + ".png");

            UnityEngine.Object.Destroy(tex);
            rt.Release();
            UnityEngine.Object.Destroy(rt);
            yield return null;
        }
    }
}
