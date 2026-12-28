using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace L7it.EditorTools
{
    public static class BuildScript
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string ArtRoot = "Assets/Art";
        const string ResRoot = "Assets/Resources";

        class MatSpec
        {
            public string Id;
            public float Smoothness;
            public float Metallic;
            public float Scale;      // texture repeats per metre
            public string[] Tints;   // "r,g,b" per variant
        }

        static readonly MatSpec[] Specs =
        {
            new MatSpec { Id = "Plaster001", Smoothness = 0.12f, Metallic = 0f, Scale = 0.42f,
                Tints = new[] { "1,1,1", "1,0.94,0.82", "1,0.87,0.66", "0.74,0.84,0.88", "0.78,0.88,0.80", "0.96,0.82,0.76", "0.90,0.86,0.70" } },
            new MatSpec { Id = "Plaster007", Smoothness = 0.10f, Metallic = 0f, Scale = 0.40f,
                Tints = new[] { "0.88,0.87,0.84", "1,0.93,0.78", "0.82,0.85,0.80" } },
            new MatSpec { Id = "Tiles007", Smoothness = 0.58f, Metallic = 0f, Scale = 0.80f,
                Tints = new[] { "1,1,1", "0.95,0.92,0.85" } },
            new MatSpec { Id = "Tiles143", Smoothness = 0.50f, Metallic = 0f, Scale = 0.80f,
                Tints = new[] { "1,1,1" } },
            new MatSpec { Id = "Asphalt033", Smoothness = 0.24f, Metallic = 0f, Scale = 0.18f,
                Tints = new[] { "1,1,1", "0.92,0.90,0.88" } },
            new MatSpec { Id = "PavingStones152", Smoothness = 0.30f, Metallic = 0f, Scale = 0.33f,
                Tints = new[] { "1,1,1", "0.95,0.93,0.88" } },
            new MatSpec { Id = "Bricks097", Smoothness = 0.18f, Metallic = 0f, Scale = 0.50f,
                Tints = new[] { "1,1,1", "0.95,0.88,0.80" } },
            new MatSpec { Id = "Wood099", Smoothness = 0.32f, Metallic = 0f, Scale = 0.60f,
                Tints = new[] { "1,1,1", "0.55,0.60,0.55", "0.45,0.35,0.28" } },
            new MatSpec { Id = "CorrugatedSteel009", Smoothness = 0.45f, Metallic = 0.7f, Scale = 0.80f,
                Tints = new[] { "1,1,1", "0.55,0.62,0.60", "0.75,0.55,0.45" } },
            new MatSpec { Id = "Fabric087", Smoothness = 0.08f, Metallic = 0f, Scale = 0.60f,
                Tints = new[] { "1,1,1", "0.85,0.30,0.25", "0.30,0.45,0.60", "0.90,0.80,0.55" } },
            new MatSpec { Id = "Concrete046", Smoothness = 0.20f, Metallic = 0f, Scale = 0.50f,
                Tints = new[] { "1,1,1", "0.90,0.88,0.84" } },
            new MatSpec { Id = "Metal063", Smoothness = 0.40f, Metallic = 0.6f, Scale = 0.70f,
                Tints = new[] { "1,1,1", "0.60,0.62,0.66" } },
        };

        public static void BuildAndroid()
        {
            Prepare();
            Build(BuildTarget.Android, "build/Android/oued.apk");
        }

        public static void BuildWebGL()
        {
            Prepare();
            Build(BuildTarget.WebGL, "build/WebGL");
        }

        public static void Prepare()
        {
            ConfigurePlayer();
            EnsureDirs();
            ImportSkyTexture();
            ImportSlotTextures();
            BuildMaterials();
            BuildCharMaterial();
            BuildSky();
            BuildOuedController();
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "L7it";
            PlayerSettings.productName = "Oued";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "ma.l7it.oued");
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = true;

            QualitySettings.antiAliasing = 4;
            QualitySettings.shadowDistance = 90f;
            QualitySettings.shadowCascades = 2;
            QualitySettings.shadowResolution = ShadowResolution.High;
            QualitySettings.pixelLightCount = 2;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
            QualitySettings.lodBias = 1.5f;
        }

        static void EnsureDirs()
        {
            foreach (var d in new[] { "Assets/Scenes", ResRoot, ResRoot + "/Materials", ResRoot + "/Shaders" })
                Directory.CreateDirectory(d);
        }

        static void ImportSkyTexture()
        {
            string p = ArtRoot + "/Sky/sky.hdr";
            if (!File.Exists(p)) { Debug.LogWarning("no sky.hdr"); return; }
            var ti = AssetImporter.GetAtPath(p) as TextureImporter;
            if (ti == null) return;
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = false;
            ti.mipmapEnabled = false;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.maxTextureSize = 4096;   // the sky is 4K HDR; 2048 halved it silently
            ti.SaveAndReimport();
        }

        static void BuildMaterials()
        {
            var shader = Resources.Load<Shader>("Shaders/WorldUV");
            if (shader == null) { Debug.LogWarning("WorldUV shader not found, using Standard"); shader = Shader.Find("Standard"); }

            int made = 0;
            foreach (var spec in Specs)
            {
                string dir = ArtRoot + "/Materials/" + spec.Id;
                if (!Directory.Exists(dir)) { Debug.LogWarning("missing material folder " + spec.Id); continue; }

                string colorPath = FindFile(dir, "*_Color.jpg");
                string normalPath = FindFile(dir, "*_NormalGL.jpg");
                if (colorPath == null) { Debug.LogWarning("missing color for " + spec.Id); continue; }

                var color = AssetDatabase.LoadAssetAtPath<Texture2D>(colorPath);
                var normal = normalPath != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath) : null;

                for (int i = 0; i < spec.Tints.Length; i++)
                {
                    var m = new Material(shader) { name = spec.Id + "_v" + i };
                    m.SetTexture("_MainTex", color);
                    if (normal != null)
                    {
                        m.SetTexture("_BumpMap", normal);
                        m.SetFloat("_BumpScale", 1f);
                        m.EnableKeyword("_NORMALMAP");
                    }
                    m.SetFloat("_Scale", spec.Scale);
                    m.SetFloat("_Glossiness", spec.Smoothness);
                    m.SetFloat("_Metallic", spec.Metallic);
                    m.SetFloat("_Grime", 0.30f);
                    var c = spec.Tints[i].Split(',');
                    m.SetColor("_Color", new Color(
                        float.Parse(c[0], CultureInfo.InvariantCulture),
                        float.Parse(c[1], CultureInfo.InvariantCulture),
                        float.Parse(c[2], CultureInfo.InvariantCulture), 1f));

                    string outPath = ResRoot + "/Materials/" + spec.Id + "_v" + i + ".mat";
                    AssetDatabase.DeleteAsset(outPath);
                    AssetDatabase.CreateAsset(m, outPath);
                    made++;
                }
            }
            Debug.Log("materials created: " + made);
        }

        static void BuildCharMaterial()
        {
            string dir = "Assets/Resources/Models/Character";
            // The atlas, never whatever png comes first: taking the normal map here paints the whole
            // cast in lavender-blue noise, which reads from outside as a broken character.
            // Both maps by name, never by directory order. If one is missing the slot stays unbound
            // and the log says so: an obviously untextured body gets fixed, a body wearing the wrong
            // map ships.
            string colorPath = FindFile(dir, "*Color*.png");
            string normalPath = FindFile(dir, "*Normal*.png");
            if (colorPath == null) Debug.LogError("[L7it] NO CHARACTER COLOUR MAP in " + dir + " - the body will be untextured on purpose");
            if (normalPath == null) Debug.LogError("[L7it] NO CHARACTER NORMAL MAP in " + dir + " - the body will have no bump on purpose");
            var shader = Resources.Load<Shader>("Shaders/CharCloth");
            if (shader == null) { Debug.LogWarning("CharCloth shader missing, using Standard"); shader = Shader.Find("Standard"); }

            var m = new Material(shader) { name = "Char" };
            if (colorPath != null) m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(colorPath));
            if (normalPath != null)
            {
                m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
                m.SetFloat("_BumpScale", 1f);
            }
            m.SetFloat("_Glossiness", 0.18f);
            m.SetFloat("_Metallic", 0f);
            string outPath = ResRoot + "/Materials/Char.mat";
            AssetDatabase.DeleteAsset(outPath);
            AssetDatabase.CreateAsset(m, outPath);
            Debug.Log("[L7it] char material from " + colorPath + " normal=" + (normalPath != null ? normalPath : "none"));
        }

        // The fetch writes 4K surface photographs into Resources/Textures/Slots, but Unity imports an
        // untouched texture at 2048 and the 4K is silently halved on the way into the build. This
        // raises the cap to 4096 for every slot file and marks the _n maps as normal maps.
        static void ImportSlotTextures()
        {
            string dir = "Assets/Resources/Textures/Slots";
            if (!Directory.Exists(dir))
            {
                Debug.LogWarning("[L7it] no slot textures to import yet");
                return;
            }
            int n = 0;
            var files = Directory.GetFiles(dir);
            for (int i = 0; i < files.Length; i++)
            {
                string p = files[i].Replace('\\', '/');
                string low = p.ToLowerInvariant();
                if (!low.EndsWith(".jpg") && !low.EndsWith(".png")) continue;
                var ti = AssetImporter.GetAtPath(p) as TextureImporter;
                if (ti == null) continue;
                bool normal = low.EndsWith("_n.jpg") || low.EndsWith("_n.png");
                ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                ti.maxTextureSize = 4096;
                ti.mipmapEnabled = true;
                ti.SaveAndReimport();
                n++;
            }
            Debug.Log("[L7it] slot textures imported at 4096: " + n + " files");
        }

        static void BuildSky()
        {
            string p = ArtRoot + "/Sky/sky.hdr";
            if (!File.Exists(p)) return;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            if (tex == null) { Debug.LogWarning("sky texture not imported"); return; }
            var shader = Resources.Load<Shader>("Shaders/EquirectSky");
            if (shader == null) { Debug.LogWarning("EquirectSky shader missing"); return; }
            var m = new Material(shader) { name = "Sky" };
            m.SetTexture("_MainTex", tex);
            m.SetFloat("_Exposure", 1.0f);
            m.SetFloat("_Rotation", 120f);
            string outPath = ResRoot + "/Sky.mat";
            AssetDatabase.DeleteAsset(outPath);
            AssetDatabase.CreateAsset(m, outPath);
        }

        static void BuildOuedController()
        {
            string animFbx = FindFile("Assets/Resources/Models/Anim", "*.fbx");
            if (animFbx == null) { Debug.LogWarning("no animation fbx"); return; }

            var clips = AssetDatabase.LoadAllAssetsAtPath(animFbx)
                .OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__"))
                .ToList();
            Debug.Log("clips found: " + clips.Count + " :: " + string.Join(", ", clips.Select(c => c.name).ToArray()));

            AnimationClip Pick(params string[] keys)
            {
                foreach (var k in keys)
                {
                    // Crouch, swim, sitting, pistol and sword variants all match the same words as the
                    // standing clips; picking one of those is what put the whole cast in a crouch.
                    var hit = clips.FirstOrDefault(c =>
                    {
                        var n = c.name.ToLowerInvariant();
                        if (n.Contains("crouch") || n.Contains("swim") || n.Contains("sitting")
                            || n.Contains("pistol") || n.Contains("sword") || n.Contains("spell")) return false;
                        return n.Contains(k.ToLowerInvariant());
                    });
                    if (hit != null) return hit;
                }
                return null;
            }

            var idle = Pick("Idle_Loop", "Idle");
            var walk = Pick("Walk_Loop", "Walk_Formal", "Walk");
            var run = Pick("Jog_Fwd_Loop", "Sprint_Loop", "Jog");
            if (idle == null) { Debug.LogWarning("no idle clip"); return; }
            if (walk == null) walk = idle;
            if (run == null) run = walk;

            string ctrlPath = ResRoot + "/Oued.controller";
            AssetDatabase.DeleteAsset(ctrlPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("run", AnimatorControllerParameterType.Bool);

            var sm = ctrl.layers[0].stateMachine;
            var sIdle = sm.AddState("Idle"); sIdle.motion = idle;
            var sWalk = sm.AddState("Walk"); sWalk.motion = walk;
            var sRun = sm.AddState("Run"); sRun.motion = run;
            sm.defaultState = sIdle;

            Link(sIdle, sWalk, AnimatorConditionMode.Greater, 0.12f, "speed");
            Link(sWalk, sIdle, AnimatorConditionMode.Less, 0.12f, "speed");
            Link(sWalk, sRun, AnimatorConditionMode.If, 0f, "run");
            Link(sRun, sWalk, AnimatorConditionMode.IfNot, 0f, "run");

            EditorUtility.SetDirty(ctrl);
            Debug.Log("controller built with idle=" + idle.name + " walk=" + walk.name + " run=" + run.name);
        }

        static void Link(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float threshold, string param)
        {
            var t = from.AddTransition(to);
            t.hasExitTime = false;
            t.exitTime = 0f;
            t.duration = 0.16f;
            t.hasFixedDuration = true;
            t.AddCondition(mode, threshold, param);
        }

        static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("Bootstrap");
            go.AddComponent<L7it.Bootstrap>();
            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        // What is actually inside the build, biggest first. A 773 MB WebGL data file cannot be
        // reasoned about from the sources: 116 MB of fbx and png becomes hundreds of megabytes once
        // meshes, animation keyframes and textures are serialised, and guessing which of them owns
        // the space is how a build gets spent on the wrong fix. This prints the top assets by
        // packed size so the next change is chosen from a list instead of from a theory.
        static void DumpPacked(BuildReport report, int top)
        {
            if (report == null) { Debug.Log("[L7it] packed: no build report"); return; }
            var bundles = report.packedAssets;
            if (bundles == null || bundles.Length == 0) { Debug.Log("[L7it] packed: report has no packed assets"); return; }

            var merged = new Dictionary<string, long>();
            for (int i = 0; i < bundles.Length; i++)
            {
                var contents = bundles[i].contents;
                if (contents == null) continue;
                for (int j = 0; j < contents.Length; j++)
                {
                    long bytes = (long)contents[j].packedSize;
                    var path = contents[j].sourceAssetPath;
                    if (string.IsNullOrEmpty(path)) path = "(no source path)";
                    long cur;
                    merged.TryGetValue(path, out cur);
                    merged[path] = cur + bytes;
                }
            }

            long total = 0;
            foreach (var kv in merged) total += kv.Value;
            Debug.Log("[L7it] packed total=" + total + " bytes across " + merged.Count + " assets");

            int n = 0;
            foreach (var kv in merged.OrderByDescending(k => k.Value))
            {
                if (n++ >= top) break;
                Debug.Log("[L7it] packed " + (kv.Value / 1024) + " KB  " + kv.Key);
            }
        }

        static void Build(BuildTarget target, string location)
        {
            var dir = Path.GetDirectoryName(location);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = location,
                target = target,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            DumpPacked(report, 30);
            var s = report.summary;
            if (s.result != BuildResult.Succeeded)
            {
                Debug.LogError("BUILD FAILED " + target + " result=" + s.result + " errors=" + s.totalErrors + " size=" + s.totalSize);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
            else
            {
                Debug.Log("BUILD OK " + target + " size=" + s.totalSize + " time=" + s.totalTime);
            }
        }

        static string FindFile(string dir, string pattern)
        {
            if (!Directory.Exists(dir)) return null;
            var files = Directory.GetFiles(dir, pattern, SearchOption.AllDirectories);
            return files.Length > 0 ? files[0].Replace('\\', '/') : null;
        }
    }
}
