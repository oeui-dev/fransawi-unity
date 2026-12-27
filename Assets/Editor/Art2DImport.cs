using UnityEditor;
using UnityEngine;

namespace L7it.EditorTools
{
    // Import rules for the 2D art. Signs and posters are painted boards: they want mipmaps
    // and anisotropy, and they must not tile, or the paint bleeds across the board edge.
    public class Art2DImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            string p = assetPath.Replace('\\', '/');
            if (p.IndexOf("/Resources/Art2D/Slots/") >= 0 || p.IndexOf("/Resources/Textures/Slots/") >= 0)
            {
                // The nine surface slots: photographic, tiling, and the normal carries the age.
                var slot = (TextureImporter)assetImporter;
                slot.textureType = TextureImporterType.Default;
                slot.mipmapEnabled = true;
                slot.anisoLevel = 8;
                slot.filterMode = FilterMode.Trilinear;
                slot.maxTextureSize = 4096;
                slot.wrapMode = TextureWrapMode.Repeat;
                bool bump = p.EndsWith("_n.png") || p.EndsWith("_n.jpg");
                slot.sRGBTexture = !bump;
                if (bump) slot.textureType = TextureImporterType.NormalMap;
                return;
            }
            if (p.IndexOf("/Resources/Art2D/") < 0) return;

            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = true;
            ti.anisoLevel = 4;
            ti.filterMode = FilterMode.Trilinear;
            ti.maxTextureSize = 4096;
            ti.wrapMode = (p.IndexOf("tv_ticker") >= 0 || p.IndexOf("/Zellij/") >= 0)
                ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;

            if (p.IndexOf("_normal") >= 0)
            {
                ti.textureType = TextureImporterType.NormalMap;
                ti.sRGBTexture = false;
                ti.alphaIsTransparency = false;
            }
            else if (p.IndexOf("_roughness") >= 0 || p.IndexOf("_height") >= 0)
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = false;
                ti.alphaIsTransparency = false;
            }
        }
    }
}
