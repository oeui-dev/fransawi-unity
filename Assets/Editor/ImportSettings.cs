using UnityEditor;
using UnityEngine;

namespace L7it.EditorTools
{
    // Import rules for the CC0 art that scripts/fetch-assets.py drops into the project.
    public class ImportSettings : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            var mi = (ModelImporter)assetImporter;
            string p = assetPath.Replace('\\', '/');

            if (p.Contains("/Models/Character/"))
            {
                // Rigged humanoid body (Quaternius Universal Base Characters, CC0).
                mi.animationType = ModelImporterAnimationType.Human;
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                mi.importAnimation = false;
                mi.importBlendShapes = false;
                mi.importCameras = false;
                mi.importLights = false;
                mi.importVisibility = false;
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
            }
            else if (p.Contains("/Models/Anim/"))
            {
                // Universal Animation Library, CC0. Same UE5-mannequin bone names as the body.
                mi.animationType = ModelImporterAnimationType.Human;
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                mi.importAnimation = true;
                mi.importBlendShapes = false;
                mi.importCameras = false;
                mi.importLights = false;
                mi.importVisibility = false;
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.animationCompression = ModelImporterAnimationCompression.Optimal;
                mi.resampleCurves = true;

                var clips = mi.defaultClipAnimations;
                foreach (var c in clips)
                {
                    c.loopTime = true;
                    c.loopPose = true;
                }
                if (clips.Length > 0) mi.clipAnimations = clips;
            }
            else if (p.Contains("/Models/Cars/"))
            {
                mi.animationType = ModelImporterAnimationType.None;
                mi.importAnimation = false;
                mi.importCameras = false;
                mi.importLights = false;
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
            }
        }

        void OnPreprocessTexture()
        {
            var ti = (TextureImporter)assetImporter;
            string p = assetPath.Replace('\\', '/');

            bool art = p.Contains("/Art/") || p.Contains("/Models/");
            if (!art) return;

            ti.mipmapEnabled = true;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.anisoLevel = 4;
            ti.maxTextureSize = 1024;

            if (p.EndsWith(".hdr"))
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = false;
                ti.maxTextureSize = 2048;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.mipmapEnabled = false;
            }
            else if (p.Contains("_Normal") || p.Contains("NormalGL"))
            {
                ti.textureType = TextureImporterType.NormalMap;
                ti.sRGBTexture = false;
                ti.maxTextureSize = 1024;
            }
            else if (p.Contains("_Roughness") || p.Contains("_Displacement"))
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = false;
                ti.maxTextureSize = 512;
            }
            else
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
            }
        }
    }
}
