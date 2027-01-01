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
            // The shopfront strip, probed here rather than behind the shutter plate's clock gate. That
            // probe has never once run: it sits behind `Time.realtimeSinceStartup < 2600f`, and at 194 s
            // a plate the run reaches that gate at 3009 s. A measurement that loses a race to a plate
            // will keep losing it, so it runs before the slow plates instead of after them.
            VoidProbe("08", 18f, 40f);
            VoidProbe("08upper", 18f, 40f, 4.0f);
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

            // A plate that actually contains a replaced shutter. The sixteen real shutters are on the
            // left facade at z 28 to 62; every plate before this one looked at z -45, which is why the
            // rollershutter run's frame was identical to the one before it and proved nothing. This
            // walks the player to z 24 facing down the street, waits for the follow camera to settle
            // on him there, and shoots the same camera contract as 05.
            //
            // Shot third, not last. It used to sit behind `Time.realtimeSinceStartup < 2600f`, and it
            // was skipped in every single run - 3390 s in one, 2927 s in the next - because a frame
            // under llvmpipe costs about 144 s and the plates ahead of it spent the budget first. A
            // gate that loses a race to the plates will keep losing it, so the plate moved up instead
            // of the ceiling moving up: at this point in the sequence it costs four frames of settle
            // and lands around 1450 s, four times clear of anything observed. The guard stays, well
            // above the longest run on record (3390 s), purely so an abnormally slow run still gives
            // up instead of dying mid-plate with no file. Its label stays 12 so the artifact name is
            // the same one across runs and the plates can be compared by name.
            //
            // What it captures is unchanged by the move: it sets its own rig pose, GroundShot and
            // rotation, the street's lighting is static for the whole run, and the only state the
            // earlier plates leave behind is a pose this block overwrites. The shutter swap has run by
            // frame 5 (PropSwapWait waits four Update frames), so the replaced shutters are in place.
            if (rig != null && Time.realtimeSinceStartup < 4200f)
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
                              + " of " + PropSwap.Placed.Count
                              + " at " + Time.realtimeSinceStartup.ToString("F2") + " s");
                }
                else
                {
                    Debug.LogWarning("[L7it] native shutter plate: no replaced shutter to point at");
                }
                ShadowProbe("08");
                yield return Shot("08-shutter-walk", 12);
            }
            else
            {
                Debug.Log("[L7it] native shutter plate skipped at "
                          + Time.realtimeSinceStartup.ToString("F2") + " s");
            }

            // One fill strength on the shutter camera, read back off the light immediately before the
            // shot because a preset applied on a later frame would silently undo it and the log would
            // be describing a number the picture never had. 0.20 was cut on 1 Jan to buy frames: at
            // 215.6 s a frame it is 648 s, and the fill A/B is a look question a later run can carry.
            //
            // Shot here, straight after the shutter plate, because the rig is already standing at the
            // shutter pose 08 set. On 1 Jan it sat after the ground block and came back photographed
            // from (0.000, 1.100, -18.000) - the ground camera - because that block leaves
            // GroundShot = 1 and nothing set it back. Moving it up removes the need for four reset
            // frames and the bug with them.
            if (rig != null && Time.realtimeSinceStartup < 3600f)
            {
                var bounceGo = GameObject.Find("BounceLight");
                var bl = bounceGo != null ? bounceGo.GetComponent<Light>() : null;
                if (bl == null)
                {
                    Debug.LogWarning("[L7it] fill test: no BounceLight in the scene, the fill plates are impossible");
                }
                else
                {
                    float[] fills = new float[] { 0.28f };
                    for (int i = 0; i < fills.Length; i++)
                    {
                        bl.intensity = fills[i];
                        for (int k = 0; k < 2; k++) yield return new WaitForEndOfFrame();
                        Debug.Log("[L7it] fill test: BounceLight set " + fills[i].ToString("0.00")
                                  + " reads " + bl.intensity.ToString("0.00") + " at the shutter"
                                  + " cam=" + Camera.main.transform.position.ToString("F2"));
                        yield return Shot("09-shutter-fill" + Mathf.RoundToInt(fills[i] * 100f), 15 + i * 3);
                    }
                }
            }
            else
            {
                Debug.Log("[L7it] fill test skipped at " + Time.realtimeSinceStartup.ToString("F2") + " s");
            }

            // The ground pose, as a third plate and only if the clock allows: it is the one view of the
            // derb with no figure in it, which is what the street itself should be judged on. It also
            // needs the three-frame wait that plate 05 never had, because its pose is applied in
            // LateUpdate. If the run is already past half the player's budget, this is the plate that
            // goes, not the two with people in them.
            // 3800, not 1800. Moving the shutter plate to third cost this block its window: it was
            // skipped at 2803.70 s in run 47, and the anchored camera the lighting predictions are
            // written on (05-ground-centre-fixed) never got shot. This build renders at about 216 s a
            // frame - run 47 measured fifteen frames between 515 s and 3749 s - so the block needs
            // roughly 1100 s and lands between 2400 s and 3500 s after the shutter plate. 3800 leaves
            // it room to finish and still gives up cleanly on a run that is genuinely slow.
            if (rig != null && Time.realtimeSinceStartup < 4400f)   // observed block entry 3,924 s; the two classroom plates are inside it, so a slow run must not lose them
            {
                rig.GroundShot = 1;
                Debug.Log("[L7it] native pose 07-ground-street ground=" + rig.GroundShot);
                for (int i = 0; i < 3; i++) yield return new WaitForEndOfFrame();
                GroundCamProbe();
                yield return Shot("07-ground-street", 9);

                // Arm's length on the two props no plate has yet covered: the slatted crates at the
                // derb mouth. Two metres out, at eye height, looking down at them, so the slats and
                // the gaps between them are the subject rather than part of a shopfront.
                Debug.Log("[L7it] native crate plate 13-crate-arm at "
                          + Time.realtimeSinceStartup.ToString("F2") + " s");
                // Aimed at the crate itself, not at where I assumed it was. The first attempt looked
                // at x 2.80 from x 0.60 and came back with two pale slabs: a cafe fridge box at
                // (1.22, 0.52, -64.00) stands between that camera and the crate, which the plate's own
                // nearRenderer lines named. The crate logs at (3.50, 0.47, -64.00), so the camera goes
                // on the crate's side of the fridge.
                // Second attempt, from the open lane instead of the pavement: the first put the lens
                // inside the stall at that corner and came back with a dark mass. LookShot only steps
                // back when the lens is inside a collider, and a stall built from renderers has none.
                yield return LookShot("13-crate-arm",
                                      new Vector3(1.60f, 1.60f, -61.60f),
                                      new Vector3(3.50f, 0.45f, -64.00f), 55f, 21);

                // A roller shutter at arm's length. The bays log their z, and this one is on the west
                // facade at z -51.7, 1.3 m wide: close enough that the slat profile is the subject.
                Debug.Log("[L7it] native shutter plate 14-shutter-arm at "
                          + Time.realtimeSinceStartup.ToString("F2") + " s");
                yield return LookShot("14-shutter-arm",
                                      new Vector3(-1.30f, 1.60f, -51.70f),
                                      new Vector3(-3.00f, 1.40f, -51.70f), 55f, 22);
                // 05-ground-centre used to be shot here, one frame after this one, on the identical
                // camera - run 44's log has both at pos=(0.000, 1.100, -18.000) rot=(3.0, 0.0, 0.0)
                // fov=55.0 - under two names. At 215.6 s a frame that duplicate cost 216 s of a
                // 5400 s clock, so it is gone. 07-ground-street is that frame.
                // The frame the lighting agent asked for, on the transform the original 05 came from.
                // Same height, yaw and pitch as the original 05, pulled back until the sole is 5.1 m
                // away. AnchorShot anchors on the player, so the player has to be standing where he
                // stood when the bands were written: z -45.0, which with camY 2.268 and a 5.107 m
                // stand-off puts the lens at z -49.652 exactly. On 1 Jan this shot followed the
                // shutter plate, which walks him to z 24, and came back at z 19.348 - a different
                // street, and the bands were not scorable off it. Two frames for the teleport to
                // reach the render.
                rig.GroundShot = 0;
                rig.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
                rig.transform.position = new Vector3(0f, World.SidewalkY, -45f);
                Debug.Log("[L7it] native anchor pose z=-45 (the 05 transform) at "
                          + Time.realtimeSinceStartup.ToString("F2") + " s");
                for (int i = 0; i < 2; i++) yield return new WaitForEndOfFrame();
                yield return AnchorShot("05-ground-centre-fixed", 2.268f, 5.107f, 18f, 55f, 11);

                // The 10-stair-approach and 10-stair-side plates are gone. They were shot to explain
                // the six colliders at z -90.70, and that question is answered: five Concrete046 boxes
                // at x -5.20 to -6.90 behind the left facade, climbing 0.19 to 1.14 m. Two plates and
                // their settle were costing about 650 s to re-photograph a settled finding.

                // The classroom wall, and the plate that verifies it rather than assuming it. The
                // 2.2 m gap cut here on 1 Jan is closed: run 50's plate showed the drawn facade solid
                // at that z with an unlit interior behind it, so the hole was invisible and would
                // have walked a player through a wall into a room with no doorway cut for it. This
                // plate now exists to prove the wall is continuous - four metres out in the lane,
                // looking straight at z 22.6, so the frame holds the wall either side of that point
                // and the ground at its foot. The z is printed from the same expression the wall
                // used, on the same line as the plate's name, so a later change is findable from the
                // log alone.
                {
                    // The fallback is the value the gap was cut at when it was observed on 1 Jan, so a
                    // run where the room was never built still points the camera at the right place
                    // and the log says roomBuilt=False rather than aiming at NaN.
                    float gapZ = World.RoomBuilt ? (World.RoomZ0 + World.RoomZ1) * 0.5f : 22.6f;
                    Debug.Log("[L7it] native door plate 11-classroom-door gapZ=" + gapZ.ToString("F1")
                              + " roomBuilt=" + World.RoomBuilt
                              + " at " + Time.realtimeSinceStartup.ToString("F2") + " s");
                    yield return LookShot("11-classroom-door",
                                          new Vector3(0.60f, 1.60f, 26.50f),
                                          new Vector3(-3.00f, 1.30f, gapZ), 55f, 19);

                    // The plate that answers the question the door plate cannot: two metres inside
                    // the doorway, at eye height, aimed at the board. A hole in the facade and a room
                    // behind it look the same from the street; only this frame can tell them apart,
                    // and if it comes back showing a corridor or a flat surface, that is the answer.
                    // 0.9 m off the door's z: the first version aimed straight down the door line and
                    // came back with the back of Salma's head at ten centimetres. The room was there
                    // and the frame could not show it, which is exactly what a plate is for.
                    float inZ = World.RoomBuilt
                        ? Mathf.Clamp(World.ClassDoorZ - 0.9f, World.RoomZ0 + 0.45f, World.RoomZ1 - 0.45f) : gapZ;
                    float inX = -(World.FacadeX + 2.0f);
                    float boardX = World.RoomBuilt ? World.RoomX : -(World.FacadeX + 6.4f);
                    float boardZ = World.RoomBuilt ? (World.RoomZ0 + World.RoomZ1) * 0.5f : inZ;
                    Debug.Log("[L7it] native inside plate 12-classroom-inside doorZ=" + inZ.ToString("F1")
                              + " room=" + World.RoomZ0.ToString("F1") + ".." + World.RoomZ1.ToString("F1")
                              + " roomBuilt=" + World.RoomBuilt
                              + " at " + Time.realtimeSinceStartup.ToString("F2") + " s");
                    yield return LookShot("12-classroom-inside",
                                          new Vector3(inX, 1.60f, inZ),
                                          new Vector3(boardX, 1.75f, boardZ), 55f, 20);
                }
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

        // What is actually in the street in the window a plate looks at, measured as AREA.
        //
        // Rewritten 31 Dec to the lighting agent's spec, because the old probe could not answer the
        // question it was written for. It counted renderers, and one wall is one renderer while one
        // pebble is one, so its counts said nothing about how much of the frame was affected. It also
        // dotted every surface with Vector3.left - the guess that the shopfronts face -X - so its
        // "turned away from the sun" number was the same number for every surface in the band, and on
        // 31 Dec a facade fill aimed on that same guess reached nothing.
        //
        // Everything below is triangle area in square metres, world space, weighted by the true face
        // normal taken from the mesh: area x face normal, accumulated. Vertex normals are smooth-shaded
        // and average a box corner to nothing - the failure the awning cloth had - so they are not used
        // for the measurement. Both sides of the lane are measured, because the left wall is most of
        // the frame and the old x >= 0.4 skip never looked at it once.
        //
        // What it prints: area per 45-degree sector of the horizontal normal for each side of the lane;
        // for the sun and for fill yaws 45/90/135/225, the area whose normal is within 60 degrees of
        // that direction; the area-weighted mean normal, so the dominant facing is one vector; and the
        // black surfaces (albedo luma under 0.12) in square metres with their facing. No cap on the
        // surface list, and the window's world bounds, so the areas can be checked against the geometry.
        static readonly string[] SectorName = { "+Z", "+X+Z", "+X", "+X-Z", "-Z", "-X-Z", "-X", "-X+Z" };

        static int SectorOf(Vector3 n)
        {
            float deg = Mathf.Atan2(n.x, n.z) * Mathf.Rad2Deg;
            if (deg < 0f) deg += 360f;
            int k = (int)((deg + 22.5f) / 45f);
            return k & 7;
        }

        // Albedo luma, with the map sampled when it can be: a dark stone wall is usually a white tint
        // over a dark texture, and the tint alone calls it bright. That is the difference between
        // "the wall is black because nothing lit it" and "the wall is black because it is black".
        static float AlbedoLuma(Material m)
        {
            if (m == null) return 1f;
            Color c = Color.white;
            bool has = false;
            if (m.HasProperty("_BaseColor")) { c = m.GetColor("_BaseColor"); has = true; }
            else if (m.HasProperty("_Color")) { c = m.GetColor("_Color"); has = true; }
            if (!has) return 1f;
            float l = 0.30f * c.r + 0.59f * c.g + 0.11f * c.b;
            Texture2D tex = null;
            if (m.HasProperty("_MainTex")) tex = m.GetTexture("_MainTex") as Texture2D;
            if (tex == null && m.HasProperty("_BaseMap")) tex = m.GetTexture("_BaseMap") as Texture2D;
            if (tex != null && tex.isReadable)
            {
                try
                {
                    int sx = Mathf.Max(1, tex.width / 16), sy = Mathf.Max(1, tex.height / 16);
                    float sum = 0f; int n = 0;
                    for (int y = sy / 2; y < tex.height; y += sy)
                        for (int x = sx / 2; x < tex.width; x += sx)
                        {
                            var p = tex.GetPixel(x, y);
                            sum += 0.30f * p.r + 0.59f * p.g + 0.11f * p.b;
                            n++;
                        }
                    if (n > 0) l *= sum / n;
                }
                catch (Exception) { }
            }
            return l;
        }

        static string AxisName(Vector3 n)
        {
            float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
            if (ax >= ay && ax >= az) return n.x >= 0f ? "+X" : "-X";
            if (ay >= ax && ay >= az) return n.y >= 0f ? "+Y" : "-Y";
            return n.z >= 0f ? "+Z" : "-Z";
        }

        // What the frame is actually made of, measured on the collision shell instead of on renderers.
        //
        // The street is static-batched at the end of World.Build - `StaticBatchingUtility.Combine(Root)`
        // - so every MeshFilter under it hands back no mesh at runtime. A renderer walk therefore
        // measures the cast and the shop signs and calls the result "the street", which is what the
        // voidprobe did on 31 Dec: 14.7 m2 of "right-hand surface" that was one coat, one shirt, a body
        // mesh and two decals.
        //
        // Physics does not batch. The walls, the ground, the kerb and the stair boxes all carry
        // colliders, so a grid of rays over the plate's own camera returns a hit point, a normal and a
        // distance per cell, and the cell's area comes from intersecting the four corner rays with the
        // hit plane - exact on a flat face, and it is the area the frame actually shows.
        //
        // Two numbers, reported separately and neither called a total: this one is the collision shell,
        // the renderer walk is the cast and props. Colliders cover walls, ground, kerb and stairs; they
        // do not cover every prop, and a prop without a collider is invisible here.
        static Vector3 PlaneHit(Camera cam, float px, float py, Vector3 p0, Vector3 n)
        {
            var r = cam.ScreenPointToRay(new Vector3(px, py, 0f));
            float den = Vector3.Dot(r.direction, n);
            if (Mathf.Abs(den) < 1e-5f) return new Vector3(float.NaN, float.NaN, float.NaN);
            float t = Vector3.Dot(p0 - r.origin, n) / den;
            if (t <= 0f) return new Vector3(float.NaN, float.NaN, float.NaN);
            return r.origin + r.direction * t;
        }

        static bool IsCastCollider(Collider c)
        {
            if (c == null) return false;
            if (c.GetComponentInParent<PlayerRig>() != null) return true;
            if (c is CharacterController) return true;
            var t = c.transform;
            for (int i = 0; i < 6 && t != null; i++)
            {
                var n = t.name.ToLowerInvariant();
                if (n.Contains("cast") || n.Contains("fatima") || n.Contains("oued")
                    || n.Contains("salma") || n.Contains("joundy") || n.Contains("bennis")
                    || n.Contains("omar") || n.Contains("larbi")) return true;
                t = t.parent;
            }
            return false;
        }

        static void SurfaceProbe(string plate, Camera cam)
        {
            if (cam == null) return;
            try
            {
                const int gw = 64, gh = 36;
                const float maxDist = 300f;
                float t0 = Time.realtimeSinceStartup;

                var lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
                Light dir = null;
                for (int i = 0; i < lights.Length; i++)
                    if (lights[i] != null && lights[i].type == LightType.Directional && lights[i].enabled)
                        if (dir == null || lights[i].intensity > dir.intensity) dir = lights[i];
                var candName = new List<string>();
                var candDir = new List<Vector3>();
                if (dir != null) { candName.Add("sun"); candDir.Add(-dir.transform.forward); }
                float[] yaws = { 45f, 90f, 135f, 225f };
                for (int i = 0; i < yaws.Length; i++)
                {
                    candName.Add("fill" + yaws[i].ToString("F0"));
                    candDir.Add(-(Quaternion.Euler(4f, yaws[i], 0f) * Vector3.forward));
                }
                Light facLight = null;
                for (int i = 0; i < lights.Length; i++)
                    if (lights[i] != null && lights[i].name.ToLowerInvariant().Contains("facade"))
                        if (facLight == null || lights[i].intensity > facLight.intensity) facLight = lights[i];
                int facIdx = -1;
                if (facLight != null)
                {
                    facIdx = candDir.Count;
                    candName.Add("facade-actual");
                    candDir.Add(-facLight.transform.forward);
                }
                int nc = candDir.Count;
                var candArea = new float[nc];
                var candRight = new float[nc];
                var candLeft = new float[nc];

                float area = 0f, right = 0f, left = 0f, blackArea = 0f;
                var secR = new float[8];
                var secL = new float[8];
                Vector3 sumN = Vector3.zero, sumBlack = Vector3.zero;
                int hits = 0, sky = 0, cast = 0, edge = 0;
                var names = new Dictionary<string, float>();
                var areas = new List<KeyValuePair<float, string>>();

                for (int gy2 = 0; gy2 < gh; gy2++)
                {
                    for (int gx = 0; gx < gw; gx++)
                    {
                        float px = (gx + 0.5f) * W / gw, py = (gy2 + 0.5f) * H / gh;
                        var ray = cam.ScreenPointToRay(new Vector3(px, py, 0f));
                        RaycastHit hit;
                        if (!Physics.Raycast(ray, out hit, maxDist, ~0, QueryTriggerInteraction.Ignore)) { sky++; continue; }
                        if (IsCastCollider(hit.collider)) { cast++; continue; }
                        hits++;
                        Vector3 n = hit.normal;
                        Vector3 p0 = hit.point;
                        Vector3 a = PlaneHit(cam, gx * W / (float)gw, gy2 * H / (float)gh, p0, n);
                        Vector3 b = PlaneHit(cam, (gx + 1) * W / (float)gw, gy2 * H / (float)gh, p0, n);
                        Vector3 c = PlaneHit(cam, (gx + 1) * W / (float)gw, (gy2 + 1) * H / (float)gh, p0, n);
                        Vector3 d = PlaneHit(cam, gx * W / (float)gw, (gy2 + 1) * H / (float)gh, p0, n);
                        float ar = 0.5f * Vector3.Cross(b - a, c - a).magnitude
                                 + 0.5f * Vector3.Cross(c - a, d - a).magnitude;
                        if (float.IsNaN(ar) || float.IsInfinity(ar) || ar > 200f) { edge++; ar = 0f; }
                        area += ar;
                        sumN += n * ar;
                        int sec = SectorOf(n);
                        if (hit.point.x >= 0f) { right += ar; secR[sec] += ar; }
                        else { left += ar; secL[sec] += ar; }
                        for (int k = 0; k < nc; k++)
                            if (Vector3.Dot(n, candDir[k]) > 0.5f)
                            {
                                candArea[k] += ar;
                                if (hit.point.x >= 0f) candRight[k] += ar; else candLeft[k] += ar;
                            }
                        var rend = hit.collider.GetComponent<Renderer>();
                        float lum = AlbedoLuma(rend != null ? rend.sharedMaterial : null);
                        if (lum < 0.12f) { blackArea += ar; sumBlack += n * ar; }
                        string nm = hit.collider.name;
                        if (names.ContainsKey(nm)) names[nm] += ar; else names[nm] = ar;
                    }
                }

                float ms = (Time.realtimeSinceStartup - t0) * 1000f;
                Debug.Log("[L7it] shellprobe " + plate + " cam=" + cam.transform.position.ToString("F2")
                          + " rot=" + cam.transform.eulerAngles.ToString("F0")
                          + " fov=" + cam.fieldOfView.ToString("F1")
                          + " grid " + gw + "x" + gh + " rays, " + maxDist.ToString("F0") + " m: hits=" + hits
                          + " cast=" + cast + " sky=" + sky + " edge=" + edge
                          + " | collision-shell area " + area.ToString("F1") + " m2 (right " + right.ToString("F1")
                          + ", left " + left.ToString("F1") + ") | " + ms.ToString("F0") + " ms");
                for (int k = 0; k < 8; k++)
                {
                    float tot = secR[k] + secL[k];
                    if (tot <= 0f) continue;
                    Debug.Log("[L7it] shellprobe " + plate + " sector " + (k * 45) + ".." + (k * 45 + 45) + " deg ("
                              + SectorName[k] + "): right " + secR[k].ToString("F1") + " m2, left "
                              + secL[k].ToString("F1") + " m2, total " + tot.ToString("F1") + " m2"
                              + (area > 0f ? " " + (100f * tot / area).ToString("F1") + "% of shell" : ""));
                }
                for (int k = 0; k < nc; k++)
                    Debug.Log("[L7it] shellprobe " + plate + " candidate " + candName[k]
                              + " toward=" + candDir[k].ToString("F2")
                              + " area=" + candArea[k].ToString("F1") + " m2"
                              + (area > 0f ? " (" + (100f * candArea[k] / area).ToString("F1") + "% of shell)" : "")
                              + " right " + candRight[k].ToString("F1") + " left " + candLeft[k].ToString("F1"));
                int fi = facIdx >= 0 ? facIdx : 2;
                Debug.Log("[L7it] shellprobe " + plate + " FACADE FILL "
                          + (facLight != null ? "yaw=" + facLight.transform.eulerAngles.y.ToString("F1")
                              + " intensity=" + facLight.intensity.ToString("F2") : "yaw=90 (no FacadeLight)")
                          + ": of " + right.ToString("F1") + " m2 of right-hand shell, "
                          + candRight[fi].ToString("F1") + " m2 faces within 60 degrees of the facade fill"
                          + (right > 0f ? " (" + (100f * candRight[fi] / right).ToString("F1") + "%)" : "")
                          + "; left-hand " + candLeft[fi].ToString("F1") + " m2 of " + left.ToString("F1")
                          + (left > 0f ? " (" + (100f * candLeft[fi] / left).ToString("F1") + "%)" : ""));
                Vector3 mean = sumN.sqrMagnitude > 1e-6f ? sumN.normalized : Vector3.zero;
                Vector3 meanB = sumBlack.sqrMagnitude > 1e-6f ? sumBlack.normalized : Vector3.zero;
                Debug.Log("[L7it] shellprobe " + plate + " mean normal area-weighted=" + mean.ToString("F2")
                          + " dominant=" + AxisName(mean));
                Debug.Log("[L7it] shellprobe " + plate + " black albedo<0.12: " + blackArea.ToString("F1")
                          + " m2 of " + area.ToString("F1")
                          + (area > 0f ? " (" + (100f * blackArea / area).ToString("F1") + "%)" : "")
                          + ", mean facing=" + meanB.ToString("F2") + " dominant=" + AxisName(meanB));
                foreach (var kv in names) areas.Add(new KeyValuePair<float, string>(kv.Value, kv.Key));
                areas.Sort((x, y2) => y2.Key.CompareTo(x.Key));
                string top = "";
                for (int i = 0; i < areas.Count && i < 8; i++)
                    top += (i > 0 ? ", " : "") + areas[i].Value + " " + areas[i].Key.ToString("F1") + " m2";
                Debug.Log("[L7it] shellprobe " + plate + " colliders=" + names.Count + " top: " + top);
            }
            catch (Exception e)
            {
                // A probe must never be able to take a plate down with it.
                Debug.LogError("[L7it] shellprobe " + plate + " threw: " + e);
            }
        }

        // The world is one static batch by the time any probe can run: World.Build ends with
        // StaticBatchingUtility.Combine(Root), and after that every MeshFilter under the street hands
        // back no mesh at all. A renderer walk therefore measures the cast and the shop signs and calls
        // the result "the street" - on 31 Dec, 14.7 m2 of "right-hand surface" that was one coat, one
        // shirt, a body mesh and two decals. So the geometry is photographed on the way past: mesh,
        // world matrix and materials for every MeshFilter under the street root, taken one line before
        // the combine, and the probe walks that list instead of the scene graph.
        public struct MeshSnap
        {
            public Mesh mesh;
            public Matrix4x4 mtx;
            public Material[] mats;
            public string name;
        }
        public static readonly List<MeshSnap> SnapMeshes = new List<MeshSnap>();

        public static void SnapshotWorld(Transform root)
        {
            SnapMeshes.Clear();
            if (root == null)
            {
                Debug.LogWarning("[L7it] mesh snapshot: no street root to photograph");
                return;
            }
            var mfs = root.GetComponentsInChildren<MeshFilter>(true);
            int noMesh = 0;
            long verts = 0;
            for (int i = 0; i < mfs.Length; i++)
            {
                var mf = mfs[i];
                if (mf == null || mf.sharedMesh == null) { noMesh++; continue; }
                var r = mf.GetComponent<Renderer>();
                var sn = new MeshSnap();
                sn.mesh = mf.sharedMesh;
                sn.mtx = mf.transform.localToWorldMatrix;
                sn.mats = r != null ? r.sharedMaterials : null;
                sn.name = mf.gameObject.name;
                SnapMeshes.Add(sn);
                verts += mf.sharedMesh.vertexCount;
            }
            Debug.Log("[L7it] mesh snapshot before the batch: " + SnapMeshes.Count + " meshes, " + verts
                      + " vertices, " + noMesh + " MeshFilters with no mesh, root=" + root.name);
        }

        // What is in the street in the window a plate looks at, measured as AREA.
        //
        // Rewritten twice on 31 Dec. The first version counted renderers, and one wall is one renderer
        // while one pebble is one, so its counts said nothing about how much of the frame was affected;
        // it also dotted every surface with Vector3.left, the guess that the shopfronts face -X, so its
        // "turned away from the sun" number was the same number for every surface in the band.
        //
        // The second version measured area, and its numbers were void for a reason nobody could see
        // from the output: World.Build ends with StaticBatchingUtility.Combine(Root), and after that
        // every MeshFilter under the street hands back no mesh. So the walk measured the cast - 14.7 m2
        // of "right-hand surface" that was one coat, one shirt, a body mesh and two decals - and called
        // it the street. The fix is a snapshot taken one line before the combine, in SnapshotWorld.
        //
        // Everything below is triangle area in square metres, world space, weighted by the true face
        // normal taken from the mesh: area x face normal, accumulated. Vertex normals are smooth-shaded
        // and average a box corner to nothing, so they are not used. Both sides of the lane are
        // measured. Two sources are reported separately and neither is a total: the snapshot (the built
        // world) and the live renderers (the cast, props and signs created outside the batch).
        // Clip a triangle to the probe's window and return the area that survives. The window used to
        // select whole meshes by bounds, which is why a 17.65 m stretch reported 8,732 m2: a wall that
        // runs the length of the derb contributed every triangle it owns. A triangle is clipped against
        // four planes and the surviving polygon's area is what counts. Clipping does not change a face
        // normal, so the normal is still the original triangle's.
        static List<Vector3> ClipPlane(List<Vector3> src, int axis, float value, bool keepAbove)
        {
            var outv = new List<Vector3>(src.Count + 2);
            if (src.Count == 0) return outv;
            for (int i = 0; i < src.Count; i++)
            {
                Vector3 p = src[i], q = src[(i + 1) % src.Count];
                float dp = axis == 1 ? p.y : p.z;
                float dq = axis == 1 ? q.y : q.z;
                bool ip = keepAbove ? dp >= value : dp <= value;
                bool iq = keepAbove ? dq >= value : dq <= value;
                if (ip) outv.Add(p);
                if (ip != iq)
                {
                    float t = (value - dp) / (dq - dp);
                    outv.Add(p + (q - p) * t);
                }
            }
            return outv;
        }

        static float ClipArea(Vector3 a, Vector3 b, Vector3 c, float zMin, float zMax, float minY)
        {
            var poly = new List<Vector3>(5);
            poly.Add(a); poly.Add(b); poly.Add(c);
            poly = ClipPlane(poly, 2, zMin, true);
            poly = ClipPlane(poly, 2, zMax, false);
            poly = ClipPlane(poly, 1, minY, true);
            poly = ClipPlane(poly, 1, 12f, false);
            if (poly.Count < 3) return 0f;
            float sum = 0f;
            for (int i = 1; i + 1 < poly.Count; i++)
                sum += 0.5f * Vector3.Cross(poly[i] - poly[0], poly[i + 1] - poly[0]).magnitude;
            return sum;
        }

        static void VoidProbe(string tag, float zMin, float zMax, float minY = 0.2f)
        {
            float t0 = Time.realtimeSinceStartup;
            try
            {
                var lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
                Light dir = null;
                for (int i = 0; i < lights.Length; i++)
                    if (lights[i] != null && lights[i].type == LightType.Directional && lights[i].enabled)
                        if (dir == null || lights[i].intensity > dir.intensity) dir = lights[i];

                var candName = new List<string>();
                var candDir = new List<Vector3>();
                if (dir != null) { candName.Add("sun"); candDir.Add(-dir.transform.forward); }
                float[] yaws = { 45f, 90f, 135f, 225f };
                for (int i = 0; i < yaws.Length; i++)
                {
                    candName.Add("fill" + yaws[i].ToString("F0"));
                    candDir.Add(-(Quaternion.Euler(4f, yaws[i], 0f) * Vector3.forward));
                }
                int facadeCand = -1;
                Light facLight = null;
                for (int i = 0; i < lights.Length; i++)
                    if (lights[i] != null && lights[i].name.ToLowerInvariant().Contains("facade"))
                        if (facLight == null || lights[i].intensity > facLight.intensity) facLight = lights[i];
                if (facLight != null)
                {
                    facadeCand = candDir.Count;
                    candName.Add("facade-actual");
                    candDir.Add(-facLight.transform.forward);
                }
                int nc = candDir.Count;
                var candArea = new float[nc];
                var candRight = new float[nc];
                var candLeft = new float[nc];

                float areaAll = 0f, areaStreet = 0f, areaRight = 0f, areaLeft = 0f;
                float areaUp = 0f, areaDown = 0f, areaSlant = 0f;
                var sectorRight = new float[8];
                var sectorLeft = new float[8];
                Vector3 sumStreet = Vector3.zero, sumAll = Vector3.zero;
                float areaBlack = 0f, areaBlackStreet = 0f;
                Vector3 sumBlack = Vector3.zero;
                var blackRight = new float[8];
                var blackLeft = new float[8];
                bool haveBounds = false;
                Bounds bounds = new Bounds();
                var rows = new List<KeyValuePair<float, string>>();
                int meshes = 0, noMesh = 0, skinned = 0, tris = 0, offCount = 0;
                int snapUsed = 0, liveUsed = 0;
                const int triBudget = 3000000;

                // One mesh, one world matrix, one material set. Shared by the snapshot walk and the live
                // renderer walk so the two sources are measured by the same arithmetic.
                Action<Mesh, Matrix4x4, Material[], string, Bounds, string> Accumulate =
                    (mesh, mtx, mats, nm, b, src) =>
                    {
                        if (mesh == null || tris > triBudget) return;
                        var verts = mesh.vertices;
                        if (verts == null || verts.Length < 3) { noMesh++; return; }
                        int sub = mesh.subMeshCount;
                        if (sub < 1) { noMesh++; return; }
                        meshes++;
                        if (!haveBounds) { bounds = b; haveBounds = true; }
                        else bounds.Encapsulate(b);

                        float meshArea = 0f;
                        Vector3 meshSum = Vector3.zero;
                        float meshLum = 1f;
                        bool meshBlack = false;
                        for (int s = 0; s < sub; s++)
                        {
                            var mat = (mats != null && mats.Length > 0) ? mats[Mathf.Min(s, mats.Length - 1)] : null;
                            float lum = AlbedoLuma(mat);
                            if (s == 0) meshLum = lum;
                            bool black = lum < 0.12f;
                            if (black) meshBlack = true;
                            var t = mesh.GetTriangles(s);
                            for (int i = 0; i + 2 < t.Length; i += 3)
                            {
                                Vector3 a = mtx.MultiplyPoint3x4(verts[t[i]]);
                                Vector3 b2 = mtx.MultiplyPoint3x4(verts[t[i + 1]]);
                                Vector3 c = mtx.MultiplyPoint3x4(verts[t[i + 2]]);
                                Vector3 cr = Vector3.Cross(b2 - a, c - a);
                                // A triangle wholly inside the window is its own area; only the ones
                                // that straddle a plane are clipped, which is a few per mesh and keeps
                                // the allocation off the hot path.
                                bool inside = a.z >= zMin && b2.z >= zMin && c.z >= zMin
                                           && a.z <= zMax && b2.z <= zMax && c.z <= zMax
                                           && a.y >= minY && b2.y >= minY && c.y >= minY
                                           && a.y <= 12f && b2.y <= 12f && c.y <= 12f;
                                float ar = inside ? 0.5f * cr.magnitude : ClipArea(a, b2, c, zMin, zMax, minY);
                                if (ar <= 1e-6f) continue;
                                Vector3 n = cr.normalized;
                                tris++;
                                areaAll += ar;
                                sumAll += n * ar;
                                float horiz = Mathf.Sqrt(n.x * n.x + n.z * n.z);
                                float cx = (a.x + b2.x + c.x) / 3f;
                                if (horiz >= 0.70f)
                                {
                                    areaStreet += ar;
                                    sumStreet += n * ar;
                                    int sec = SectorOf(n);
                                    if (cx >= 0f) { areaRight += ar; sectorRight[sec] += ar; }
                                    else { areaLeft += ar; sectorLeft[sec] += ar; }
                                    if (black)
                                    {
                                        areaBlackStreet += ar;
                                        sumBlack += n * ar;
                                        if (cx >= 0f) blackRight[sec] += ar; else blackLeft[sec] += ar;
                                    }
                                }
                                else if (n.y > 0.7f) areaUp += ar;
                                else if (n.y < -0.7f) areaDown += ar;
                                else areaSlant += ar;
                                if (black) areaBlack += ar;
                                for (int k = 0; k < nc; k++)
                                    if (Vector3.Dot(n, candDir[k]) > 0.5f)
                                    {
                                        candArea[k] += ar;
                                        if (cx >= 0f) candRight[k] += ar; else candLeft[k] += ar;
                                    }
                                meshArea += ar;
                                meshSum += n * ar;
                            }
                        }
                        Vector3 mn = meshSum.sqrMagnitude > 1e-6f ? meshSum.normalized : Vector3.zero;
                        string matName = (mats != null && mats.Length > 0 && mats[0] != null) ? mats[0].name : "null";
                        rows.Add(new KeyValuePair<float, string>(meshArea,
                            "[L7it] voidprobe " + tag + " surf " + src + " " + nm
                            + " mat=" + matName + " lum=" + meshLum.ToString("F2")
                            + (meshBlack ? " BLACK" : "")
                            + " subs=" + sub
                            + " centre=" + b.center.ToString("F1")
                            + " size=" + b.size.ToString("F1")
                            + " area=" + meshArea.ToString("F1") + " m2"
                            + " normal=" + mn.ToString("F2")));
                    };

                // Source one: the built world, photographed before the batch swallowed it.
                for (int si = 0; si < SnapMeshes.Count; si++)
                {
                    var sn = SnapMeshes[si];
                    if (sn.mesh == null) continue;
                    Bounds sb = sn.mesh.bounds;
                    sb = new Bounds(sn.mtx.MultiplyPoint3x4(sb.center), Vector3.Scale(sb.size, sn.mtx.lossyScale));
                    if (sb.max.z < zMin || sb.min.z > zMax) continue;
                    if (sb.max.y < minY || sb.min.y > 12f) continue;
                    Accumulate(sn.mesh, sn.mtx, sn.mats, sn.name, sb, "snap");
                    snapUsed++;
                }

                // Source two: the live scene graph, which is the cast, the props and the signs - they
                // are parented outside the batch on purpose, so they still have meshes.
                var rends = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
                for (int ri = 0; ri < rends.Length; ri++)
                {
                    var r = rends[ri];
                    if (r == null) continue;
                    if (!r.enabled) { offCount++; continue; }
                    var b = r.bounds;
                    if (b.max.z < zMin || b.min.z > zMax) continue;
                    if (b.max.y < minY || b.min.y > 12f) continue;
                    if (tris > triBudget) break;

                    Mesh mesh = null;
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf != null) mesh = mf.sharedMesh;
                    else
                    {
                        var sk = r as SkinnedMeshRenderer;
                        if (sk != null) { mesh = sk.sharedMesh; skinned++; }
                    }
                    if (mesh == null) { noMesh++; continue; }
                    Accumulate(mesh, r.transform.localToWorldMatrix, r.sharedMaterials, r.name, b, "live");
                    liveUsed++;
                }

                float ms = (Time.realtimeSinceStartup - t0) * 1000f;
                Debug.Log("[L7it] voidprobe " + tag + " window z " + zMin.ToString("F0") + ".." + zMax.ToString("F0")
                          + " y>=" + minY.ToString("F1") + " both sides: snapshot " + SnapMeshes.Count + " meshes ("
                          + snapUsed + " in the window), live " + liveUsed + " renderers, " + tris + " triangles, "
                          + noMesh + " with no mesh, " + offCount + " switched off, " + skinned + " skinned (bind pose)"
                          + " | total " + areaAll.ToString("F1") + " m2"
                          + ", street-facing " + areaStreet.ToString("F1") + " m2"
                          + " (right " + areaRight.ToString("F1") + ", left " + areaLeft.ToString("F1") + ")"
                          + ", up " + areaUp.ToString("F1") + ", down " + areaDown.ToString("F1")
                          + ", slanted " + areaSlant.ToString("F1")
                          + " | " + ms.ToString("F0") + " ms, areas clipped to the window");
                if (haveBounds)
                    Debug.Log("[L7it] voidprobe " + tag + " world bounds of the window: centre=" + bounds.center.ToString("F2")
                              + " size=" + bounds.size.ToString("F2"));
                if (tris > triBudget)
                    Debug.LogWarning("[L7it] voidprobe " + tag + " hit the " + triBudget + " triangle budget: the areas above are a partial total");

                for (int k = 0; k < 8; k++)
                {
                    float tot = sectorRight[k] + sectorLeft[k];
                    Debug.Log("[L7it] voidprobe " + tag + " sector " + (k * 45) + ".." + (k * 45 + 45) + " deg ("
                              + SectorName[k] + "): right " + sectorRight[k].ToString("F1")
                              + " m2, left " + sectorLeft[k].ToString("F1")
                              + " m2, total " + tot.ToString("F1") + " m2"
                              + (areaStreet > 0f ? " " + (100f * tot / areaStreet).ToString("F1") + "% of street-facing" : ""));
                }

                for (int k = 0; k < nc; k++)
                {
                    Debug.Log("[L7it] voidprobe " + tag + " candidate " + candName[k]
                              + " toward=" + candDir[k].ToString("F2")
                              + " area=" + candArea[k].ToString("F1") + " m2"
                              + " (street " + (areaStreet > 0f ? (100f * candArea[k] / areaStreet).ToString("F1") : "0.0") + "%"
                              + ", all " + (areaAll > 0f ? (100f * candArea[k] / areaAll).ToString("F1") : "0.0") + "%)"
                              + " right " + candRight[k].ToString("F1") + " left " + candLeft[k].ToString("F1"));
                }

                // The line the probe exists for: of the right-hand surface, how much faces the fill.
                int fi = facadeCand >= 0 ? facadeCand : 2;
                string facDesc = facadeCand >= 0
                    ? ("yaw=" + facLight.transform.eulerAngles.y.ToString("F1")
                       + " intensity=" + facLight.intensity.ToString("F2") + " on=" + facLight.enabled)
                    : "yaw=90 (no FacadeLight found, using the candidate)";
                Debug.Log("[L7it] voidprobe " + tag + " FACADE FILL " + facDesc + " toward=" + candDir[fi].ToString("F2")
                          + ": of " + areaRight.ToString("F1") + " m2 of right-hand surface, "
                          + candRight[fi].ToString("F1") + " m2 faces within 60 degrees of the facade fill"
                          + (areaRight > 0f ? " (" + (100f * candRight[fi] / areaRight).ToString("F1") + "%)" : "")
                          + "; left-hand " + candLeft[fi].ToString("F1") + " m2 of " + areaLeft.ToString("F1")
                          + (areaLeft > 0f ? " (" + (100f * candLeft[fi] / areaLeft).ToString("F1") + "%)" : "")
                          + "; whole street " + candArea[fi].ToString("F1") + " m2 of " + areaStreet.ToString("F1"));

                Vector3 meanStreet = sumStreet.sqrMagnitude > 1e-6f ? sumStreet.normalized : Vector3.zero;
                Vector3 meanAll = sumAll.sqrMagnitude > 1e-6f ? sumAll.normalized : Vector3.zero;
                Debug.Log("[L7it] voidprobe " + tag + " mean normal area-weighted: street-facing=" + meanStreet.ToString("F2")
                          + " dominant=" + AxisName(meanStreet)
                          + " | all surfaces=" + meanAll.ToString("F2") + " dominant=" + AxisName(meanAll));

                Vector3 meanBlack = sumBlack.sqrMagnitude > 1e-6f ? sumBlack.normalized : Vector3.zero;
                Debug.Log("[L7it] voidprobe " + tag + " black albedo<0.12: " + areaBlack.ToString("F1") + " m2 of "
                          + areaAll.ToString("F1") + (areaAll > 0f ? " (" + (100f * areaBlack / areaAll).ToString("F1") + "%)" : "")
                          + ", street-facing " + areaBlackStreet.ToString("F1") + " m2 of " + areaStreet.ToString("F1")
                          + (areaStreet > 0f ? " (" + (100f * areaBlackStreet / areaStreet).ToString("F1") + "%)" : "")
                          + ", mean facing=" + meanBlack.ToString("F2") + " dominant=" + AxisName(meanBlack));
                for (int k = 0; k < 8; k++)
                {
                    float tot = blackRight[k] + blackLeft[k];
                    if (tot <= 0f) continue;
                    Debug.Log("[L7it] voidprobe " + tag + " black sector " + (k * 45) + ".." + (k * 45 + 45) + " deg ("
                              + SectorName[k] + "): right " + blackRight[k].ToString("F1")
                              + " m2, left " + blackLeft[k].ToString("F1") + " m2, total " + tot.ToString("F1") + " m2");
                }

                rows.Sort((x, y2) => y2.Key.CompareTo(x.Key));
                for (int i = 0; i < rows.Count && i < 40; i++) Debug.Log(rows[i].Value);
                Debug.Log("[L7it] voidprobe " + tag + " done, " + rows.Count + " surfaces, top 40 listed, "
                          + (Time.realtimeSinceStartup - t0).ToString("F2") + " s");
            }
            catch (Exception e)
            {
                // A probe must never be able to take a plate down with it.
                Debug.LogError("[L7it] voidprobe " + tag + " threw: " + e);
            }
        }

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
        // A camera placed at a point and aimed at a target, for asking "is there anything there" about a
        // shape the collider dump found and the renderers did not. Same clearance rule as the fixed
        // camera: if the lens is inside something it steps along the view axis and says how far.
        IEnumerator LookShot(string plate, Vector3 pos, Vector3 target, float fov, int frame)
        {
            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogWarning("[L7it] lookshot " + plate + ": no camera");
                yield break;
            }
            Vector3 dir = (target - pos).normalized;
            float[] steps = new float[] { 0f, -0.25f, 0.25f, -0.5f, 0.5f, -1.0f, 1.0f };
            Vector3 chosen = pos;
            float offset = 0f;
            bool clear = false;
            for (int k = 0; k < steps.Length; k++)
            {
                chosen = pos + dir * steps[k];
                offset = steps[k];
                if (CamClear(chosen, dir)) { clear = true; break; }
            }
            cam.transform.position = chosen;
            cam.transform.rotation = Quaternion.LookRotation((target - chosen).normalized, Vector3.up);
            cam.fieldOfView = fov;

            // What is actually at the target: every renderer within 2.5 m of it, and every collider.
            int rends = 0, cols = 0;
            var all = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                var r = all[i];
                if (r == null || !r.enabled) continue;
                if (Vector3.Distance(r.bounds.ClosestPoint(target), target) > 2.5f) continue;
                Debug.Log("[L7it] lookshot " + plate + " nearRenderer " + r.name
                          + " mat=" + (r.sharedMaterial == null ? "none" : r.sharedMaterial.name)
                          + " centre=" + r.bounds.center.ToString("F2")
                          + " size=" + r.bounds.size.ToString("F2"));
                rends++;
            }
            var hits = Physics.OverlapSphere(target, 1.2f);
            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i];
                var hr = h.GetComponent<Renderer>();
                Debug.Log("[L7it] lookshot " + plate + " collider " + h.name
                          + " visible=" + (hr != null && hr.enabled)
                          + " centre=" + h.bounds.center.ToString("F2")
                          + " size=" + h.bounds.size.ToString("F2"));
                cols++;
            }
            Debug.Log("[L7it] lookshot " + plate + " pos=" + chosen.ToString("F2")
                      + " target=" + target.ToString("F2") + " moved=" + offset.ToString("F2")
                      + " clear=" + clear + " renderersNearTarget=" + rends
                      + " collidersNearTarget=" + cols);
            yield return Shot(plate, frame);
        }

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

        // What a plate actually costs to draw. The shoot went from 2,965 s to 5,321 s for the same
        // eight plates when the scans and the slatted meshes arrived, and a number that size has to
        // be attributed before another prop goes in. Vertex count is available on every imported
        // mesh; triangles only where the asset is readable, so both are printed and the readable
        // count is printed too rather than letting a zero look like an empty scene.
        static void MeshStats(string plate)
        {
            var rends = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            int enabled = 0, verts = 0, tris = 0, readable = 0;
            for (int i = 0; i < rends.Length; i++)
            {
                var r = rends[i];
                if (r == null || !r.enabled) continue;
                enabled++;
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                verts += mf.sharedMesh.vertexCount;
                if (mf.sharedMesh.isReadable)
                {
                    readable++;
                    tris += mf.sharedMesh.triangles.Length / 3;
                }
            }
            Debug.Log("[L7it] meshstats " + plate + " meshRenderers=" + enabled
                      + " vertices=" + verts + " triangles=" + tris + " readableMeshes=" + readable);
        }

        IEnumerator Shot(string plate, int frame)
        {
            MeshStats(plate);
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
            // Asked for before the render, because the copy is made inside OnRenderImage: set it
            // after the render and the first plate would come back with no buffer beside it.
            var aoPost = cam.GetComponent<CinePostEffect>();
            if (aoPost != null) aoPost.KeepAO = true;
            // The frame's own measurement, on the plate's camera, before the render: the collision
            // shell in square metres by facing, which is the number the renderer walk cannot give
            // because the street is one static batch.
            SurfaceProbe(plate, cam);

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

            // The occlusion buffer beside the plate, because a mean of 0.959 does not say whether the
            // pass is a thin veil over the whole frame or a real line at a few creases, and those two
            // want opposite fixes. The image answers it in one look instead of one argument.
            if (aoPost != null && aoPost.AOCopy != null)
            {
                var aoPrev = RenderTexture.active;
                RenderTexture.active = aoPost.AOCopy;
                var aoTex = new Texture2D(aoPost.AOCopy.width, aoPost.AOCopy.height, TextureFormat.RGB24, false);
                aoTex.ReadPixels(new Rect(0, 0, aoPost.AOCopy.width, aoPost.AOCopy.height), 0, 0);
                aoTex.Apply();
                RenderTexture.active = aoPrev;
                var aoPath = Path.Combine(OutDir, name + "_ao.png");
                try
                {
                    File.WriteAllBytes(aoPath, aoTex.EncodeToPNG());
                    Debug.Log("[L7it] ao dump " + aoPath + " " + aoPost.AOCopy.width + "x" + aoPost.AOCopy.height);
                }
                catch (Exception e) { Debug.LogError("[L7it] ao dump failed: " + e.Message); }
                UnityEngine.Object.Destroy(aoTex);
            }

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
