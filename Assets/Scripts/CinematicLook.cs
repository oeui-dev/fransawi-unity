using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace L7it
{
    // Role 02 - lighting and cinematic post.
    //
    // The build shipped with one directional light, no shadows reaching the frame and no post at
    // all: everything was lit evenly from the sky and the street read as flat boxes. This owns the
    // whole look from here: the sun and its shadows, the sky and its haze, the fog, a bounce light
    // off the sunlit wall, sodium lamps at night, the practical light inside, contact occlusion,
    // light in the air, the lens, and a tone-mapped, graded image on the main camera.
    //
    // It hangs itself off the scene, so nothing in the world builder has to change for it to run.
    public class CinematicLook : MonoBehaviour
    {
        public static CinematicLook Instance;

        // Measurement switch, off unless the build asks for it. With L7IT_GRADE_BYPASS=1 the pass
        // writes the tonemapped, gamma-encoded image with no grade on it, so a captured plate IS the
        // value every grade question starts from: the contrast and its pivot, the lift and the
        // vignette can then be simulated offline against the real pixels instead of inferred from a
        // graded frame. On 1 Jan a cost prediction was out by 3x because the only thing available was
        // the graded result, and this is the cheapest way to stop that happening again: one run, then
        // every candidate grade can be priced exactly without another.
        public static readonly bool GradeBypass =
            System.Environment.GetEnvironmentVariable("L7IT_GRADE_BYPASS") == "1";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var go = new GameObject("CinematicLook");
            go.AddComponent<CinematicLook>();
        }

        struct Preset
        {
            public string Name;
            public float Elevation, Azimuth;
            public Color SunColor;
            public float SunIntensity;
            public float Ambient;
            public float SkyboxAmbient;      // 1 = ambient from the sky, 0 = a flat colour
            public Color AmbientTint;
            public Color FillColor;
            public float FillIntensity;
            public Color FacadeColor;      // a fill that only finds vertical surfaces
            public float FacadeIntensity;
            public float FacadeYaw;
            public float Exposure;
            public Color FogColor;
            public float FogDensity;
            public Color ShadowTint, HighTint;
            public float SkyRotation;
            public Color Horizon, Zenith;
            public float HorizonStrength;
            public float Lamps;
            public float SkyExposure;
            public float HighDesat;          // how far the top of the range desaturates toward its own luma
            public float AmbientIntensity;   // hemisphere ambient strength; 0 = legacy tint path
            public Color AmbientGround;      // the ground half of the hemisphere: shadows are never black
        }

        // ---- the states -------------------------------------------------------------------

        static Preset Base()
        {
            Preset p = new Preset();
            p.Name = "matin";
            // The user's spec, applied verbatim: Directional light rotation X 35, Y -40, colour #FFD9B0,
            // intensity 2.5, soft shadows. Elevation/Azimuth feed the same forward vector Unity's Euler
            // (35,-40,0) produces, so these are his numbers, not a lookalike.
            // 35 is also the right number for this street: the facades are 2 x World.FacadeX apart, so a
            // 12 m facade needs atan(12 / (2 x FacadeX)) to clear the road - 35.5 degrees on the 8.4 m
            // street and about 63 on the re-cut 3.0 m one. Below that the whole street floor sits in the
            // opposite building's shadow, which is why 8 and 16 degrees measured a black road no matter
            // what the exposure was.
            p.Elevation = 35f; p.Azimuth = -40f;
            p.SunColor = new Color(1f, 0.851f, 0.690f);      // #FFD9B0
            p.SunIntensity = 2.5f;
            // Environment lighting source = Color: flat, #7A8BA8 at intensity 1.0. This replaces the
            // skybox ambient the rig has been using, which is the user's call to make.
            // Revised spec: hemisphere light, "bleu ciel / brun sol pour que les ombres ne soient jamais
            // noires". Trilight gives the sky half and the ground half separate colours, which is the
            // directional ambient a flat colour could not give - the thing this rig was missing.
            p.Ambient = 0.3125f;
            p.SkyboxAmbient = 0f;
            // Shadow visibility, run 6. The shadows were real and invisible: 12,066 casters, a sun at
            // 2.50, and not one edge in the frame, because the hemisphere ambient sat at full strength
            // over a fill light that casts nothing. A shadow filled to the brightness of its own
            // surroundings is not a shadow, it is a slightly cooler patch. 0.45 is the first step of
            // the only experiment that settles it: if the shadow under the player reads at 0.45 and
            // not at 1.0, the ambient was the whole cause.
            p.AmbientIntensity = 0.45f;
            // #658BE5, was #7A8BA8. Rec.709 luma is 0.5390 both sides, so this changes the colour of
            // the shade and not its brightness: unlit faces go blue against the warm sunlit ones, and
            // the frame stops reading as one flat orange panel. Measured before the change, the
            // shopfront shade sat at B/R 0.651 against the sunlit wall's 0.473 - a separation of
            // 0.178, which is why lit and unlit faces read the same. The tint is the sky half of the
            // hemisphere; the ground half stays warm so a surface facing down still gets bounce.
            p.AmbientTint = new Color(0.396f, 0.545f, 0.900f);   // #658BE5, sky half
            p.AmbientGround = new Color(0.451f, 0.341f, 0.251f); // #735740, warm ground half
            // The bounce is aimed at Euler(20, Azimuth - 168, 0), so with the sun at azimuth -40 its
            // travel direction is about (0.47, -0.34, -0.88): it reaches surfaces that face -X and
            // misses those that face +X. That is the whole reason it is the right lever for the
            // right-hand facade. The sun at azimuth -40 lights the LEFT wall and never touches the
            // right one - 435 surfaces on that side measured a sunDot of -0.53, every one of them
            // turned away - so that wall was lit by ambient alone and read as a black hole in the
            // frame. The bounce hits it at 0.47 and hits the sunlit wall at -0.47, so raising this
            // one number lifts the dark side and leaves the lit side alone.
            //
            // 0.40, up from 0.10. The note this replaces said the bounce at 0.28 flattened the
            // picture as much as the ambient; if 0.40 does that again the plate will show a flat
            // grey wall with no modelling and the number comes back down. The frame decides.
            // Warmer than sodium and less orange than sunset: this is plaster bouncing off plaster.
            p.FillColor = new Color(1f, 0.88f, 0.74f);
            p.FillIntensity = 0.40f;
            p.Exposure = 0f;        // his 1.15 is an absolute multiplier, applied in Apply()
            p.FogColor = new Color(0.784f, 0.831f, 0.878f);      // #C8D4E0
            p.FogDensity = 0.008f;
            p.ShadowTint = new Color(0.80f, 0.89f, 1.00f);
            p.HighTint = new Color(1.07f, 1.00f, 0.91f);
            p.SkyRotation = 150f;
            p.Horizon = new Color(0.95f, 0.89f, 0.81f);
            p.Zenith = new Color(0.26f, 0.44f, 0.70f);
            p.HorizonStrength = 0.40f;
            p.Lamps = 0f;
            p.SkyExposure = 0.92f;
            p.HighDesat = 0.15f;
            // The bounce that would come off the sunlit side of the lane if the street were real.
            // Cool, because it is sky and plaster, not sodium; near-horizontal, so it lands on the
            // facades and misses the pavement; and its own light, so it can be tuned without moving
            // the street floor the way the global fill does. Set last because it is an addition to
            // the daylight model above, not part of it.
            p.FacadeColor = new Color(0.78f, 0.85f, 1.00f);
            p.FacadeIntensity = 0.25f;
            p.FacadeYaw = 90f;
            return p;
        }

        // 1. early morning: soft blue in the shade, the first gold on the top of one wall
        static Preset EarlyMorning()
        {
            Preset p = Base();
            p.Name = "aube";
            // Raking: az 128 with el 7 gives forward (0.78, -0.12, -0.61) - the sun is ahead of the
            // camera and to its left, so every awning and cable throws its shadow down the street and
            // along the wall instead of off it. Az 308 (forward.x -0.70, the other side of the street)
            // was built as part 7 on 2026-12-28 and reverted here; 128 is the configuration that
            // measured the wall at p05 0.524 / p95 0.809 in part 4.
            p.Elevation = 7f; p.Azimuth = 128f;
            p.SunColor = new Color(1f, 0.80f, 0.58f);
            p.SunIntensity = 2.1f;
            p.Ambient = 0.14f;
            p.SkyExposure = 0.74f;
            p.FillColor = new Color(0.72f, 0.80f, 1f);
            p.FillIntensity = 0.22f;
            p.FacadeIntensity = 0f;
            // Measured on the derb wall: exposure owns the TOP of the wall, ambient owns the bottom.
            // -1.11 EV on doree took p95 from 0.809 to 0.649 and left p05 at 0.526, which is where the
            // spread went. Base exposure, not a cut.
            p.Exposure = 0f;
            p.FogColor = new Color(0.84f, 0.84f, 0.86f);
            p.FogDensity = 0.0075f;
            p.ShadowTint = new Color(0.72f, 0.84f, 1.05f);
            p.HighTint = new Color(1.12f, 1.00f, 0.86f);
            p.Horizon = new Color(0.95f, 0.90f, 0.86f);
            p.Zenith = new Color(0.30f, 0.46f, 0.72f);
            return p;
        }

        // 2. harsh midday: white sun overhead, short hard shadows, deep but coloured shade
        static Preset Midday()
        {
            Preset p = Base();
            p.Name = "midi";
            p.Elevation = 68f; p.Azimuth = 104f;
            p.SunColor = new Color(1f, 0.98f, 0.94f);
            p.SunIntensity = 3.10f;
            p.Ambient = 0.16f;
            p.SkyExposure = 1.00f;
            p.FillColor = new Color(0.95f, 0.95f, 0.98f);
            p.FillIntensity = 0.18f;
            p.FacadeIntensity = 0f;
            p.Exposure = 0f;
            p.FogColor = new Color(0.93f, 0.93f, 0.92f);
            p.FogDensity = 0.0032f;
            p.ShadowTint = new Color(0.84f, 0.92f, 1.06f);
            p.HighTint = new Color(1.03f, 1.00f, 0.97f);
            p.Horizon = new Color(0.94f, 0.94f, 0.93f);
            p.Zenith = new Color(0.20f, 0.42f, 0.78f);
            p.HorizonStrength = 0.18f;
            return p;
        }

        // 3. golden hour: the one everybody photographs, kept from going orange-sweet
        static Preset Golden()
        {
            Preset p = Base();
            p.Name = "doree";
            // Az 315 (forward.x -0.70, the far side of the street) was part 7's decisive test on
            // 2026-12-28 and is reverted here. 135 is the raking angle that measured the wall at
            // p05 0.524 / p95 0.809 with ambient 0.20 and exposure 0.03 in part 4.
            p.Elevation = 8f; p.Azimuth = 135f;
            // Measured: the wall albedo is 0.84/0.83/0.82 with saturation 0.03, so the salmon in our
            // frames was this sun tint multiplied over a neutral wall, not the material. The reference
            // photograph's lit wall is 0.89/0.75/0.59 (R:B = 1.5); at 0.68/0.36 ours was 1.9.
            // Measured on the last build: at ratio 1.89 the wall came out 0.90/0.71/0.55 (R:B 1.64),
            // at 1.39 it came out 0.78/0.74/0.71 (1.10). The reference wall is 1.51, so the sun wants
            // a ratio near 1.75, not either extreme.
            p.SunColor = new Color(1f, 0.76f, 0.58f);
            p.SunIntensity = 2.30f;
            p.Ambient = 0.20f;
            p.SkyExposure = 0.80f;
            p.FillColor = new Color(0.86f, 0.66f, 0.52f);
            p.FillIntensity = 0.20f;
            p.FacadeIntensity = 0f;
            p.Exposure = 0f;
            p.FogColor = new Color(0.80f, 0.80f, 0.84f);
            p.FogDensity = 0.0080f;
            p.ShadowTint = new Color(0.66f, 0.78f, 0.98f);
            p.HighTint = new Color(1.06f, 1.00f, 0.94f);
            // The reference sky is pale blue with a brighter, near-neutral horizon: 0.55/0.60/0.63 up
            // top and 0.74/0.74/0.74 at the horizon. Ours was warm brown with blue as the lowest channel.
            p.Horizon = new Color(0.88f, 0.88f, 0.90f);
            p.Zenith = new Color(0.42f, 0.52f, 0.66f);
            p.HorizonStrength = 0.35f;
            return p;
        }

        // 4. night: not black. Blue sky, sodium on the lamps, warm windows
        static Preset Night()
        {
            Preset p = Base();
            p.Name = "nuit";
            p.Elevation = 34f; p.Azimuth = 250f;
            p.SunColor = new Color(0.42f, 0.55f, 0.85f);
            p.SunIntensity = 0.30f;
            p.Ambient = 0.05f;
            p.SkyboxAmbient = 0f;
            p.AmbientIntensity = 0f;      // night keeps the legacy tint path: the user's flat ambient is a daylight value
            p.SkyExposure = 0.16f;
            p.AmbientTint = new Color(0.20f, 0.26f, 0.42f);
            p.FillColor = new Color(0.30f, 0.36f, 0.55f);
            p.FillIntensity = 0.10f;
            p.FacadeIntensity = 0f;
            p.Exposure = -0.45f;
            p.FogColor = new Color(0.13f, 0.15f, 0.22f);
            p.FogDensity = 0.0110f;
            p.ShadowTint = new Color(0.50f, 0.60f, 0.90f);
            // Was 1.15/0.92/0.70: multiplying the highlights by that re-warmed a lamp that was already
            // saturated orange, so the pool read orange to its core. A sodium pool desaturates toward
            // white where it is brightest, the way a bright source does on film.
            p.HighTint = new Color(1.10f, 0.97f, 0.88f);
            p.HighDesat = 0.60f;
            p.Horizon = new Color(0.16f, 0.20f, 0.32f);
            p.Zenith = new Color(0.05f, 0.07f, 0.16f);
            p.HorizonStrength = 0.35f;
            p.Lamps = 1f;
            return p;
        }

        // 5. inside: one warm practical, one cold doorway, nothing else
        static Preset Interior()
        {
            Preset p = Base();
            p.Name = "interieur";
            p.Elevation = 30f; p.Azimuth = 90f;
            p.SunColor = new Color(0.70f, 0.78f, 0.95f);
            p.SunIntensity = 0.12f;
            p.Ambient = 0.14f;
            p.SkyboxAmbient = 0f;
            p.AmbientIntensity = 0f;
            p.SkyExposure = 0.05f;
            p.AmbientTint = new Color(0.22f, 0.19f, 0.16f);
            p.FillColor = new Color(1f, 0.78f, 0.52f);
            p.FillIntensity = 0.05f;
            p.FacadeIntensity = 0f;
            p.Exposure = -0.70f;
            p.FogColor = new Color(0.14f, 0.12f, 0.11f);
            p.FogDensity = 0.0040f;
            p.ShadowTint = new Color(0.74f, 0.80f, 0.98f);
            p.HighTint = new Color(1.18f, 0.96f, 0.74f);
            p.Horizon = new Color(0.12f, 0.12f, 0.14f);
            p.Zenith = new Color(0.08f, 0.08f, 0.10f);
            p.HorizonStrength = 0.2f;
            return p;
        }

        static Preset ForPhase(int phase)
        {
            if (phase == 1) return Midday();
            if (phase == 2) return Golden();
            return Base();
        }

        // Post settings that do not change with the hour.
        // 0.080, back from 0.050. 0.050 was tried on 31 Dec and taken out again the same morning: it
        // did not unclamp the shade, it darkened it. This number drives the toe lerp above as well as
        // the max below, so lowering it pulls every value under 0.45 down, and pixels that had been
        // just above the clamp fall under the new one. Measured on the anchored camera: shopfront
        // strip clamped share 30.2% -> 38.2%, strip median 0.0627 -> 0.0314, frame p5 0.0431 ->
        // 0.0157, under-0.05 11.0% -> 32.8%. The shade's pixels sit below both floors: the floor was
        // never hiding detail there, it was standing in for light that is not in the scene. If the
        // shade needs to read, give it light and hue, not a lower black point.
        // 0.092, 1 Jan: the lift maps black to this value and the vignette multiplies it afterwards,
        // so the shopfront strip's real black measured 0.043 rather than 0.080. 0.092 is the smallest
        // step that raises the shade's floor; it takes the vignetted corner from 0.0235 to about 0.027,
        // against the 0.080 that moving the lift after the vignette would have cost.
        public float Lift = 0.092f;
        public Color MidWarm = new Color(1.06f, 1.00f, 0.93f);
        public float MidWarmAmount = 0.35f;
        // The user's Color Adjustments: contrast 18, saturation 12, on a -100..100 scale, expressed as
        // the multipliers this stack uses. These REPLACE the previous 1.09 / 1.07 rather than adding to
        // them: his warning was that more than this burns the image, and stacking would do exactly that.
        public float Contrast = 1.18f;
        public float Saturation = 1.12f;
        public float HighDesat = 0.15f;
        public float Vignette = 0.20f;            // revised spec, was 0.22
        // The user's film grain is a post-volume weight; this stack adds noise in display space as
        // (hash - 0.5) * Grain, so the weight would be 6% per-pixel noise if used literally. The
        // conversion is weight x 0.29: his 0.12 became 0.035, and the revised 0.1 becomes 0.029.
        public float Grain = 0.029f;
        public float Shoulder = 1.0f;
        // Contact occlusion at shoe scale. The sample ring has to be about the size of the thing that
        // meets the ground, or the samples land past it and the crease stays clean. Bias moves with the
        // radius: the plane test divides by bias, so a tight ring with a wide bias returns nothing.
        // At 0.30 the ring was 0.56 m wide and 0.31 m tall, which in a lane this narrow found geometry
        // behind almost every pixel and laid a 1.7-3.4% veil over 95% of the frame (measured mean
        // 0.959). A veil is not contact: it takes contrast out of everything evenly and seats nothing.
        public float AOAmount = 1.0f;
        public float AORadius = 0.12f;
        public float AOBias = 0.010f;
        public float AOContactRadius = 0.035f;
        public float AOContact = 1.0f;
        public float BloomAmount = 0.25f;         // the user's spec
        public float BloomThreshold = 0.9f;
        public float ShaftStrength = 0.55f;
        public float DofAmount = 0.9f;
        public float DofRadius = 7f;
        public Vector3 SunDir = Vector3.up;
        public Color ShadowTint = new Color(0.80f, 0.89f, 1.00f);
        public Color HighTint = new Color(1.07f, 1.00f, 0.91f);
        public float Exposure = 1f;

        Preset _applied, _target;
        int _phase = -1;
        bool _showMode;
        Light _sun, _fill, _facade;
        readonly System.Collections.Generic.List<Light> _lamps = new System.Collections.Generic.List<Light>();
        Light _practical, _doorway;
        Material _sky;
        Material _glass;   // World's shared GlassDark, kept here so a state can make it glow
        bool _skyFallback;
        bool _ready;
        bool _envDirty;
        int _closeup = -1;
        bool _shadowDriftLogged;

        void Awake()
        {
            Instance = this;
        }

        void Start()
        {
            // Explicit, because the player shipped with shadows not reaching the frame at all.
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.High;      // the user's spec
            QualitySettings.shadowCascades = 4;                            // the user's spec
            QualitySettings.shadowProjection = ShadowProjection.StableFit;
            // 60 m, not Filament's 100 m hint: the derb is about 40 m of visible street, so 100 m was
            // buying nothing but coarser texels. At 1024 and 2 cascades, cascade 0 covers 19.8 m at
            // 60 m - 1.9 cm per texel - against 33 m and 3.2 cm at 100 m. A 6 cm sill needs that.
            QualitySettings.shadowDistance = 80f;                          // the user's spec
            QualitySettings.shadowNearPlaneOffset = 2f;
            QualitySettings.pixelLightCount = 4;
            // The user asked for SMAA or TAA. This is a Built-in pipeline custom post stack with no
            // motion vectors, so TAA is not available and SMAA would need a new pass; MSAA 4x is the
            // anti-aliasing this pipeline can actually do, and it is what the frames will show.
            QualitySettings.antiAliasing = 4;
            // Unity's default normal bias of 0.4 m pushes the shadow lookup along the receiver normal
            // far enough to lose the shadow of anything within a metre or two of a wall, which is
            // exactly the awning-and-wall case. Tighten both biases and let the strength be full.
            if (_sun != null)
            {
                _sun.shadowBias = 0.02f;
                _sun.shadowNormalBias = 0.15f;
                _sun.shadowStrength = 1.0f;
            }

            _target = ForPhase(Phase());
            _applied = _target;
            _phase = Phase();
            StartCoroutine(WaitForWorld());
        }

        static int Phase()
        {
            if (Game.State == null) return 0;
            return Mathf.Clamp(Game.State.phase, 0, 2);
        }

        IEnumerator WaitForWorld()
        {
            for (int i = 0; i < 600 && _sun == null; i++)
            {
                var go = GameObject.Find("Sun");
                if (go != null) _sun = go.GetComponent<Light>();
                if (_sun != null) break;
                yield return null;
            }
            if (_sun == null)
            {
                Debug.LogWarning("[L7it] look: no Sun found, lighting left alone");
                yield break;
            }

            _sun.shadows = LightShadows.Soft;
            _sun.shadowStrength = 0.90f;
            _sun.shadowBias = 0.02f;
            _sun.shadowNormalBias = 0.12f;
            _sun.shadowNearPlane = 0.2f;
            _sun.renderMode = LightRenderMode.ForcePixel;

            var fillGo = new GameObject("BounceLight");
            fillGo.transform.SetParent(transform, false);
            _fill = fillGo.AddComponent<Light>();
            _fill.type = LightType.Directional;
            _fill.shadows = LightShadows.None;
            _fill.renderMode = LightRenderMode.ForcePixel;

            var facadeGo = new GameObject("FacadeLight");
            facadeGo.transform.SetParent(transform, false);
            _facade = facadeGo.AddComponent<Light>();
            _facade.type = LightType.Directional;
            _facade.shadows = LightShadows.None;
            _facade.renderMode = LightRenderMode.ForcePixel;

            BuildLamps();
            BuildPracticals();

            _sky = Resources.Load<Material>("Sky");
            if (_sky == null)
            {
                var shader = Resources.Load<Shader>("Shaders/ProceduralSky");
                if (shader != null)
                {
                    _sky = new Material(shader);
                    _sky.hideFlags = HideFlags.DontSave;
                    _skyFallback = true;
                    Debug.Log("[L7it] look: HDRI sky missing, using the procedural sky");
                }
            }
            if (_sky != null) RenderSettings.skybox = _sky;

            BuildSkyProbe();
            WirePharmacie();
            _glass = Mats.Flat("GlassDark", new Color(0.055f, 0.075f, 0.09f), 0.9f, 0.55f);

            _ready = true;
            Apply(_applied);
            DiagnoseMaterials();

            yield return null;
            yield return null;
            DynamicGI.UpdateEnvironment();

            Debug.Log("[L7it] shadow state at the end of boot: shadows=" + QualitySettings.shadows
                      + " distance=" + QualitySettings.shadowDistance
                      + " cascades=" + QualitySettings.shadowCascades
                      + " split=" + QualitySettings.shadowCascade2Split.ToString("0.00")
                      + " res=" + QualitySettings.shadowResolution
                      + " level=" + QualitySettings.GetQualityLevel()
                      + " sun=" + _sun.intensity.ToString("0.00")
                      + " sunEuler=" + _sun.transform.eulerAngles.ToString("0")
                      + " sunFwd=" + _sun.transform.forward.ToString("0.00")
                      + " ao=" + AORadius.ToString("0.00") + "@" + AOAmount.ToString("0.0")
                      + " bloom=" + BloomAmount.ToString("0.00") + "@" + BloomThreshold.ToString("0.0")
                      + " ev=" + _applied.Exposure.ToString("0.00")
                      + " ambient=" + RenderSettings.ambientIntensity.ToString("0.00")
                      + " sky=" + (RenderSettings.skybox != null) + " fallback=" + _skyFallback
                      + " lamps=" + _lamps.Count
                      + " linear=" + (QualitySettings.activeColorSpace == ColorSpace.Linear)
                      + " casters=" + CasterCounts()
                      + " sunBias=" + (_sun != null ? _sun.shadowBias.ToString("0.000") + "/" + _sun.shadowNormalBias.ToString("0.00") : "none"));
        }



        // How many renderers can cast at all, by mode. If every caster is On and nothing TwoSided
        // exists, the flat panels are Boxes and the quad question was never the problem.
        string CasterCounts()
        {
            int on = 0, two = 0, off = 0;
            var rs = FindObjectsOfType<MeshRenderer>(true);
            for (int i = 0; i < rs.Length; i++)
            {
                if (rs[i] == null) continue;
                switch (rs[i].shadowCastingMode)
                {
                    case ShadowCastingMode.On: on++; break;
                    case ShadowCastingMode.TwoSided: two++; break;
                    case ShadowCastingMode.Off: off++; break;
                }
            }
            return "on" + on + "/two" + two + "/off" + off;
        }

        // The pharmacie cross: emissive above 1 so it blooms, plus one short-range warm-green point
        // light in front of it. The sign lives on the 2D artist's branch, so this finds it by name and
        // says in the log whether it found anything, instead of silently doing nothing.
        void WirePharmacie()
        {
            int found = 0;
            var rends = FindObjectsOfType<MeshRenderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                var r = rends[i];
                if (r == null) continue;
                string n = (r.gameObject.name + " " + (r.sharedMaterial != null ? r.sharedMaterial.name : "")).ToLower();
                if (n.IndexOf("pharmacie") < 0 && n.IndexOf("pharmacy") < 0 && n.IndexOf("croix") < 0) continue;

                var mat = r.material;
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", new Color(0.22f, 1.00f, 0.45f) * 2.6f);
                found++;

                var go = new GameObject("PharmacieGlow");
                go.transform.SetParent(r.transform, false);
                var b = r.bounds;
                Vector3 facing = r.transform.forward;
                if (facing.sqrMagnitude < 0.01f) facing = Vector3.back;
                go.transform.position = b.center + facing * 0.9f - Vector3.up * 0.25f;
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(0.40f, 1.00f, 0.55f);
                l.range = 4.5f;
                l.intensity = 3.2f;
                l.shadows = LightShadows.None;   // a small practical: no shadow map cost
                _lamps.Add(l);
            }
            Debug.Log("[L7it] look pharmacie=" + (found > 0 ? found + " cross lit" : "absent from this build"));
        }

        // Filament treats the environment as the primary light. Unity's skybox ambient gives us the
        // diffuse half for free; this probe gives us the specular half - a wall that catches the sky.
        void BuildSkyProbe()
        {
            var go = new GameObject("SkyProbe");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, 6f, 0f);
            var probe = go.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            probe.clearFlags = ReflectionProbeClearFlags.Skybox;
            probe.cullingMask = 0;                 // sky only: nothing but the skybox is rendered
            probe.resolution = 128;
            probe.size = new Vector3(600f, 200f, 600f);
            probe.nearClipPlane = 0.3f;
            probe.farClipPlane = 1000f;
            probe.hdr = true;
            probe.intensity = 1f;
            probe.RenderProbe();

            if (probe.texture != null) RenderSettings.customReflectionTexture = probe.texture;
            Debug.Log("[L7it] look: sky probe rendered, custom reflection=" + (probe.texture != null));
        }

        // Sodium on the twelve street lamp heads, and one bulb in the derb.
        void BuildLamps()
        {
            // Measured on the night frame: 1/0.56/0.22 is 4.5:1 red-to-blue, and the pool came out
            // orange in every direction from it. Real sodium on a wall reads warm but not monochrome;
            // 1/0.80/0.60 is 1.7:1 and leaves the tonemap room to desaturate the core.
            var sodium = new Color(1f, 0.80f, 0.60f);
            for (float z = World.ZMin + 12f; z < World.ZMax - 12f; z += 26f)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * (World.RoadHalf + 0.25f);
                    MakeLamp("Lamp", new Vector3(x, World.SidewalkY + 6.15f, z), sodium, 14f);
                }
            }
            MakeLamp("DerbBulb", new Vector3(-1.2f, World.SidewalkY + 4.0f, World.ZMin - 3.4f), new Color(1f, 0.82f, 0.64f), 9f);
        }

        void MakeLamp(string name, Vector3 p, Color c, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = p;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = range;
            l.intensity = 0f;
            l.shadows = LightShadows.None;
            l.renderMode = LightRenderMode.ForcePixel;
            _lamps.Add(l);
        }

        // The two lights inside: a warm bulb over the room, and the cold doorway.
        void BuildPracticals()
        {
            var warmGo = new GameObject("Practical");
            warmGo.transform.SetParent(transform, false);
            _practical = warmGo.AddComponent<Light>();
            _practical.type = LightType.Point;
            _practical.color = new Color(1f, 0.74f, 0.44f);
            _practical.range = 9f;
            _practical.intensity = 0f;
            _practical.shadows = LightShadows.Soft;
            _practical.shadowStrength = 0.7f;
            _practical.renderMode = LightRenderMode.ForcePixel;

            var doorGo = new GameObject("Doorway");
            doorGo.transform.SetParent(transform, false);
            _doorway = doorGo.AddComponent<Light>();
            _doorway.type = LightType.Point;
            _doorway.color = new Color(0.72f, 0.82f, 1f);
            _doorway.range = 7f;
            _doorway.intensity = 0f;
            _doorway.shadows = LightShadows.None;
            _doorway.renderMode = LightRenderMode.ForcePixel;
        }

        void Update()
        {
            if (!_ready) return;

            if (!_showMode)
            {
                int phase = Phase();
                if (phase != _phase)
                {
                    _phase = phase;
                    _target = ForPhase(phase);
                    _envDirty = true;
                }
            }

            float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 2.2f);
            _applied = Mix(_applied, _target, k);
            Apply(_applied);

            if (_envDirty)
            {
                _envDirty = false;
                DynamicGI.UpdateEnvironment();
            }

            // A shadow that is enabled at boot and overridden later looks exactly like no shadow
            // at all. Assert it every frame, and say so in the log the first time it drifts.
            // Options.Apply() runs at boot from the panel and writes its own distance over mine;
            // anything shorter than 55 m cuts the far half of the street out of the shadow map.
            if (Bootstrap.CaptureCheap)
            {
                // fast capture: no shadow map at all, and nothing to reassert over it
                if (QualitySettings.shadows != ShadowQuality.Disable)
                {
                    QualitySettings.shadows = ShadowQuality.Disable;
                    QualitySettings.shadowDistance = 0f;
                }
            }
            else if (QualitySettings.shadows != ShadowQuality.All || Mathf.Abs(QualitySettings.shadowDistance - 80f) > 1f)
            {
                if (!_shadowDriftLogged)
                {
                    _shadowDriftLogged = true;
                    Debug.LogWarning("[L7it] look: shadows drifted to " + QualitySettings.shadows + " at " + QualitySettings.shadowDistance + "m - reasserting");
                }
                QualitySettings.shadows = ShadowQuality.All;
                QualitySettings.shadowDistance = 80f;
                if (_sun != null) _sun.shadows = LightShadows.Soft;
            }

            ShotKeys();
        }

        static Preset Mix(Preset a, Preset b, float t)
        {
            Preset p = a;
            p.Elevation = Mathf.Lerp(a.Elevation, b.Elevation, t);
            p.Azimuth = Mathf.Lerp(a.Azimuth, b.Azimuth, t);
            p.SunColor = Color.Lerp(a.SunColor, b.SunColor, t);
            p.SunIntensity = Mathf.Lerp(a.SunIntensity, b.SunIntensity, t);
            p.Ambient = Mathf.Lerp(a.Ambient, b.Ambient, t);
            p.SkyboxAmbient = Mathf.Lerp(a.SkyboxAmbient, b.SkyboxAmbient, t);
            p.AmbientTint = Color.Lerp(a.AmbientTint, b.AmbientTint, t);
            p.FillColor = Color.Lerp(a.FillColor, b.FillColor, t);
            p.FillIntensity = Mathf.Lerp(a.FillIntensity, b.FillIntensity, t);
            p.FacadeColor = Color.Lerp(a.FacadeColor, b.FacadeColor, t);
            p.FacadeIntensity = Mathf.Lerp(a.FacadeIntensity, b.FacadeIntensity, t);
            p.FacadeYaw = Mathf.Lerp(a.FacadeYaw, b.FacadeYaw, t);
            p.Exposure = Mathf.Lerp(a.Exposure, b.Exposure, t);
            p.FogColor = Color.Lerp(a.FogColor, b.FogColor, t);
            p.FogDensity = Mathf.Lerp(a.FogDensity, b.FogDensity, t);
            p.ShadowTint = Color.Lerp(a.ShadowTint, b.ShadowTint, t);
            p.HighTint = Color.Lerp(a.HighTint, b.HighTint, t);
            p.SkyRotation = Mathf.Lerp(a.SkyRotation, b.SkyRotation, t);
            p.Horizon = Color.Lerp(a.Horizon, b.Horizon, t);
            p.Zenith = Color.Lerp(a.Zenith, b.Zenith, t);
            p.HorizonStrength = Mathf.Lerp(a.HorizonStrength, b.HorizonStrength, t);
            p.Lamps = Mathf.Lerp(a.Lamps, b.Lamps, t);
            p.SkyExposure = Mathf.Lerp(a.SkyExposure, b.SkyExposure, t);
            p.HighDesat = Mathf.Lerp(a.HighDesat, b.HighDesat, t);
            p.AmbientIntensity = Mathf.Lerp(a.AmbientIntensity, b.AmbientIntensity, t);
            p.AmbientGround = Color.Lerp(a.AmbientGround, b.AmbientGround, t);
            return p;
        }

        // DIAGNOSTIC SWITCH. MUST BE false IN EVERY BUILD THAT IS JUDGED ON ITS LOOK.
        // When true it replaces every renderer using the ground material with a plain Standard 0.4 grey,
        // so one build can answer whether the ambient reaches the geometry at all: a 0.4 grey in shade
        // should read about 0.20-0.35, and anything near 0.03 means the light is not arriving whatever
        // the material is. The material scan below runs either way and costs nothing.
        static readonly bool GroundFlatTest = false;
        bool _diagDone;

        void DiagnoseMaterials()
        {
            if (_diagDone) return;
            _diagDone = true;
            var seen = new List<string>();
            Material road = null;
            var rends = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);   // Unity 6: FindObjectsOfType is deprecated
            foreach (var r in rends)
            {
                var m = r.sharedMaterial;
                if (m == null || m.shader == null) continue;
                string key = m.name + " -> " + m.shader.name;
                if (!seen.Contains(key))
                {
                    seen.Add(key);
                    if (m.name.Contains("road") || m.name.Contains("paving") || m.name.Contains("photo_"))
                        Debug.Log("[L7it] material shader: " + key);
                }
                if (road == null && m.name.Contains("road")) road = m;
            }
            Debug.Log("[L7it] material scan: " + rends.Length + " renderers, " + seen.Count + " distinct material/shader pairs");
            if (road != null) Debug.Log("[L7it] ground material is " + road.name + " shader=" + road.shader.name);
            else Debug.Log("[L7it] ground material not found by name - the road may not use a photo slot");

            if (GroundFlatTest && road != null)
            {
                var flat = new Material(Shader.Find("Standard"));
                flat.name = "DIAG_flat_ground";
                flat.color = new Color(0.4f, 0.4f, 0.4f);
                flat.SetFloat("_Glossiness", 0.10f);
                flat.SetFloat("_Metallic", 0f);
                int n = 0;
                foreach (var r in rends) if (r.sharedMaterial == road) { r.sharedMaterial = flat; n++; }
                Debug.Log("[L7it] DIAG flat ground: " + n + " renderers switched from " + road.name
                          + " to Standard 0.4 grey - this build's ground is a test surface");
            }
        }

        // Writing ambientMode every frame invalidates Unity's ambient probe, and the probe is only
        // rebuilt when DynamicGI.UpdateEnvironment() runs - so most frames rendered against a zero
        // probe and every shaded surface landed on the film-black floor (measured: p25 = 0.027 on the
        // ground plates, which is exactly the floor, while a 0.40 albedo under #7A8BA8 cannot be).
        // Write the ambient only when it actually changes, rebuild the probe once, and log the DC term
        // so the next console states whether the probe is real instead of raising another theory.
        AmbientMode _ambMode = (AmbientMode)(-1);
        Color _ambSky, _ambEquator, _ambGround;
        float _ambIntensity = -1f;

        void SetAmbient(AmbientMode mode, Color sky, Color equator, Color ground, float intensity)
        {
            // Also re-assert when something outside this file has changed the mode underneath us:
            // CastSheet writes Flat and never restores it, and with only the cached fields compared
            // the cached Trilight looked "already applied", so every later frame rendered Flat.
            if (mode == _ambMode
                && Mathf.Approximately(intensity, _ambIntensity)
                && sky == _ambSky && equator == _ambEquator && ground == _ambGround
                && RenderSettings.ambientMode == mode
                && Mathf.Approximately(RenderSettings.ambientIntensity, intensity)) return;

            _ambMode = mode; _ambIntensity = intensity;
            _ambSky = sky; _ambEquator = equator; _ambGround = ground;

            RenderSettings.ambientMode = mode;
            RenderSettings.ambientIntensity = intensity;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;
            DynamicGI.UpdateEnvironment();

            var probe = RenderSettings.ambientProbe;
            Debug.Log("[L7it] ambient set: mode=" + mode
                      + " intensity=" + intensity.ToString("0.00")
                      + " sky=" + sky.r.ToString("0.000") + "/" + sky.g.ToString("0.000") + "/" + sky.b.ToString("0.000")
                      + " ground=" + ground.r.ToString("0.000") + "/" + ground.g.ToString("0.000") + "/" + ground.b.ToString("0.000")
                      + " probeDC=" + probe[0, 0].ToString("0.000") + "/" + probe[1, 0].ToString("0.000") + "/" + probe[2, 0].ToString("0.000"));
        }

        void Apply(Preset p)
        {
            float e = p.Elevation * Mathf.Deg2Rad;
            float a = p.Azimuth * Mathf.Deg2Rad;
            Vector3 travel = new Vector3(Mathf.Sin(a) * Mathf.Cos(e), -Mathf.Sin(e), Mathf.Cos(a) * Mathf.Cos(e));
            SunDir = -travel;

            if (_sun != null)
            {
                _sun.transform.rotation = Quaternion.LookRotation(travel);
                _sun.color = p.SunColor;
                _sun.intensity = p.SunIntensity;
            }

            if (_fill != null)
            {
                _fill.transform.rotation = Quaternion.Euler(20f, p.Azimuth - 168f, 0f);
                _fill.color = p.FillColor;
                _fill.intensity = p.FillIntensity;
            }

            if (_facade != null)
            {
                // 4 degrees, not 20. A facade fill that is tilted down lands on the pavement, which is
                // the one thing it must not do: at 4 degrees a floor takes sin(4) = 0.07 of it and a
                // wall facing it takes cos(4) = 0.997.
                _facade.transform.rotation = Quaternion.Euler(4f, p.FacadeYaw, 0f);
                _facade.color = p.FacadeColor;
                _facade.intensity = p.FacadeIntensity;
            }

            // A point light falls off with the square of the distance. At 6.15 m above the pavement an
            // intensity of 2.6 gives 2.6/38 = 0.07 at the ground: present, and invisible. The night
            // state needs the lamps to be the light source, so the multiplier is what carries it.
            for (int i = 0; i < _lamps.Count; i++)
                // 5.3, not 7: desaturating the sodium from 1/0.56/0.22 to 1/0.80/0.60 raised the
                // lamp's Rec.709 luma from 0.629 to 0.828, so at 7 it emitted 32% more light and the
                // pavement went 0.389 -> 0.574. 7 x (0.629/0.828) = 5.3 keeps the hue and restores
                // the light output the old colour had, so the pools separate again.
                if (_lamps[i] != null) _lamps[i].intensity = p.Lamps * 5.3f;

            if (_sky != null)
            {
                _sky.SetVector("_SunDir", SunDir);
                _sky.SetColor("_SunTint", p.SunColor);
                _sky.SetColor("_SunColor", p.SunColor);
                _sky.SetFloat("_SunGlow", _skyFallback ? 0.55f : 0.85f);
                _sky.SetColor("_HorizonColor", p.Horizon);
                _sky.SetColor("_Horizon", p.Horizon);
                _sky.SetColor("_Zenith", p.Zenith);
                _sky.SetFloat("_HorizonStrength", p.HorizonStrength);
                _sky.SetFloat("_HorizonPower", 5.5f);
                _sky.SetFloat("_ZenithDarken", 0.18f);
                _sky.SetFloat("_Haze", _skyFallback ? p.HorizonStrength : 0f);
                if (!_skyFallback)
                {
                    _sky.SetFloat("_Exposure", p.SkyExposure);
                    _sky.SetFloat("_Rotation", p.SkyRotation);
                }
            }

            if (p.SkyboxAmbient > 0.5f)
            {
                SetAmbient(AmbientMode.Skybox, p.AmbientTint, p.AmbientTint, p.AmbientTint,
                           p.Ambient * 0.85f * Mathf.Max(0.35f, Settings.brightness));
            }
            else if (p.AmbientIntensity > 0f)
            {
                // Hemisphere: sky above, warm ground below, equator between them. A shadowed wall
                // still picks up the sky half and a shadowed floor picks up the warm half, which is
                // what stops the shade going to a single flat grey.
                SetAmbient(AmbientMode.Trilight,
                           p.AmbientTint * p.AmbientIntensity,
                           Color.Lerp(p.AmbientTint, p.AmbientGround, 0.5f) * p.AmbientIntensity,
                           p.AmbientGround * p.AmbientIntensity,
                           1f);
            }
            else
            {
                // Night and the interior keep the old flat path untouched.
                Debug.Log("[L7it] look writes Flat for state=" + name + " ai=" + p.AmbientIntensity + " ambient=" + p.Ambient);
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = p.AmbientTint * (p.Ambient * 3.2f);
            }
            RenderSettings.reflectionIntensity = Mathf.Lerp(0.18f, 0.55f, p.SkyboxAmbient);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;     // the user asked for exponential, not squared
            RenderSettings.fogColor = p.FogColor;
            RenderSettings.fogDensity = p.FogDensity;

            // p.Exposure is in EV stops, the way Filament specifies it: 0 is the reference, +1 doubles.
            // GlassDark is smoothness 0.9 / metallic 0.55, so with no reflection source it rendered
            // as a pure black hole. The sky probe now gives it something to reflect; this adds the
            // warm interior glow when the lamps are on, so a window at night reads as inhabited.
            if (_glass != null)
            {
                _glass.EnableKeyword("_EMISSION");
                _glass.SetColor("_EmissionColor", new Color(1f, 0.72f, 0.42f) * (0.05f + 0.55f * p.Lamps));
            }

            // Revised spec: exposure 1.15 absolute, not an offset. 1.15 is 2^0.20, so it is +0.20 EV
            // against 1.0, and 0.13 EV darker than the 1.257x (+0.30 EV) of the first spec. The
            // state's own EV rides on top of it as the creative offset.
            Exposure = 1.15f * Mathf.Pow(2f, p.Exposure);
            ShadowTint = p.ShadowTint;
            HighTint = p.HighTint;
            HighDesat = p.HighDesat;
            // Which preset the frame is actually rendered under, printed where the ambient decision has
            // just been made. Build 37 and 38 both read sh=0.0032 ambMode=Flat, and Flat here means the
            // Night or Interior branch (AmbientIntensity 0) or NoAmbient(), which nothing calls. Without
            // this line the probe cannot be told apart from a wrong preset.
            Debug.Log("[L7it] look applied state=" + name + " ambient=" + p.Ambient + " ai=" + p.AmbientIntensity
                      + " fill=" + p.FillIntensity.ToString("0.00") + " facade=" + p.FacadeIntensity.ToString("0.00")
                      + " sun=" + p.SunIntensity.ToString("0.00")
                      + " sunShadow=" + (_sun != null ? _sun.shadowStrength.ToString("0.00") : "na")
                      + " mode=" + RenderSettings.ambientMode);
        }

        // ---- the show: five states on one camera, and a set of close-ups --------------------

        void ShotKeys()
        {
            if (Input.GetKeyDown(KeyCode.Alpha4)) Show(EarlyMorning(), "aube");
            if (Input.GetKeyDown(KeyCode.Alpha5)) Show(Midday(), "midi");
            if (Input.GetKeyDown(KeyCode.Alpha6)) Show(Golden(), "doree");
            if (Input.GetKeyDown(KeyCode.Alpha7)) Show(Night(), "nuit");
            if (Input.GetKeyDown(KeyCode.Alpha8)) InteriorShot();
            if (Input.GetKeyDown(KeyCode.Alpha0)) Closeup();
            if (Input.GetKeyDown(KeyCode.P)) NoAmbient();
        }

        void Show(Preset p, string name)
        {
            _showMode = true;
            _target = p;
            _applied = p;
            _envDirty = true;
            Apply(_applied);
            DerbCamera();
            Debug.Log("[L7it] look state=" + name + " lamps=" + p.Lamps.ToString("0.0"));
        }

        // The hero camera: the derb mouth seen from the street, the same one env-art shoots.
        // One frame with no ambient at all: shadows that exist but are drowned show up black-on-lit.
        public void NoAmbient()
        {
            _showMode = true;
            Preset p = _applied;
            p.Ambient = 0f;
            p.SkyboxAmbient = 0f;
            p.AmbientTint = Color.black;
            _target = p;
            _applied = p;
            Apply(_applied);

            string rec = "none";
            var rends = Game.World != null && Game.World.Root != null
                ? Game.World.Root.GetComponentsInChildren<MeshRenderer>() : null;
            if (rends != null && rends.Length > 0)
                rec = "receive=" + rends[0].receiveShadows + " cast=" + rends[0].shadowCastingMode + " n=" + rends.Length;
            Debug.Log("[L7it] look state=noambient shadows=" + QualitySettings.shadows
                      + " dist=" + QualitySettings.shadowDistance
                      + " sunShadows=" + (_sun != null ? _sun.shadows.ToString() : "null")
                      + " sunStrength=" + (_sun != null ? _sun.shadowStrength.ToString("0.00") : "-")
                      + " " + rec);
        }

        public void DerbCamera()
        {
            QualitySettings.shadowResolution = ShadowResolution.Medium;
            if (Game.Player == null) return;
            float zMouth = World.ZMin + 1.0f;
            Game.Player.FreezeCamera(new Vector3(2.6f, 1.72f, zMouth + 9.5f),
                                     new Vector3(-1.3f, 2.05f, zMouth - 3.0f), 46f);
        }

        public void InteriorShot()
        {
            _showMode = true;
            _target = Interior();
            _applied = _target;
            _envDirty = true;
            Apply(_applied);

            if (Game.Player == null) return;
            float cz = (World.RoomZ0 + World.RoomZ1) * 0.5f;
            float rw = Mathf.Max(2f, World.RoomZ1 - World.RoomZ0);
            // The classroom is built behind the WEST facade: it spans x from -FacadeX (the door)
            // to World.RoomX (the back wall). Standing at positive x looked at the outside of that
            // facade across the whole street, which is why 34-interieur was a shopfront, not a room.
            if (World.RoomBuilt)
            {
                float inX = -(World.FacadeX + 1.0f);            // 1 m inside the door
                float backX = World.RoomX + 0.2f;               // the blackboard
                Game.Player.FreezeCamera(new Vector3(inX, 1.62f, cz - rw * 0.30f),
                                         new Vector3(backX, 1.50f, cz + rw * 0.10f), 60f);
                if (_practical != null) _practical.transform.position = new Vector3(-(World.FacadeX + 3.4f), 2.90f, cz);
                if (_doorway != null) _doorway.transform.position = new Vector3(-(World.FacadeX + 0.15f), 1.95f, cz);
            }
            else
            {
                Game.Player.FreezeCamera(new Vector3(-(World.FacadeX - 1.2f), 1.62f, cz - 1.2f),
                                         new Vector3(World.RoomX + 0.6f, 1.5f, cz + 0.6f), 62f);
                if (_practical != null) _practical.transform.position = new Vector3(-(World.FacadeX - 3.4f), 2.6f, cz);
                if (_doorway != null) _doorway.transform.position = new Vector3(-(World.FacadeX - 0.4f), 1.9f, cz);
            }
            if (_practical != null) _practical.intensity = 6.5f;
            if (_doorway != null) _doorway.intensity = 3.0f;
            Debug.Log("[L7it] look state=interieur room=" + cz.ToString("0.0")
                      + " rw=" + rw.ToString("0.0") + " built=" + World.RoomBuilt
                      + " backX=" + World.RoomX.ToString("0.0")
                      + " camX=" + (World.RoomBuilt ? -(World.FacadeX + 1.0f) : -(World.FacadeX - 1.2f)).ToString("0.0"));
        }

        // A set of close-ups: a face, the door, the zellij, the plaque, the stall.
        public void Closeup()
        {
            if (Game.Player == null) return;
            // A close-up is one frame where 24 MB and 4x caster fill is worth paying: at 2048 with a
            // 60 m distance a 6 cm sill is 0.9 cm per texel, which reads at arm's length.
            QualitySettings.shadowResolution = ShadowResolution.High;
            _showMode = true;
            _closeup = (_closeup + 1) % 5;
            Vector3 pp = Game.Player.transform.position;
            switch (_closeup)
            {
                case 0: // a face, lit by whatever is on
                    Game.Player.FreezeCamera(pp + new Vector3(0f, 1.58f, -1.7f), pp + new Vector3(0f, 1.56f, 0f), 34f);
                    break;
                // These three used to be hard-coded at x -6.0, -7.4 and -4.6 looking at -8.4, which
                // was the west facade when FacadeX was 8.4. The street was re-cut to FacadeX 3.0, so all
                // three cameras ended up inside the building pointing at masonry. They are now written
                // against World.FacadeX and stay in front of the wall at any street width.
                case 1: // Hassan's door
                    Game.Player.FreezeCamera(new Vector3(-(World.FacadeX - 1.6f), 1.62f, -39.6f),
                                             new Vector3(-World.FacadeX, 1.75f, -42.6f), 40f);
                    break;
                case 2: // the zellij round the door
                    Game.Player.FreezeCamera(new Vector3(-(World.FacadeX - 1.0f), 1.45f, -41.2f),
                                             new Vector3(-World.FacadeX, 2.30f, -42.9f), 32f);
                    break;
                case 3: // the plaque at the derb mouth
                    Game.Player.FreezeCamera(new Vector3(1.9f, 1.75f, -73.6f), new Vector3(-2.5f, 2.55f, -75.6f), 42f);
                    break;
                default: // Fatima's stall
                    Game.Player.FreezeCamera(new Vector3(-(World.FacadeX - 2.0f), 1.45f, -41.0f),
                                             new Vector3(-World.FacadeX, 1.05f, -43.2f), 40f);
                    break;
            }
            Debug.Log("[L7it] look closeup=" + _closeup);
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            if (cam.GetComponent<CinePostEffect>() == null) cam.gameObject.AddComponent<CinePostEffect>();

            // Options.Apply() and the quality level both write shadowDistance after Start, which is why
            // the boot line kept printing 100. This is a ceiling, not a floor: a player who lowers the
            // shadow quality still gets 18 or 40, but nothing pushes it back above 60.
            if (QualitySettings.shadowDistance > 80.5f) QualitySettings.shadowDistance = 80f;

        }
    }

    [RequireComponent(typeof(Camera))]
    public class CinePostEffect : MonoBehaviour
    {
        Material _mat, _aoMat, _shaftMat, _dofMat, _bloomMat, _glass;
        // Capture only. The occlusion buffer is a temporary that dies with the frame, so a plate can
        // never be asked what the pass actually did. When KeepAO is set the pass is copied into a
        // texture that survives, and the capture writes it beside the plate. Off in play, where the
        // copy would be an extra blit every frame for nobody.
        public bool KeepAO;
        public RenderTexture AOCopy;
        bool _aoLogged;
        bool _gradeLogged;
        Camera _cam;

        void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam != null) _cam.depthTextureMode |= DepthTextureMode.Depth;
        }

        // The film black the grade is actually running with, read off the material rather than off
        // the source, so a build that is not carrying the latest value says so. -1 means the grade
        // material has not been built yet, which is itself an answer.
        public float Lift
        {
            get { return _mat != null && _mat.HasProperty("_Lift") ? _mat.GetFloat("_Lift") : -1f; }
        }

        Material Need(ref Material slot, string path)
        {
            if (slot != null) return slot;
            var sh = Resources.Load<Shader>(path);
            if (sh == null) return null;
            slot = new Material(sh);
            slot.hideFlags = HideFlags.HideAndDontSave;
            return slot;
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            var look = CinematicLook.Instance;
            if (look == null || !Settings.postProcessing || src == null)
            {
                Graphics.Blit(src, dst);
                return;
            }
            if (Need(ref _mat, "Shaders/CinePost") == null)
            {
                Debug.LogWarning("[L7it] look: CinePost shader missing");
                Graphics.Blit(src, dst);
                return;
            }
            if (_cam != null) _cam.depthTextureMode |= DepthTextureMode.Depth;

            // Say what is actually being applied, once. Six systems tonight were silent about what
            // they were doing and every silence cost a build.
            if (!_gradeLogged)
            {
                _gradeLogged = true;
                Debug.Log("[L7it] grade: exposure=" + look.Exposure.ToString("0.000")
                          + " contrast=" + look.Contrast.ToString("0.00")
                          + " saturation=" + look.Saturation.ToString("0.00")
                          + " bloom=" + look.BloomAmount.ToString("0.00") + "@" + look.BloomThreshold.ToString("0.00")
                          + " vignette=" + look.Vignette.ToString("0.00")
                          + " grain=" + look.Grain.ToString("0.000")
                          + " lift=" + look.Lift.ToString("0.000")
                          + " ao=" + look.AOAmount.ToString("0.00")
                          + " enabled=" + Settings.postProcessing);
            }

            int w = Mathf.Max(1, src.width / 2);
            int h = Mathf.Max(1, src.height / 2);
            RenderTexture ao = null, shafts = null, dof = null, bloom = null, blur = null;

            // --- contact occlusion
            if (!Bootstrap.CaptureCheap && look.AOAmount > 0.001f && Need(ref _aoMat, "Shaders/CineAO") != null)
            {
                _aoMat.SetFloat("_Radius", look.AORadius);
                _aoMat.SetFloat("_Bias", look.AOBias);
                _aoMat.SetFloat("_Strength", 1.0f);
                _aoMat.SetFloat("_ContactRadius", look.AOContactRadius);
                _aoMat.SetFloat("_Contact", look.AOContact);
                _aoMat.SetFloat("_FadeStart", 24f);
                _aoMat.SetFloat("_FadeEnd", 46f);
                float fov = (_cam != null ? _cam.fieldOfView : 60f) * Mathf.Deg2Rad;
                _aoMat.SetFloat("_TanHalfFov", Mathf.Tan(fov * 0.5f));
                _aoMat.SetFloat("_Aspect", (float)src.width / Mathf.Max(1, src.height));
                ao = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(src, ao, _aoMat);
                if (KeepAO)
                {
                    if (AOCopy == null || AOCopy.width != ao.width || AOCopy.height != ao.height)
                    {
                        if (AOCopy != null) AOCopy.Release();
                        AOCopy = new RenderTexture(ao.width, ao.height, 0, RenderTextureFormat.ARGB32);
                        AOCopy.Create();
                    }
                    Graphics.Blit(ao, AOCopy);
                }
                // What the occlusion pass actually produced, measured off the buffer rather than
                // guessed from the picture. CinePost floors it at 0.60, so the most any contact can
                // darken a surface is 40 percent - a subtle edge, not the seam that seats an object
                // on the ground. A frame with no darkening at all is not a pass at its limit, it is a
                // pass returning white everywhere, and mean near 1.00 says so in one line.
                if (!_aoLogged)
                {
                    _aoLogged = true;
                    var prev = RenderTexture.active;
                    RenderTexture.active = ao;
                    var probe = new Texture2D(w, h, TextureFormat.RGBA32, false);
                    probe.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                    probe.Apply();
                    RenderTexture.active = prev;
                    var px = probe.GetPixels();
                    var vals = new List<float>(px.Length / 9 + 1);
                    float sum = 0f, mn = 1f, mx = 0f;
                    for (int i = 0; i < px.Length; i += 9)
                    {
                        float v = px[i].grayscale;
                        vals.Add(v); sum += v;
                        if (v < mn) mn = v;
                        if (v > mx) mx = v;
                    }
                    vals.Sort();
                    int p5 = vals.Count > 0 ? Mathf.Clamp(Mathf.RoundToInt(vals.Count * 0.05f), 0, vals.Count - 1) : 0;
                    Debug.Log("[L7it] ao buffer " + w + "x" + h
                              + " mean=" + (vals.Count > 0 ? (sum / vals.Count).ToString("0.000") : "na")
                              + " p5=" + (vals.Count > 0 ? vals[p5].ToString("0.000") : "na")
                              + " min=" + mn.ToString("0.000") + " max=" + mx.ToString("0.000")
                              + " strength=" + look.AOAmount.ToString("0.00")
                              + " radius=" + look.AORadius.ToString("0.00")
                              + " contact=" + look.AOContact.ToString("0.00") + "@" + look.AOContactRadius.ToString("0.00"));
                    UnityEngine.Object.Destroy(probe);
                }
                _mat.SetTexture("_AOTex", ao);
                _mat.SetFloat("_AOAmount", look.AOAmount);
            }
            else
            {
                _mat.SetTexture("_AOTex", Texture2D.whiteTexture);
                _mat.SetFloat("_AOAmount", 0f);
            }

            // --- light in the air
            float shaftAmount = 0f;
            if (!Bootstrap.CaptureCheap && look.ShaftStrength > 0.001f && _cam != null && Need(ref _shaftMat, "Shaders/CineShafts") != null)
            {
                Vector3 toSun = -look.SunDir;
                Vector3 vp = _cam.WorldToViewportPoint(_cam.transform.position + toSun * 2000f);
                bool vis = vp.z > 0f;
                _shaftMat.SetVector("_SunScreen", new Vector4(vp.x, vp.y, vis ? 1f : 0f, look.ShaftStrength));
                _shaftMat.SetFloat("_Length", 0.55f);
                _shaftMat.SetFloat("_Threshold", 1.1f);
                _shaftMat.SetFloat("_Decay", 0.93f);
                _shaftMat.SetFloat("_SkyStart", 45f);
                _shaftMat.SetFloat("_SkyEnd", 90f);
                shafts = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGBHalf);
                Graphics.Blit(src, shafts, _shaftMat);
                _mat.SetTexture("_ShaftTex", shafts);
                shaftAmount = 1f;
            }
            else
            {
                _mat.SetTexture("_ShaftTex", Texture2D.blackTexture);
            }
            _mat.SetFloat("_ShaftAmount", shaftAmount);

            // --- bloom at 384 px wide: Filament's budget, and only on genuinely bright sources
            float bloomAmount = 0f;
            if (!Bootstrap.CaptureCheap && look.BloomAmount > 0.001f && Need(ref _bloomMat, "Shaders/CineBloom") != null)
            {
                int bw = 384;
                int bh = Mathf.Max(1, Mathf.RoundToInt(bw * (float)src.height / Mathf.Max(1, src.width)));
                bloom = RenderTexture.GetTemporary(bw, bh, 0, RenderTextureFormat.ARGBHalf);
                blur = RenderTexture.GetTemporary(bw, bh, 0, RenderTextureFormat.ARGBHalf);
                _bloomMat.SetFloat("_Threshold", look.BloomThreshold);
                _bloomMat.SetFloat("_Prefilter", 1f);
                Graphics.Blit(src, bloom, _bloomMat);
                _bloomMat.SetFloat("_Prefilter", 0f);
                _bloomMat.SetVector("_Dir", new Vector4(1f, 0f, 0f, 0f));
                Graphics.Blit(bloom, blur, _bloomMat);
                _bloomMat.SetVector("_Dir", new Vector4(0f, 1f, 0f, 0f));
                Graphics.Blit(blur, bloom, _bloomMat);
                _mat.SetTexture("_BloomTex", bloom);
                bloomAmount = look.BloomAmount;
            }
            else
            {
                _mat.SetTexture("_BloomTex", Texture2D.blackTexture);
            }
            _mat.SetFloat("_BloomAmount", bloomAmount);

            // --- the lens, in photo mode only, and only when Oued is in front of the camera
            float dofAmount = 0f, focus = 0f, range = 6f;
            if (look.DofAmount > 0.001f && Game.Player != null && Game.Player.PhotoMode && Need(ref _dofMat, "Shaders/CineDof") != null)
            {
                float dist = Vector3.Distance(_cam.transform.position, Game.Player.transform.position + Vector3.up * 1.4f);
                if (dist < 25f)
                {
                    focus = dist;
                    range = Mathf.Max(3f, dist * 0.85f);
                    _dofMat.SetFloat("_Radius", look.DofRadius);
                    dof = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGBHalf);
                    Graphics.Blit(src, dof, _dofMat);
                    _mat.SetTexture("_DofTex", dof);
                    dofAmount = look.DofAmount;
                }
            }
            if (dof == null) _mat.SetTexture("_DofTex", Texture2D.blackTexture);
            _mat.SetFloat("_DofAmount", dofAmount);
            _mat.SetFloat("_Focus", focus);
            _mat.SetFloat("_FocusRange", range);

            _mat.SetFloat("_Exposure", look.Exposure);
            // gb is 1 in the game and 0 only for a measurement run. At 0 every grade term goes to its
            // neutral value and the exposure and tonemap are left alone, so the plate is the pre-grade
            // image. Nothing in the look changes when the switch is off: gb = 1 is the old line.
            // CinematicLook.GradeBypass, not GradeBypass: this is CinePostEffect, a separate class in
            // the same file. The switch is declared on CinematicLook and this line is 1200 lines below
            // it, past the end of that class, which is why the bare name did not compile on 1 Jan.
            float gb = CinematicLook.GradeBypass ? 0f : 1f;
            _mat.SetFloat("_Lift", look.Lift * gb);
            _mat.SetColor("_MidWarm", look.MidWarm);
            _mat.SetFloat("_MidWarmAmount", look.MidWarmAmount * gb);
            _mat.SetFloat("_Shoulder", look.Shoulder);
            _mat.SetFloat("_Contrast", Mathf.Lerp(1f, look.Contrast * Settings.contrast, gb));
            _mat.SetFloat("_Saturation", Mathf.Lerp(1f, look.Saturation, gb));
            _mat.SetFloat("_HighDesat", look.HighDesat * gb);
            _mat.SetFloat("_Vignette", look.Vignette * gb);
            _mat.SetFloat("_Grain", look.Grain * gb);
            _mat.SetFloat("_Fade", 1f);
            _mat.SetColor("_ShadowTint", Color.Lerp(Color.white, look.ShadowTint, gb));
            _mat.SetColor("_HighTint", Color.Lerp(Color.white, look.HighTint, gb));

            Graphics.Blit(src, dst, _mat);

            if (ao != null) RenderTexture.ReleaseTemporary(ao);
            if (shafts != null) RenderTexture.ReleaseTemporary(shafts);
            if (dof != null) RenderTexture.ReleaseTemporary(dof);
            if (bloom != null) RenderTexture.ReleaseTemporary(bloom);
            if (blur != null) RenderTexture.ReleaseTemporary(blur);
        }
    }
}
