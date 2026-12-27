using UnityEngine;

namespace L7it
{
    // The colour of the place, sampled from his seven photographs of Marrakech. A Moroccan
    // street reads as Moroccan by its colour before it reads by its shapes, so the palette is
    // the first thing that gets applied to the CC0 surfaces, not the last.
    public static class Palette
    {
        public static readonly Color SkyBlue = new Color(0.25f, 0.47f, 0.77f);     // #3f78c4
        public static readonly Color SkyHaze = new Color(0.81f, 0.78f, 0.74f);     // #cfc7bd
        public static readonly Color AtlasBlue = new Color(0.60f, 0.72f, 0.84f);   // #9ab7d7

        public static readonly Color WallSalmon = new Color(0.79f, 0.54f, 0.45f);  // #c98a72
        public static readonly Color WallOchre = new Color(0.75f, 0.48f, 0.35f);   // #c07a58
        public static readonly Color WallTerracotta = new Color(0.66f, 0.38f, 0.25f); // #a9603f
        public static readonly Color WallCream = new Color(0.87f, 0.82f, 0.72f);   // #ddd0b8
        public static readonly Color WallWhite = new Color(0.90f, 0.88f, 0.83f);   // #e6e0d4

        public static readonly Color RoofPink = new Color(0.75f, 0.50f, 0.40f);    // #c07f66
        public static readonly Color TileGreen = new Color(0.25f, 0.42f, 0.32f);   // #3f6b52
        // Casablanca stone is pale; the tower is the skyline anchor until the mosque and the
        // ocean end of the boulevard exist.
        public static readonly Color StoneMinaret = new Color(0.90f, 0.88f, 0.83f);
        public static readonly Color Gold = new Color(0.85f, 0.68f, 0.26f);

        public static readonly Color AwningCream = new Color(0.91f, 0.87f, 0.79f);// #e8dfc9
        public static readonly Color AwningRed = new Color(0.66f, 0.23f, 0.20f);   // #a83a34
        public static readonly Color TaxiBeige = new Color(0.85f, 0.79f, 0.63f);   // #d8c9a0
        public static readonly Color DoorBlue = new Color(0.18f, 0.37f, 0.48f);
        public static readonly Color DoorGreen = new Color(0.20f, 0.42f, 0.31f);
        public static readonly Color Bougainvillea = new Color(0.72f, 0.23f, 0.45f);
        public static readonly Color CanvasDark = new Color(0.23f, 0.20f, 0.18f);

        // CASABLANCA is the committed palette for the neighbourhood: white and cream Art Deco
        // concrete, with pale grey and the occasional salmon block so the buildings differ from
        // one another. The other cities are separate districts, built later, each with its own set.
        public static readonly Color WallPaleGrey = new Color(0.84f, 0.84f, 0.82f);
        public static readonly Color TramRed = new Color(0.72f, 0.12f, 0.12f);
        public static readonly Color TramWhite = new Color(0.93f, 0.93f, 0.91f);
        public static readonly Color OceanBlue = new Color(0.16f, 0.31f, 0.42f);

        // One city, three zones, blended by zone rather than stirred together.
        public enum Zone { Medina = 0, Centre = 1, Corniche = 2 }

        public static readonly Color MedinaBlue = new Color(0.32f, 0.47f, 0.60f);
        public static readonly Color MedinaWhite = new Color(0.90f, 0.90f, 0.87f);
        public static readonly Color ZellijBlue = new Color(0.20f, 0.36f, 0.55f);
        public static readonly Color ZellijGreen = new Color(0.22f, 0.44f, 0.34f);

        public static Color WallFor(Zone zone, System.Random r)
        {
            double v = r.NextDouble();
            switch (zone)
            {
                case Zone.Medina:
                    // ochre and pink-red plaster, plus the blue-and-white of the Tangier alley
                    if (v < 0.30) return WallSalmon;
                    if (v < 0.52) return WallOchre;
                    if (v < 0.66) return WallTerracotta;
                    if (v < 0.84) return MedinaWhite;
                    return MedinaBlue;
                case Zone.Corniche:
                    if (v < 0.62) return WallWhite;
                    if (v < 0.90) return WallCream;
                    return WallSalmon;
                default:
                    // the centre: white and cream Art Deco concrete
                    if (v < 0.46) return WallWhite;
                    if (v < 0.78) return WallCream;
                    return WallPaleGrey;
            }
        }

        public static Color Wall(System.Random r)
        {
            double v = r.NextDouble();
            if (v < 0.40) return WallWhite;
            if (v < 0.70) return WallCream;
            if (v < 0.88) return WallPaleGrey;
            if (v < 0.96) return WallSalmon;
            return WallOchre;
        }

        // Canvas in the souk: cream and red, nothing else.
        public static Color Awning(System.Random r)
        {
            return r.NextDouble() < 0.62 ? AwningCream : AwningRed;
        }

        public static Color Door(System.Random r)
        {
            double v = r.NextDouble();
            if (v < 0.5) return DoorBlue;
            if (v < 0.75) return DoorGreen;
            return new Color(0.38f, 0.26f, 0.17f);
        }

        // Multiply tint for a texture: brings a grey CC0 surface into the street's colour
        // without repainting it.
        public static Color Tint(Color target)
        {
            return new Color(Mathf.Clamp(target.r * 1.15f, 0f, 1f), Mathf.Clamp(target.g * 1.15f, 0f, 1f), Mathf.Clamp(target.b * 1.15f, 0f, 1f));
        }
    }
}
