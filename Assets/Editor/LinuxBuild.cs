using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace L7it.EditorTools
{
    // The native capture needs a player, not a browser. Everything the WebGL build does to the
    // project - materials, the sky, the Oued controller, the scene - is done by BuildScript.Prepare(),
    // so this only adds the target and the path. It exists as its own file rather than as a method
    // on BuildScript because BuildScript is the file every build target already depends on, and the
    // Linux player is the experiment, not the line.
    public static class LinuxBuild
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string OutputDir = "build/StandaloneLinux64";

        public static void Build()
        {
            BuildScript.Prepare();
            Directory.CreateDirectory(OutputDir);
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = Path.Combine(OutputDir, "oued.x86_64"),
                target = BuildTarget.StandaloneLinux64,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            var s = report.summary;
            Debug.Log("L7IT_LINUX_BUILD result=" + s.result + " size=" + s.totalSize
                      + " time=" + s.totalTime + " errors=" + s.totalErrors);
            if (s.result != BuildResult.Succeeded)
            {
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }
    }
}
