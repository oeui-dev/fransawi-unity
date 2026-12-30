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
            // Three frames, not thirty. The thirty-frame settle was written for a machine that renders
            // at 60 fps; the first native run showed this one renders at 143.9 s a frame at 1280x720
            // hero under llvmpipe, so thirty frames was a seventy-minute wait for a picture that the
            // fourth frame would have given us. The job's timeout killed Xvfb first and nothing was
            // written. Three frames is enough for the world to settle and the shaders to compile.
            Debug.Log("[L7it] native shoot waiting for three frames, preset=" + PresetName()
                      + " renderer=" + Safe(SystemInfo.graphicsDeviceName));
            float t0 = Time.realtimeSinceStartup;
            for (int i = 0; i < 3; i++)
            {
                yield return new WaitForEndOfFrame();
                Debug.Log("[L7it] native frame " + i + " at " + Time.realtimeSinceStartup.ToString("F2")
                          + " s dt=" + Time.deltaTime.ToString("F3"));
            }
            Debug.Log("[L7it] native three frames done at " + (Time.realtimeSinceStartup - t0).ToString("F2") + " s");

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
                // NOT rig.GroundShot = 1, which is what this used to do and what the plate's name still
                // claimed. That pose is applied in PlayerRig.LateUpdate, and this coroutine shot the
                // frame before any LateUpdate ran, so plate 05 was never the ground pose: it was the
                // follow camera, at the rig's own pitch, at the player's own z. Plate 06 waits three
                // frames after setting its pose and lands on it to the digit, which is the proof.
                // The follow camera is the one with the player in it, so it is named for what it is.
                if (Game.Hud != null) Game.Hud.gameObject.SetActive(false);
                Debug.Log("[L7it] native pose 05-follow-walk ground=" + rig.GroundShot
                          + " (follow camera)"
                          + " hud=" + (Game.Hud != null ? Game.Hud.gameObject.activeSelf.ToString() : "none"));
            }
            Debug.Log("[L7it] native frames settled, camera=" + (Camera.main != null)
                      + " rtSupported=" + SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGB32));
            yield return Shot("05-follow-walk", 3);

            // One more plate, and only if another frame actually arrives, at a deliberately DIFFERENT
            // pose: 06-ground-derb is GroundShot = 2, the derb mouth. The last pair were both shot on
            // ground=1 and came back 429 bytes apart, which is one picture under two names. If this
            // pair also comes back nearly identical, the pose field is not reaching the camera and
            // that is the finding, not the picture.
            Debug.Log("[L7it] native waiting for one more frame before the second plate");
            yield return new WaitForEndOfFrame();
            Debug.Log("[L7it] native fourth frame at " + Time.realtimeSinceStartup.ToString("F2") + " s");
            if (rig != null)
            {
                rig.GroundShot = 2;
                Debug.Log("[L7it] native pose 06-ground-derb ground=" + rig.GroundShot);
                for (int i = 0; i < 3; i++) yield return new WaitForEndOfFrame();
                yield return Shot("06-ground-derb", 6);
            }

            // One plate with the film black forced to 0.5, on the same follow camera as 05. If its
            // centre pixel moves to about 0.5 the uniform reaches the shader and the shader's corner
            // behaviour is the question; if it does not move, the material being sampled is not the
            // material being rendered. This is a reading, not a fix: the value is put back after.
            {
                // Camera.main, not cam: cam is declared inside Shot(), and using it here is what broke
                // the build of run 52696598967 with CS0103 and cost two runs to find.
                var postCam = Camera.main;
                var postEff = postCam != null ? postCam.GetComponent<CinePostEffect>() : null;
                if (postEff != null)
                {
                    if (rig != null) rig.GroundShot = 0;
                    for (int i = 0; i < 2; i++) yield return new WaitForEndOfFrame();
                    postEff.ForceLift(0.5f);
                    yield return new WaitForEndOfFrame();
                    Debug.Log("[L7it] lift forced to 0.5 for the next plate, in force=" + postEff.Lift.ToString("0.000"));
                    yield return Shot("08-lift-half", 8);
                    postEff.ForceLift(-1f);
                    Debug.Log("[L7it] lift restored, in force=" + postEff.Lift.ToString("0.000"));
                }
                else
                {
                    Debug.LogWarning("[L7it] no CinePostEffect on the camera, the lift plate is impossible");
                }
            }

            // The ground pose, as a third plate and only if the clock allows: it is the one view of the
            // derb with no figure in it, which is what the street itself should be judged on. It also
            // needs the three-frame wait that plate 05 never had, because its pose is applied in
            // LateUpdate. If the run is already past half the player's budget, this is the plate that
            // goes, not the two with people in them.
            if (rig != null && Time.realtimeSinceStartup < 1800f)
            {
                rig.GroundShot = 1;
                Debug.Log("[L7it] native pose 07-ground-street ground=" + rig.GroundShot);
                for (int i = 0; i < 3; i++) yield return new WaitForEndOfFrame();
                yield return Shot("07-ground-street", 9);
            }
            else
            {
                Debug.Log("[L7it] native ground plate skipped at "
                          + Time.realtimeSinceStartup.ToString("F2") + " s");
            }

            Debug.Log("[L7it] native shoot done at " + Time.realtimeSinceStartup.ToString("F2") + " s");
            yield return null;
            Application.Quit(0);
        }

        // What the player's feet are actually resting on, and whether that is the pavement. The
        // framing line prints the root height, which is not the same number: on run 52732432922 the
        // root read 0.000 against a ground of 0.160 and there was no way to tell from the log
        // whether he was standing on the pavement, sunk into it, or mid-bob.
        static float GroundUnder(PlayerRig rig)
        {
            if (rig == null) return float.NaN;
            var c = rig.GetComponent<Collider>();
            if (c == null) c = rig.GetComponentInChildren<Collider>();
            return c != null ? c.bounds.min.y : rig.transform.position.y;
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

            // Why the player's feet are out of frame, asked as a measurement instead of a guess. At
            // height 2.268, five metres back and 18 degrees of pitch, the soles should sit well inside
            // a 55 degree vertical field, so if they are not, one of those three numbers is not what
            // the log says. The sole's viewport y is the answer: below 0 means it is under the frame.
            // This is a camera fault if it reads below 0 at the distance and height the rig claims,
            // and the fix belongs in the rig, not in the plate.
            {
                var rigNow = Game.Player;
                if (rigNow != null)
                {
                    var pp = rigNow.transform.position;
                    var sole = new Vector3(pp.x, World.SidewalkY, pp.z);
                    Vector3 vp = cam.WorldToViewportPoint(sole);
                    float dist = Vector3.Distance(cam.transform.position, sole);
                    float angSole = Vector3.Angle(cam.transform.forward, sole - cam.transform.position);
                    Debug.Log("[L7it] plate framing " + plate
                              + " camY=" + cam.transform.position.y.ToString("0.000")
                              + " playerY=" + pp.y.ToString("0.000")
                              + " groundY=" + World.SidewalkY.ToString("0.000")
                              + " distToSole=" + dist.ToString("0.000")
                              + " distField=" + rigNow.Dist.ToString("0.00")
                              + " distMin=" + rigNow.MinDist.ToString("0.00")
                              + " pitchField=" + rigNow.Pitch.ToString("0.0")
                              + " pitch=" + cam.transform.eulerAngles.x.ToString("0.0")
                              + " fov=" + cam.fieldOfView.ToString("0.0")
                              + " halfFov=" + (cam.fieldOfView * 0.5f).ToString("0.0")
                              + " soleAngle=" + angSole.ToString("0.0")
                              + " soleViewportY=" + vp.y.ToString("0.000")
                              + " soleViewportX=" + vp.x.ToString("0.000")
                              + " soleDepth=" + vp.z.ToString("0.000")
                              + " playerGround=" + GroundUnder(rigNow).ToString("0.000")
                              + " snapped=" + (Mathf.Abs(GroundUnder(rigNow) - World.SidewalkY) <= 0.01f));
                }
            }

            float t0 = Time.realtimeSinceStartup;
            // The camera goes in the line because two plates 429 bytes apart in size meant the pose
            // call had not moved the camera, and nothing in the output said so. Position, rotation
            // and field of view are the three things a plate is; if they are the same for two plates,
            // the second plate is not a second plate.
            // "frame" here is the number the caller waited, not the frame the player is on: a label
            // that says 3 while Time.frameCount says 900 is a label nobody can line up against the
            // moment a garment shell was built. Both go in the line, with the clock.
            Debug.Log("[L7it] shot start " + plate + " frame=" + frame
                      + " fc=" + Time.frameCount + " t=" + Time.time.ToString("F3")
                      + " rt=" + Time.realtimeSinceStartup.ToString("F3") + " cam=" + cam.name
                      + " enabled=" + cam.enabled + " targetTex=" + (cam.targetTexture != null)
                      + " pos=" + cam.transform.position.ToString("F3")
                      + " rot=" + cam.transform.eulerAngles.ToString("F1")
                      + " fov=" + cam.fieldOfView.ToString("F1"));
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
            // Capture integrity. Every number taken off a plate so far assumes the PNG is the graded
            // image the log describes. If this RenderTexture is not sRGB in a linear project, ReadPixels
            // hands back linear values and they are written to the PNG unconverted: shadows come out
            // darker than the grade produced and every percentile becomes a fact about the plumbing.
            // The same pixel is sampled twice, once from what ReadPixels returned and once from the PNG
            // after it was written, so a transform between the two is visible rather than inferred.
            var post = cam.GetComponent<CinePostEffect>();
            float lift = post != null ? post.Lift : -1f;
            Color fromRt = tex.GetPixel(W / 2, H / 2);
            Color fromPng = Color.black;
            bool pngRead = false;
            // The centre was identical and that is what hid the corner. The darkest pixel the
            // lighting agent found sits at (14, 693) in image coordinates, which is (14, H-1-693) in
            // Unity's bottom-left texture space, so both ends of the frame are sampled now.
            int cx = Mathf.Clamp(14, 0, W - 1);
            int cyTop = Mathf.Clamp(H - 1 - 693, 0, H - 1);
            Color cornerRt = tex.GetPixel(cx, cyTop);
            Color cornerPng = Color.black;
            {
                var back = new Texture2D(2, 2, TextureFormat.RGB24, false);
                if (back.LoadImage(png))
                {
                    pngRead = true;
                    fromPng = back.GetPixel(W / 2, H / 2);
                    cornerPng = back.GetPixel(cx, cyTop);
                }
                UnityEngine.Object.Destroy(back);
            }
            Debug.Log("[L7it] capture integrity " + plate
                      + " lift=" + lift.ToString("0.000")
                      + " colourSpace=" + QualitySettings.activeColorSpace
                      + " rtSrgb=" + rt.sRGB + " rtFormat=" + rt.format + " rtReadable=" + rt.IsCreated()
                      + " texSrgb=" + tex.isDataSRGB + " texFormat=" + tex.format
                      + " camHdr=" + cam.allowHDR + " postOn=" + (post != null)
                      + " centreRt=" + fromRt.r.ToString("0.000") + "/" + fromRt.g.ToString("0.000") + "/" + fromRt.b.ToString("0.000")
                      + " centrePng=" + (pngRead ? fromPng.r.ToString("0.000") + "/" + fromPng.g.ToString("0.000") + "/" + fromPng.b.ToString("0.000") : "unread")
                      + " corner" + cx + "x" + (H - 1 - cyTop) + "Rt=" + cornerRt.r.ToString("0.000")
                      + " cornerPng=" + (pngRead ? cornerPng.r.ToString("0.000") : "unread"));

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
