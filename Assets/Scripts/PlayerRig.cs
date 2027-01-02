using System.Collections.Generic;
using UnityEngine;

namespace L7it
{
    public class PlayerRig : MonoBehaviour
    {
        #if UNITY_WEBGL && !UNITY_EDITOR
        // The pose bridge: l7it.jslib supplies L7itPoseGet, and the harness sets the pose from the
        // page instead of pressing a key. This page stops accepting key events after four per load,
        // so a keystroke is not a channel the capture can rely on.
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern int L7itPoseGet();
        // The play flag, from the same file. When the harness sets it, the player prints one line a
        // second saying where it is, where the camera is, and what the game state is: a play proof
        // needs a position delta and a state delta, and neither can be inferred from a picture.
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern int L7itPlayGet();
        float _playT0 = -1f;
        int _playDbg;
        float _playLast;
        int _lastJsPose = -1;
        #endif

        #if !UNITY_WEBGL || UNITY_EDITOR
        // The native player has no page to set a flag, so the play proof reads an environment
        // variable instead. Same instrument, same line, one per frame: where the player is, what a
        // frame costs, and what the game state holds. A play proof needs a position delta and a state
        // delta, and neither can be inferred from a picture - a screenshot can show a dialogue panel
        // and still not say whether the player walked to it or was standing there at boot.
        static int L7itPlayGet()
        {
            return System.Environment.GetEnvironmentVariable("L7IT_PLAY") == "1" ? 1 : 0;
        }
        float _playT0 = -1f;
        int _playDbg;
        float _playLast;
        float _playRt;
        int _playFrames;
        bool _meshCensusDone;

        // What the scene costs, named. 552 M vertices over 11,890 renderers is a number nobody can
        // act on, and it barely moves between plates, so it is not the scene growing between shots.
        // Per mesh it is a short list of things to fix: one asset drawn thousands of times is a
        // batching problem, and one enormous mesh is a decimation problem, and the fix is different.
        // Run once, on the third frame, so the world has finished dressing before it is counted.
        void MeshCensus()
        {
            _meshCensusDone = true;
            var rends = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            var per = new Dictionary<Mesh, int[]>();
            var order = new List<Mesh>();
            int enabled = 0;
            long total = 0;
            for (int i = 0; i < rends.Length; i++)
            {
                var r = rends[i];
                if (r == null || !r.enabled) continue;
                enabled++;
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                var m = mf.sharedMesh;
                total += m.vertexCount;
                int[] row;
                if (!per.TryGetValue(m, out row)) { row = new int[] { 0, m.vertexCount }; per[m] = row; order.Add(m); }
                row[0]++;
            }
            order.Sort(delegate (Mesh a, Mesh b)
            {
                long ta = (long)per[a][0] * per[a][1];
                long tb = (long)per[b][0] * per[b][1];
                return tb.CompareTo(ta);
            });
            Debug.Log("[L7it] meshcensus renderers=" + enabled + " meshes=" + order.Count + " verts=" + total);
            for (int i = 0; i < order.Count && i < 12; i++)
            {
                var m = order[i];
                var row = per[m];
                Debug.Log("[L7it] meshcost #" + (i + 1) + " " + m.name + " renderers=" + row[0]
                          + " vertsEach=" + row[1] + " vertsTotal=" + ((long)row[0] * row[1]));
            }
        }

        void NativePlayLog()
        {
            int on = L7itPlayGet();
            if (_playDbg < 5) { _playDbg++; Debug.Log("[L7it] playjs " + on); }
            if (on <= 0) return;
            if (_playT0 < 0f) { _playT0 = Time.time; _playRt = Time.realtimeSinceStartup; Debug.Log("[L7it] play on"); }
            if (Time.time - _playLast < 0.05f) return;
            _playLast = Time.time;
            _playFrames++;
            float now = Time.realtimeSinceStartup;
            float dt = now - _playRt;
            _playRt = now;
            if (!_meshCensusDone && _playFrames >= 3) MeshCensus();
            var st = Game.State;
            Debug.Log("[L7it] play t=" + (Time.time - _playT0).ToString("F2")
                      + " frame=" + _playFrames + " dt=" + dt.ToString("F2") + "s"
                      + " pos=(" + transform.position.x.ToString("F2") + "," + transform.position.y.ToString("F2") + "," + transform.position.z.ToString("F2") + ")"
                      + " day=" + (st != null ? st.day : -1)
                      + " phase=" + (st != null ? st.phase : -1)
                      + " chapter=" + (st != null && st.chapter != null ? st.chapter : "none")
                      + " place=" + (st != null && st.place != null ? st.place : "none")
                      + " words=" + (st != null && st.words != null ? st.words.Count : -1)
                      + " traces=" + (st != null && st.traces != null ? st.traces.Count : -1));
        }
        #endif
        public Transform Body;
        public Animator Anim;
        public Camera Cam;

        public float WalkSpeed = 2.2f;
        public float RunSpeed = 5.4f;
        public float Speed;

        // camera rig
        public float Yaw = 0f;
        public float Pitch = 18f;
        // 4.5 m, not 3.2. Measured at the shutter, the camera was 2.49 m from the point on the ground
        // under the player and the soles sat 63 percent of a frame below the bottom edge, so the walk
        // - the animation the canon names twice, as sliding and floating feet - could not be seen at
        // all. At 4.5 m and a 2.05 m eye height the distance to the sole is 4.89 m and the sole lands
        // about 40 percent down the frame, which is where a third-person camera belongs.
        public float Dist = 4.15f;
        // A derb is narrow, so the collision below engages constantly in exactly the street this game
        // is set in. It may shorten the distance; it may not put the camera on the player's back.
        // 2.5 m is safe by geometry, not by taste: at 2.5 m horizontal and a 2.05 m eye height the sole
        // sits 39.3 degrees below the horizon, and at pitch 18 the bottom edge of a 55 degree field is
        // 45.5 degrees down, so the feet stay in frame with about 6 degrees to spare even when the
        // collision is fully engaged.
        // THIS FLOOR IS NOT THE FINAL ANSWER. The placement below walks straight back toward the head
        // in 0.15 m steps, so a wall behind the player pulls the camera onto his back instead of
        // letting it slide along the wall. Sliding is the right answer and it is a new placement
        // algorithm, so it needs its own run and its own frame before anyone trusts it. Until then the
        // floor is what keeps the walk visible.
        public float MinDist = 2.5f;
        // When the collision shortens the boom, the camera must look down or the feet leave the frame.
        // The margin is in degrees of view and is subtracted from the half field, so 2.5 means the
        // sole lands inside the bottom edge with a little room rather than exactly on it.
        public float LookMargin = 2.5f;
        public float MaxLookPitch = 45f;
        float _aimPitch = 18f;
        int _logFrames;
        public float Height = 2.05f;

        // Capture-rig poses for checking texture tiling at ground level. Nothing sets this in
        // play: scripts/shoot.js presses 7 (centre road) or 8 (derb), which flips this.
        public int GroundShot;

        // photo mode (driven by Hud)
        public bool PhotoMode;
        public bool FreeCamera;
        public float PhotoDist = 5f;

        int _camLogFrame;
        // What the last frame actually drew. Culled geometry reports isVisible false, geometry that
        // is drawn but black reports true, so one count per plate separates "missing" from "dark".
        Renderer[] _allRend;
        int _rendVis, _rendTotal;
        static string Fmt(Vector3 v)
        {
            return "(" + v.x.ToString("0.00") + "," + v.y.ToString("0.00") + "," + v.z.ToString("0.00") + ")";
        }
        public float PhotoYaw = 0f;
        public float PhotoPitch = 6f;
        public float PhotoFov = 60f;
        public Vector3 FreePos;
        public bool Frozen;        // options open
        public bool HeadBob = true;
        public bool CameraSway = true;

        // Conversation camera: one camera for every scene in the game.
        public bool Conversation;
        public Transform ConversationTarget;
        float _handheld;
        float _bobT;
        float _freeYaw, _freePitch;

        Vector3 _camPos;
        bool _camInit;
        float _targetY;
        // A camera line is only worth reading if it describes the frame that gets photographed.
        // The old print ran in Tick, before LateUpdate had applied the pose, so the line carried
        // the previous frame's camera. This flag defers it to the end of the frame.
        bool _camPrint;

        public void Init()
        {
            Cam = Camera.main;
            if (Cam == null)
            {
                var go = new GameObject("MainCamera");
                go.tag = "MainCamera";
                Cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            Cam.fieldOfView = 55f;
            Cam.nearClipPlane = 0.12f;
            Cam.farClipPlane = 600f;
            Cam.allowHDR = true;
            _targetY = transform.position.y;
            _camPos = transform.position - Vector3.forward * Dist + Vector3.up * Height;
            _camInit = true;
            FreePos = _camPos;
        }

        public void Tick(Vector2 move, bool run, Vector2 look, float dt)
        {
            #if !UNITY_WEBGL || UNITY_EDITOR
            NativePlayLog();
            #endif
            // Absolute, not toggles. A pose that a plate depends on must not be able to be left in
            // a stale state by a missed keystroke: build 12 pressed 8, F3, 1 and 2 for four plates
            // and every one of them came back on pose 1's camera, because F4 - the reset - never
            // arrived and the toggles then flipped back to where they started. Pressing 7 now
            // always means pose 1, 8 always pose 2, F3 always pose 3. F4 still clears.
            // Every key the page receives, logged. Build 23's input stopped dead after the second
            // pose: 05 and 06 took their cameras and printed their lines, then twelve plates got
            // nothing at all. F4 is the browser's address-bar shortcut and pressing it takes focus
            // off the page, so the clear that was supposed to follow the derb pose is the moment
            // the keyboard went away. This line makes that visible instead of inferable.
            string kn = "?";
            if (Input.anyKeyDown)
            {
                foreach (KeyCode kc in System.Enum.GetValues(typeof(KeyCode)))
                {
                    if (Input.GetKeyDown(kc)) { kn = kc.ToString(); break; }
                }
                _lastKey = kn;
                _keysSeen++;
            }
            int gsBefore = GroundShot;
            // The pose keys used to be 4,5,6,7 - the same digits CinematicLook binds to EarlyMorning,
            // Midday, Golden and Night. Holding 7 to set ground-centre also put the scene into Night,
            // which is why the plates were rendered Flat with a 0.0032 probe while the look log said
            // Trilight. Poses live on F5..F9 now and the look keeps the digits.
            if (Input.GetKeyDown(KeyCode.F5)) GroundShot = 1;
            if (Input.GetKeyDown(KeyCode.F6)) GroundShot = 2;
            // 5 is the shaded-lane plate: eye height on the centreline, three-quarter onto the
            // shaded side of the lane. Every other ground pose looks at the sunlit half or down
            // the road, so the surface the plates are judged on had no view of its own.
            // Alpha5, not 9 and not F6: 9 raises the cast sheet's lineup, and F6 is the browser's
            // address bar - build 23 pressed F6 and no camera line ever arrived.
            if (Input.GetKeyDown(KeyCode.F7)) GroundShot = 5;
            // 6 is the walk camera: it stands 3.2 m behind and 0.9 m to the side of a pedestrian
            // in trousers and looks at their hips. Every character in the cast wears a djellaba to
            // the ankles, so no plate in thirteen builds showed a foot, a knee or a stride, and
            // the crowd's 1.25 m/s clip speed has never been measured against the ground.
            if (Input.GetKeyDown(KeyCode.F8)) GroundShot = 6;
            if (Input.GetKeyDown(KeyCode.F3)) GroundShot = 3;
            // A ground pose that stays on is not a cosmetic problem: LateUpdate returns before the
            // normal camera runs, so the next plate is a copy of this one and the HUD never gets
            // its state back. Toggling with the same key is one dropped keystroke away from that,
            // which is what happened on build 9 - 10-beat-matin came out as 06-ground-derb. This
            // is the unconditional way out, and the capture presses it after every ground plate.
            // Escape, not F4. F4 is browser-reserved like F5 and F6, so the clear never arrived
            // either: build 23 pressed F4 after every ground plate and every plate after the derb
            // stayed on ground=2 - 09-ground-shade, all six cross frames, both walk frames, both
            // beats. One key that never reached the page kept the camera pinned for the rest of
            // the run. Escape is dispatched and demonstrably reaches the page (the dialogue step
            // uses it).
            if (Input.GetKeyDown(KeyCode.Escape)) GroundShot = 0;
            // 4 is the crossing camera: fixed, side-on to the derb mouth, for judging a walk as a
            // sequence rather than a still. F5 flips it, F4 still clears everything.
            // Absolute too: F5 always means the crossing camera. The burst that judges a walk is six
            // frames from this camera and nothing else, so a missed keystroke must not leave it
            // somewhere else - and a second F5 must not switch it off. F4 clears.
            // Alpha4, not F5. F5 is the browser's reload and F6 focuses the address bar: both were
            // dispatched and neither ever produced a camera line in any build, which is why the
            // crossing camera never arrived and the six cross frames were copies of whatever the
            // lens was pointing at. The digit keys are the ones that demonstrably work - 7 and 8
            // have moved the camera in every build they were used in.
            if (Input.GetKeyDown(KeyCode.F9)) GroundShot = 4;
            // A pose change prints its camera on the frame it takes effect, with no key press from
            // the harness: that is the reading that says whether the pose key did anything at all.
            if (GroundShot != gsBefore) _camPrint = true;
            // One line per key press that says what the pose switch did with it. Build 24 answered
            // 7, 8 and F3 and stayed silent for 5, 6, 1 and 2, which could be a keyboard that
            // stopped arriving or a switch with no case for those poses - and those two need
            // different fixes. This line separates them: `changed` means the branch ran,
            // `no change` means the key arrived and fell through.
            if (kn != "?")
                Debug.Log("[L7it] posekey " + kn + " -> ground=" + GroundShot
                          + (GroundShot != gsBefore ? " (changed)" : " (no change)")
                          + " n=" + _keysSeen + " t=" + Time.realtimeSinceStartup.ToString("F1"));
            // A frame's first question is whether the things in it are drawn at all, and the answer
            // belongs next to the picture, not in an argument afterwards. shoot.js presses 0
            // immediately before every shot, so `[L7it] vis visible=N of M` lands on its own line
            // right above that plate's marker. It is read before the Frozen check on purpose: the
            // cast sheet freezes the camera, and that plate needs a count more than any other.
            // F2, not 0: CinematicLook binds Alpha0 to a cinematic closeup, so pressing 0 before
            // every plate would have posed the camera for every frame in the set.
            // The pose bridge. This page stops accepting key events after four per page load - build 26
            // and build 27 both show exactly four, then silence, with the hold length making no
            // difference - so the capture cannot set a pose with a keyboard. window.l7itPose(n) sets a
            // number in the page; l7it.jslib reads it back here and the same pose path runs, camera
            // line and all. No focus, no dispatch, no frame timing.
            #if UNITY_WEBGL && !UNITY_EDITOR
            int jsPose = L7itPoseGet();
            if (jsPose >= 0 && jsPose != _lastJsPose)
            {
                _lastJsPose = jsPose;
                int jsBefore = GroundShot;
                GroundShot = jsPose;
                if (GroundShot != jsBefore) _camPrint = true;
                Debug.Log("[L7it] posejs " + jsPose + " -> ground=" + GroundShot
                          + (GroundShot != jsBefore ? " (changed)" : " (no change)"));
            }
            // Five reads, zeros included. A silent play pass could not say whether the page never
            // set the flag or the game never saw it, and those are different bugs with different
            // fixes. This prints the value the game actually reads, not the one the harness set.
            int jsPlay = L7itPlayGet();
            if (_playDbg < 5) { _playDbg++; Debug.Log("[L7it] playjs " + jsPlay); }
            if (jsPlay > 0)
            {
                if (_playT0 < 0f) { _playT0 = Time.time; Debug.Log("[L7it] play on"); }
                if (Time.time - _playLast >= 1f)
                {
                    _playLast = Time.time;
                    var st = Game.State;
                    Debug.Log("[L7it] play t=" + (Time.time - _playT0).ToString("F1")
                              + " pos=(" + transform.position.x.ToString("F2") + "," + transform.position.y.ToString("F2") + "," + transform.position.z.ToString("F2") + ")"
                              + " cam=" + (Cam != null
                                  ? "(" + Cam.transform.position.x.ToString("F2") + "," + Cam.transform.position.y.ToString("F2") + "," + Cam.transform.position.z.ToString("F2") + ")"
                                  : "none")
                              + " day=" + (st != null ? st.day : -1)
                              + " phase=" + (st != null ? st.phase : -1)
                              + " chapter=" + (st != null && st.chapter != null ? st.chapter : "none")
                              + " place=" + (st != null && st.place != null ? st.place : "none")
                              + " words=" + (st != null && st.words != null ? st.words.Count : -1)
                              + " traces=" + (st != null && st.traces != null ? st.traces.Count : -1));
                }
            }
            #endif
            if (Input.GetKeyDown(KeyCode.F2))
            {
                CountVisible();
                Debug.Log("[L7it] vis visible=" + _rendVis + " of " + _rendTotal);
                // What is actually in the frame, named. The lighting agent can measure that the
                // right half of 05-ground-centre is 0.031 dark but cannot tell a facade that
                // ambient never reaches from a dark prop standing in front of one, and neither can
                // any number of pixels. Two rays through fixed viewport points, each naming the
                // nearest renderer whose bounds it crosses, settle it in one build.
                ProbePixel(0.50f, 0.50f);
                ProbePixel(0.75f, 0.50f);
                // The two pale panels in 05-ground-centre. The lighting agent measured them at mean
                // 0.74, std 0.02, and the same pixels read 0.73 to 0.75 under Night at ambient 0.05:
                // a 6.25x change in ambient light moved them by less than 0.02 while every lit
                // surface in the frame moved 0.3 to 0.6. A surface whose brightness does not follow
                // the light is not being lit by it - an unlit shader, an emissive material, or a
                // material that never got its texture. These rays go through that region of that
                // camera, viewport x 0.05..0.20 and y 0.30..0.56, and name whatever they hit and
                // what it carries. Naming only: nothing here changes a material.
                for (int pi = 0; pi < PanelProbe.Length; pi += 2) ProbePixel(PanelProbe[pi], PanelProbe[pi + 1]);
                // The red board that floats free of anything, upper right of centre in the same
                // frame. Same question, same answer line.
                ProbePixel(0.77f, 0.53f);
                // Naming two objects is not the same as finding a class. A surface that does not
                // respond to ambient is a kind of object, not a pair of objects in one frame, so
                // this counts the whole scene the same way and prints the count and the first
                // examples. Read-only: it reports what each material is, and changes none of them.
                SweepNotLit();
                // Headwear against skulls, for the whole row at once. The cast sheet is the one
                // controlled frame - clean background, six bodies in a line - so it is where a
                // placement fault should be readable in a single screen rather than one character
                // at a time on the street.
                LogHeadwear();
                // The plate's camera, printed with the plate. Build 11 wrote four plates that were
                // one frame and nothing in the log said the camera had not moved, so the harness
                // believed it. shoot.js now reads this line and fails the run when two plates share
                // a camera; a plate that did not move is a fault, not a picture.
                //
                // Printed at the end of LateUpdate, not here. Build 14 read this line as proof that
                // a pose key had moved the camera and got the camera from before the pose: Tick runs
                // before LateUpdate, and the ground poses are applied in LateUpdate, so every pose
                // plate was measured one frame behind the frame it was photographing.
                _camPrint = true;
            }
            if (Frozen) return;
            if (PhotoMode && FreeCamera)
            {
                TickFreeCamera(move, run, look, dt);
                return;
            }

            // camera orbit
            Yaw += look.x;
            Pitch = Mathf.Clamp(Pitch - look.y, -25f, 62f);

            var rot = Quaternion.Euler(Pitch, Yaw, 0f);
            var fwd = rot * Vector3.forward;
            fwd.y = 0f;
            fwd.Normalize();
            var right = Vector3.Cross(Vector3.up, fwd) * -1f;

            var dir = fwd * move.y + right * move.x;
            if (dir.sqrMagnitude > 1f) dir.Normalize();

            bool moving = dir.sqrMagnitude > 0.002f;
            float target = moving ? (run ? RunSpeed : WalkSpeed) : 0f;
            Speed = Mathf.MoveTowards(Speed, target, (run ? 14f : 9f) * dt);

            if (moving)
            {
                var want = Quaternion.LookRotation(dir, Vector3.up);
                Body.rotation = Quaternion.Slerp(Body.rotation, want, 10f * dt);
                transform.position += dir * Speed * dt;
            }
            else
            {
                transform.position += Body.forward * Speed * dt * 0.35f;
            }

            // stay on the street, step up onto the pavements
            var p = transform.position;
            bool inRoomZone = World.RoomBuilt && p.z > World.RoomZ0 + 0.5f && p.z < World.RoomZ1 - 0.5f;
            float minX = inRoomZone ? World.RoomX + 0.8f : -World.FacadeX + 0.9f;
            p.x = Mathf.Clamp(p.x, minX, World.FacadeX - 0.9f);
            p.z = Mathf.Clamp(p.z, World.ZMin + 3f, World.ZMax - 3f);
            if (p.x < -World.FacadeX + 0.2f)
                p.z = Mathf.Clamp(p.z, World.RoomZ0 + 0.7f, World.RoomZ1 - 0.7f);
            float wantY = Mathf.Abs(p.x) > World.RoadHalf ? World.SidewalkY : 0f;
            _targetY = Mathf.Lerp(_targetY, wantY, 10f * dt);
            p.y = _targetY;
            transform.position = p;

            if (Anim != null)
            {
                Anim.SetFloat("speed", Mathf.Clamp01(Speed / RunSpeed));
                Anim.SetBool("run", Speed > WalkSpeed + 0.4f);
            }
        }

        void TickFreeCamera(Vector2 move, bool run, Vector2 look, float dt)
        {
            _freeYaw += look.x;
            _freePitch = Mathf.Clamp(_freePitch - look.y, -80f, 80f);
            var rot = Quaternion.Euler(_freePitch, _freeYaw, 0f);
            float sp = (run ? 12f : 4.5f) * dt;
            FreePos += rot * new Vector3(move.x * sp, 0f, move.y * sp);
            if (move.y == 0f && move.x == 0f) { }
            FreePos.y = Mathf.Max(0.35f, FreePos.y);
            Cam.transform.position = FreePos;
            Cam.transform.rotation = rot;
            Cam.fieldOfView = PhotoFov;
        }

        // Name the nearest renderer under a viewport point. Bounds rather than colliders: the
        // world's primitives have their colliders destroyed at build, so a physics raycast hits
        // almost nothing and would answer "no hit" for a wall that is plainly in the frame.
        // Viewport points through the panel region of the ground camera, in pairs.
        static readonly float[] PanelProbe =
        {
            0.06f, 0.32f, 0.06f, 0.44f, 0.06f, 0.54f,
            0.10f, 0.32f, 0.10f, 0.44f, 0.10f, 0.54f,
            0.14f, 0.32f, 0.14f, 0.44f, 0.14f, 0.54f,
            0.18f, 0.32f, 0.18f, 0.44f, 0.18f, 0.54f,
        };

        // Which materials in this scene are outside the lighting model, counted rather than
        // guessed: every MeshRenderer whose shader is not a lit one, every material with emission
        // on, and every one with no texture in its main slot. The last is reported separately
        // because a flat-coloured Standard material legitimately has no texture and still answers
        // to the light, while an unlit or emissive one cannot.
        void SweepNotLit()
        {
            var all = Object.FindObjectsOfType<MeshRenderer>();
            int total = 0, notLit = 0, emissive = 0, noTex = 0;
            var examples = new System.Text.StringBuilder();
            int shown = 0;
            for (int i = 0; i < all.Length; i++)
            {
                var r = all[i];
                if (r == null || !r.enabled) continue;
                total++;
                var m = r.sharedMaterial;
                string sh = (m != null && m.shader != null) ? m.shader.name : "none";
                bool lit = sh.IndexOf("Standard", System.StringComparison.OrdinalIgnoreCase) >= 0
                        || sh.IndexOf("Lit", System.StringComparison.OrdinalIgnoreCase) >= 0
                        || sh.IndexOf("Diffuse", System.StringComparison.OrdinalIgnoreCase) >= 0
                        || sh.IndexOf("Nature", System.StringComparison.OrdinalIgnoreCase) >= 0
                        || sh.IndexOf("VertexLit", System.StringComparison.OrdinalIgnoreCase) >= 0;
                bool em = m != null && (m.IsKeywordEnabled("_EMISSION")
                        || (m.HasProperty("_EmissionColor") && m.GetColor("_EmissionColor").maxColorComponent > 0.001f));
                bool nt = m == null || !m.HasProperty("_MainTex") || m.GetTexture("_MainTex") == null;
                if (!lit) notLit++;
                if (em) emissive++;
                if (nt) noTex++;
                if ((!lit || em) && shown < 12)
                {
                    shown++;
                    examples.Append(" | ").Append(r.gameObject.name)
                            .Append(" mat=").Append(m != null ? m.name : "none")
                            .Append(" sh=").Append(sh)
                            .Append(!lit ? " NOTLIT" : "").Append(em ? " EMISSIVE" : "")
                            .Append(" tex=").Append(nt ? "NULL" : "set")
                            .Append(" pos=").Append(r.transform.position.x.ToString("F1"))
                            .Append(",").Append(r.transform.position.y.ToString("F1"))
                            .Append(",").Append(r.transform.position.z.ToString("F1"));
                }
            }
            Debug.Log("[L7it] sweep meshRenderers=" + total + " notLit=" + notLit
                      + " emissive=" + emissive + " noTexture=" + noTex + examples);
        }

        // The cast sheet's upper band, asked for by CastSheet on the frame it shows the lineup.
        // Three objects and a curved shape have floated above that lineup in every sheet, and no
        // spawn-time record explains them: every cast3d line carries a body, and the six stand on
        // the floor within a centimetre. So they are named here rather than argued about.
        bool _probeSheetBand;
        public void ProbeSheetBandNextFrame() { _probeSheetBand = true; }
        void ProbeSheetBandNow()
        {
            ProbePixel(0.25f, 0.83f);
            ProbePixel(0.35f, 0.83f);
            ProbePixel(0.45f, 0.83f);
            ProbePixel(0.55f, 0.83f);
        }

        void ProbePixel(float ux, float uy)
        {
            if (Cam == null) return;
            Ray ray = Cam.ViewportPointToRay(new Vector3(ux, uy, 0f));
            Renderer best = null;
            float bestD = float.MaxValue;
            var all = Object.FindObjectsOfType<MeshRenderer>();
            for (int i = 0; i < all.Length; i++)
            {
                var r = all[i];
                if (r == null || !r.enabled) continue;
                float d;
                if (!r.bounds.IntersectRay(ray, out d)) continue;
                if (d < bestD) { bestD = d; best = r; }
            }
            string px = "px=(" + ux.ToString("F2") + "," + uy.ToString("F2") + ")";
            if (best == null)
            {
                Debug.Log("[L7it] probe " + px + " no renderer under this ray within the scene");
                return;
            }
            // Ambient actually arriving at the hit point, evaluated from the same spherical
            // harmonics the shader uses. If this reads the 0.183 the renderer reports, the ambient
            // is arriving and something else is eating it; if it reads near zero on a surface that
            // is visibly black while a shopfront two metres away is lit, the surface is outside the
            // probe and the fault is settings, not another lighting pass over the street.
            float amb = -1f;
            try
            {
                var sh = RenderSettings.ambientProbe;
                var dirs = new Vector3[] { -ray.direction.normalized };
                // SphericalHarmonicsL2.Evaluate wants Color[] for its out parameter, not float[]
                // (build 25 died on CS1503 at this line). The channels come back as linear floats,
                // which is exactly what the luma wants.
                // One result per direction, not three. Build 27 threw on every probe with
                // "Length of the directions array and the results array must match", which is why every
                // probe line in every build printed sh=-1.0000: the catch ran, the number was the
                // sentinel, and the black wall was never measured at all.
                var res = new Color[dirs.Length];
                sh.Evaluate(dirs, res);
                amb = 0.2126f * res[0].r + 0.7152f * res[0].g + 0.0722f * res[0].b;
            }
            catch (System.Exception e) { Debug.Log("[L7it] probe SH failed: " + e.Message); }
            var m = best.sharedMaterial;
            Debug.Log("[L7it] probe " + px + " hit=" + best.gameObject.name
                      + " mat=" + (m != null ? m.name : "none")
                      + " shader=" + (m != null && m.shader != null ? m.shader.name : "none")
                      + " dist=" + bestD.ToString("F2")
                      + " y=" + best.transform.position.y.ToString("F2")
                      + " sh=" + amb.ToString("F4")
                      + " ambMode=" + RenderSettings.ambientMode.ToString()
                      + " ambInt=" + RenderSettings.ambientIntensity.ToString("F2")
                      + " ao=" + (m != null && m.HasProperty("_OcclusionStrength") ? m.GetFloat("_OcclusionStrength").ToString("F2") : "n/a")
                      // Three numbers that separate a dark light from a white material lit badly from a
                      // shared material mutated by another consumer. _Color is what the shader multiplies the
                      // texture by; the texture name says whether the slot arrived at all; the instance id
                      // says whether this wall shares one material instance with every other wall on the slot.
                      + " col=" + (m != null && m.HasProperty("_Color") ? m.GetColor("_Color").ToString("F3") : "n/a")
                      + " tex=" + (m != null && m.HasProperty("_MainTex") && m.GetTexture("_MainTex") != null ? m.GetTexture("_MainTex").name : "NULL")
                      + " texSlot=" + (m != null && m.HasProperty("_MainTex"))
                      + " emission=" + (m != null && (m.IsKeywordEnabled("_EMISSION") || (m.HasProperty("_EmissionColor") && m.GetColor("_EmissionColor").maxColorComponent > 0.001f)))
                      // GetInstanceID() became a hard error in Unity 6.7 (CS0619, "use GetEntityId
                      // instead"), and it is the reason builds 30, 31, 34, 35 and 36 never compiled.
                      // The field only has to say whether two walls share one material instance, and
                      // the object hash answers that without an API Unity has deprecated.
                      + " matId=" + (m != null ? m.GetHashCode().ToString() : "none"));
        }

        // Every hair, hijab and turban holder in the scene, with its world y, next to the y of the
        // skull it belongs to. One line each, so the row reads top to bottom.
        void LogHeadwear()
        {
            var all = Object.FindObjectsOfType<Transform>();
            int n = 0;
            for (int i = 0; i < all.Length; i++)
            {
                var t = all[i];
                if (t == null) continue;
                var nm = t.name;
                if (nm == null) continue;
                bool isHijab = nm.StartsWith("hijab");
                bool isTurban = nm.StartsWith("turban");
                bool isHair = nm.StartsWith("hair_");
                if (!isHijab && !isTurban && !isHair) continue;
                n++;
                // The body this holder hangs from, and the skull it is meant to cover.
                Transform bodyT = t.parent;
                float skullY = float.NaN;
                if (bodyT != null && bodyT.parent != null) bodyT = bodyT.parent;
                if (bodyT != null)
                {
                    var sm = bodyT.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                    if (sm.Length > 0 && sm[0].bounds.size.y > 0.2f) skullY = sm[0].bounds.max.y - sm[0].bounds.size.y * 0.08f;
                }
                // Measure the mesh that draws, not the transform that holds it: the holder sits at
                // the body's origin by design and its vertices carry the offset.
                var hmr = t.GetComponent<MeshRenderer>();
                Vector3 hc = hmr != null ? hmr.bounds.center : t.position;
                Debug.Log("[L7it] headwear " + nm + " meshY=" + hc.y.ToString("F3")
                          + " holderY=" + t.position.y.ToString("F3")
                          + " skullY=" + (float.IsNaN(skullY) ? "?" : skullY.ToString("F3"))
                          + " dy=" + (float.IsNaN(skullY) ? "?" : (hc.y - skullY).ToString("F3"))
                          + " rot=" + t.eulerAngles.ToString("F0"));
            }
            Debug.Log("[L7it] headwear count=" + n);
        }

        // Frame time, once a second, because there is no frame-time number anywhere in the build
        // and every capture takes 25 minutes for a dozen plates with nothing saying whether that
        // is the renderer or the harness. One line, no per-frame spam.
        float _ftAccum;
        int _ftFrames;
        string _lastKey = "none";
        bool _gpuLogged;
        int _keysSeen;
        void FrameTimeTick()
        {
            _ftAccum += Time.unscaledDeltaTime;
            _ftFrames++;
            if (!_gpuLogged)
            {
                // The capture runs in GitHub Actions with no GPU, so its frame time is a software
                // rasteriser's, not the phone's. Name the device once, next to the first frame
                // number, so nobody quotes CI as if it were the device he plays on.
                _gpuLogged = true;
                Debug.Log("[L7it] gpu device=" + SystemInfo.graphicsDeviceName
                          + " type=" + SystemInfo.graphicsDeviceType
                          + " vendor=" + SystemInfo.graphicsDeviceVendor
                          + " api=" + SystemInfo.graphicsDeviceVersion
                          + " shaderLevel=" + SystemInfo.graphicsShaderLevel);
            }
            if (_ftAccum < 1f) return;
            // The heartbeat carries the key count so a page that stopped receiving input reads as
            // a number that stopped moving, not as silence.
            Debug.Log("[L7it] frame ms=" + (_ftAccum * 1000f / _ftFrames).ToString("F1")
                      + " fps=" + _ftFrames.ToString("F1")
                      + " over=" + _ftAccum.ToString("F2") + "s keys=" + _keysSeen + " last=" + _lastKey);
            _ftAccum = 0f;
            _ftFrames = 0;
        }

        void CountVisible()
        {
            if (_allRend == null || _allRend.Length == 0)
            {
                if (Game.World == null || Game.World.Root == null) return;
                _allRend = Game.World.Root.GetComponentsInChildren<Renderer>(true);
                _rendTotal = _allRend.Length;
            }
            int n = 0;
            for (int i = 0; i < _allRend.Length; i++)
            {
                var r = _allRend[i];
                if (r != null && r.isVisible) n++;
            }
            _rendVis = n;
        }

        public void LateUpdate()
        {
            FrameTimeTick();
            LateUpdateCamera();
            // The sheet's camera is set by CastSheet, not by a pose, so these rays wait one frame
            // for it and then run once.
            if (_probeSheetBand) { _probeSheetBand = false; ProbeSheetBandNow(); }
            if (!_camPrint) return;
            _camPrint = false;
            if (Cam == null) return;
            Debug.Log("[L7it] cam pos=" + Cam.transform.position.ToString("F3")
                      + " rot=" + Cam.transform.eulerAngles.ToString("F2")
                      + " fov=" + Cam.fieldOfView.ToString("F1")
                      + " ground=" + GroundShot + " frozen=" + Frozen);
        }

        void LateUpdateCamera()
        {
            if (Cam == null) return;

            if (GroundShot != 0)
            {
                // Ground level, looking along the street: the frame the texture pass is judged on.
                // Ground level, looking along the street. The derb is not a view along the street at
                // all: its mouth is at x = -3.42 and the alley runs west from there, so this pose
                // stands inside it looking down the tunnel. Standing in the carriageway looking
                // north never showed the derb, whatever else was set.
                // The third pose is the one the road has been argued about without: standing where
                // the player stands, pitched down at the ground under the camera. Every other plate
                // looks at the horizon, where the road is a thin band at the bottom of the frame.
                // The crossing camera. The derb's mouth is at x = -3.42 and the alley runs west,
                // so this stands eight metres south of the mouth at eye height looking north across
                // it: anyone walking in or out crosses the frame side-on. First attempt - the plate
                // decides, and if it shows a wall the number that moves is the z of this position.
                if (GroundShot == 4)
                {
                    Cam.transform.position = new Vector3(-3.42f, 1.55f, -50f);
                    Cam.transform.rotation = Quaternion.Euler(5f, 180f, 0f);
                    Cam.fieldOfView = 50f;
                    return;
                }
                if (GroundShot == 6)
                {
                    // Follow a pedestrian, not a cast member: the crowd is the only thing in the
                    // street whose legs are visible. The camera sits behind and to the side so the
                    // planted foot is against the road, which is what tells a stride from a skate.
                    // Say what was searched for and how many candidates there were, before
                    // falling back. Build 23's walk pair fell back to the ground pose and the
                    // frames were a near-black street with no way to tell a wrong name from a
                    // crowd that had not spawned yet: `found=0` answers that in one line.
                    Transform ped = null;
                    int nPed = 0;
                    string firstPed = "none";
                    var allT = Object.FindObjectsOfType<Transform>();
                    for (int i = 0; i < allT.Length; i++)
                    {
                        var tn = allT[i] != null ? allT[i].name : null;
                        if (tn == null || !tn.StartsWith("Cast_ped_")) continue;
                        nPed++;
                        if (firstPed == "none") firstPed = tn;
                        if (ped == null && tn == "Cast_ped_hoodie") ped = allT[i];
                        else if (ped == null && tn == "Cast_ped_jeans") ped = allT[i];
                    }
                    if (ped == null && nPed > 0)
                    {
                        for (int i = 0; i < allT.Length; i++)
                        {
                            var tn = allT[i] != null ? allT[i].name : null;
                            if (tn != null && tn.StartsWith("Cast_ped_")) { ped = allT[i]; break; }
                        }
                    }
                    Debug.Log("[L7it] walkcam looking for Cast_ped_hoodie, found=" + nPed + " first=" + firstPed);
                    var pedGo = ped != null ? ped.gameObject : null;
                    if (pedGo != null)
                    {
                        Vector3 pf = pedGo.transform.forward;
                        pf.y = 0f;
                        if (pf.sqrMagnitude < 0.01f) pf = Vector3.forward;
                        pf.Normalize();
                        Vector3 ps = Vector3.Cross(Vector3.up, pf);
                        Vector3 cp = pedGo.transform.position - pf * 3.2f + ps * 0.9f + Vector3.up * 1.55f;
                        Cam.transform.position = cp;
                        Cam.transform.rotation = Quaternion.LookRotation(pedGo.transform.position + Vector3.up * 0.95f - cp);
                        Cam.fieldOfView = 42f;
                        return;
                    }
                    // No pedestrian to follow: fall back to the ground-centre camera rather than
                    // leaving the lens wherever the last plate put it.
                    Cam.transform.position = new Vector3(0f, 1.10f, -18f);
                    Cam.transform.rotation = Quaternion.Euler(3f, 0f, 0f);
                    Cam.fieldOfView = 55f;
                    return;
                }
                if (GroundShot == 5)
                {
                    // 65 degrees of yaw put the lens on the right-hand facade and filled the frame
                    // with plaster. The lane runs along z, so looking down it is yaw 0; a lean of
                    // 20 degrees onto the shaded side shows that face without losing the road, and
                    // 12 degrees of pitch puts the surface in the lower half.
                    Cam.transform.position = new Vector3(0f, 1.58f, -30f);
                    Cam.transform.rotation = Quaternion.Euler(12f, 20f, 0f);
                    Cam.fieldOfView = 65f;
                    return;
                }
                if (GroundShot == 3)
                {
                    Cam.transform.position = transform.position + Vector3.up * 1.55f;
                    Cam.transform.rotation = Quaternion.Euler(35f, Yaw, 0f);
                    Cam.fieldOfView = 55f;
                    return;
                }
                // The derb camera stood at (-8, 1.10, -58) yaw 90, facing +x into the alley's side
                // wall eight metres south of the mouth. Every plate taken on it - 06, 08-cross-0
                // through 5, 10 and 12 - was the same dark image (med 0.031, three of them
                // byte-identical), because nothing that moves is ever in that frame. Same spot,
                // same alley, now at eye height and yawed 30 degrees onto the mouth at
                // x = -3.42, z = -50, so the cast crosses it and the sunlit lane is behind them.
                // The derb opening spans z = -61 to -55 in the side=-1 facade and runs 13 m back
                // in -x, so the alley's axis is x and its centreline is z = -58. Yaw 90 looks
                // along that axis toward the mouth and the sunlit lane; yaw 30 (build 21) looked
                // at the alley's own side wall. This stands 3.5 m inside the mouth, on the
                // centreline, at eye height, with a wider lens so the mouth fills the frame.
                Vector3 gp = GroundShot == 1 ? new Vector3(0f, 1.10f, -18f) : new Vector3(-7f, 1.55f, -58f);
                Cam.transform.position = gp;
                Cam.transform.rotation = GroundShot == 1 ? Quaternion.Euler(3f, 0f, 0f) : Quaternion.Euler(2f, 90f, 0f);
                Cam.fieldOfView = GroundShot == 1 ? 55f : 60f;
                return;
            }

            if (Conversation)
            {
                TickConversation();
                return;
            }

            if (PhotoMode)
            {
                if (FreeCamera)
                {
                    Cam.fieldOfView = PhotoFov;
                    return;
                }
                var rot = Quaternion.Euler(PhotoPitch, PhotoYaw, 0f);
                var focus = transform.position + Vector3.up * 1.45f;
                var want = focus - rot * Vector3.forward * PhotoDist;
                want.x = Mathf.Clamp(want.x, -World.FacadeX + 0.7f, World.FacadeX - 0.7f);
                want.y = Mathf.Max(0.6f, want.y);
                Cam.transform.position = Vector3.Lerp(Cam.transform.position, want, 12f * Time.unscaledDeltaTime);
                Cam.transform.rotation = rot;
                Cam.fieldOfView = PhotoFov;
                return;
            }

            Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, 55f, 8f * Time.deltaTime);

            var r = Quaternion.Euler(Pitch, Yaw, 0f);
            // Where the camera wants to be: behind the head, along the reverse view direction.
            var head = transform.position + Vector3.up * Height;
            Vector3 back = -(r * Vector3.forward);
            Vector3 desired = head + back * Dist;
            desired.x = Mathf.Clamp(desired.x, -World.FacadeX + 0.7f, World.FacadeX - 0.7f);
            desired.y = Mathf.Max(0.55f, desired.y);

            // Place it, then prove it. Two older versions failed here and are worth not repeating:
            // one pushed the camera 30 cm off whatever it overlapped, and ClosestPoint inside a
            // convex shape returns a degenerate direction, so the camera stayed inside the player's
            // body and every frame was the inside of the mesh; the other shortened the boom in
            // 0.15 m steps until nothing overlapped, which in a derb put the lens on his back. The
            // placement below is a search, not a push, and it prefers a sideways swing to a
            // shorter boom.
            // Slide before closing. A derb does not always give four metres straight back, and the old
            // answer was to walk the camera onto the player's back in 0.15 m steps. A third person
            // camera slides instead: it keeps the boom and swings sideways until the lane lets it
            // through, and only gives up length when the lane will not. If every sideways direction is
            // blocked too, it goes up and over rather than closing in, and the pitch curve below turns
            // that into a high angle shot, which is a legitimate way to film a narrow street.
            Vector3 placed = desired;
            string hitNames = "none";
            int steps = 0;
            bool cleared = false;
            if ((desired - head).magnitude > 0.05f)
            {
                float[] swings = new float[] { 0f, 15f, -15f, 30f, -30f, 45f, -45f, 60f, -60f, 75f, -75f, 90f, -90f };
                float bestLen = 0f, bestYaw = 0f;
                for (int i = 0; i < swings.Length; i++)
                {
                    var swingRot = Quaternion.Euler(Pitch, Yaw + swings[i], 0f);
                    Vector3 swingBack = -(swingRot * Vector3.forward);
                    string h;
                    float clear = ClearAlong(head, swingBack, Dist, out h);
                    if (clear > bestLen + 0.01f) { bestLen = clear; bestYaw = swings[i]; hitNames = h; }
                    if (clear >= Dist - 0.05f)
                    {
                        bestLen = Dist; bestYaw = swings[i]; hitNames = "none"; cleared = true; steps = i;
                        break;
                    }
                }
                if (cleared)
                {
                    placed = head - (Quaternion.Euler(Pitch, Yaw + bestYaw, 0f) * Vector3.forward) * Dist;
                }
                else if (bestLen >= MinDist)
                {
                    // A partial slide: the boom is kept at the length the lane actually allows.
                    placed = head - (Quaternion.Euler(Pitch, Yaw + bestYaw, 0f) * Vector3.forward) * (bestLen - 0.05f);
                    steps = -1;
                }
                else
                {
                    // Nowhere sideways. Go up and over, keeping the least-swung yaw, and let the pitch
                    // curve look down on him from there.
                    for (float lift = 0.5f; lift <= 4.0f; lift += 0.5f)
                    {
                        Vector3 upHead = head + Vector3.up * lift;
                        var liftRot = Quaternion.Euler(Pitch, Yaw + bestYaw, 0f);
                        Vector3 liftBack = -(liftRot * Vector3.forward);
                        string lh;
                        float liftClear = ClearAlong(upHead, liftBack, Dist, out lh);
                        if (liftClear >= Dist * 0.75f)
                        {
                            placed = upHead + liftBack * (Dist - 0.05f);
                            if (lh != "none") hitNames = lh;
                            cleared = true; steps = 100 + (int)(lift * 2f);
                            break;
                        }
                    }
                    if (!cleared)
                    {
                        placed = head + Vector3.up * 3f - (Quaternion.Euler(Pitch, Yaw, 0f) * Vector3.forward) * MinDist;
                        steps = 999;
                    }
                }
                // Nothing may end up inside the player.
                if ((placed - head).magnitude < MinDist)
                    placed = head + (placed - head).normalized * MinDist;
            }

            // A blocked boom must not just shorten, it must look down. At 2.6 m with the camera 2.74 m
            // above the sole the sole sits 48 degrees below the horizon, and the bottom edge of a 55
            // degree field at pitch 18 is 45.5 degrees down, which is exactly why the feet leave the
            // frame the moment the derb refuses four metres. The pitch that keeps the sole inside the
            // frame is atan(up / flat) minus half the field plus a margin, and it only bites when the
            // boom is short: at 4 m of flat distance the same arithmetic asks for 7 degrees and the
            // field's own 18 already covers it. The position is not moved by this, only the aim.
            float upSole = placed.y - transform.position.y;
            float flatSole = new Vector2(placed.x - transform.position.x, placed.z - transform.position.z).magnitude;
            _aimPitch = Pitch;
            if (flatSole > 0.2f && Cam != null)
            {
                float halfFov = Cam.fieldOfView * 0.5f;
                float need = Mathf.Atan2(upSole, flatSole) * Mathf.Rad2Deg - halfFov + LookMargin;
                _aimPitch = Mathf.Clamp(Mathf.Max(Pitch, need), Pitch, MaxLookPitch);
            }

            // One line, so the console says what the camera did instead of leaving the frame to
            // argue for itself. It fires whenever the camera could not be cleared, and otherwise
            // every 30 frames.
            _camLogFrame++;
            if (!cleared || _camLogFrame % 30 == 0 || _camLogFrame <= 12)
            {
                CountVisible();
                Debug.Log("[L7it] cam " + _camLogFrame + ": desired=" + Fmt(desired) + " placed=" + Fmt(placed)
                          + " hits=" + hitNames + " steps=" + steps + " cleared=" + (cleared ? "true" : "false")
                          + " pitchField=" + Pitch.ToString("0.0") + " pitchUsed=" + _aimPitch.ToString("0.0")
                          + " distField=" + Dist.ToString("0.00") + " distMin=" + MinDist.ToString("0.00")
                          + " playerVp=" + Cam.WorldToViewportPoint(transform.position + Vector3.up * 1.0f).x.ToString("0.00")
                          + "," + Cam.WorldToViewportPoint(transform.position + Vector3.up * 1.0f).y.ToString("0.00")
                          + " visible=" + _rendVis + " of " + _rendTotal);
            }

            var target = placed;
            if (!_camInit) { _camPos = target; _camInit = true; }
            // A target that moved more than half a metre in one frame is a pose change or a world that
            // is still being placed, not a walk. Snapping there is what makes a plate honest: the
            // first native run measured a camera 77 percent of the way to where it was going, and a
            // frame that catches the camera in transit reports numbers the player never sees.
            _camPos = (target - _camPos).magnitude > 0.5f ? target : Vector3.Lerp(_camPos, target, 9f * Time.deltaTime);

            // Head bob and camera sway: small, switchable in the options screen.
            var bob = Vector3.zero;
            if (HeadBob && Speed > 0.05f)
            {
                _bobT += Time.deltaTime * (4.2f + Speed * 1.1f);
                bob = Vector3.up * (Mathf.Sin(_bobT * 2f) * 0.022f * Mathf.Clamp01(Speed / WalkSpeed));
            }
            var sway = CameraSway ? new Vector3(Mathf.Sin(_bobT * 0.7f) * 0.012f, 0f, 0f) : Vector3.zero;
            if (++_logFrames % 90 == 0)
                Debug.Log("[L7it] rig pos=" + transform.position.x.ToString("0.0") + "," + transform.position.z.ToString("0.0")
                          + " yaw=" + Yaw.ToString("0.0") + " dist=" + Dist.ToString("0.0")
                          + " cam=" + Cam.transform.position.x.ToString("0.0") + "," + Cam.transform.position.y.ToString("0.0") + "," + Cam.transform.position.z.ToString("0.0"));
            Cam.transform.position = _camPos + bob;
            // The rotation used to be a LookRotation from the camera to a point at eye height on the
            // player. That throws the pitch away: a camera 2.5 m back at the same height as the point
            // it is aimed at is level, whatever Pitch says, which is why the frame measured 9.7
            // degrees with the field at 18 and the ground was never in shot. Pitch and Yaw are the
            // aim; the collision moves the camera, it does not re-aim it.
            Cam.transform.rotation = Quaternion.Euler(_aimPitch, Yaw, 0f) * Quaternion.Euler(sway.y, sway.x, sway.z);
            if (!cleared || _camLogFrame % 30 == 0 || _camLogFrame <= 12)
                Debug.Log("[L7it] cam aim pitchField=" + Pitch.ToString("0.0")
                          + " pitchUsed=" + _aimPitch.ToString("0.0")
                          + " yaw=" + Yaw.ToString("0.0")
                          + " boom=" + (Cam.transform.position - (transform.position + Vector3.up * Height)).magnitude.ToString("0.00")
                          + " hits=" + hitNames + " steps=" + steps + " cleared=" + (cleared ? "true" : "false"));
        }

        // How far the camera can go along a direction before something that is not the player is in
        // the way, and a description of what stopped it. The description carries the collider's world
        // bounds because every collision box in EnvArt is called "col": a name that says nothing on
        // its own, and the size and height say whether it was the facade, the kerb or the floor.
        float ClearAlong(Vector3 from, Vector3 dir, float len, out string hit)
        {
            hit = "none";
            float nearest = len;
            var cast = Physics.SphereCastAll(from, 0.25f, dir, len, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < cast.Length; i++)
            {
                var c = cast[i].collider;
                if (c == null) continue;
                if (c.transform == transform || c.transform.IsChildOf(transform)) continue;
                if (cast[i].distance < nearest) { nearest = cast[i].distance; hit = Describe(c); }
            }
            return nearest;
        }

        static string Describe(Collider c)
        {
            var b = c.bounds;
            return c.name + "[" + b.size.x.ToString("0.0") + "x" + b.size.y.ToString("0.0") + "x" + b.size.z.ToString("0.0")
                   + "@" + b.center.x.ToString("0.0") + "," + b.center.y.ToString("0.0") + "," + b.center.z.ToString("0.0") + "]";
        }

        // Start a conversation on this person. Shoulder, eye height, 50mm, a very light
        // handheld, and no cut inside a line: the camera never jumps while someone is talking.
        public void Focus(Transform target)
        {
            Conversation = true;
            ConversationTarget = target;
            _handheld = 0f;
        }

        public void Clear()
        {
            Conversation = false;
            ConversationTarget = null;
        }

        void TickConversation()
        {
            if (Cam == null) return;

            // 50mm on a 35mm frame is about 40 degrees across; on a phone held landscape the
            // vertical figure that reads the same is about 24. We sit a touch wider at 30 so two
            // heads and both shoulders fit without cropping.
            Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, 30f, 6f * Time.unscaledDeltaTime);

            var me = transform.position + Vector3.up * 1.62f;
            var other = ConversationTarget != null
                ? ConversationTarget.position + Vector3.up * 1.62f
                : me + transform.forward * 2f;

            var line = other - me;
            line.y = 0f;
            if (line.sqrMagnitude < 0.01f) line = transform.forward;
            line.Normalize();
            var side = Vector3.Cross(Vector3.up, line);

            // Over the right shoulder, a step back, at eye height; look a third of the way from
            // the other person's face back toward the player so both read in frame.
            var want = me - line * 1.35f - side * 0.62f;
            var lookAt = Vector3.Lerp(other, me, 0.35f);

            // Never inside a wall.
            var ray = want - me;
            float len = ray.magnitude;
            if (len > 0.05f)
            {
                var hits = Physics.RaycastAll(me, ray / len, len, ~0, QueryTriggerInteraction.Ignore);
                float nearest = len;
                for (int i = 0; i < hits.Length; i++)
                {
                    if (hits[i].collider == null) continue;
                    if (hits[i].collider.transform.IsChildOf(transform)) continue;
                    if (hits[i].distance < nearest) nearest = hits[i].distance;
                }
                if (nearest < len - 0.01f) want = me + ray / len * Mathf.Max(0.35f, nearest - 0.2f);
            }

            // Handheld: two slow sines at different rates. Never enough to notice as movement,
            // enough that the frame is not a still.
            _handheld += Time.unscaledDeltaTime;
            var drift = new Vector3(Mathf.Sin(_handheld * 0.61f) * 0.012f, Mathf.Sin(_handheld * 0.43f) * 0.009f, 0f);

            _camPos = _camInit ? Vector3.Lerp(_camPos, want, 4.5f * Time.unscaledDeltaTime) : want;
            _camInit = true;
            Cam.transform.position = _camPos + drift;

            var look = lookAt - Cam.transform.position;
            if (look.sqrMagnitude > 0.001f)
                Cam.transform.rotation = Quaternion.Slerp(
                    Cam.transform.rotation,
                    Quaternion.LookRotation(look) * Quaternion.Euler(drift.y * 40f, drift.x * 40f, 0f),
                    6f * Time.unscaledDeltaTime);
        }

        // Used by the cast sheet: park the camera where it is wanted and leave it there.
        public void FreezeCamera(Vector3 pos, Vector3 lookAt, float fov)
        {
            PhotoMode = true;
            FreeCamera = true;
            FreePos = pos;
            var dir = (lookAt - pos).normalized;
            _freeYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            _freePitch = -Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) * Mathf.Rad2Deg;
            PhotoFov = fov;
            if (Cam != null)
            {
                Cam.transform.position = pos;
                Cam.transform.rotation = Quaternion.LookRotation(dir);
                Cam.fieldOfView = fov;
            }
        }

        public void EnterPhotoMode()
        {
            PhotoMode = true;
            PhotoYaw = Yaw;
            PhotoPitch = Pitch;
            PhotoDist = Dist;
            PhotoFov = 60f;
            FreePos = Cam.transform.position;
            _freeYaw = Yaw;
            _freePitch = Pitch;
        }

        public void ExitPhotoMode()
        {
            PhotoMode = false;
            FreeCamera = false;
            Cam.fieldOfView = 55f;
        }
    }
}
