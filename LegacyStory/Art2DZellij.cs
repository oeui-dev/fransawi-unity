using UnityEngine;

namespace L7it
{
    // The zellij panel: one material, tiled at the right scale for a facade band.
    // Colour, normal and gloss come from the same set so the glaze catches the sun.
    public static class Art2DZellij
    {
        public static Material Mat(float tiling = 2.5f)
        {
            var m = Art2D.Make(Art2D.Tex("Zellij/zellij_color"), 0.55f, false, false, true);
            if (m == null) return null;
            var n = Art2D.Tex("Zellij/zellij_normal");
            if (n != null)
            {
                n.wrapMode = TextureWrapMode.Repeat;
                m.EnableKeyword("_NORMALMAP");
                m.SetTexture("_BumpMap", n);
                m.SetFloat("_BumpScale", 0.85f);
            }
            m.mainTextureScale = new Vector2(tiling, tiling);
            return m;
        }
    }
}
