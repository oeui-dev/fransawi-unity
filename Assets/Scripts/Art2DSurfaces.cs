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
            var sample = new System.Collections.Generic.List<string>();
            var sampleSeen = new System.Collections.Generic.HashSet<string>();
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

                // What the world's materials are actually called, next to what the map makes of
                // them. Twenty names is enough to see whether a map is wrong or simply unused.
                if (sample.Count < 20 && sampleSeen.Add(mat.name))
                {
                    string probe = Mats.SlotFor(mat.name);
                    if (probe == null && mat.name.StartsWith("photo_")) probe = mat.name.Substring(6);
                    sample.Add(mat.name + " -> " + (probe == null ? "none" : probe));
                }

                // If this renderer already wears a real texture - the film surfaces EnvArt put
                // on it, or an artist's own - leave it alone. Without this the pass hands a
                // 1024 placeholder back over a 2048 film surface and calls it a fill, which is
                // exactly what it did to the road on the first build that ran it.
                var current = mat.mainTexture as Texture2D;
                if (current != null && current.width >= 2048) { skipped++; continue; }

                string slot = Mats.SlotFor(mat.name);
                if (slot == null && mat.name.StartsWith("photo_")) slot = mat.name.Substring(6);
                if (slot == null) continue;
                // the slot textures live in two places on this project and the branch only has
                // one of them: Textures/Slots/env_<slot>, fetched by the build. Look there too
                // rather than ship a second copy of the same nine files and let the two disagree.
                // The photo system already resolved this slot to a file of its own choosing
                // (photo slot road <- env_asphalt, photo slot kerb_paint <- env_concrete...), so
                // ask it rather than guessing "env_<slot>", which only ever matched paving.
                var ownerMat0 = Mats.Photo(slot);
                var tex = ownerMat0 != null ? ownerMat0.mainTexture as Texture2D : null;
                if (tex == null) tex = Resources.Load<Texture2D>("Art2D/Slots/" + slot);
                if (tex == null) tex = Resources.Load<Texture2D>("Textures/Slots/env_" + slot);
                if (tex == null)
                {
                    Debug.Log("[L7it] [Art2D] surface " + slot + ": no file found by photo, Art2D/Slots or env_");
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
            for (int i = 0; i < sample.Count; i++)
                Debug.Log("[L7it] [Art2D] surface name " + (i + 1) + ": " + sample[i]);

            return Art2D.Say("surfaces", filled,
                "of " + scanned + " renderers scanned, " + skipped + " left to a photograph");
        }
    }
}
