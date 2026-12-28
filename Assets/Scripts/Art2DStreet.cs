using System.Collections.Generic;
using UnityEngine;

namespace L7it
{
    // Street level: paint on the road and kerb, and the marks on the walls that make a
    // street look lived on. Everything here sits on surfaces World already built - the
    // road plane, the kerb line, the two blank end walls - so nothing floats.
    public static class Art2DStreet
    {
        static readonly string[] Tags =
        {
            "Decals/decal_bubble_1", "Decals/decal_tag_1", "Decals/decal_flyer_1",
            "Decals/decal_tag_3", "Decals/decal_paint_wall_1", "Decals/decal_stencil_1",
            "Decals/decal_tag_2",
        };

        public static int Build(Transform root)
        {
            int before = root != null ? root.childCount : 0;
            Road(root);
            WallMarks(root, World.ZMin + 0.03f, 180f, 1);
            WallMarks(root, World.ZMax - 0.03f, 0f, -1);
            Volume(root);
            Paper(root);

            return Art2D.Say("street", root != null ? root.childCount - before : 0,
                "road, two wall-mark rows, volume, paper");
        }

        // The paper and paint that make the derb talk: notices pasted at head height, ardoises
        // outside the cafe, market boards, painted shutters and awning valances. Each one is a
        // sheet of its own, placed by hand down both sides, never a repeated row.
        static void Volume(Transform root)
        {
            Place(root, "Street/notice_0", -1, 9f, 1.72f, 0.46f, 0.63f, 2.0f);
            Place(root, "Street/notice_1", 1, 14f, 1.62f, 0.44f, 0.60f, -3.0f);
            Place(root, "Street/notice_2", -1, 24f, 1.80f, 0.50f, 0.68f, 1.2f);
            Place(root, "Street/notice_3", 1, -18f, 1.55f, 0.42f, 0.58f, -2.4f);
            Place(root, "Street/notice_4", -1, -30f, 1.66f, 0.46f, 0.63f, 0.8f);
            Place(root, "Street/notice_5", 1, 33f, 1.74f, 0.46f, 0.63f, 3.0f);

            Place(root, "Street/ardoise_0", -1, 6.4f, 0.62f, 0.62f, 0.85f, 6f);
            Place(root, "Street/ardoise_1", 1, -6.2f, 0.62f, 0.58f, 0.80f, -7f);
            Place(root, "Street/ardoise_2", -1, 12.5f, 0.60f, 0.55f, 0.76f, 4f);

            Place(root, "Street/stall_0", 1, 4.5f, 1.02f, 1.55f, 0.52f, 0f);
            Place(root, "Street/stall_1", -1, 17f, 1.02f, 1.50f, 0.50f, 0f);
            Place(root, "Street/stall_2", 1, -12f, 1.05f, 1.45f, 0.48f, 0f);
            Place(root, "Street/stall_3", -1, -24f, 1.00f, 1.42f, 0.47f, 0f);

            Place(root, "Street/shutter_0", 1, 21f, 1.35f, 2.40f, 1.60f, 0f);
            Place(root, "Street/shutter_1", -1, 2f, 1.35f, 2.30f, 1.55f, 0f);
            Place(root, "Street/shutter_2", 1, -27f, 1.35f, 2.35f, 1.58f, 0f);

            Place(root, "Street/valance_0", -1, 6.4f, 2.62f, 2.40f, 0.40f, 0f);
            Place(root, "Street/valance_1", 1, 4.5f, 2.58f, 2.30f, 0.38f, 0f);
            Place(root, "Street/valance_2", -1, -24f, 2.60f, 2.20f, 0.37f, 0f);

            // wall plates at first-floor level, small, the kind screwed to a facade beside a door
            Place(root, "Plain/plate_cabinet", -1, 11f, 3.55f, 0.62f, 0.23f, 0f);
            Place(root, "Plain/plate_avocat", 1, -9f, 3.40f, 0.58f, 0.22f, 0f);
            Place(root, "Plain/plate_ecole", -1, 27f, 3.60f, 0.60f, 0.22f, 0f);
            Place(root, "Plain/plate_derb", 1, 18f, 2.95f, 0.66f, 0.25f, 0f);
            Place(root, "Plain/plate_pharmacie", -1, -16f, 3.30f, 0.64f, 0.24f, 0f);
            Place(root, "Plain/plate_medina", 1, 31f, 3.20f, 0.60f, 0.22f, 0f);

            // the blue enamel street plate: on the corner of every street in the medina, at
            // about 3 m, small and repeated. Three variants, placed apart so no two of the same
            // name can be seen at once from the pavement.
            Place(root, "Plain/plate_street_0", -1, 8.0f, 3.15f, 0.55f, 0.183f, 0f);
            Place(root, "Plain/plate_street_1", 1, -14.0f, 3.20f, 0.55f, 0.183f, 0f);
            Place(root, "Plain/plate_street_2", -1, 22.5f, 3.10f, 0.55f, 0.183f, 0f);

            // repairs and repaints, cut from the film, laid on top of the wall as shapes with
            // an edge. A patch is not a surface: it has a boundary, and the boundary is what
            // the eye reads as somebody having fixed something twenty years ago.
            PlaceA(root, "Decals/film_patch_repair", -1, 12.0f, 1.85f, 0.95f, 0.95f, 0f);
            PlaceA(root, "Decals/film_patch_flake", 1, -3.5f, 2.10f, 1.05f, 1.05f, 0f);
            PlaceA(root, "Decals/film_patch_repaint", -1, -20.0f, 2.35f, 1.20f, 1.20f, 0f);
            PlaceA(root, "Decals/film_patch_repair", 1, 27.0f, 1.70f, 0.80f, 0.80f, 0f);
            PlaceA(root, "Decals/film_patch_flake", -1, 30.5f, 1.55f, 0.70f, 0.70f, 0f);
            PlaceA(root, "Decals/film_patch_repair_b", 1, 8.5f, 2.45f, 1.10f, 1.10f, 0f);
            PlaceA(root, "Decals/film_patch_flake_b", -1, -9.0f, 1.42f, 0.85f, 0.85f, 0f);
            PlaceA(root, "Decals/film_patch_repaint_b", 1, 24.0f, 2.60f, 1.15f, 1.15f, 0f);

            // door height: the small plates nobody designs and everybody walks past
            Place(root, "Plain/door_rue", -1, 3.2f, 2.10f, 0.34f, 0.085f, 0f);
            Place(root, "Plain/door_eau", 1, 7.6f, 1.62f, 0.30f, 0.075f, 0f);
            Place(root, "Plain/door_sonnette", -1, 15.5f, 1.55f, 0.22f, 0.055f, 0f);
            Place(root, "Plain/door_rue", 1, -21f, 2.05f, 0.32f, 0.080f, 0f);
            Place(root, "Plain/door_eau", -1, -33f, 1.66f, 0.28f, 0.070f, 0f);
        }

        // The dictionary page that is still up, and the pale rectangle of the page that hung
        // there before it. One nail holds both: the old sheet lifted and left its pale plaster
        // and its pin hole, the sheet up now hangs on that same nail, so the hole is behind the
        // paper and the paper carries the pin. The ghost is wider and taller than the sheet, so
        // its pale field shows as a band above and a strip down one side.
        static void Paper(Transform root)
        {
            // site A, left facade. Ghost 0.36 x 0.45 at 1.5825, hole 5.3 cm below its top edge
            // at 1.7545; the sheet is 0.30 x 0.4245 with its pin 1.2 cm below its top edge, so
            // the pin sits exactly on the nail. Shadow between the two, wider at the bottom.
            Decal(root, "Decals/film_page_ghost", -1, 13.60f, 1.5825f, 0.36f, 0.45f, 0.8f, 0.010f);
            Decal(root, "Decals/film_page_shadow", -1, 13.620f, 1.5478f, 0.3647f, 0.5294f, 1.6f, 0.015f);
            PlacePage(root, "Plain/page_ensemble_circled", -1, 13.620f, 1.5883f, 0.30f, 0.4245f, 1.6f, 0.020f);

            // site B, right facade: the same nail, the other page
            Decal(root, "Decals/film_page_ghost", 1, -11.00f, 1.5225f, 0.36f, 0.45f, -1.1f, 0.010f);
            Decal(root, "Decals/film_page_shadow", 1, -10.980f, 1.4878f, 0.3647f, 0.5294f, -2.2f, 0.015f);
            PlacePage(root, "Plain/page_ensemble_plain", 1, -10.980f, 1.5283f, 0.30f, 0.4245f, -2.2f, 0.020f);
        }

        // an opaque sheet of paper: no alpha, so it takes the ordinary wall material
        static void PlacePage(Transform root, string tex, int side, float z, float y,
            float w, float h, float tilt, float outM)
        {
            var t = Art2D.Tex(tex);
            if (t == null) return;
            var mat = Art2D.Make(t, 0.10f, false, false, false);
            if (mat == null) return;
            float x = side * (World.FacadeX - outM);
            var q = Art2D.Quad(root, mat, new Vector3(x, y, z), Art2D.StreetYaw(x), w, h);
            if (q != null) q.transform.localRotation = Quaternion.Euler(0f, Art2D.StreetYaw(x), tilt);
        }

        // the same placement as PlaceA, with the distance off the facade given in metres, so
        // two decals can share a wall without z-fighting
        static void Decal(Transform root, string tex, int side, float z, float y,
            float w, float h, float tilt, float outM)
        {
            var t = Art2D.Tex(tex);
            if (t == null) return;
            var mat = Art2D.Make(t, 0.10f, false, true, false);
            if (mat == null) return;
            float x = side * (World.FacadeX - outM);
            var q = Art2D.Quad(root, mat, new Vector3(x, y, z), Art2D.StreetYaw(x), w, h);
            if (q != null) q.transform.localRotation = Quaternion.Euler(0f, Art2D.StreetYaw(x), tilt);
        }

        // a patch has transparent edges, so it needs the alpha material - the opaque path
        // would draw its cut-away corners as black, which is the bug the decal shader fixed
        static void PlaceA(Transform root, string tex, int side, float z, float y,
            float w, float h, float tilt)
        {
            var t = Art2D.Tex(tex);
            if (t == null) return;
            var mat = Art2D.Make(t, 0.10f, false, true, false);
            if (mat == null) return;
            float x = side * (World.FacadeX - 0.055f);
            var q = Art2D.Quad(root, mat, new Vector3(x, y, z), Art2D.StreetYaw(x), w, h);
            if (q != null) q.transform.localRotation = Quaternion.Euler(0f, Art2D.StreetYaw(x), tilt);
        }

        static void Place(Transform root, string tex, int side, float z, float y,
            float w, float h, float tilt)
        {
            var t = Art2D.Tex(tex);
            if (t == null) return;
            var mat = Art2D.Make(t, 0.10f, false, false, false);
            if (mat == null) return;
            float x = side * (World.FacadeX - 0.06f);
            var q = Art2D.Quad(root, mat, new Vector3(x, y, z), Art2D.StreetYaw(x), w, h);
            if (q != null) q.transform.localRotation = Quaternion.Euler(0f, Art2D.StreetYaw(x), tilt);
        }

        static void Road(Transform root)
        {
            float len = World.ZMax - World.ZMin;

            // the red and white kerb, painted down both sides
            var kerbMat = Art2D.Make(Art2D.Tex("Road/road_kerb"), 0.25f, false, false, true);
            if (kerbMat != null)
            {
                kerbMat.mainTextureScale = new Vector2(len / 2.4f, 1f);
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * (World.RoadHalf + 0.01f);
                    Art2D.Quad(root, kerbMat, new Vector3(x, 0.085f, (World.ZMin + World.ZMax) * 0.5f),
                        Art2D.StreetYaw(x), len, 0.155f);
                }
            }

            // a painted crossing, worn through the middle
            var crossMat = Art2D.Make(Art2D.Tex("Road/road_crossing"), 0.25f, false, true, false);
            if (crossMat != null)
            {
                var q = Art2D.Quad(root, crossMat, new Vector3(0f, 0.014f, -26f), 0f, 10.2f, 3.1f);
                if (q != null) q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }

            // lane dashes down the middle, faded
            var dashMat = Art2D.Make(Art2D.Tex("Road/road_dashes"), 0.25f, false, true, true);
            if (dashMat != null)
            {
                for (float z = World.ZMin + 6f; z < World.ZMax - 6f; z += 9f)
                {
                    var q = Art2D.Quad(root, dashMat, new Vector3(0f, 0.013f, z), 0f, 0.42f, 4.2f);
                    if (q != null) q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                }
            }
        }

        static void WallMarks(Transform root, float z, float yaw, int seed)
        {
            // a pasted, painted, sprayed wall at hand height: eight marks, never a pattern, and
            // none of them a plate. A pasted notice is 0.3 to 0.6 m; the largest thing on a wall
            // like this is a painted word under a metre. Anything wider reads as a board.
            float[] xs = { -4.6f, -3.5f, -2.2f, -0.6f, 0.9f, 2.4f, 3.3f, 4.9f };
            float[] ys = { 1.45f, 2.15f, 1.30f, 2.55f, 1.62f, 1.28f, 2.30f, 1.50f };
            float[] ws = { 0.62f, 0.34f, 0.95f, 0.40f, 0.52f, 0.30f, 0.72f, 0.46f };
            for (int i = 0; i < xs.Length; i++)
            {
                string path = Tags[(i + seed + 7) % Tags.Length];
                var tex = Art2D.Tex(path);
                if (tex == null) continue;
                bool alpha = true;
                var mat = Art2D.Make(tex, 0.08f, false, alpha, false);
                float h = ws[i] * 0.62f;
                var q = Art2D.Quad(root, mat, new Vector3(xs[i], ys[i], z), yaw, ws[i], h);
                if (q != null) q.transform.localRotation = Quaternion.Euler(0f, yaw, (i % 2 == 0) ? 1.5f : -2.0f);
            }
        }

        public static int PriceBoard(Transform root, Vector3 near)
        {
            int before = root != null ? root.childCount : 0;
            var mat = Art2D.Make(Art2D.Tex("Road/price_board"), 0.15f, false, true, false);
            if (mat == null) return Art2D.Say("board", 0, "price board material is null");
            float side = near.x >= 0f ? 1f : -1f;
            var q = Art2D.Quad(root, mat, new Vector3(side * (World.FacadeX - 1.35f), 0.16f + 0.45f, near.z + 2.6f),
                Art2D.StreetYaw(near.x), 0.52f, 0.72f);
            if (q != null) q.transform.localRotation = Quaternion.Euler(0f, Art2D.StreetYaw(near.x) - side * 8f, 0f);

            return Art2D.Say("board", root != null ? root.childCount - before : 0, "price board by the bakery");
        }
    }
}
