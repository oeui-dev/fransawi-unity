using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace L7it2.EditorTools
{
    // CI entry point: game-ci runs Unity with -executeMethod L7it2.EditorTools.BuildV2.Build.
    // The whole player configuration lives here so the repository carries no hand-made Player
    // Settings asset and the settings cannot drift between the editor and the build.
    //
    // The numbers, and why:
    //   URP from the first commit - the pipeline decides what light can do, and light is most of the
    //     difference between this and a game that looks made in 1990;
    //   IL2CPP, ARM64 - Mono is the slow runtime and ARM64 is every phone above the floor;
    //   minSdk 24 (Android 7) - the floor device is a Mi 10T Lite on Android 11, and 24 is the
    //     lowest API that Unity 6 supports without cutting the graphics path;
    //   Vulkan first, GLES3 as the fallback - Vulkan is what the Adreno 619 wants, and GLES3 keeps
    //     the older half of the fleet alive;
    //   landscape, 60 fps target set in code at boot (V2.Boot).
    public static class BuildV2
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string UrpPath = "Assets/Settings/L7it2URP.asset";

        public static void Build()
        {
            ConfigurePipeline();
            EnsureScene();
            ConfigurePlayer();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "build/Android/l7it2.apk",
                target = BuildTarget.Android,
                options = BuildOptions.None
            });
            var s = report.summary;
            Debug.Log("L7IT2_BUILD result=" + s.result + " size=" + s.totalSize + " time=" + s.totalTime);
            if (s.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        // The same project, built for the capture box so the bot can play the loop on every build.
        // A loop that only exists on Android is a loop nobody has watched run.
        public static void BuildLinux()
        {
            ConfigurePipeline();
            EnsureScene();
            PlayerSettings.companyName = "L7it";
            PlayerSettings.productName = "L7it li Kayheder";
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "build/StandaloneLinux64/l7it2.x86_64",
                target = BuildTarget.StandaloneLinux64,
                options = BuildOptions.None
            });
            var s = report.summary;
            Debug.Log("L7IT2_LINUX result=" + s.result + " size=" + s.totalSize + " time=" + s.totalTime);
            if (s.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        static void ConfigurePipeline()
        {
            Directory.CreateDirectory("Assets/Settings");
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpPath);
            if (asset == null)
            {
                asset = UniversalRenderPipelineAsset.Create();
                AssetDatabase.CreateAsset(asset, UrpPath);
                AssetDatabase.SaveAssets();
            }
            GraphicsSettings.defaultRenderPipeline = asset;
            QualitySettings.renderPipeline = asset;
            Debug.Log("L7IT2_PIPELINE " + asset.name + " type=" + GraphicsSettings.defaultRenderPipeline.GetType().Name);
        }

        static void EnsureScene()
        {
            if (File.Exists(ScenePath)) return;
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
        }

        static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "L7it";
            PlayerSettings.productName = "L7it li Kayheder";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.l7it.kayheder");
            PlayerSettings.bundleVersion = "2.0.0";
            PlayerSettings.Android.bundleVersionCode = 2;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[]
            {
                UnityEngine.Rendering.GraphicsDeviceType.Vulkan,
                UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3
            });
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("L7IT2_PLAYER minSdk=24 il2cpp=IL2CPP arm=ARM64 gfx=Vulkan,GLES3");
        }
    }
}
