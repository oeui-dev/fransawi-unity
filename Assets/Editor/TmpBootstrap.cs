using UnityEditor;
using UnityEngine;

// TextMeshPro needs its Essential Resources (TMP Settings + the default SDF font)
// inside the project's own Assets folder before a player build. Unity 6 ships a
// package-level default, so TMPro.TMP_Settings.defaultFontAsset is non-null in the
// editor even when the project has no TMP Settings asset - which is why the earlier
// "import if the font asset is null" guard never ran, and why the WebGL player
// shipped without settings and threw
//   NullReferenceException at TMPro.TMP_Settings.get_autoSizeTextContainer()
//   at TMP_Text.LoadDefaultSettings() -> TextMeshProUGUI.Awake()
// on the first text object. Check for the asset on disk instead, and import.
[InitializeOnLoad]
public static class TmpBootstrap
{
    const string SettingsAsset = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

    static TmpBootstrap()
    {
        Ensure();
    }

    public static void Ensure()
    {
        try
        {
            if (AssetDatabase.LoadAssetAtPath<TMPro.TMP_Settings>(SettingsAsset) != null) return;
            Debug.Log("[fransawi] TMP essentials missing at " + SettingsAsset + ", importing");
            TMPro.TMP_PackageResourceImporter.ImportResources(true, false, false);
            AssetDatabase.Refresh();
            AssetDatabase.SaveAssets();
            var ok = AssetDatabase.LoadAssetAtPath<TMPro.TMP_Settings>(SettingsAsset) != null;
            Debug.Log("[fransawi] TMP essentials import result: " + ok);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[fransawi] TMP essentials import failed: " + e.Message);
        }
    }
}
