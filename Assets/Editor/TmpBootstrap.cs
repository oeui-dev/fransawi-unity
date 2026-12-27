using UnityEditor;
using UnityEngine;

// TextMeshPro needs its Essential Resources (TMP Settings + the default SDF font)
// inside the project before a player build. Doing that import inside the build
// method was too late: the WebGL player shipped without a default font asset and
// threw "ArgumentNullException: Value cannot be null. Parameter name: collection"
// on every text object at startup. This runs when the editor loads, which is well
// before BuildPlayer, and again before every build through the build methods.
[InitializeOnLoad]
public static class TmpBootstrap
{
    static TmpBootstrap()
    {
        Ensure();
    }

    public static void Ensure()
    {
        try
        {
            if (TMPro.TMP_Settings.defaultFontAsset != null) return;
            Debug.Log("[fransawi] TMP essentials missing, importing");
            TMPro.TMP_PackageResourceImporter.ImportResources(true, false, false);
            AssetDatabase.Refresh();
            AssetDatabase.SaveAssets();
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[fransawi] TMP essentials import failed: " + e.Message);
        }
    }
}
