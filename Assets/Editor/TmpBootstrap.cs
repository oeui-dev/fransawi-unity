using System.IO;
using UnityEditor;
using UnityEngine;

// TextMeshPro needs its Essential Resources inside the project's own Assets folder
// before a player build. Unity 6 keeps a copy in the ugui package, so the editor has
// a font while the player does not - and the player then dies on the first text
// object with
//   NullReferenceException at TMPro.TMP_Settings.get_autoSizeTextContainer()
//   at TMP_Text.LoadDefaultSettings() -> TextMeshProUGUI.Awake()
//
// TMPro.TMP_PackageResourceImporter.ImportResources() is not dependable in batch
// mode (it goes through an asynchronous import that the build can outrun), so this
// imports the .unitypackage directly and then waits for the settings asset to exist.
// If it never appears the build is failed on purpose rather than shipping a player
// that crashes the moment it draws a label.
[InitializeOnLoad]
public static class TmpBootstrap
{
    public const string SettingsAsset = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

    static TmpBootstrap()
    {
        Ensure();
    }

    public static bool Ensure()
    {
        if (File.Exists(SettingsAsset))
        {
            Debug.Log("[fransawi] TMP essentials present");
            return true;
        }

        string package = PackagePath();
        string essentials = package == null ? null : Path.Combine(package, "Package Resources", "TMP Essential Resources.unitypackage");
        if (essentials == null || !File.Exists(essentials))
        {
            Debug.LogError("[fransawi] TMP essentials package not found (package=" + package + ")");
            return false;
        }

        Debug.Log("[fransawi] importing TMP essentials from " + essentials);
        AssetDatabase.ImportPackage(essentials, false);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        AssetDatabase.SaveAssets();

        bool ok = File.Exists(SettingsAsset);
        Debug.Log("[fransawi] TMP essentials import result: " + ok);
        if (!ok) Debug.LogError("[fransawi] TMP Settings still missing at " + SettingsAsset);
        return ok;
    }

    // Entry point for `-executeMethod` in a local batch run.
    public static void EnsureForBatch()
    {
        bool ok = Ensure();
        Debug.Log("[fransawi] EnsureForBatch ok=" + ok + " fileExists=" + File.Exists(SettingsAsset));
        EditorApplication.Exit(ok ? 0 : 2);
    }

    static string PackagePath()
    {
        var info = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.ugui/package.json");
        return info != null ? info.resolvedPath : null;
    }
}
