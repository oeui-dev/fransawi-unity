using System.Reflection;
using UnityEngine;

// Last-resort runtime fallback for TextMeshPro settings.
//
// Importing TMP Essential Resources inside the build does not work reliably in
// batch mode: Unity hands the .unitypackage to an out-of-process import worker and
// the player is built before the settings asset exists, so every TextMeshProUGUI
// dies in Awake() with
//   NullReferenceException at TMP_Settings.get_autoSizeTextContainer()
// This installs a TMP_Settings instance and a font asset at runtime instead, before
// the first scene loads, so his UI and cutscene text have something to render with.
// It does nothing when the real settings asset is present.
public static class TmpRuntimeFallback
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Install()
    {
        var type = typeof(TMPro.TMP_Settings);
        var instanceField = type.GetField("s_Instance", BindingFlags.Static | BindingFlags.NonPublic);
        if (instanceField == null) return;
        if (instanceField.GetValue(null) != null) return;

        var settings = ScriptableObject.CreateInstance<TMPro.TMP_Settings>();

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font != null)
        {
            var fontAsset = TMPro.TMP_FontAsset.CreateFontAsset(font);
            if (fontAsset != null)
            {
                var fontField = type.GetField("m_defaultFontAsset", BindingFlags.Instance | BindingFlags.NonPublic);
                if (fontField != null) fontField.SetValue(settings, fontAsset);
            }
        }

        instanceField.SetValue(null, settings);
        Debug.Log("[fransawi] installed runtime TMP settings fallback");
    }
}
