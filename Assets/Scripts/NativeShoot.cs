using System;
using System.Collections;
using System.Collections.Generic;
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
            InvisibleColliders();
            VoidProbe("05", -60f, -40f);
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
                GroundCamProbe();
                yield return Shot("07-ground-street", 9);
                // The same camera under the name the lighting prediction was made on. GroundShot = 1
                // is the ground-centre camera - (0, 1.10, -18), rot (3, 0, 0), fov 55 - so this is a
                // second frame of it, not a second definition. Main asked for a plate called
                // 05-ground-centre from that camera so the fill 0.40 change can be scored against the
                // frame it was predicted on; the earlier 05 carried the follow camera's name by mistake.
                yield return Shot("05-ground-centre", 10);
                // The frame the lighting agent asked for, on the transform the original 05 came from.
                // Option 1: same height, yaw and pitch as the original 05, pulled back until the sole
                // is 5.1 m away. The world-space fixed shot from the last run put the lens 27 cm behind
                // his head, because that transform is the follow rig's position at a moment when he was
                // five metres out, not a camera position that exists.
                yield return AnchorShot("05-ground-centre-fixed", 2.268f, 5.107f, 18f, 55f, 11);
            }
            else
            {
                Debug.Log("[L7it] native ground plate skipped at "
                          + Time.realtimeSinceStartup.ToString("F2") + " s");
            }

            // A plate that actually contains a replaced shutter. The sixteen real shutters are on the
            // left facade at z 28 to 62; every plate before this one looked at z -45, which is why the
            // rollershutter run's frame was identical to the one before it and proved nothing. This
            // walks the player to z 24 facing down the street, waits for the follow camera to settle
            // on him there, and shoots the same camera contract as 05.
            if (rig != null && Time.realtimeSinceStartup < 2600f)
            {
                rig.GroundShot = 0;
                rig.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
                rig.transform.position = new Vector3(0.70f, World.SidewalkY, 24.0f);
                for (int i = 0; i < 4; i++) yield return new WaitForEndOfFrame();
                var camNow = Camera.main;
                if (camNow != null && PropSwap.Placed.Count > 0)
                {
                    float best = float.MaxValue;
                    Vector3 at = Vector3.zero;
                    for (int i = 0; i < PropSwap.Placed.Count; i++)
                    {
                        float d = Vector3.Distance(camNow.transform.position, PropSwap.Placed[i]);
                        if (d < best) { best = d; at = PropSwap.Placed[i]; }
                    }
                    Debug.Log("[L7it] native shutter plate: cam=" + camNow.transform.position.ToString("F2")
                              + " nearest shutter " + best.ToString("F2") + " m at " + at.ToString("F2")
                              + " of " + PropSwap.Placed.Count);
                }
                else
                {
                    Debug.LogWarning("[L7it] native shutter plate: no replaced shutter to point at");
                }
                ShadowProbe("08");
                VoidProbe("08", 18f, 40f);
                // The black corner above the sign: upper storeys only, so the answer is about that
                // band and not about the shopfronts underneath it.
                VoidProbe("08upper", 18f, 40f, 4.0f);
                yield return Shot("08-shutter-walk", 12);
            }
            else
            {
                Debug.Log("[L7it] native shutter plate skipped at "
                          + Time.realtimeSinceStartup.ToString("F2") + " s");
            }

            // Three fill strengths on one camera, so the plate that gets judged is chosen from frames
            // that differ in exactly one number. Main asked for 0.40 first, then 0.28, then 0.20 if
            // 0.40 flattens the wall; shooting all three in one run turns that into a comparison
            // instead of three separate nights. The value is read back off the light immediately
            // before each shot, because a preset applied on a later frame would silently undo it and
            // the log would be describing a number the picture never had.
            if (rig != null && Time.realtimeSinceStartup < 2900f)
            {
                var bounceGo = GameObject.Find("BounceLight");
                var bl = bounceGo != null ? bounceGo.GetComponent<Light>() : null;
                if (bl == null)
                {
                    Debug.LogWarning("[L7it] fill test: no BounceLight in the scene, the fill plates are impossible");
                }
                else
                {
                    float[] fills = new float[] { 0.28f, 0.20f };
                    for (int i = 0; i < fills.Length; i++)
                    {
                        bl.intensity = fills[i];
                        for (int k = 0; k < 2; k++) yield return new WaitForEndOfFrame();
                        Debug.Log("[L7it] fill test: BounceLight set " + fills[i].ToString("0.00")
                                  + " reads " + bl.intensity.ToString("0.00") + " at the shutter");
                        yield return Shot("09-shutter-fill" + Mathf.RoundToInt(fills[i] * 100f), 15 + i * 3);
                    }
                }
            }
            else
            {
                Debug.Log("[L7it] fill test skipped at " + Time.realtimeSinceStartup.ToString("F2") + " s");
            }

            Debug.Log("[L7it] native shoot done at " + Time.realtimeSinceStartup.ToString("F2") + " s");
            yield return null;
            Application.Quit(0);
        }

        // What is actually on the right-hand side of the street, in the window a plate looks at.
        // The frame shows a black hole where a wall should be, and a hole can be missing geometry or
        // geometry that receives no light: those have different fixes, so this names what is there
        // instead of guessing. For each surface: material, albedo, whether it is on, and the angle
        // between the street-facing normal and the sun - a surface turned away from a 2.5 sun reads
        // black whatever its albedo is. Capped at twenty surfaces, largest first.
        static void VoidProbe(string tag, float zMin, float zMax, float minY = 0.2f)
        {
            var all = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            var pick = new List<MeshRenderer>();
            int found = 0, dark = 0, off = 0, away = 0;
            var sun = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            Light dir = null;
            for (int i = 0; i < sun.Length; i++)
                if (sun[i] != null && sun[i].type == LightType.Directional && sun[i].enabled)
                    if (dir == null || sun[i].intensity > dir.intensity) dir = sun[i];

            for (int i = 0; i < all.Length; i++)
            {
                var r = all[i];
                if (r == null) continue;
                var b = r.bounds;
                if (b.center.x < 0.4f) continue;                       // the right-hand side only
                if (b.max.z < zMin || b.min.z > zMax) continue;
                if (b.max.y < minY || b.min.y > 12f) continue;
                found++;
                var m = r.sharedMaterial;
                float lum = 1f;
                if (m != null && m.HasProperty("_Color"))
                {
                    var c = m.GetColor("_Color");
                    lum = 0.30f * c.r + 0.59f * c.g + 0.11f * c.b;
                }
                if (lum < 0.12f) dark++;
                if (!r.enabled) off++;
                float lit = 1f;
                if (dir != null) lit = Vector3.Dot(Vector3.left, -dir.transform.forward);
                if (lit <= 0f) away++;
                pick.Add(r);
            }

            pick.Sort((a, b2) => b2.bounds.size.sqrMagnitude.CompareTo(a.bounds.size.sqrMagnitude));
            int cap = pick.Count < 20 ? pick.Count : 20;
            Debug.Log("[L7it] voidprobe " + tag + " window z " + zMin.ToString("F0") + ".." + zMax.ToString("F0")
                      + ": " + found + " surfaces on the right, " + dark + " with albedo under 0.12, "
                      + off + " switched off, " + away + " turned away from the sun"
                      + " | sun=" + (dir != null ? dir.intensity.ToString("F2") + " at " + dir.transform.eulerAngles.ToString("F0") : "none")
                      + " ambientMode=" + RenderSettings.ambientMode
                      + " ambientIntensity=" + RenderSettings.ambientIntensity.ToString("F2")
                      + " ambientLight=" + RenderSettings.ambientLight.ToString("F2"));
            for (int i = 0; i < cap; i++)
            {
                var r = pick[i];
                var m = r.sharedMaterial;
                var c = (m != null && m.HasProperty("_Color")) ? m.GetColor("_Color") : Color.magenta;
                float lum = 0.30f * c.r + 0.59f * c.g + 0.11f * c.b;
                float lit = dir != null ? Vector3.Dot(Vector3.left, -dir.transform.forward) : 0f;
                Debug.Log("[L7it] voidprobe " + tag + " " + (i + 1) + " " + r.name
                          + " mat=" + (m != null ? m.name : "null")
                          + " albedo=" + c.ToString("F2") + " lum=" + lum.ToString("F2")
                          + " on=" + r.enabled
                          + " shadow=" + r.shadowCastingMode
                          + " centre=" + r.bounds.center.ToString("F1")
                          + " size=" + r.bounds.size.ToString("F1")
                          + " sunDot=" + lit.ToString("F2"));
            }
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

        // Main's question: he stands on bright paving at the shutter with no contact shadow at all,
        // not a soft one. A 2.50 sun at 35 degrees should throw a hard shape, so either his renderers
        // are not in the caster set, or he is outside the shadow distance of the cascade that covers
        // him, or the AO pass is doing something to the ground. One line per candidate, so the answer
        // is a number. Nothing here changes lighting.
        // Collision without geometry. The shadow probe found two of these: a collider named `col`
        // standing in the lane 2.35 m in front of the ground camera at 0.98 m height with no material,
        // and the same kind of thing under the player's feet. A collider with no renderer is something
        // the walk can be stopped by, or stand on, that the player never sees. This counts them all.
        static void InvisibleColliders()
        {
            var cols = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None);
            int total = 0, hidden = 0;
            for (int i = 0; i < cols.Length; i++)
            {
                var c = cols[i];
                if (c == null) continue;
                total++;
                var r = c.GetComponent<Renderer>();
                if (r != null && r.enabled) continue;
                hidden++;
                var b = c.bounds;
                Debug.Log("[L7it] invisible " + hidden + " " + c.name
                          + " type=" + c.GetType().Name
                          + " on=" + c.gameObject.name
                          + " layer=" + c.gameObject.layer
                          + " centre=" + b.center.ToString("F2")
                          + " size=" + b.size.ToString("F2")
                          + " trigger=" + c.isTrigger
                          + " parent=" + (c.transform.parent != null ? c.transform.parent.name : "root"));
                if (hidden >= 200)
                {
                    Debug.Log("[L7it] invisible list capped at 200 of " + total + " colliders");
                    break;
                }
            }
            Debug.Log("[L7it] invisible total colliders=" + total + " withoutRenderer=" + hidden);
        }

        // A fixed camera rather than the rig, for the frame the lighting agent scores against: the
        // transform the original 05 plate came from, (0, 2.268, -45.671), rot (18, 0, 0), fov 55. The
        // transform is set and the frame rendered in the same call, so LateUpdate never overwrites it.
        //
        // Two things are checked and printed before the shot: whether the lens is inside anything, and
        // how much of the frame is close geometry. If the position is blocked, it steps along the view
        // axis in 25 cm steps, forward and back, and takes the first clear one - and says how far it
        // moved, because a camera that has been moved is no longer the frame anybody predicted.
        static bool CamClear(Vector3 p, Vector3 fwd)
        {
            if (Physics.OverlapSphere(p, 0.30f).Length > 0) return false;
            RaycastHit h;
            if (Physics.Raycast(p, fwd, out h, 1.20f)) return false;
            return true;
        }

        IEnumerator FixedShot(string plate, Vector3 pos, Vector3 euler, float fov, int frame)
        {
            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogWarning("[L7it] fixedcam " + plate + ": no camera");
                yield break;
            }
            var rot = Quaternion.Euler(euler);
            Vector3 fwd = rot * Vector3.forward;
            float[] steps = new float[] { 0f, -0.25f, 0.25f, -0.5f, 0.5f, -0.75f, 0.75f, -1.0f, 1.0f };
            Vector3 chosen = pos;
            float offset = 0f;
            bool clear = false;
            for (int k = 0; k < steps.Length; k++)
            {
                chosen = pos + fwd * steps[k];
                offset = steps[k];
                if (CamClear(chosen, fwd)) { clear = true; break; }
            }
            var inside = Physics.OverlapSphere(chosen, 0.30f);
            cam.transform.position = chosen;
            cam.transform.rotation = rot;
            cam.fieldOfView = fov;

            var rig = Game.Player;
            bool inFrustum = false;
            Vector3 vp = Vector3.zero;
            if (rig != null)
            {
                var b = new Bounds(rig.transform.position + Vector3.up * 0.95f, new Vector3(0.9f, 1.9f, 0.9f));
                var planes = GeometryUtility.CalculateFrustumPlanes(cam);
                inFrustum = GeometryUtility.TestPlanesAABB(planes, b);
                vp = cam.WorldToViewportPoint(rig.transform.position + Vector3.up * 0.95f);
            }

            // How much of the frame is close geometry: 25 rays across the viewport, counted when they
            // hit something nearer than 2.5 m. A third of the picture is about eight of the twenty-five.
            int close = 0;
            for (int i = -2; i <= 2; i++)
            {
                for (int j = -2; j <= 2; j++)
                {
                    var ray = cam.ViewportPointToRay(new Vector3(0.5f + i * 0.2f, 0.5f + j * 0.2f, 0f));
                    RaycastHit h;
                    if (Physics.Raycast(chosen, ray.direction, out h, 2.5f)) close++;
                }
            }

            Debug.Log("[L7it] fixedcam " + plate
                      + " pos=" + chosen.ToString("F3") + " asked=" + pos.ToString("F3")
                      + " moved=" + offset.ToString("F2") + " clear=" + clear
                      + " insideColliders=" + inside.Length
                      + " playerInFrustum=" + inFrustum + " playerVp=" + vp.ToString("F2")
                      + " nearHits=" + close + "/25");
            yield return Shot(plate, frame);
        }

        // The fixed camera the lighting agent scores against, anchored to the player rather than to a
        // world position: the same height and the same yaw and pitch as the original 05, pulled back
        // until the sole is at the distance that plate had. The player is not moved - he is where the
        // run puts him - so the distance is taken from him.
        //
        // It goes back along the horizontal, not along the sloped view axis: the axis drops 18 degrees,
        // so a literal pull-back would end with the lens at 0.71 m off the ground, which is a different
        // shot. Height and angles are held, and the horizontal distance is what changes.
        IEnumerator AnchorShot(string plate, float camY, float soleDist, float pitch, float fov, int frame)
        {
            var cam = Camera.main;
            var rig = Game.Player;
            if (cam == null || rig == null)
            {
                Debug.LogWarning("[L7it] anchorshot " + plate + ": no camera or no player");
                yield break;
            }
            var pp = rig.transform.position;
            float ground = World.SidewalkY;
            float drop = camY - ground;
            float horiz = Mathf.Sqrt(Mathf.Max(1f, soleDist * soleDist - drop * drop));
            var pos = new Vector3(pp.x, camY, pp.z - horiz);
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.Euler(pitch, 0f, 0f);
            cam.fieldOfView = fov;

            var sole = new Vector3(pp.x, ground, pp.z);
            float d = Vector3.Distance(pos, sole);
            Vector3 vp = cam.WorldToViewportPoint(sole);
            var inside = Physics.OverlapSphere(pos, 0.30f);
            int near = 0;
            for (int i = -2; i <= 2; i++)
            {
                for (int j = -2; j <= 2; j++)
                {
                    var ray = cam.ViewportPointToRay(new Vector3(0.5f + i * 0.2f, 0.5f + j * 0.2f, 0f));
                    RaycastHit h;
                    if (Physics.Raycast(pos, ray.direction, out h, 2.5f)) near++;
                }
            }
            // What a literal pull-back along the sloped axis would have done, so the choice is on the record.
            float literal = 5.05f;
            Debug.Log("[L7it] anchorshot " + plate
                      + " pos=" + pos.ToString("F3")
                      + " playerPos=" + pp.ToString("F2")
                      + " camY=" + camY.ToString("F3") + " horiz=" + horiz.ToString("F3")
                      + " distToSole=" + d.ToString("F3")
                      + " soleVp=" + vp.ToString("F3")
                      + " pitch=" + pitch.ToString("0.0") + " fov=" + fov.ToString("0.0")
                      + " insideColliders=" + inside.Length + " nearHits=" + near + "/25"
                      + " literalAxisPullBack=" + literal.ToString("F2") + " m would put camY at "
                      + (camY - Mathf.Sin(pitch * Mathf.Deg2Rad) * literal).ToString("F2"));
            yield return Shot(plate, frame);
        }

        // The ground-centre camera at (0, 1.10, -18) returns a plate with a flat wall filling its right
        // half and no player in it, so the frame the lighting predictions were made on is not a usable
        // comparison. This asks what is actually there: what colliders the camera point sits inside, a
        // fan of rays across the front, and the nearest renderers whether or not they have colliders.
        static void GroundCamProbe()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogWarning("[L7it] groundcam: no camera");
                return;
            }
            var pos = cam.transform.position;
            var cols = Physics.OverlapSphere(pos, 0.35f);
            string inside = cols.Length == 0 ? "none" : "";
            for (int i = 0; i < cols.Length; i++) inside += (i > 0 ? "," : "") + cols[i].name;
            Debug.Log("[L7it] groundcam pos=" + pos.ToString("F2")
                      + " rot=" + cam.transform.eulerAngles.ToString("F0")
                      + " fov=" + cam.fieldOfView.ToString("F0")
                      + " insideColliders=" + cols.Length + " [" + inside + "]");

            float[] yaws = new float[] { -60f, -45f, -30f, -15f, 0f, 15f, 30f, 45f, 60f };
            for (int i = 0; i < yaws.Length; i++)
            {
                var dir = Quaternion.Euler(0f, yaws[i], 0f) * cam.transform.forward;
                RaycastHit hit;
                if (Physics.Raycast(pos, dir, out hit, 12f))
                {
                    var r = hit.collider.GetComponent<Renderer>();
                    Debug.Log("[L7it] groundcam yaw=" + yaws[i].ToString("F0") + " hit=" + hit.collider.name
                              + " mat=" + (r == null || r.sharedMaterial == null ? "none" : r.sharedMaterial.name)
                              + " dist=" + hit.distance.ToString("F2") + " at " + hit.point.ToString("F2"));
                }
                else
                {
                    Debug.Log("[L7it] groundcam yaw=" + yaws[i].ToString("F0") + " hit=none within 12 m");
                }
            }

            var all = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            int n = 0;
            for (int i = 0; i < all.Length && n < 12; i++)
            {
                var r = all[i];
                if (r == null || !r.enabled) continue;
                float d = Vector3.Distance(pos, r.bounds.ClosestPoint(pos));
                if (d > 3.5f) continue;
                Debug.Log("[L7it] groundcam near " + r.name
                          + " mat=" + (r.sharedMaterial == null ? "none" : r.sharedMaterial.name)
                          + " d=" + d.ToString("F2")
                          + " centre=" + r.bounds.center.ToString("F2")
                          + " size=" + r.bounds.size.ToString("F2"));
                n++;
            }
            Debug.Log("[L7it] groundcam near total=" + n);
        }

        static void ShadowProbe(string tag)
        {
            var cam = Camera.main;
            var rig = Game.Player;
            Light sun = null;
            var lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null && lights[i].type == LightType.Directional) { sun = lights[i]; break; }
            }
            Debug.Log("[L7it] shadowprobe " + tag
                      + " shadowDistance=" + QualitySettings.shadowDistance.ToString("0.0")
                      + " cascades=" + QualitySettings.shadowCascades
                      + " res=" + QualitySettings.shadowResolution
                      + " projection=" + QualitySettings.shadowProjection
                      + " sun=" + (sun == null ? "none"
                          : sun.name + " shadows=" + sun.shadows
                            + " strength=" + sun.shadowStrength.ToString("0.00")
                            + " bias=" + sun.shadowBias.ToString("0.0000")
                            + " normalBias=" + sun.shadowNormalBias.ToString("0.00")
                            + " nearPlane=" + sun.shadowNearPlane.ToString("0.00")
                            + " mask=" + sun.cullingMask
                            + " euler=" + sun.transform.eulerAngles.ToString("0.0")));
            if (rig == null || cam == null)
            {
                Debug.LogWarning("[L7it] shadowprobe " + tag + ": no rig or camera");
                return;
            }

            var rs = rig.GetComponentsInChildren<Renderer>(true);
            int on = 0, off = 0, shadowsOnly = 0, recv = 0, outside = 0, maskedOut = 0;
            float far = 0f, bigVol = 0f;
            string biggest = "none";
            for (int i = 0; i < rs.Length; i++)
            {
                var r = rs[i];
                if (r == null) continue;
                if (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.On) on++;
                else if (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) shadowsOnly++;
                else off++;
                if (r.receiveShadows) recv++;
                float d = Vector3.Distance(cam.transform.position, r.bounds.center);
                if (d > far) far = d;
                if (d > QualitySettings.shadowDistance) outside++;
                if (sun != null && (sun.cullingMask & (1 << r.gameObject.layer)) == 0) maskedOut++;
                float v = r.bounds.size.x * r.bounds.size.y * r.bounds.size.z;
                if (v > bigVol)
                {
                    bigVol = v;
                    biggest = r.name + " size=" + r.bounds.size.ToString("F2") + " at " + r.bounds.center.ToString("F2");
                }
            }
            Debug.Log("[L7it] shadowprobe " + tag + " player renderers=" + rs.Length
                      + " castingOn=" + on + " off=" + off + " shadowsOnly=" + shadowsOnly
                      + " receiveShadows=" + recv + " beyondShadowDistance=" + outside
                      + " outsideSunMask=" + maskedOut
                      + " farthest=" + far.ToString("F2") + " m");
            Debug.Log("[L7it] shadowprobe " + tag + " biggest=" + biggest);

            // The paving under him, found by looking down from his hips rather than by name.
            RaycastHit hit;
            if (Physics.Raycast(rig.transform.position + Vector3.up * 1.0f, Vector3.down, out hit, 3.0f))
            {
                var gr = hit.collider.GetComponent<Renderer>();
                Debug.Log("[L7it] shadowprobe " + tag + " groundUnder=" + hit.collider.name
                          + " at " + hit.point.ToString("F2")
                          + " mat=" + (gr == null || gr.sharedMaterial == null ? "none" : gr.sharedMaterial.name)
                          + " groundCast=" + (gr == null ? "n/a" : gr.shadowCastingMode.ToString())
                          + " groundReceive=" + (gr == null ? "n/a" : gr.receiveShadows.ToString()));
            }
            else
            {
                Debug.Log("[L7it] shadowprobe " + tag + " groundUnder=none within 3 m");
            }

            // The AO amount lives on CinematicLook's Preset, which is not public, so the number is
            // taken from the look line already printed above; this says only whether the pass can run
            // at all in this build.
            // Resources.Load, not Shader.Find: Shader.Find resolves a shader by the name declared inside
            // the file, and this one is loaded by its Resources path. The first version of this line used
            // Shader.Find and reported the AO shader missing from a build in which the AO pass was running.
            Debug.Log("[L7it] shadowprobe " + tag + " captureCheap=" + Bootstrap.CaptureCheap
                      + " aoShader=" + (Resources.Load<Shader>("Shaders/CineAO") != null));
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
            {
                var back = new Texture2D(2, 2, TextureFormat.RGB24, false);
                if (back.LoadImage(png))
                {
                    pngRead = true;
                    fromPng = back.GetPixel(W / 2, H / 2);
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
                      + " centrePng=" + (pngRead ? fromPng.r.ToString("0.000") + "/" + fromPng.g.ToString("0.000") + "/" + fromPng.b.ToString("0.000") : "unread"));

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
