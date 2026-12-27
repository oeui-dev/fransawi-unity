using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Fransawi.EditorTools
{
    // Browser build used for fast previews of every commit (hosted as a static site).
    public static class WebGLBuild
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string OutputDir = "build/WebGL";

        public static void Build()
        {
            EnsureTmpEssentials();
            EnsureScene();
            PlayerSettings.companyName = "Fransawi";
            PlayerSettings.productName = "Fransawi";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.WebGL, ScriptingImplementation.IL2CPP);
            // Full managed stack traces: without them the runtime failures in this
            // build only say "ArgumentNullException: Value cannot be null" with no
            // class or method, which is unactionable. Development builds are slower
            // and show a watermark; that is fine for a diagnostic preview.
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.FullWithStacktrace;
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Directory.CreateDirectory(OutputDir);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = Path.Combine(OutputDir, "index.html"),
                target = BuildTarget.WebGL,
                options = BuildOptions.Development
            });
            var s = report.summary;
            Debug.Log($"FRANSAWI_WEBGL_BUILD result={s.result} size={s.totalSize} time={s.totalTime}");
            if (s.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        static void EnsureTmpEssentials()
        {
            try
            {
                if (TMPro.TMP_Settings.defaultFontAsset == null)
                {
                    TMPro.TMP_PackageResourceImporter.ImportResources(true, false, false);
                    AssetDatabase.Refresh();
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[fransawi] TMP essentials import failed: " + e.Message);
            }
        }

        static void EnsureScene()
        {
            if (File.Exists(ScenePath)) return;
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
        }
    }
}
