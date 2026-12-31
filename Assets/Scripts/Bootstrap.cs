using UnityEngine;

namespace L7it
{
    public class Bootstrap : MonoBehaviour
    {
        // The street crowd cycles the roster so no two pedestrians share a face and a build.
        static readonly string[] PedLooks = { "mehdi", "karim", "omar", "joundy", "larbi", "bennis", "fatima" };

        // Capture presets. The headless capture runs on a software rasteriser, and build 55 proved
        // the page stops answering the debugger at full quality: every Runtime.evaluate timed out,
        // every screenshot timed out, and not one plate was shot in 32 minutes. `?capture=fast`
        // drops what costs the most per pixel and nothing that changes the composition, so motion,
        // framing and the walk can still be judged. `?capture=hero` keeps the full look and is the
        // only thing that may be shown as the game.
        public static int CapturePreset;            // 0 none, 1 fast, 2 hero, 3 lean

        // The seed a capture run builds the world with, printed in the log beside every plate's boot.
        // Fixed rather than random: two runs of the same commit must place the crowd and the props the
        // same way, or a plate comparison measures the crowd instead of the change.
        public const int WorldSeed = 20261231;
        public static bool CaptureFast { get { return CapturePreset == 1; } }
        // lean is the diagnostic: the derb, the player and the grade, and nothing else that costs a
        // frame. Build 53 shot plates at 4 to 20 s a frame; anything above 60 s and the capture's
        // debugger can never get a word in, which is exactly the wedge build 55 and part 218 hit.
        public static bool CaptureLean { get { return CapturePreset == 3; } }
        public static bool CaptureCheap { get { return CaptureFast || CaptureLean; } }

        // Boot timing. Build 55 and part 218 both went silent after the last boot line with no
        // evidence of which stage stopped, so every stage now says when it finished, and the first
        // twelve frames say how long each one took. A frame that never completes is then visible as
        // the absence of a line rather than as a theory.
        static float _stage0;
        static void Stage(string name)
        {
            float now = Time.realtimeSinceStartup;
            if (_stage0 <= 0f) _stage0 = now;
            Debug.Log("[L7it] stage " + name + " at " + now.ToString("F2") + " s (+" + (now - _stage0).ToString("F2") + ")");
        }

        System.Collections.IEnumerator FrameProbe()
        {
            for (int i = 0; i < 12; i++)
            {
                yield return new WaitForEndOfFrame();
                Debug.Log("[L7it] frame " + i + " dt=" + Time.deltaTime.ToString("F2")
                          + " t=" + Time.realtimeSinceStartup.ToString("F2"));
            }
            Debug.Log("[L7it] frame probe done at " + Time.realtimeSinceStartup.ToString("F2") + " s");
        }

        static int ParseCapture(string url)
        {
            if (string.IsNullOrEmpty(url)) return 0;
            if (url.Contains("capture=hero")) return 2;
            if (url.Contains("capture=none")) return 0;
            if (url.Contains("capture=lean")) return 3;
            if (url.Contains("capture=fast")) return 1;
            // The headless capture serves the build from its own loopback server. A page loaded from
            // there is a capture, not a player, so it gets the fast preset unless the URL says
            // otherwise. This exists because the alternative is one wasted 30-minute run per build
            // while the workflow and the game are changed in separate pushes, and the rule is that a
            // run never goes out with two changes pending.
            if (url.Contains("127.0.0.1:8080") || url.Contains("localhost:8080")) return 3;
            return 0;
        }

        void Awake()
        {
            Stage("awake");
            // A native player has no URL, so the capture is turned on from the command line and the
            // preset stays at "none", which is the full look. Parsed before anything is built so the
            // log names the directory even when the boot is what fails.
            NativeShoot.Parse();
            Game.State = PlayerState.Load();
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            // Shadows are only ever enabled by Settings.Apply(), and until now that was called from the
            // options panel alone - so the sun was configured and cast nothing until a player opened
            // the menu. Apply at boot, before anything is built.
            Settings.Apply();
            Stage("settings");

            // Prove the shadow state from the log instead of trusting the code: QA reads this line.
            FrenchDB.Load();

            Debug.Log("[L7it] quality shadows=" + QualitySettings.shadows
                      + " distance=" + QualitySettings.shadowDistance
                      + " cascades=" + QualitySettings.shadowCascades
                      + " level=" + QualitySettings.GetQualityLevel());

            CapturePreset = ParseCapture(Application.absoluteURL);
            // A native player has no URL, so ParseCapture answers "none" and the log would say none
            // while the frame is the full look. The native capture is a hero capture by definition:
            // full quality, full look, 1280x720, and the PNG name carries the word.
            if (NativeShoot.Active) CapturePreset = 2;
            if (CaptureCheap)
            {
                QualitySettings.shadows = ShadowQuality.Disable;
                QualitySettings.shadowDistance = 0f;
                QualitySettings.antiAliasing = 0;
                QualitySettings.pixelLightCount = 1;
            }
            Debug.Log("[L7it] capture preset=" + (CaptureLean ? "lean" : CaptureFast ? "fast" : (CapturePreset == 2 ? "hero" : "none"))
                      + " shadows=" + QualitySettings.shadows
                      + " distance=" + QualitySettings.shadowDistance
                      + " aa=" + QualitySettings.antiAliasing
                      + " url=" + Application.absoluteURL);

            // Determinism for captures. Unity's global RNG is seeded from the clock, so the same commit
            // built twice puts the pedestrians, the traffic and the loose props in different places -
            // and on 31 Dec a pale cart appearing between two plates moved the whole-frame median by
            // 0.035, which is larger than the fill change those two runs were measuring. A capture run
            // seeds the world and prints the seed, so two plates differ only by what was changed
            // between them. An interactive run keeps the clock: a crowd that repeats exactly every
            // time is a worse street to play in.
            if (NativeShoot.Active)
            {
                Random.InitState(WorldSeed);
                Debug.Log("[L7it] world seed " + WorldSeed + " applied (capture run, deterministic)");
            }
            else
            {
                Debug.Log("[L7it] world seed " + WorldSeed + " not applied (interactive run)");
            }

            // camera first, so PlayerRig can find it
            var camGo = new GameObject("MainCamera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.6f, 0.72f, 0.85f);

            var worldGo = new GameObject("World");
            var world = worldGo.AddComponent<World>();
            Game.World = world;
            world.Build();
            Stage("world");

            // Oued
            var playerGo = new GameObject("Oued");
            playerGo.transform.position = world.SpawnPoint;
            var rig = playerGo.AddComponent<PlayerRig>();

            // His own face when he chooses one: swap the "oued" look in Cast3D.Roster.
            var body = Cast3D.Spawn("oued", world.SpawnPoint, 0f);
            if (body != null)
            {
                // Parent without moving the body. Cast3D.Spawn already placed it at the spawn point
                // plus its own foot offset, and this used to apply that offset a second time as a
                // local position - which sank the player by a second offset and left FootPlant to
                // fight it back up. Keeping the world position makes the offset apply exactly once,
                // whatever number Cast3D computes for it.
                body.transform.SetParent(playerGo.transform, true);
                body.transform.localRotation = Quaternion.identity;
                rig.Body = body.transform;
                rig.Anim = body.GetComponent<Animator>();
            }
            else
            {
                rig.Body = playerGo.transform;
            }
            Game.Player = rig;
            rig.Init();
            Stage("player");

            var hudGo = new GameObject("Hud");
            var hud = hudGo.AddComponent<Hud>();
            Stage("hud");
            Game.Hud = hud;

            if (CaptureLean)
            {
                Debug.Log("[L7it] lean: crowd, traffic and pigeons skipped");
            }
            else
            {
                SpawnResidents(world);
                SpawnTraffic(world);
                SpawnPigeons(world);
            }

            Stage("crowd");
            // The two things the 05 plate shows that nothing in the source explains: a black disc on
            // the paving with no caster, and a figure who reads unclothed. Both are answered from the
            // build here, once, before the first frame is drawn.
            Census.Run();
            // The primitives the user named, replaced with real CC0 objects one family at a time.
            // This is the roller shutters; the jars, the counter and the crates follow on their own
            // runs, one family each, so a plate can attribute what changed. It cannot be a direct
            // call here: EnvArt builds the facades from its own hook, after this, and ends by
            // statically batching them, so the swap waits for the shutters to exist and then
            // reads them from their transforms rather than their bounds.
            gameObject.AddComponent<PropSwapWait>();
            Debug.Log("[L7it] bootstrap done. interactables=" + Game.Interactables.Count);
            Stage("done");
            StartCoroutine(FrameProbe());
            // The native capture starts here, after the world, the player, the HUD and the crowd are
            // all up, because that is the frame the plates are judged on.
            if (NativeShoot.Active) gameObject.AddComponent<NativeShoot>().Begin();

            // Read the shadow state again, at the end, after World, the options and the player have all
            // run: a shadow that is enabled and then overridden looks exactly like no shadow at all.
            var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            int casting = 0;
            for (int i = 0; i < lights.Length; i++) if (lights[i].shadows != LightShadows.None) casting++;
            Debug.Log("[L7it] shadow state at the end of boot: shadows=" + QualitySettings.shadows
                      + " distance=" + QualitySettings.shadowDistance
                      + " cascades=" + QualitySettings.shadowCascades
                      + " level=" + QualitySettings.GetQualityLevel()
                      + " lights=" + lights.Length + " casting=" + casting
                      + " ambient=" + RenderSettings.ambientIntensity.ToString("0.00"));
        }

        static void SpawnResidents(World world)
        {
            var shirts = new[]
            {
                new Color(0.55f, 0.20f, 0.16f), new Color(0.18f, 0.28f, 0.40f),
                new Color(0.75f, 0.72f, 0.62f), new Color(0.24f, 0.32f, 0.26f),
                new Color(0.42f, 0.34f, 0.44f), new Color(0.86f, 0.84f, 0.78f),
            };
            var pants = new[]
            {
                new Color(0.14f, 0.15f, 0.18f), new Color(0.28f, 0.26f, 0.24f), new Color(0.20f, 0.22f, 0.30f),
            };

            var parent = new GameObject("Residents").transform;
            for (int i = 0; i < (CaptureFast ? 2 : 7); i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                float x = side * (World.RoadHalf + 1.5f + Random.Range(-0.7f, 0.7f));
                float z = Random.Range(-58f, 62f);
                var go = Cast3D.Spawn(PedLooks[i % PedLooks.Length], new Vector3(x, World.SidewalkY, z), Random.Range(0f, 360f));
                if (go == null) continue;
                go.transform.SetParent(parent, true);
                var ped = go.AddComponent<Pedestrian>();
                ped.MinZ = -70f;
                ped.MaxZ = 70f;
                ped.Dir = Random.value > 0.5f ? 1 : -1;
                ped.Speed = Random.Range(0.9f, 1.5f);
                ped.Anim = go.GetComponent<Animator>();
            }
        }

        static void SpawnTraffic(World world)
        {
            var parent = new GameObject("Traffic").transform;
            string[] names = { "NormalCar2", "Taxi", "SportsCar" };
            for (int i = 0; i < 3; i++)
            {
                int dir = i % 2 == 0 ? 1 : -1;
                float lane = dir > 0 ? 2.4f : -2.4f;
                float z = Random.Range(-60f, 60f);
                var car = Cars.Spawn(parent, names[i % names.Length], new Vector3(lane, 0f, z),
                    dir > 0 ? 0f : 180f, Cars.Paints[i % Cars.Paints.Length]);
                if (car == null) continue;
                var tr = car.AddComponent<Traffic>();
                tr.Dir = dir;
                tr.Lane = lane;
                tr.ZMin = World.ZMin + 2f;
                tr.ZMax = World.ZMax - 2f;
                tr.Speed = Random.Range(3.4f, 5.6f);
            }
        }

        static void SpawnPigeons(World world)
        {
            var parent = new GameObject("Pigeons").transform;
            var grey = Mats.Flat("PigeonGrey", new Color(0.30f, 0.31f, 0.34f), 0.25f, 0f);
            var dark = Mats.Flat("PigeonDark", new Color(0.16f, 0.17f, 0.19f), 0.3f, 0f);
            var beak = Mats.Flat("PigeonBeak", new Color(0.55f, 0.42f, 0.30f), 0.4f, 0f);

            for (int i = 0; i < 12; i++)
            {
                float x = Random.Range(-4.4f, 4.4f);
                float z = Random.Range(-34f, 2f);
                var go = new GameObject("Pigeon");
                go.transform.SetParent(parent, false);
                go.transform.position = new Vector3(x, 0.02f, z);
                go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

                var body = new GameObject("body").transform;
                body.SetParent(go.transform, false);
                body.localPosition = new Vector3(0f, 0.09f, 0f);
                B.Sphere(body, grey, Vector3.zero, 0.055f).transform.localScale = new Vector3(0.13f, 0.12f, 0.19f);

                var head = B.Sphere(body, dark, new Vector3(0f, 0.045f, 0.105f), 0.032f);
                head.transform.localScale = Vector3.one * 0.062f;
                B.Box(body, beak, new Vector3(0f, 0.04f, 0.145f), new Vector3(0.012f, 0.012f, 0.03f));
                B.Box(body, grey, new Vector3(0f, 0.05f, -0.13f), new Vector3(0.06f, 0.012f, 0.09f));

                var lw = B.Box(body, dark, new Vector3(-0.055f, 0.055f, 0f), new Vector3(0.012f, 0.05f, 0.13f));
                var rw = B.Box(body, dark, new Vector3(0.055f, 0.055f, 0f), new Vector3(0.012f, 0.05f, 0.13f));

                var pg = go.AddComponent<Pigeon>();
                pg.Home = go.transform.position;
                pg.Body = body;
                pg.LeftWing = lw.transform;
                pg.RightWing = rw.transform;
            }
        }
    }
}
