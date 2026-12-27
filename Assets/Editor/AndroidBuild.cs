using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Fransawi.EditorTools
{
    // Entry point used by CI: game-ci runs Unity with -executeMethod Fransawi.EditorTools.AndroidBuild.Build
    // so the repository never needs a hand-made .unity scene or a saved Player Settings asset.
    public static class AndroidBuild
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string OutputPath = "build/Android/fransawi.apk";

        public static void Build()
        {
            EnsureTmpEssentials();
            EnsureScene();
            ConfigurePlayer();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = OutputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            });
            var s = report.summary;
            Debug.Log($"FRANSAWI_BUILD result={s.result} size={s.totalSize} time={s.totalTime}");
            if (s.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        static void EnsureTmpEssentials()
        {
            // Not fatal any more: TmpRuntimeFallback installs TMP settings in the
            // player when the editor-side import loses the race with the build.
            if (!TmpBootstrap.Ensure())
                Debug.LogWarning("[fransawi] TMP essentials missing in the editor; relying on the runtime fallback");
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
            PlayerSettings.companyName = "Fransawi";
            PlayerSettings.productName = "Fransawi";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.fransawi.street");
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.Mono2x);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
