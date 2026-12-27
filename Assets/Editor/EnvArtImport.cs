using UnityEditor;
using UnityEngine;

namespace L7it.EditorTools
{
    // Import settings for the art that arrives at build time. The fetcher downloads 4K
    // surfaces; Unity's default cap is 2048, which would quietly halve them, so the cap is
    // raised here for the surface folders and nowhere else.
    public class EnvArtImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            bool slots = assetPath.StartsWith("Assets/Resources/Textures/Slots/");
            bool art = assetPath.StartsWith("Assets/Art/Materials/");
            if (!slots && !art) return;

            var ti = (TextureImporter)assetImporter;
            bool normal = assetPath.EndsWith("_n.jpg") || assetPath.EndsWith("_n.png");
            ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.sRGBTexture = !normal;
            ti.maxTextureSize = 4096;
            ti.mipmapEnabled = true;
            ti.anisoLevel = 4;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            if (assetPath.EndsWith(".png") && assetPath.Contains("env_tag"))
            {
                ti.textureType = TextureImporterType.Default;
                ti.alphaIsTransparency = true;
                ti.maxTextureSize = 512;
            }
        }
    }
}
