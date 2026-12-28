using UnityEngine;

namespace L7it
{
    // The colour of the place, sampled from his seven photographs of Marrakech. A Moroccan
    // street reads as Moroccan by its colour before it reads by its shapes, so the palette is
    // the first thing that gets applied to the CC0 surfaces, not the last.
    public static class Palette
    {
        public static readonly Color SkyBlue = new Color(0.839f, 0.886f, 0.910f);  // #D6E2E8 sky top
        public static readonly Color SkyHaze = new Color(0.933f, 0.941f, 0.925f);  // #EEF0EC horizon
        public static readonly Color AtlasBlue = new Color(0.471f, 0.588f, 0.808f); // #7896CE majorelle light

        public static readonly Color WallSalmon = new Color(0.831f, 0.761f, 0.635f); // #D4C2A2 lime wash mid
        public static readonly Color WallOchre = new Color(0.675f, 0.580f, 0.455f); // #AC9474 lime wash shade
        public static readonly Color WallTerracotta = new Color(0.761f, 0.471f, 0.306f); // #C2784E terracotta mid
        public static readonly Color WallCream = new Color(0.980f, 0.969f, 0.933f); // #FAF7EE lime wash light
        public static readonly Color WallWhite = new Color(0.980f, 0.969f, 0.933f); // #FAF7EE lime wash light

        public static readonly Color RoofPink = new Color(0.871f, 0.635f, 0.455f); // #DEA274 terracotta light
        public static readonly Color TileGreen = new Color(0.243f, 0.376f, 0.290f); // #3E604A mint dark
        // Casablanca stone is pale; the tower is the skyline anchor until the mosque and the
        // ocean end of the boulevard exist.
        public static readonly Color StoneMinaret = new Color(0.980f, 0.969f, 0.933f); // #FAF7EE
        public static readonly Color Gold = new Color(0.85f, 0.68f, 0.26f);

        public static readonly Color AwningCream = new Color(0.745f, 0.847f, 0.761f); // #BED8C2 mint light
        public static readonly Color AwningRed = new Color(0.588f, 0.769f, 0.647f); // #96C4A5 mint mid
        public static readonly Color TaxiBeige = new Color(0.85f, 0.79f, 0.63f);   // #d8c9a0
        public static readonly Color DoorBlue = new Color(0.235f, 0.376f, 0.675f); // #3C60AC majorelle mid
        public static readonly Color DoorGreen = new Color(0.243f, 0.376f, 0.290f); // #3E604A mint dark
        public static readonly Color Bougainvillea = new Color(0.72f, 0.23f, 0.45f);
        public static readonly Color CanvasDark = new Color(0.204f, 0.149f, 0.125f); // #342620 ink

        // The neighbourhood palette is Marrakech: ochre and rose render in the centre as well as
        // the medina, with cream and white kept as the minority and pale grey rarer still. The
        // other cities are separate districts, built later, each with its own set.
        public static readonly Color WallPaleGrey = new Color(0.620f, 0.612f, 0.588f); // #9E9C96 grey light
        public static readonly Color TramRed = new Color(0.72f, 0.12f, 0.12f);
        public static readonly Color TramWhite = new Color(0.980f, 0.969f, 0.933f); // #FAF7EE
        public static readonly Color OceanBlue = new Color(0.16f, 0.31f, 0.42f);

        // One city, three zones, blended by zone rather than stirred together.
        public enum Zone { Medina = 0, Centre = 1, Corniche = 2 }

        public static readonly Color MedinaBlue = new Color(0.235f, 0.376f, 0.675f); // #3C60AC the one accent wall
        public static readonly Color MedinaWhite = new Color(0.980f, 0.969f, 0.933f); // #FAF7EE
        public static readonly Color ZellijBlue = new Color(0.118f, 0.180f, 0.376f); // #1E2E60 majorelle shade
        public static readonly Color ZellijGreen = new Color(0.243f, 0.376f, 0.290f); // #3E604A mint dark

        public static Color WallFor(Zone zone, System.Random r)
        {
            double v = r.NextDouble();
            switch (zone)
            {
                case Zone.Medina:
                    // lime wash dominates; terracotta is trim; Majorelle is the one accent wall
                    if (v < 0.34) return MedinaWhite;
                    if (v < 0.62) return WallCream;
                    if (v < 0.78) return WallSalmon;
                    if (v < 0.90) return WallOchre;
                    if (v < 0.96) return WallTerracotta;
                    return MedinaBlue;
                case Zone.Corniche:
                    if (v < 0.62) return WallWhite;
                    if (v < 0.90) return WallCream;
                    return WallSalmon;
                default:
                    // The centre of a Moroccan city is still Moroccan. Gueliz, the avenue and the
                    // new town are ochre render with salmon and rose blocks, cream and white kept
                    // for the modern concrete, and one Majorelle accent in the run. The old mix -
                    // 46% white, 22% pale grey - was a European centre, and at the spawn it read as
                    // pale cream slabs with teal trim, which is the tell that a place is a level.
                    if (v < 0.34) return WallOchre;
                    if (v < 0.60) return WallSalmon;
                    if (v < 0.66) return WallTerracotta;
                    if (v < 0.80) return WallCream;
                    if (v < 0.88) return WallWhite;
                    if (v < 0.96) return MedinaBlue;
                    return WallPaleGrey;
            }
        }

        public static Color Wall(System.Random r)
        {
            double v = r.NextDouble();
            if (v < 0.42) return WallWhite;
            if (v < 0.74) return WallCream;
            if (v < 0.86) return WallSalmon;
            if (v < 0.94) return WallPaleGrey;
            if (v < 0.98) return WallOchre;
            return WallTerracotta;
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
