using System.Reflection;
using UnityEngine;

// Runtime fallback for TextMeshPro settings.
//
// Importing TMP Essential Resources inside the CI build does not work: Unity hands
// the .unitypackage to an out-of-process import worker and the player is built before
// the settings asset exists ("TMP essentials import result: False"). Without settings
// every TextMeshProUGUI dies in Awake() with
//   NullReferenceException at TMP_Settings.get_autoSizeTextContainer()
//
// This installs a TMP_Settings instance and a font asset before the first scene
// loads. Each step logs, because the first attempt failed silently and a silent
// failure costs a 25-minute build cycle. It does nothing when real settings exist.
public static class TmpRuntimeFallback
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Install()
    {
        try
        {
            var type = typeof(TMPro.TMP_Settings);
            var instanceField = type.GetField("s_Instance", BindingFlags.Static | BindingFlags.NonPublic);
            if (instanceField == null)
            {
                Debug.LogWarning("[fransawi] TMP fallback: no s_Instance field on TMP_Settings");
                return;
            }
            if (instanceField.GetValue(null) != null)
            {
                Debug.Log("[fransawi] TMP fallback: settings already present");
                return;
            }

            var settings = ScriptableObject.CreateInstance<TMPro.TMP_Settings>();
            instanceField.SetValue(null, settings);
            Debug.Log("[fransawi] TMP fallback: settings instance installed");

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
            {
                Debug.LogWarning("[fransawi] TMP fallback: builtin font LegacyRuntime.ttf not found");
                return;
            }

            var fontAsset = TMPro.TMP_FontAsset.CreateFontAsset(font);
            if (fontAsset == null)
            {
                Debug.LogWarning("[fransawi] TMP fallback: CreateFontAsset returned null");
                return;
            }

            TMPro.TMP_Settings.defaultFontAsset = fontAsset;
            Debug.Log("[fransawi] TMP fallback: font installed " + fontAsset.name);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[fransawi] TMP fallback failed: " + e);
        }
    }
}
