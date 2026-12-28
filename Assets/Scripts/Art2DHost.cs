using System.Collections.Generic;
using UnityEngine;

namespace L7it
{
    // Installs the 2D art on the street World has already built: painted signs over the
    // shop boards, film posters, the cafe television, and the HUD skin. Nothing here
    // touches the scene file; every piece is found by name or by the material World used.
    public class Art2DHost : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            Debug.Log("[L7it] [Art2D] host: booted");
            var go = new GameObject("Art2D");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<Art2DHost>();
        }

        // French first, Arabic small underneath: the painted panels World's boards carry.
        static readonly string[] BoardPanels =
        {
            "French/Wide/fr_boulangerie", "French/Wide/fr_epicerie", "French/Wide/fr_cafe",
            "French/Wide/fr_boucherie", "French/Wide/fr_pharmacie", "French/Wide/fr_coiffure",
            "French/Wide/fr_telephone", "French/Wide/fr_tabac", "French/Wide/fr_alimentation",
            "French/Wide/fr_quincaillerie", "French/Wide/fr_electricite", "French/Wide/fr_maison_de_the",
            "French/Wide/fr_hotel", "French/Wide/fr_snack", "French/Wide/fr_atelier",
        };

        // the painted boards themselves: each shop gets its own paint, not a flat colour
        // A real street's signage: small flat panels, one line, plain sans-serif, blue more
        // often than not, a thin border. The photograph he sent is the register.
        static readonly string[] PlainBoards =
        {
            "Plain/shop_epicerie", "Plain/shop_hanout", "Plain/shop_coiffeur",
            "Plain/shop_alimentation", "Plain/shop_librairie", "Plain/shop_tabac",
            "Plain/shop_telephone", "Plain/shop_quincaillerie", "Plain/shop_centre_francais",
        };

        static readonly string[] BoardArt =
        {
            "Signs/sign_boulangerie_1", "Signs/sign_epicerie_1", "Signs/sign_cafe_1",
            "Signs/sign_hanout_1", "Signs/sign_coiffeur_1", "Signs/sign_ferran_1",
            "Signs/sign_patisserie_1", "Signs/sign_pharmacie_1", "Signs/sign_tabac_1",
            "Signs/sign_telephone_1", "Signs/sign_boulangerie_2", "Signs/sign_cafe_2",
            "Signs/sign_hanout_2", "Signs/sign_coiffeur_2", "Signs/sign_epicerie_1",
        };

        static readonly Color[] BoardColours =
        {
            new Color(0.93f, 0.90f, 0.80f), new Color(0.90f, 0.88f, 0.83f),
            new Color(0.82f, 0.87f, 0.86f), new Color(0.88f, 0.86f, 0.76f),
            new Color(0.85f, 0.82f, 0.74f), new Color(0.91f, 0.87f, 0.78f),
        };

        static readonly string[] Posters =
        {
            "Posters/poster_dernier_tram", "Posters/poster_bab_medina", "Posters/poster_pain_de_la_vie",
            "Posters/poster_enfants_du_derb", "Posters/poster_lettre_f", "Posters/poster_marche_des_mots",
            "Posters/poster_nuit_a_casa", "Posters/poster_les_vagues",
        };

        Transform _placed;

        // how many pieces a pass actually put in the world, counted on the root it was
        // given, so a pass cannot claim work it did not do
        int Placed(int before) { return _placed != null ? _placed.childCount - before : 0; }
        Vector3 _cafe, _boulangerie, _pharmacie, _posterWall;
        float _cafeSide;

        void Start()
        {
            _placed = new GameObject("placed").transform;
            _placed.SetParent(transform, false);

            try { Art2DSurfaces.Apply(); }
            catch (System.Exception e) { Debug.LogWarning("[Art2D] surfaces: " + e.Message); }
            try { ShopSigns(); }
            catch (System.Exception e) { Debug.LogWarning("[Art2D] signs: " + e.Message); }
            try { PosterWall(); }
            catch (System.Exception e) { Debug.LogWarning("[Art2D] posters: " + e.Message); }
            try { FacadeRow(); }
            catch (System.Exception e) { Debug.LogWarning("[Art2D] facade posters: " + e.Message); }
            try { CafePosters(); }
            catch (System.Exception e) { Debug.LogWarning("[Art2D] cafe posters: " + e.Message); }
            try
            {
                var tv = gameObject.AddComponent<Art2DTv>();
                tv.CafePos = _cafe;
                tv.CafeSide = _cafeSide;
                tv.Root = _placed;
            }
            catch (System.Exception e) { Debug.LogWarning("[Art2D] tv: " + e.Message); }
            try { Art2DStreet.Build(_placed); }
            catch (System.Exception e) { Debug.LogWarning("[Art2D] street: " + e.Message); }
            try { Art2DStreet.PriceBoard(_placed, _boulangerie); }
            catch (System.Exception e) { Debug.LogWarning("[Art2D] board: " + e.Message); }
            try { gameObject.AddComponent<Art2DDialogueFit>(); }
            catch (System.Exception e) { Debug.LogWarning("[Art2D] dialogue: " + e.Message); }
            try { Art2DHud.Skin(); }
            catch (System.Exception e) { Debug.LogWarning("[Art2D] hud: " + e.Message); }

            Art2DShot.Apply(_cafe, _boulangerie, _pharmacie, _posterWall);
            Art2D.Say("host", _placed.childCount, "pieces under the placed root at the end of Start");
        }

        // ---------------------------------------------------------------- shop signs

        int ShopSigns()
        {
            int before = _placed.childCount;
            int scanned = 0, signNodes = 0;
            // the world draws its own text on the named shops; the painted board replaces it
            foreach (var t in Art2D.All<Transform>())
            {
                string n = t.name;
                scanned++;
                if (!n.StartsWith("Sign_")) continue;
                signNodes++;
                bool shop = n.IndexOf("BOULANGERIE") >= 0 || n.IndexOf("CAFE") >= 0 || n.IndexOf("CENTRE") >= 0;
                if (!shop) continue;
                Vector3 p = t.position;
                if (n.IndexOf("BOULANGERIE") >= 0) _boulangerie = p;
                if (n.IndexOf("CAFE") >= 0) { _cafe = p; _cafeSide = p.x >= 0f ? 1f : -1f; }
                if (n.IndexOf("PHARMACIE") >= 0) _pharmacie = p;
                t.gameObject.SetActive(false);
            }

            var boards = new List<MeshRenderer>();
            foreach (var r in Art2D.All<MeshRenderer>())
            {
                string m = Art2D.MaterialName(r);
                if (m == "SignBoard" || m == "SignCream" || m == "SignCafe" || m == "SignCentre") boards.Add(r);
            }
            boards.Sort(delegate (MeshRenderer a, MeshRenderer b)
            {
                return a.transform.position.z.CompareTo(b.transform.position.z);
            });

            int open = 0;
            foreach (var r in boards)
            {
                Transform t = r.transform;
                Vector3 p = t.position;
                Vector3 s = t.lossyScale;
                float len = Mathf.Abs(s.z);
                float hgt = Mathf.Abs(s.y);
                float thick = Mathf.Abs(s.x);
                if (len < 1f || hgt < 0.2f) continue;
                float side = p.x >= 0f ? 1f : -1f;
                float yaw = Art2D.StreetYaw(p.x);
                Vector3 pos = new Vector3(p.x - side * (thick * 0.5f + 0.012f), p.y, p.z);
                Vector3 n = new Vector3(-side, 0f, 0f);

                string mat = Art2D.MaterialName(r);
                if (mat == "SignCentre")
                {
                    // the school keeps its own painted board: it is the one shop with a name
                    float cw = Mathf.Min(len - 0.04f, hgt * 6f);
                    Art2D.Quad(_placed, Art2D.SignMat("Signs/sign_centre_1"), pos, yaw, cw, cw / 6f);
                    continue;
                }

                string panel;
                Color boardCol;
                if (mat == "SignCream") { panel = BoardPanels[0]; boardCol = BoardColours[0]; }
                else if (mat == "SignCafe") { panel = BoardPanels[2]; boardCol = BoardColours[2]; }
                else
                {
                    panel = BoardPanels[open % BoardPanels.Length];
                    boardCol = BoardColours[open % BoardColours.Length];
                    open++;
                }

                // the board itself is a painted board, lettered in its own paint: double sided,
                // lit, and never a flat colour with nothing on it
                string boardTex;
                bool lit = false;
                if (mat == "SignCream") { boardTex = "Plain/shop_boulangerie"; lit = true; }
                else if (mat == "SignCafe") { boardTex = "Plain/shop_cafe"; lit = true; }
                else if (mat == "SignCentre") { boardTex = "Plain/shop_centre_francais"; }
                else if (panel.IndexOf("pharmacie") >= 0) { boardTex = "Plain/shop_pharmacie"; lit = true; }
                else boardTex = PlainBoards[open % PlainBoards.Length];
                if (lit && Art2D.Tex(boardTex + "_lit") != null) boardTex += "_lit";
                var boardMat = Art2D.Make(Art2D.Tex(boardTex), 0.10f, true, false, false);
                if (boardMat == null) boardMat = Mats.Flat("ArtBoard" + open, boardCol, 0.18f, 0f);
                var bq = Art2D.Quad(_placed, boardMat, pos, yaw, len, hgt);
                if (bq != null && boardMat != null && boardMat.mainTexture != null)
                {
                    // the paint already carries the words: no second lettering on top of it
                    open++;
                    continue;
                }

                float w = Mathf.Min(len - 0.12f, hgt * 6f);
                float h = w / 6f;
                var lettering = Art2D.Make(Art2D.Tex(panel), 0.10f, false, true, false);
                Art2D.Quad(_placed, lettering, pos + n * 0.006f, yaw, w, h);

                if (panel.IndexOf("pharmacie") >= 0)
                {
                    var cross = Art2D.Make(Art2D.Tex("Signs/sign_pharmacie_cross"), 0.25f, true, true, false);
                    Art2D.Quad(_placed, cross, new Vector3(p.x - side * 0.62f, p.y - 0.05f, p.z + len * 0.5f - 0.30f),
                        0f, 0.54f, 0.54f);
                    _pharmacie = new Vector3(p.x, p.y, p.z);
                }
                if (mat == "SignCream") _boulangerie = new Vector3(p.x, p.y, p.z);
            }

            return Art2D.Say("signs", Placed(before),
                "scanned " + scanned + " transforms, " + signNodes + " named Sign_*, "
                + boards.Count + " boards by material");
        }

        // ---------------------------------------------------------------- posters

        int PosterWall()
        {
            int before = _placed.childCount;
            // the blank wall that closes the north end: a pasted wall of film posters
            float z = World.ZMin + 0.03f;
            _posterWall = new Vector3(0.5f, 1.8f, z);
            float[] xs = { -1.6f, 0.5f, 2.5f };
            for (int i = 0; i < xs.Length; i++)
            {
                var mat = Art2D.Make(Art2D.Tex(Posters[i % Posters.Length]), 0.06f, false, false, false);
                Art2D.Quad(_placed, mat, new Vector3(xs[i], 1.82f, z), 180f, 0.94f, 1.41f);
            }
            // a second row, smaller, as if the wall has been pasted over for years
            for (int i = 0; i < 2; i++)
            {
                var mat = Art2D.Make(Art2D.Tex(Posters[(i + 3) % Posters.Length]), 0.06f, false, false, false);
                Art2D.Quad(_placed, mat, new Vector3(-0.55f + i * 1.7f, 3.35f, z), 180f, 0.62f, 0.93f);
            }
            var cinema = Art2D.SignMat("Signs/sign_cinema_1");
            Art2D.Quad(_placed, cinema, new Vector3(0.5f, 4.35f, z), 180f, 2.2f, 0.37f);

            return Art2D.Say("posters", Placed(before), "poster wall at z=" + z);
        }

        // ---------------------------------------------------------------- pasted row
        int FacadeRow()
        {
            int before = _placed.childCount;
            // Fourteen pasted film posters on the two side facades at head height, seven a side.
            // A pasted poster is 0.44 m by 0.62 m - the same sheet the environment pass pastes -
            // so this is a row of paper on a wall, not a gallery. Heights vary a little and the
            // tilts are hand-set, because a row of perfect rectangles reads as a texture atlas.
            float[] zs = { -31.5f, -24.2f, -17.6f, -11.1f, -3.4f, 5.2f, 12.8f, 19.5f, 26.4f, 33.1f,
                           -36.4f, 1.6f, 15.9f, 29.8f };
            float[] ys = { 1.62f, 1.78f, 1.55f, 1.86f, 1.66f, 1.72f, 1.58f, 1.80f, 1.64f, 1.70f,
                           1.74f, 1.60f, 1.84f, 1.68f };
            for (int i = 0; i < zs.Length; i++)
            {
                var mat = Art2D.Make(Art2D.Tex("Posters/env_poster_" + i), 0.06f, false, false, false);
                if (mat == null) continue;
                int side = (i % 2 == 0) ? -1 : 1;
                float x = side * (World.FacadeX - 0.07f);
                var q = Art2D.Quad(_placed, mat, new Vector3(x, ys[i], zs[i]), Art2D.StreetYaw(x), 0.44f, 0.62f);
                if (q != null)
                    q.transform.localRotation = Quaternion.Euler(0f, Art2D.StreetYaw(x), (i % 3 == 0) ? 1.4f : -1.1f);
            }

            return Art2D.Say("facade posters", Placed(before), zs.Length + " slots down both facades");
        }

        int CafePosters()
        {
            int before = _placed.childCount;
            if (_cafe == Vector3.zero)
                return Art2D.Say("cafe posters", 0, "no cafe node found");
            float side = _cafeSide;
            float x = side * (World.FacadeX + 0.27f);
            float yaw = Art2D.StreetYaw(x);
            for (int i = 0; i < 2; i++)
            {
                var mat = Art2D.Make(Art2D.Tex(Posters[(i * 3 + 4) % Posters.Length]), 0.08f, false, false, false);
                Art2D.Quad(_placed, mat, new Vector3(x, 1.62f, _cafe.z + (i == 0 ? -1.55f : 1.55f)), yaw, 0.62f, 0.93f);
            }

            return Art2D.Say("cafe posters", Placed(before), "beside the cafe at z=" + _cafe.z);
        }
    }
}
