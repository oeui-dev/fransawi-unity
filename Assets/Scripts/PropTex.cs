using System.Collections.Generic;
using UnityEngine;

// Part 218 - prop surfaces.
//
// The props are real Poly Haven scans with real materials, but the FBX arrives without its maps:
// every chair, pot and table in the street was rendering on an untextured surface. The maps now
// sit next to the model in Assets/Resources/Props/<id>/ and this puts them on the instance that
// was just created.
//
// Smoothness and metallic are baked per prop from the mean of the arm map (G = roughness,
// B = metallic), measured once offline, rather than sampled at runtime: the Standard shader has
// no way to take a packed arm map apart, and a measured constant is honest about what it is.
// The numbers below are the means of each prop's own arm map, not invented.
public static class PropTex
{
    // smoothness = 1 - mean roughness, metallic = mean metallic, both from the arm map.
    static readonly Dictionary<string, float[]> Packed = new Dictionary<string, float[]>
    {
        { "CheeseBox_01", new[] { 0.33f, 0.01f } },
        { "CoffeeTable_01", new[] { 0.42f, 0.02f } },
        { "GreenChair_01", new[] { 0.43f, 0.01f } },
        { "SchoolChair_01", new[] { 0.70f, 0.31f } },
        { "Shelf_01", new[] { 0.38f, 0.01f } },
        { "WoodenChair_01", new[] { 0.65f, 0.01f } },
        { "WoodenTable_01", new[] { 0.70f, 0.01f } },
        { "WoodenTable_02", new[] { 0.46f, 0.01f } },
        { "WoodenTable_03", new[] { 0.52f, 0.24f } },
        { "binder_notebook", new[] { 0.36f, 0.06f } },
        { "boombox", new[] { 0.52f, 0.94f } },
        { "brass_diya_lantern", new[] { 0.82f, 0.83f } },
        { "brass_pot_01", new[] { 0.78f, 0.96f } },
        { "brass_pot_02", new[] { 0.76f, 0.92f } },
        { "cardboard_box_01", new[] { 0.42f, 0.00f } },
        { "carved_wooden_plate", new[] { 0.30f, 0.00f } },
        { "ceramic_pot", new[] { 0.46f, 0.06f } },
        { "crystalline_iceplant", new[] { 0.45f, 0.01f } },
        { "dining_chair_02", new[] { 0.38f, 0.01f } },
        { "dining_table", new[] { 0.33f, 0.01f } },
        { "drawer_cabinet", new[] { 0.61f, 0.10f } },
        { "folding_wooden_stool", new[] { 0.09f, 0.08f } },
    };

    // One dressed material per (prop, material name), so 150 instances share a handful of
    // materials and batching survives.
    static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
    static readonly HashSet<string> Reported = new HashSet<string>();

    public static void Apply(GameObject go, string id)
    {
        if (go == null || string.IsNullOrEmpty(id)) return;

        Texture2D diff = Resources.Load<Texture2D>("Props/" + id + "/" + id + "_diff_1k");
        Texture2D nor = Resources.Load<Texture2D>("Props/" + id + "/" + id + "_nor_1k");

        if (diff == null)
        {
            if (Reported.Add(id))
                Debug.Log("[L7it] prop tex " + id + " MISSING - left untextured (no maps on Poly Haven)");
            return;
        }

        float gloss = 0.4f, metal = 0f;
        float[] cfg;
        if (Packed.TryGetValue(id, out cfg))
        {
            gloss = cfg[0];
            metal = cfg[1];
        }

        var rends = go.GetComponentsInChildren<MeshRenderer>();
        int dressed = 0;
        for (int r = 0; r < rends.Length; r++)
        {
            var mats = rends[r].sharedMaterials;
            if (mats == null) continue;
            for (int m = 0; m < mats.Length; m++)
            {
                var src = mats[m];
                string key = id + "|" + (src != null ? src.name : "null");
                Material dressedMat;
                if (!Cache.TryGetValue(key, out dressedMat))
                {
                    dressedMat = src != null ? new Material(src) : new Material(Shader.Find("Standard"));
                    dressedMat.name = "prop_" + id + (src != null ? "_" + src.name : "");
                    dressedMat.mainTexture = diff;
                    dressedMat.mainTextureScale = Vector2.one;
                    dressedMat.SetFloat("_Glossiness", gloss);
                    dressedMat.SetFloat("_Metallic", metal);
                    if (nor != null)
                    {
                        dressedMat.EnableKeyword("_NORMALMAP");
                        dressedMat.SetTexture("_BumpMap", nor);
                        dressedMat.SetFloat("_BumpScale", 1f);
                    }
                    Cache[key] = dressedMat;
                }
                mats[m] = dressedMat;
                dressed++;
            }
            rends[r].sharedMaterials = mats;
        }

        if (Reported.Add(id))
            Debug.Log("[L7it] prop tex " + id + " " + diff.width + "x" + diff.height
                      + (nor != null ? " +normal" : " no normal")
                      + " gloss=" + gloss.ToString("0.00") + " metal=" + metal.ToString("0.00")
                      + " renderers=" + dressed);
    }
}
