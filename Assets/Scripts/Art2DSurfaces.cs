using UnityEngine;

namespace L7it
{
    // The nine Mats.Photo slots are the surfaces the whole quarter is made of. A photograph
    // dropped into Resources/Textures/Slots owns a slot. When nothing owns one, these nine
    // procedural surfaces fill the gap: seamless, with a normal map, and only ever a fallback,
    // so an artist's own photographs are never overwritten.
    public static class Art2DSurfaces
    {
        static readonly string[] Slots =
        {
            "wall_plaster", "wall_painted", "door_wood", "shutter_metal", "kerb_paint",
            "paving", "zellige_tiles", "road", "awning_cloth",
        };

        static readonly float[] Tiling = { 1.0f, 1.4f, 1.0f, 1.0f, 2.0f, 2.4f, 1.6f, 3.0f, 1.2f };
        static readonly float[] Smooth = { 0.12f, 0.20f, 0.18f, 0.34f, 0.30f, 0.16f, 0.42f, 0.14f, 0.10f };

        public static int Apply()
        {
            int filled = 0, skipped = 0, scanned = 0;
            var cache = new System.Collections.Generic.Dictionary<string, Material>();
            // walked from the scene roots rather than Object.FindObjectsOfType: that call is
            // obsolete in Unity 6 and its replacement changed shape inside Unity 6, so this
            // path is the one that compiles on every version the team is on.
            var roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
            for (int g = 0; g < roots.Length; g++)
            {
              var renderers = roots[g].GetComponentsInChildren<Renderer>(true);
              for (int i = 0; i < renderers.Length; i++)
              {
                var r = renderers[i];
                if (r == null) continue;
                scanned++;
                var mat = r.sharedMaterial;
                if (mat == null) continue;

                string slot = Mats.SlotFor(mat.name);
                if (slot == null && mat.name.StartsWith("photo_")) slot = mat.name.Substring(6);
                if (slot == null) continue;
                // the slot textures live in two places on this project and the branch only has
                // one of them: Textures/Slots/env_<slot>, fetched by the build. Look there too
                // rather than ship a second copy of the same nine files and let the two disagree.
                var tex = Resources.Load<Texture2D>("Art2D/Slots/" + slot);
                if (tex == null) tex = Resources.Load<Texture2D>("Textures/Slots/env_" + slot);
                if (tex == null)
                {
                    Debug.Log("[L7it] [Art2D] surface " + slot + ": no file at Art2D/Slots/ or Textures/Slots/env_");
                    continue;
                }

                // a real photograph owns the slot. The CI fetch drops 1024 ambientCG
                // placeholders there, and a placeholder is not an owner: it gets replaced,
                // loudly, so the log says which surface was upgraded and from what.
                var ownerMat = Mats.Photo(slot);
                var owner = ownerMat != null ? ownerMat.mainTexture : null;   // a Material has no size
                if (owner != null && owner.width >= 2048) { skipped++; continue; }
                if (owner != null)
                    Debug.Log("[Art2D] surface " + slot + ": placeholder " + owner.width + "x" + owner.height
                        + " replaced by " + tex.width + "x" + tex.height);

                int k = System.Array.IndexOf(Slots, slot);
                float tile = k >= 0 ? Tiling[k] : 1.2f;
                float smooth = k >= 0 ? Smooth[k] : 0.2f;

                Material m;
                if (!cache.TryGetValue(slot, out m) || m == null)
                {
                    m = new Material(mat);
                    m.name = "art2d_slot_" + slot;
                    m.mainTexture = tex;
                    m.mainTextureScale = new Vector2(tile, tile);
                    m.SetFloat("_Glossiness", smooth);
                    m.SetFloat("_Metallic", slot == "shutter_metal" ? 0.35f : 0f);
                    var bump = Resources.Load<Texture2D>("Art2D/Slots/" + slot + "_n");
                    if (bump == null) bump = Resources.Load<Texture2D>("Textures/Slots/env_" + slot + "_n");
                    if (bump != null)
                    {
                        m.EnableKeyword("_NORMALMAP");
                        m.SetTexture("_BumpMap", bump);
                        m.SetFloat("_BumpScale", 1.1f);
                    }
                    cache[slot] = m;
                }
                r.sharedMaterial = m;
                filled++;
              }
            }
            return Art2D.Say("surfaces", filled,
                "of " + scanned + " renderers scanned, " + skipped + " left to a photograph");
        }
    }
}
