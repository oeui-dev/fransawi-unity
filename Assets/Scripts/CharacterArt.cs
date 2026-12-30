using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace L7it
{
    // Puts the CC0 pack's own art on a body, which is what stops the cast reading as grey
    // mannequins:
    //   - the pack's skin albedo, normal and its separate eye mesh, each with its own material
    //     instead of one procedural shader painting bands over all of them;
    //   - the pack's hair and beard meshes, grafted onto the body's head bone;
    //   - clothes cut out of the body's own skin and pushed out along the normals, so the
    //     garment is skinned exactly like the body and deforms with every animation clip.
    //
    // Everything loads from Assets/Resources, because Assets/Art is fetched at build time and is
    // not in the repo.
    // What the dresser ended up doing, so a camera can refuse to photograph a fallback.
    public class CharacterDress : MonoBehaviour
    {
        public bool Clothed;
    }

    public static class CharacterArt
    {
        const string BodyDir = "Models/Character/";
        const string HairDir = "Models/Hair/";

        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

        // Robe skirts are built along the pelvis bone's own axes, which have not been measured on
        // this rig yet. Off until they are, rather than a disc through the hips.
        // Two bodies per run is enough to see whether a garment shell exists, is enabled and has a
        // material; sixty copies is noise in a log that already carries a line per character.
        static int dressDumps;

        public static bool SkirtsEnabled = false;

        // The collar band covered the whole shoulder line and read as a white yoke over the shirt.
        public static bool CollarsEnabled = false;

        // ---------------------------------------------------------------- materials

        // A material with a NULL albedo texture is not a flat colour: an explicitly nulled slot
        // samples black in a build, which is how the whole cast turned into black shapes that take
        // no light. Every flat material gets this instead, so "no texture" means "white", and the
        // colour in _Color is what you see.
        static Texture2D _white;
        static Texture2D White
        {
            get
            {
                if (_white == null)
                {
                    _white = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                    _white.SetPixel(0, 0, Color.white);
                    _white.Apply();
                    _white.name = "flat_white";
                }
                return _white;
            }
        }

        // A flat tangent-space normal: (0.5, 0.5, 1) unpacks to straight out of the surface. Same
        // reason as White. A shader that samples a null normal map gets black, UnpackNormal turns
        // black into a normal pointing down into the body, and the whole character is lit as if its
        // surface faced somewhere else - which is what flattened every face into an egg.
        static Texture2D _flatN;
        static Texture2D FlatNormal
        {
            get
            {
                if (_flatN == null)
                {
                    _flatN = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                    _flatN.SetPixel(0, 0, new Color(0.5f, 0.5f, 1f, 1f));
                    _flatN.Apply();
                    _flatN.name = "flat_normal";
                }
                return _flatN;
            }
        }

        static Material Make(string key, string texName, string normalName, Color tint, float smooth, float bump)
        {
            if (Cache.TryGetValue(key, out var cached)) return cached;
            var sh = Shader.Find("Standard");
            if (sh == null) sh = Shader.Find("Diffuse");
            var m = new Material(sh) { name = key };
            m.color = tint;
            var tex = string.IsNullOrEmpty(texName) ? null : Resources.Load<Texture2D>(texName);
            if (tex == null && !string.IsNullOrEmpty(texName))
            {
                // A missing texture used to leave a bare Standard surface with gloss 0.5, which
                // mirrors the street in a sunset and reads as a costume failure. Fall back to the
                // pack's own body atlas, and if that is missing too, to a flat colour at the
                // roughness of skin, so the surface can never be a mirror.
                tex = Resources.Load<Texture2D>(BodyDir + "T_Body_Color");
                if (tex == null) { m.color = tint; smooth = Mathf.Min(smooth, 0.15f); }
                Debug.LogWarning("[L7it] material " + key + " had no texture at " + texName
                                 + (tex != null ? ", using the body atlas" : ", using flat colour"));
            }
            m.mainTexture = tex != null ? tex : White;
            var nrm = string.IsNullOrEmpty(normalName) ? null : Resources.Load<Texture2D>(normalName);
            if (nrm != null)
            {
                m.SetTexture("_BumpMap", nrm);
                m.SetFloat("_BumpScale", bump);
                m.EnableKeyword("_NORMALMAP");
            }
            m.SetFloat("_Glossiness", smooth);
            m.SetFloat("_Metallic", 0f);
            Cache[key] = m;
            return m;
        }

        // The pack's albedo already carries a skin tone; a ratio moves it to the tone read off the
        // photographs without repainting the texture, which is what keeps the face intact. The
        // reference is the median of each texture's lit pixels, measured off the file itself.
        static Color Ratio(Color want, Color reference, float lo, float hi)
        {
            return new Color(
                Mathf.Clamp(want.r / Mathf.Max(0.02f, reference.r), lo, hi),
                Mathf.Clamp(want.g / Mathf.Max(0.02f, reference.g), lo, hi),
                Mathf.Clamp(want.b / Mathf.Max(0.02f, reference.b), lo, hi));
        }

        // Median of the lit pixels in T_Superhero_Male_Dark / Female_Dark, measured with PIL.
        // What each look's skin tint actually was, so a frame can be read against it instead of
        // against the roster's intent. Written by Skin(), read by the ground census.
        public static readonly Dictionary<string, Color> SkinTints = new Dictionary<string, Color>();

        static readonly Color MaleReference = new Color(0.663f, 0.447f, 0.314f);
        static readonly Color FemaleReference = new Color(0.671f, 0.463f, 0.322f);
        // Median of the hair texture: it ships almost neutral, so a ratio is the hair colour.
        static readonly Color HairReference = new Color(0.553f, 0.561f, 0.553f);

        // The skin material: L7it/Skin, which is wrap diffuse, a red transmission term, pores and
        // an oil band across the forehead and nose. oilY and oilBand are in object space, taken
        // from the body's own bounds so it follows the height of whoever wears it.
        // The skin normal map the code asked for was never in the project: `skin_f_normal` and
        // `skin_m_normal` do not exist, so SetTexture("_BumpMap", null) unbound the map and the
        // shader sampled black. UnpackNormal(black) is a normal pointing into the body, so every
        // character was lit as if the surface faced somewhere it does not - which is why a head
        // with a 49 mm nose and a real jaw rendered as a smooth egg, and why the arms ended in
        // tubes. Ask for the body's own normal atlas, then a flat one, and never bind null.
        static Texture2D ResolveSkinNormal(bool female)
        {
            var t = Resources.Load<Texture2D>(BodyDir + (female ? "skin_f_normal" : "skin_m_normal"));
            if (t == null) t = Resources.Load<Texture2D>(BodyDir + "T_Body_Normal");
            if (t == null) t = FlatNormal;
            if (!LoggedNormals)
            {
                LoggedNormals = true;
                Debug.Log("[L7it] skin normal <- " + t.name);
            }
            return t;
        }

        static bool LoggedNormals;

        public static Material Skin(string id, Color skin, bool female, float oilY, float oilBand)
        {
            string normal = BodyDir + (female ? "skin_f_normal" : "skin_m_normal");
            // The per-person baked atlases sample the wrong region of their texture: in the round 7
            // close plate Salma's face carried garment lettering and Fatima's carried a printed
            // pattern. A blank head reads as unfinished; a head with lettering on it reads as
            // broken. Until a baked atlas is verified against the body's own UVs, use the pack's
            // skin atlas, which is the one texture guaranteed to match those UVs.
            const bool UseBakedFaces = false;
            // Off: the atlas carries label text on the head island. See the albedo note below.
            const bool FlatSkin = true;
            // THE DIVERGENCE, build 20: the in-game vendor has a real face and the six cast members
            // do not, and the only material difference between them is this. The vendor goes through
            // People.Spawn, which uses the pack's own material; the cast goes through Skin() and my
            // custom L7it/Skin shader, which REPLACES the interpolated normal with the bump map's:
            //     o.Normal = normalize(float3(baseN.xy + pores.xy * _PoreStrength, max(0.30, baseN.z)));
            // If T_Body_Normal is not the normal map for these UVs - or is imported as a plain texture
            // so UnpackNormal misreads it - every pixel is lit as if the surface faced somewhere it
            // does not, and a nose stops reading while the silhouette stays. The vendor proves the
            // mesh and the atlas are fine. So stop overriding the normal: take the Standard path, the
            // same one the vendor uses, and let the geometry speak.
            Shader shader = null;   // deliberately null: take the Standard path below
            if (shader != null)
            {
                var key = "skinsh_" + id;
                if (Cache.TryGetValue(key, out var cached)) return cached;
                // The real bodies carry their own atlas, which is skin that was authored for that
                // mesh; the baked face atlases were painted for the superhero body's UVs and do not
                // fit it. Prefer the real atlas, then the baked face, then the shared skin.
                // No albedo at all. The pack's skin atlas has its own label text printed on the
                // head's UV island - "VES" across Salma's face in the run 26 close plate - and the
                // baked atlases were cut from that sheet, so both carry the lettering. A flat tone
                // cannot. The normal map stays, so the surface still takes light.
                var realTex = Resources.Load<Texture2D>(BodyDir + "real_body");
                var bakedTex = (realTex != null || !UseBakedFaces) ? null : Resources.Load<Texture2D>(BodyDir + "face_" + id);
                string albedoPath = FlatSkin ? null
                                  : realTex != null ? BodyDir + "real_body"
                                  : (bakedTex != null ? BodyDir + "face_" + id : BodyDir + (female ? "skin_f" : "skin_m"));
                var tintSh = FlatSkin ? skin
                    : (realTex != null || bakedTex != null) ? Color.white
                    : Ratio(skin, female ? FemaleReference : MaleReference, 0.78f, 1.30f) * 1.12f;

                var m = new Material(shader) { name = key };
                var albedoTex = string.IsNullOrEmpty(albedoPath) ? null : Resources.Load<Texture2D>(albedoPath);
                m.SetTexture("_MainTex", albedoTex != null ? albedoTex : White);
                m.SetTexture("_BumpMap", ResolveSkinNormal(female));
                var pores = Resources.Load<Texture2D>(BodyDir + "pores_normal");
                if (pores != null) m.SetTexture("_PoreMap", pores);
                m.SetColor("_Color", tintSh);
                m.SetFloat("_PoreScale", 260f);
                m.SetFloat("_PoreStrength", 0.22f);
                m.SetFloat("_Glossiness", 0.30f);
                m.SetFloat("_OilGloss", 0.72f);
                m.SetFloat("_OilHeight", oilY);
                m.SetFloat("_OilBand", oilBand);
                m.SetFloat("_Wrap", 0.45f);
                m.SetFloat("_SSSStrength", 0.55f);
                m.SetFloat("_Thickness", 0.55f);
                m.SetFloat("_RimStrength", 0.12f);
                Cache[key] = m;
                return m;
            }
            // no shader in the build: fall back to the standard surface rather than nothing

            // One atlas per person, baked from the pack's own texture by scripts/make-faces.py:
            // the skin tone, the width and length of the face, the beard shadow and the age are
            // already in the file, so the material is not tinted on top of it. The cast that has
            // no baked face yet falls back to the shared atlas with the tone as a ratio.
            var baked = UseBakedFaces ? Resources.Load<Texture2D>(BodyDir + "face_" + id) : null;
            if (baked != null) return Make("skin_" + id, BodyDir + "face_" + id, normal, Color.white, 0.30f, 0.65f);

            string albedo = BodyDir + (female ? "skin_f" : "skin_m");
            // The atlas is a bright neutral skin, so the tone has to come from this tint. The old line
            // clamped the ratio to 0.78..1.30 and then multiplied by 1.12: that squeezed every member
            // of the cast into a band about a fifth of a stop wide and washed it a stop bright, which
            // is why every face and hand in every plate has been the same pale plastic whatever the
            // roster says. Wider clamp, no boost, and the tint is recorded so a plate can be read
            // against the number that made it.
            var tint = Ratio(skin, female ? FemaleReference : MaleReference, 0.50f, 1.55f);
            SkinTints[id] = tint;
            return Make("skin_" + id, albedo, normal, tint, 0.30f, 0.65f);
        }

        public static Material Eyes(string id)
        {
            // Wet: a tight highlight is the whole read. But at head distance a mirror gloss on a
            // small sphere under a dawn sky has nothing to reflect, and the eye line then reads as
            // a dark band - which is exactly what build 9's faces look like. Softer gloss, plus a
            // small emissive floor, so an eye stays an eye even when the light misses it.
            var m = Make("eyes_" + id, BodyDir + "eyes", null, Color.white, 0.70f, 1f);
            if (m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(0.15f, 0.13f, 0.11f, 1f));
            }
            return m;
        }

        public static Material HairMat(string id, Color hairColor)
        {
            var tint = Ratio(hairColor, HairReference, 0.10f, 1.35f);
            var key = "hair_" + id;
            if (Cache.TryGetValue(key, out var cached)) return cached;

            var shader = Resources.Load<Shader>("Shaders/Hair");
            if (shader == null) shader = Shader.Find("L7it/Hair");
            if (shader != null)
            {
                var m = new Material(shader) { name = key };
                m.SetTexture("_MainTex", Resources.Load<Texture2D>(HairDir + "hair_albedo"));
                m.SetTexture("_BumpMap", Resources.Load<Texture2D>(HairDir + "hair_normal"));
                m.SetColor("_Color", tint);
                // Dark hair must stay dark: the highlight is gated on the hair's own luminance, so
                // black hair gets a wide dim sheen and only light hair gets the strong one.
                float lum = 0.3f * hairColor.r + 0.59f * hairColor.g + 0.11f * hairColor.b;
                float dark = Mathf.Clamp01(1f - lum / 0.45f);
                m.SetFloat("_Smoothness", Mathf.Lerp(0.30f, 0.10f, dark));
                m.SetFloat("_Aniso", Mathf.Lerp(26f, 14f, dark));
                m.SetFloat("_Shift", 0.12f);
                m.SetFloat("_RimStrength", Mathf.Lerp(0.22f, 0.04f, dark));
                m.SetFloat("_SpecScale", Mathf.Lerp(1.0f, 0.18f, dark));
                Cache[key] = m;
                return m;
            }
            return Make(key, HairDir + "hair_albedo", HairDir + "hair_normal", tint, 0.24f, 0.55f);
        }

        // The garment surfaces: one woven fabric with a side seam, a hem band and grime towards
        // the bottom (scripts/make-cloth.py). Plain cloth (shoes, collars) gets no texture.
        static Material Cloth(string id, Color colour, float smooth, bool woven)
        {
            // The colour IS the albedo. This used to divide by 0.58 to compensate for a fabric albedo
            // that is not there - both paths below run with a white texture - and then clamp at 1.0,
            // so every garment colour above 0.58 collapsed to pure white: the player's cream tee
            // rendered 1.000,1.000,1.000, his off-white trainers the same, and the whole cast's
            // bright clothing merged into one pale mass that read as skin under a warm grade. A
            // clamp that destroys every value above the midpoint is not a compensation, it is a bug
            // that hides in the brightest part of the frame.
            var c = new Color(Mathf.Clamp01(colour.r), Mathf.Clamp01(colour.g), Mathf.Clamp01(colour.b), 1f);
            string dir = "Models/Cloth/";
            // The fabric atlas is not used for colour: the shells' UVs run over its seam and
            // sample a bright blue texel, which is the blue stripe at the waist and down the leg.
            // The weave stays in the normal map, where it does the work and cannot go the wrong
            // colour.
            return woven
                ? Make("cloth_" + id, null, dir + "fabric_normal", c, smooth, 0.30f)
                : Make("clothflat_" + id, null, null, c, smooth, 1f);
        }

        // ---------------------------------------------------------------- dressing

        // The body is the skinned mesh with the most vertices; the pack also ships the eyebrows
        // and the eyes as their own skinned meshes and they must keep their own materials.
        // The body renderer says it is the body. A finder that guesses silently is how the hijab
        // ended up measuring the shirt's collar once the garments grew bigger than the body: it
        // returned "whichever mesh has the most vertices", which is a different mesh every time
        // the wardrobe changes. The marker is added the first time the body is found, before any
        // garment exists, and every later call returns the marked renderer or says so.
        public class CharacterBody : MonoBehaviour { }

        public static SkinnedMeshRenderer MainBody(GameObject go)
        {
            var marked = go.GetComponentsInChildren<CharacterBody>(true);
            if (marked != null && marked.Length > 0)
            {
                var r = marked[0].GetComponent<SkinnedMeshRenderer>();
                if (r != null) return r;
            }

            SkinnedMeshRenderer best = null;
            int bestVerts = 0;
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                string n = r.name.ToLowerInvariant();
                if (n.Contains("shirt") || n.Contains("trousers") || n.Contains("coat") || n.Contains("shoes")
                    || n.Contains("collar") || n.Contains("hijab") || n.Contains("turban") || n.Contains("skirt")) continue;
                int v = r.sharedMesh != null ? r.sharedMesh.vertexCount : 0;
                if (v > bestVerts) { bestVerts = v; best = r; }
            }
            if (best == null)
            {
                Debug.LogError("[L7it] no body renderer found on " + go.name);
                return null;
            }
            if (best.GetComponent<CharacterBody>() == null) best.gameObject.AddComponent<CharacterBody>();
            Debug.Log("[L7it] body marked by inference: " + best.name + " verts=" + bestVerts);
            return best;
        }

        public static void Dress(GameObject go, Look look, float h, Transform head, Transform pelvis, Transform spine)
        {
            var body = MainBody(go);
            if (body == null) { Debug.LogWarning("[L7it] no body renderer on " + look.id); return; }

            var b = body.localBounds;
            int up = UpAxisFromTransform(body);
            var upv = UpVector(up);
            Vector3 ax = up == 0 ? Vector3.forward : Vector3.right;
            Vector3 bx = up == 2 ? Vector3.up : Vector3.forward;
            float footY = UpOf(b.min, up), headY = UpOf(b.max, up);
            float rawUp = headY - footY;
            if (rawUp < 0.6f || rawUp > 2.5f)
                Debug.LogWarning("[L7it] body height " + rawUp.ToString("F2") + " m on " + look.id
                                 + " with up axis " + up + " - the up axis is probably wrong");
            float hUp = Mathf.Clamp(rawUp, 0.5f, 2.5f);

            var skin = Skin(look.id, look.skin, look.female, footY + 0.90f * hUp, 0.055f * hUp);
            var eyes = Eyes(look.id);
            var hair = HairMat(look.id, look.hairColor);

            // The faces read as a mask in build 9: a dark band across the eye line on every
            // character, no brows, no visible eyeballs. Three renderers per body means the eye and
            // brow meshes are there, so the question is whether they are on the skull and what
            // they are wearing. This line answers it from the console alone.
            var eyeTex = eyes.GetTexture("_MainTex");
            Debug.Log("[L7it] eyes " + look.id + " tex=" + (eyeTex != null ? eyeTex.name : "null")
                      + " col=" + eyes.GetColor("_Color").ToString("F2")
                      + " gloss=" + eyes.GetFloat("_Glossiness").ToString("F2"));

            int assigned = 0;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.gameObject.name.ToLowerInvariant();
                if (r is SkinnedMeshRenderer smr && smr.sharedMesh != null)
                {
                    if (n.Contains("eye") && !n.Contains("brow")) smr.sharedMaterial = eyes;
                    else if (n.Contains("brow")) smr.sharedMaterial = hair;
                    else smr.sharedMaterial = skin;
                    var lb = smr.localBounds;
                    Debug.Log("[L7it] rend " + look.id + " " + r.gameObject.name
                              + " mat=" + (r.sharedMaterial != null ? r.sharedMaterial.name : "null")
                              + " lbC=" + lb.center.ToString("F3") + " lbS=" + lb.size.ToString("F3")
                              + (r.enabled ? "" : " DISABLED"));
                }
                else
                {
                    r.sharedMaterial = skin;
                }
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
                assigned++;
            }
            // Whether the eye geometry is actually on the face: measure it against the skull.
            Vector3 skC; float skR;
            if (HeadSphere(body, out skC, out skR))
            {
                foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (r.sharedMesh == null || !r.gameObject.name.ToLowerInvariant().Contains("eye")) continue;
                    float d = (r.localBounds.center - skC).magnitude;
                    Debug.Log("[L7it] eyecheck " + look.id + " " + r.gameObject.name
                              + " dist=" + d.ToString("F3") + " skullR=" + skR.ToString("F3")
                              + (d > skR * 1.8f ? " OFF" : " on"));
                }
            }

            // Whether a body draws at all is the first question anyone asks of a frame, and the
            // answer is one line: where the body renderer is and how big it is in world space.
            var wb = body.bounds;
            Debug.Log("[L7it] dress " + look.id + " renderers=" + assigned + " body=" + body.name
                      + " verts=" + body.sharedMesh.vertexCount
                      + " worldCentre=" + wb.center.ToString("F2") + " worldSize=" + wb.size.ToString("F2"));

            // Build 12 measured Larbi at 2.95 m when his body is 1.96: something in his renderer
            // set reaches a metre above his head and FootPlant believes it. One line names it.
            {
                Renderer top = null; float topY = float.NegativeInfinity;
                foreach (var rr in go.GetComponentsInChildren<Renderer>(true))
                {
                    float yy = rr.bounds.max.y;
                    if (yy > topY) { topY = yy; top = rr; }
                }
                Debug.Log("[L7it] topmost " + look.id + " " + (top != null ? top.name : "none")
                          + " y=" + topY.ToString("F2") + " bodyTop=" + wb.max.y.ToString("F2"));
            }

            // Clothes from the body's own skin.
            // Offsets are cloth thickness, not skin: 2 cm reads as a bodysuit. A knit sits about
            // 3 cm off the body and widens toward the hem; a coat sits 6 cm off and widens to 14.
            bool tee = look.top == Top.Tee;
            // The hem was at 0.36 of the height, which is mid-thigh: the tee hung over the hips and
            // past them, so the only thing a viewer saw between the belt and the knee was cloth in a
            // skin-family cream, and the trousers that do cover the hips were hidden underneath it.
            // That is what made a fully dressed figure read as bare from behind, twice, in two
            // separate runs. A tee ends at the hip, not at the knee: 0.50 of the height, which also
            // puts the trouser waistband back in the picture where it belongs.
            var shirt = BuildShell(body, "shirt", (p, bone) =>
                                   {
                                       float u = UpOf(p, up);
                                       if (u <= footY + 0.50f * hUp || u >= footY + 0.90f * hUp) return false;
                                       if (IsHand(bone)) return false;
                                       if (tee && IsLowerArm(bone)) return false;   // short sleeve
                                       return true;
                                   },
                                   0.024f, 0.032f, footY + 0.80f * hUp, footY + 0.50f * hUp, footY + 0.005f);
            // Different fabrics answer the light differently, and that difference is what makes a
            // street read as a street: wool djellaba is dull, denim has a slight sheen, cotton
            // knit sits between them.
            float topSmooth;
            switch (look.top)
            {
                case Top.Djellaba: topSmooth = 0.055f; break;   // wool
                case Top.Kaftan:   topSmooth = 0.14f;  break;   // silk-blend, catches more light
                case Top.Overcoat: topSmooth = 0.075f; break;   // wool coat
                case Top.Apron:    topSmooth = 0.16f;  break;   // cotton canvas
                case Top.Tee:      topSmooth = 0.14f;  break;   // cotton jersey
                default:           topSmooth = 0.11f;  break;   // jumper, hoodie, knit
            }
            float bottomSmooth = look.top == Top.Knit || look.top == Top.Hoodie ? 0.17f : 0.12f;  // denim vs cloth

            if (shirt != null) shirt.sharedMaterial = Cloth(look.id + "_top", look.topColor, topSmooth, true);

            var trousers = BuildShell(body, "trousers", (p, bone) => UpOf(p, up) <= footY + 0.58f * hUp && !IsFoot(bone),
                                      0.024f, 0.044f, footY + 0.56f * hUp, footY + 0.02f * hUp, footY + 0.005f);
            if (trousers != null) trousers.sharedMaterial = Cloth(look.id + "_bottom", look.bottomColor, bottomSmooth, true);

            // The outer layer, and the one that gives the silhouette: a coat that hangs from the
            // shoulder to the knee, a djellaba to the ankle. It is a separate surface from the
            // sweater, standing further off the body and flaring at the hem, with the front open
            // so the knit underneath shows - which is what the reference photographs show.
            float coatBottom;
            bool hasCoat = true;
            switch (look.top)
            {
                case Top.Overcoat: coatBottom = 0.30f; break;   // to the knee
                case Top.Djellaba: coatBottom = 0.10f; break;   // to the ankle
                case Top.Kaftan:   coatBottom = 0.10f; break;
                case Top.Apron:    coatBottom = 0.44f; break;
                default:           coatBottom = 0.50f; hasCoat = false; break;
            }
            SkinnedMeshRenderer coatShell = null;
            if (hasCoat)
            {
                float cb = footY + coatBottom * hUp;
                var cCentre = body.localBounds.center;
                Vector3 front = -bx;
                var coat = BuildShell(body, "coat", (p, bone) =>
                {
                    float u = UpOf(p, up);
                    // Up to 0.93 of the height: a coat covers the shoulder. At 0.88 it was a tabard
                    // with bare deltoids, which is what the run 18 plate showed.
                    if (u <= cb || u >= footY + 0.93f * hUp || IsHand(bone)) return false;
                    // The opening is a wedge at the front centre, but only above the waist: below
                    // it the coat closes, which is how a real coat overlaps and why the bare strip
                    // ran from the belt to the ground.
                    if (u <= footY + 0.45f * hUp) return true;
                    // A djellaba is a closed tube of cloth: the only skin a robe shows is the face
                    // and the hands. Only the overcoat opens, over a knit, the way the man in the
                    // brown coat wears his.
                    if (look.top != Top.Overcoat) return true;
                    var d = p - cCentre; d -= upv * UpOf(d, up);
                    float ang = Mathf.Atan2(Vector3.Dot(d, ax), Vector3.Dot(d, front));
                    return Mathf.Abs(ang) > 0.16f;
                }, 0.042f, 0.100f, footY + 0.78f * hUp, cb, footY + 0.005f);
                if (coat != null)
                {
                    coatShell = coat;
                    float tl = 0.30f * look.topColor.r + 0.59f * look.topColor.g + 0.11f * look.topColor.b;
                    float ck = Mathf.Max(0.10f, tl * 0.55f) / Mathf.Max(0.01f, tl);
                    var coatCol = new Color(Mathf.Clamp01(look.topColor.r * ck), Mathf.Clamp01(look.topColor.g * ck),
                                            Mathf.Clamp01(look.topColor.b * ck), 1f);
                    coat.sharedMaterial = Cloth(look.id + "_coat", coatCol, topSmooth * 1.2f, true);
                }
            }

            var shoes = BuildShell(body, "shoes", (p, bone) => IsFoot(bone), 0.014f);
            if (shoes != null) shoes.sharedMaterial = Cloth(look.id + "_shoe", look.shoeColor, 0.35f, false);

            if (look.collar && shirt != null && CollarsEnabled)
            {
                var collar = BuildShell(body, "collar", (p, bone) => { float u = UpOf(p, up); return u > footY + 0.80f * hUp && u < footY + 0.865f * hUp && !IsHand(bone); }, 0.020f);
                if (collar != null) collar.sharedMaterial = Cloth(look.id + "_collar", look.collarColor, 0.20f, false);
            }

            // Floor, not a finish: if the garment geometry did not come out skinned, paint a shirt
            // and trousers onto the body so the cast is never naked in a frame. The moment the real
            // clothes draw, this is switched off.
            // Ask the builder what it built. The old test was `shirt != null && trousers != null`,
            // and it read False on a build where the trousers shell existed: a test that re-derives
            // the answer can disagree with the thing it is testing. This counts the garment
            // renderers that were actually created.
            bool clothed = (shirt != null || coatShell != null) && trousers != null;
            if (skin != null && skin.HasProperty("_PaintAmount"))
            {
                skin.SetFloat("_PaintAmount", clothed ? 0f : 1f);
                skin.SetColor("_ClothColor", look.topColor);
                skin.SetColor("_PantsColor", look.bottomColor);
                // Normalised against the body's own bounds: the shader works in the renderer's
                // local space, which is not always metres.
                float span = Mathf.Max(0.01f, headY - footY);
                skin.SetFloat("_BodyMinY", footY);
                skin.SetFloat("_BodySpan", span);
                skin.SetFloat("_PantsT", 0.50f);
                skin.SetFloat("_CollarT", 0.79f);
                skin.SetFloat("_Radius", 0.16f * hUp / Mathf.Max(0.01f, span));
            }
            // Main's question: the plate is shot on the third frame, and if the shells are built
            // after that frame the picture is honest and the log is honest and they disagree. The
            // frame count and the clock at the moment the garment geometry exists, so it can be put
            // against the shot line's fc= and t= directly.
            Debug.Log("[L7it] dresswhen " + look.id + " fc=" + Time.frameCount
                      + " t=" + Time.time.ToString("F3")
                      + " rt=" + Time.realtimeSinceStartup.ToString("F3")
                      + " shirt=" + (shirt != null) + " trousers=" + (trousers != null)
                      + " clothed=" + clothed);
            var flag = go.GetComponent<CharacterDress>();
            if (flag == null) flag = go.AddComponent<CharacterDress>();
            flag.Clothed = clothed;
            Debug.Log("[L7it] clothed " + look.id + " = " + clothed);
            // The frame that came back showed a figure with no clothes on it while this line said
            // top=Tee, so the flag is not the evidence - the renderers are. Twice per run, list every
            // renderer on the dressed body with its material, its shader and whether it is on: a
            // shell whose renderer is disabled, whose material is null or whose shader fell back to
            // something that draws nothing is invisible in a way a boolean cannot express.
            if (dressDumps < 2)
            {
                dressDumps++;
                var rs = go.GetComponentsInChildren<Renderer>(true);
                for (int ri = 0; ri < rs.Length; ri++)
                {
                    var r = rs[ri];
                    var mat = r.sharedMaterial;
                    Debug.Log("[L7it] wear " + look.id + " " + ri + "/" + rs.Length
                              + " name=" + r.name + " on=" + r.enabled
                              + " mat=" + (mat != null ? mat.name : "null")
                              + " shader=" + (mat != null && mat.shader != null ? mat.shader.name : "null")
                              + " colour=" + (mat != null && mat.HasProperty("_Color") ? mat.GetColor("_Color").ToString("F2") : "na")
                              + " boundsY=" + r.bounds.min.y.ToString("F2") + ".." + r.bounds.max.y.ToString("F2"));
                }
            }

            // A bare body in a public build is worse than a missing person: round 7 found two nude
            // figures walking the pavement, because a shell that failed to build still left the
            // body rendering. Painted bands are not clothes either - they are a texture on a nude
            // silhouette and they read as one. If there is no garment geometry, the figure does
            // not render.
            if (!clothed)
            {
                // Painted clothes, not an invisible person. Hiding an unclothed figure was the
                // right instinct against nudity and the wrong failure mode in practice: one
                // unreadable mesh turned the entire cast invisible and the street empty. The
                // shader paints a garment over the skin, which reads as cheap but reads as a
                // person, and the log says exactly which characters are wearing paint.
                Debug.LogWarning("[L7it] not clothed " + look.id + ": painted clothes, no garment geometry");
            }

            if (head != null && !string.IsNullOrEmpty(look.hairMesh) && look.headwear == Headwear.None) GraftHair(go, body, head, look, hair);
            if (head != null && !string.IsNullOrEmpty(look.beardMesh)) GraftHair(go, body, head, look, hair, look.beardMesh, true);
            if (head != null) FaceReport(go, body, head, look);
            ThinBrows(go, body);

            // A robe or a coat is silhouette, not colour: a skirt hanging from the hips.
            if (pelvis != null && look.skirt > 0.01f && SkirtsEnabled)
            {
                float top = footY + 0.52f * hUp;
                float bottom = footY + (1f - look.skirt) * hUp;
                var mat = Cloth(look.id + "_skirt", look.topColor, topSmooth, true);
                Skirt(pelvis, "skirt", hUp, top, bottom, 0.115f * hUp, 0.175f * hUp, mat, go.transform.rotation);
            }
        }

        // The pack's mesh is Z-up: its vertices run 0..1.81 along Z, not Y. Unity rotates the
        // root, so anything measured in the renderer's own space has to know which axis is up,
        // and a band written as p.y selects a slice through the depth of the body instead of its
        // height. This picks the axis the model is tallest along, once, from its bounds.
        // Which local axis is world up. NOT which axis the bounds are longest along: a body in an
        // A-pose is wider fingertip to fingertip than it is tall, so the longest axis is X, and a
        // height band cut along X matches nothing. The cast plate came out with six names and no
        // bodies under them because of exactly that. A character always stands upright, so the
        // honest question is which local axis points at the sky, and the transform can answer it
        // even when the armature carries a -90 degree import rotation.
        public static int UpAxisFromTransform(SkinnedMeshRenderer body)
        {
            if (body == null) return 1;
            var u = body.transform.InverseTransformDirection(Vector3.up);
            float ax = Mathf.Abs(u.x), ay = Mathf.Abs(u.y), az = Mathf.Abs(u.z);
            if (ay >= ax && ay >= az) return 1;
            if (az >= ax) return 2;
            return 0;
        }

        static int UpAxis(Bounds b)
        {
            if (b.size.z > b.size.y && b.size.z > b.size.x) return 2;
            if (b.size.x > b.size.y && b.size.x > b.size.z) return 0;
            return 1;
        }

        static Vector3 UpVector(int axis)
        {
            return axis == 2 ? Vector3.forward : (axis == 0 ? Vector3.right : Vector3.up);
        }

        static float UpOf(Vector3 p, int axis)
        {
            return axis == 2 ? p.z : (axis == 0 ? p.x : p.y);
        }

        // A tee stops above the elbow. The shell is cut from the body's own vertices, so a short
        // sleeve is a bone test: everything bound to the forearm and below is bare skin.
        static bool IsLowerArm(string bone)
        {
            if (string.IsNullOrEmpty(bone)) return false;
            return bone.StartsWith("lowerarm") || bone.StartsWith("forearm") || bone.StartsWith("lower_arm");
        }

        static bool IsHand(string bone)
        {
            if (string.IsNullOrEmpty(bone)) return false;
            return bone.StartsWith("hand") || bone.StartsWith("index") || bone.StartsWith("middle")
                || bone.StartsWith("ring") || bone.StartsWith("pinky") || bone.StartsWith("thumb");
        }

        static bool IsFoot(string bone)
        {
            if (string.IsNullOrEmpty(bone)) return false;
            return bone.StartsWith("foot") || bone.StartsWith("ball") || bone.StartsWith("toe");
        }

        // A garment is the body's own triangles, pushed out along the normal and re-skinned with
        // the body's own bones, so it moves with the animation instead of hovering over it.

        // One reader for the body's geometry. An FBX imported with Read/Write off has a real
        // vertexCount and no readable vertices, and `mesh.vertices` then throws
        // "Not allowed to access vertices" and returns empty. BakeMesh reads through the GPU and
        // hands back a readable copy in world space, which is converted into the renderer's local
        // space so every caller keeps working in the same coordinates it always did.
        static bool ReadBodyMesh(SkinnedMeshRenderer body, out Vector3[] verts, out Vector3[] norms,
                                 out Vector2[] uvs, out int[] tris)
        {
            verts = null; norms = null; uvs = null; tris = null;
            var mesh = body != null ? body.sharedMesh : null;
            if (mesh == null) return false;
            verts = mesh.vertices; norms = mesh.normals; uvs = mesh.uv; tris = mesh.triangles;
            if (verts != null && verts.Length > 0) return true;

            var tmp = new Mesh();
            body.BakeMesh(tmp);
            var bv = tmp.vertices;
            if (bv == null || bv.Length == 0) { Object.Destroy(tmp); verts = null; return false; }
            // BakeMesh already returns vertices in the renderer's LOCAL space, the same space
            // mesh.vertices would have used. Converting them again with worldToLocalMatrix shifted
            // every vertex by minus the character's world position - which is why the head measured
            // at centre (-44.7, -15.2, -0.4) instead of (0, 1.6, 0), why every height band missed,
            // and why FootPlant then dragged whole characters off the street to plant a shell that
            // was 44 m away. The radius was right (0.134) because scale survives the shift; only
            // the centre moved. Take them as they come.
            verts = bv;
            var bn = tmp.normals;
            if (bn != null && bn.Length == bv.Length) norms = bn;
            var bu = tmp.uv;
            if (bu != null && bu.Length == bv.Length) uvs = bu;
            var bt = tmp.triangles;
            if (bt != null && bt.Length > 0) tris = bt;
            Object.Destroy(tmp);
            Debug.Log("[L7it] read body mesh through BakeMesh: vertexCount=" + mesh.vertexCount + " vertices=" + verts.Length);
            return true;
        }

        static SkinnedMeshRenderer BuildShell(SkinnedMeshRenderer body, string name, System.Func<Vector3, string, bool> keep, float gap)
        {
            return BuildShell(body, name, keep, gap, 0f, 0f, 0f, float.NegativeInfinity);
        }

        // gap is how far the cloth stands off the skin at the top of the garment. flare is how much
        // further it stands off at the hem: cloth hangs from the shoulders, it does not follow the
        // muscle underneath. refY is the height the flare starts from, bottomY the hem.
        static SkinnedMeshRenderer BuildShell(SkinnedMeshRenderer body, string name, System.Func<Vector3, string, bool> keep,
                                              float gap, float flare, float refY, float bottomY)
        {
            return BuildShell(body, name, keep, gap, flare, refY, bottomY, float.NegativeInfinity);
        }

        static SkinnedMeshRenderer BuildShell(SkinnedMeshRenderer body, string name, System.Func<Vector3, string, bool> keep,
                                              float gap, float flare, float refY, float bottomY, float floorY)
        {
            var mesh = body.sharedMesh;
            if (mesh == null) return null;
            Vector3[] verts, norms; Vector2[] uvs; int[] trisSrc;
            if (!ReadBodyMesh(body, out verts, out norms, out uvs, out trisSrc))
            { Debug.LogWarning("[L7it] shell " + name + " skipped: body has no readable geometry"); return null; }
            if (verts == null || verts.Length == 0) { Debug.LogWarning("[L7it] shell " + name + " skipped: body has no readable vertices"); return null; }
            if (norms == null || norms.Length != verts.Length) return null;
            int up = UpAxisFromTransform(body);

            var dominant = DominantBones(body);

            // Folds: cloth hangs and creases. The first version used p.y as height and p.x/p.z as
            // girth, which means nothing on a Z-up mesh - the creases ran across the body instead
            // of down it - and 6 mm of amplitude is invisible at three metres. Now the up axis
            // decides what a crease is: folds run vertically around the girth, they drift as they
            // climb, they open out toward the hem where the cloth is free, and a coat creases
            // deeper than a tee.
            var folded = new Vector3[verts.Length];
            int h0 = up == 0 ? 1 : 0;
            int h1 = up == 2 ? 1 : 2;
            float foldAmp = name == "coat" ? 0.014f
                          : name == "trousers" ? 0.010f
                          : name == "shirt" ? 0.009f
                          : 0.002f;
            for (int i = 0; i < verts.Length; i++)
            {
                var p = verts[i];
                float h = UpOf(p, up);
                float a = Mathf.Atan2(p[h1], p[h0]);
                float t = refY > bottomY ? Mathf.Clamp01((refY - h) / Mathf.Max(0.05f, refY - bottomY)) : 0.4f;
                float crease = Mathf.Sin(a * 11f + h * 3.1f) * 0.65f + Mathf.Sin(a * 19f - h * 5.3f) * 0.35f;
                float band = Mathf.Sin(h * 34f) * 0.25f;
                folded[i] = norms[i] * ((crease + band) * foldAmp * (0.55f + 0.45f * t));
            }

            int[] remap = new int[verts.Length];
            for (int i = 0; i < remap.Length; i++) remap[i] = -1;
            var keepPos = new List<Vector3>();
            var keepNrm = new List<Vector3>();
            var keepUv = new List<Vector2>();
            var keepW = new List<BoneWeight>();
            var weights = mesh.boneWeights;
            // Without skin weights a garment is worse than no garment: every vertex would ride
            // bone zero and the whole thing folds into a lump at the hips. Refuse to build it and
            // let the painted floor cover the body instead.
            if (weights == null || weights.Length != verts.Length)
            {
                Debug.LogWarning("[L7it] shell " + name + " skipped: mesh has "
                                 + (weights == null ? 0 : weights.Length) + " bone weights for " + verts.Length + " vertices");
                return null;
            }
            var tris = new List<int>();

            var src = trisSrc;
            for (int t = 0; t < src.Length; t += 3)
            {
                int a = src[t], bb = src[t + 1], c = src[t + 2];
                // Judged by the triangle's middle, not by all three corners. Requiring every corner
                // to pass dropped every triangle that straddled a boundary, which left a bare band
                // of skin at the waist between the shirt's hem and the trousers' top - the tan
                // patches on both thighs in the close plate.
                var mid = (verts[a] + verts[bb] + verts[c]) / 3f;
                if (!keep(mid, dominant[a])) continue;
                tris.Add(Map(a, verts, norms, uvs, keepPos, keepNrm, keepUv, keepW, weights, remap, gap, folded, flare, refY, bottomY, up));
                tris.Add(Map(bb, verts, norms, uvs, keepPos, keepNrm, keepUv, keepW, weights, remap, gap, folded, flare, refY, bottomY, up));
                tris.Add(Map(c, verts, norms, uvs, keepPos, keepNrm, keepUv, keepW, weights, remap, gap, folded, flare, refY, bottomY, up));
            }
            if (tris.Count == 0)
            {
                // A shell that matches no triangles is the difference between "the garments are on"
                // and "the garments are on except one", and it was silent. Say which shell, which
                // height band and which up axis, so the next console answers it.
                Debug.LogWarning("[L7it] shell " + name + " matched no triangles: verts=" + verts.Length
                                 + " up=" + up + " refY=" + refY.ToString("F3") + " bottomY=" + bottomY.ToString("F3")
                                 + " floorY=" + floorY.ToString("F3"));
                return null;
            }

            // Cloth reads as cloth when it stops showing the muscle underneath. Two Laplacian
            // passes over the shell's own connectivity take the striations out and leave the
            // silhouette, which is what the reference photographs are actually showing.
            {
                int n = keepPos.Count;
                var adj = new List<int>[n];
                for (int t = 0; t < tris.Count; t += 3)
                {
                    int a0 = tris[t], b0 = tris[t + 1], c0 = tris[t + 2];
                    Link(adj, a0, b0); Link(adj, b0, c0); Link(adj, c0, a0);
                }
                var next = new Vector3[n];
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int i = 0; i < n; i++)
                    {
                        var list = adj[i];
                        if (list == null || list.Count == 0) { next[i] = keepPos[i]; continue; }
                        var sum = Vector3.zero;
                        for (int k = 0; k < list.Count; k++) sum += keepPos[list[k]];
                        next[i] = Vector3.Lerp(keepPos[i], sum / list.Count, 0.45f);
                    }
                    for (int i = 0; i < n; i++) keepPos[i] = next[i];
                }
            }

            // A hem must never hang below the sole. FootPlant measures the lowest vertex of every
            // renderer under the character and moves the root until that vertex touches the ground,
            // so one garment dipping below the foot buries the whole body in the road. Clamping the
            // shell at the sole leaves the shoe as the lowest thing it can find, whatever the hem,
            // the smoothing or a flare does.
            if (!float.IsNegativeInfinity(floorY))
            {
                for (int i = 0; i < keepPos.Count; i++)
                {
                    if (UpOf(keepPos[i], up) >= floorY) continue;
                    var v = keepPos[i];
                    if (up == 0) v.x = floorY; else if (up == 1) v.y = floorY; else v.z = floorY;
                    keepPos[i] = v;
                }
            }

            // A garment needs its own wrap: the body's UVs are an atlas of islands, and a fabric
            // texture pushed through them tears at every seam. Cylindrical about the model's up
            // axis, with v running once from hem to collar so the seam and the hem band on the
            // texture land once instead of tiling.
            float yMin = float.MaxValue, yMax = float.MinValue;
            for (int i = 0; i < keepPos.Count; i++) { yMin = Mathf.Min(yMin, keepPos[i].y); yMax = Mathf.Max(yMax, keepPos[i].y); }
            float span = Mathf.Max(0.05f, yMax - yMin);
            var wrap = new List<Vector2>(keepPos.Count);
            for (int i = 0; i < keepPos.Count; i++)
            {
                var p = keepPos[i];
                wrap.Add(new Vector2(Mathf.Atan2(p.x, p.z) / (Mathf.PI * 2f) * 2f + 0.5f, (p.y - yMin) / span));
            }

            // Thickness: the same surface again, five millimetres inside and wound the other
            // way. Without it a cuff or a hem is a one-sided sheet that disappears edge-on.
            int outer = keepPos.Count;
            for (int i = 0; i < outer; i++)
            {
                keepPos.Add(keepPos[i] - keepNrm[i] * 0.005f);
                keepNrm.Add(-keepNrm[i]);
                wrap.Add(wrap[i]);
                keepW.Add(keepW[i]);
            }
            int outerTris = tris.Count;
            for (int t = 0; t < outerTris; t += 3)
            {
                tris.Add(tris[t + 2] + outer);
                tris.Add(tris[t + 1] + outer);
                tris.Add(tris[t] + outer);
            }

            var shell = new Mesh { name = name };
            shell.indexFormat = keepPos.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            shell.SetVertices(keepPos);
            shell.SetUVs(0, wrap);
            shell.boneWeights = keepW.ToArray();
            shell.SetTriangles(tris, 0);
            shell.RecalculateNormals();   // the smoothed surface's own normals, not the skin's
            shell.RecalculateBounds();

            var go = new GameObject(name);
            go.transform.SetParent(body.transform.parent, false);
            go.transform.localPosition = body.transform.localPosition;
            go.transform.localRotation = body.transform.localRotation;
            go.transform.localScale = body.transform.localScale;

            // The bind poses are what make the shell follow the body: a new Mesh has none, and a
            // skinned renderer with bones but no bind poses draws nothing at all.
            shell.bindposes = mesh.bindposes;

            Debug.Log("[L7it] shell " + name + " verts=" + keepPos.Count + " weights=" + keepW.Count
                      + " srcWeights=" + (weights == null ? -1 : weights.Length) + " srcVerts=" + verts.Length);
            var smr = go.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = shell;
            smr.bones = body.bones;
            smr.rootBone = body.rootBone;
            smr.updateWhenOffscreen = true;
            smr.shadowCastingMode = ShadowCastingMode.On;
            smr.receiveShadows = true;
            return smr;
        }

        static int Map(int i, Vector3[] verts, Vector3[] norms, Vector2[] uvs,
                       List<Vector3> pos, List<Vector3> nrm, List<Vector2> uv, List<BoneWeight> weightsOut,
                       BoneWeight[] weights, int[] remap, float gap, Vector3[] folds,
                       float flare = 0f, float refY = 0f, float bottomY = 0f, int up = 1)
        {
            if (remap[i] >= 0) return remap[i];
            remap[i] = pos.Count;
            float extra = 0f;
            if (flare > 0f && refY > bottomY)
            {
                float u = UpOf(verts[i], up);
                extra = flare * Mathf.Clamp01((refY - u) / Mathf.Max(0.05f, refY - bottomY));
            }
            pos.Add(verts[i] + norms[i] * (gap + extra) + (folds != null ? folds[i] : Vector3.zero));
            // The bone weights are the whole game: a skinned vertex with no weights rides bone
            // zero, which piles the entire garment into one crumpled lump at the hips.
            weightsOut.Add(weights != null && i < weights.Length ? weights[i] : new BoneWeight());
            nrm.Add(norms[i]);
            if (uvs != null && i < uvs.Length) uv.Add(uvs[i]);
            return remap[i];
        }

        static void Link(List<int>[] adj, int a, int b)
        {
            if (adj[a] == null) adj[a] = new List<int>(4);
            if (!adj[a].Contains(b)) adj[a].Add(b);
        }

        static string[] DominantBones(SkinnedMeshRenderer smr)
        {
            var mesh = smr.sharedMesh;
            var bones = smr.bones;
            var outNames = new string[mesh.vertexCount];
            if (mesh.boneWeights == null || mesh.boneWeights.Length != mesh.vertexCount || bones == null) return outNames;
            var bw = mesh.boneWeights;
            for (int i = 0; i < bw.Length; i++)
            {
                float best = -1f; int idx = -1;
                if (bw[i].weight0 > best) { best = bw[i].weight0; idx = bw[i].boneIndex0; }
                if (bw[i].weight1 > best) { best = bw[i].weight1; idx = bw[i].boneIndex1; }
                if (bw[i].weight2 > best) { best = bw[i].weight2; idx = bw[i].boneIndex2; }
                if (bw[i].weight3 > best) { best = bw[i].weight3; idx = bw[i].boneIndex3; }
                if (idx >= 0 && idx < bones.Length && bones[idx] != null)
                    outNames[i] = bones[idx].name.ToLowerInvariant();
            }
            return outNames;
        }

        // The pack's hair is authored in the same space as the body, so it only has to be put
        // where the body's own mesh sits and then hung off the head bone.
        static void GraftHair(GameObject go, SkinnedMeshRenderer body, Transform head, Look look, Material mat, string meshName = null, bool isBeard = false)
        {
            string name = meshName != null ? meshName : look.hairMesh;
            var prefab = Resources.Load<GameObject>(HairDir + name);
            if (prefab == null) { Debug.LogWarning("[L7it] hair mesh missing: " + HairDir + name); return; }
            var inst = Object.Instantiate(prefab);
            inst.name = "hair_" + name;

            // The pack's hair and beard FBX import with Read/Write off, so their vertices cannot be
            // read and any code that measures them throws - FootPlant scans every MeshRenderer on
            // the character and called .vertices on the hair, 2,415 exceptions in one build. Bake
            // through the prefab's own renderer: BakeMesh is the readable path (it is the same one
            // the body uses) and it hands back a mesh we own.
            Mesh mesh = null;
            Mesh baked = null;
            foreach (var sm in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (sm.sharedMesh != null && sm.sharedMesh.vertexCount > 200)
                {
                    mesh = sm.sharedMesh;
                    baked = new Mesh();
                    sm.BakeMesh(baked);
                    // No transform here on purpose. The pack's hair vertices are already in the same
                    // model space as the body mesh - identity parenting in build 9 put the caps
                    // upright, just 0.4 m too high - so the only thing that needs correcting is
                    // the offset, and that is the snap below. Applying the prefab's own renderer
                    // transform here is what threw the hair 400 units out of the frame in v5.
                    baked.RecalculateBounds();
                    break;
                }
            if (mesh == null)
                foreach (var mf in inst.GetComponentsInChildren<MeshFilter>(true))
                    if (mf.sharedMesh != null && mf.sharedMesh.vertexCount > 200) { mesh = mf.sharedMesh; break; }
            if (mesh == null) { Object.Destroy(inst); Debug.LogWarning("[L7it] hair mesh empty: " + name); return; }
            if (baked == null) baked = mesh;
            baked.name = "hairbaked_" + name;

            // Where the hair goes: the pack's hair is authored on a reference rig that is taller
            // than the body it is being grafted onto, so its own coordinates put it about 0.4 m
            // over the skull (the three floating caps in build 9). Orientation survives identity
            // parenting; height does not. So measure both ends and snap: the hair's own bounds
            // centre lands on the measured skull centre, and its width is scaled to the skull.
            int up = UpAxisFromTransform(body);
            Vector3 upv = UpVector(up);
            Vector3 skullC; float skullR;
            if (!HeadSphere(body, out skullC, out skullR)) { skullC = head != null ? head.position : body.transform.position; skullR = 0.13f; }

            var hb = baked.bounds;
            float width = 0.02f;
            for (int a = 0; a < 3; a++) if (a != up) width = Mathf.Max(width, hb.size[a]);
            // The cap has to be BIGGER than the skull, not the same size. Build 12: Hair_SimpleParted
            // bounds are 0.187 m across, the skull is 0.244 m, and the clamp at 1.15 produced a
            // 0.215 m cap - hair buried two centimetres inside a head three centimetres wider, which
            // is why every character is bald while the console swears the mesh is readable. Aim the
            // cap at 1.06 skull diameters and let the clamp reach 1.45.
            float scale = Mathf.Clamp(2.12f * skullR / width, 0.95f, 1.45f);
            // A cap sits on the crown; a beard hangs on the jaw. Both are the skull, offset along up.
            Vector3 target = skullC + upv * (skullR * (isBeard ? -0.30f : 0.10f));

            var holder = new GameObject("hair_" + name);
            holder.transform.SetParent(body.transform, false);
            holder.transform.localScale = Vector3.one * scale;
            // The baked hair mesh is authored Z-up (the body mesh's convention) and the body's
            // transform is Y-up. Parented with an identity rotation its height axis lies along the
            // body's forward, and the cap ends up a head-height from the skull: `wbC` read
            // y = 1.967 against a skull at 1.693 while every other reading said the object was
            // correct. Rotate the mesh into the body's space, and rotate the offset by the same
            // amount so its centre still lands on the target.
            Quaternion meshToBody = Quaternion.Euler(-90f, 0f, 0f);
            holder.transform.localRotation = meshToBody;
            holder.transform.localPosition = target - meshToBody * (hb.center * scale);
            holder.AddComponent<MeshFilter>().sharedMesh = baked;
            var mr = holder.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;
            // On, explicitly. QA read 81 of 81 hairdraw lines as visibleAtBuild=False and called it a
            // renderer switch; isVisible is "a camera drew this in the last frame", so it is always
            // false on the frame an object is created, and the same probe logged visible=True in
            // build 19. This line is a no-op if the renderer is already enabled - it is here so the
            // question is settled rather than argued, and the next hairdraw line prints enabled=True.
            mr.enabled = true;
            // Then stop guessing. The -90 moved the caps from a metre above the heads to the floor
            // at their feet, which says the mesh's own origin is not where the offset maths assumed
            // it was. Measure where the renderer actually landed and shift it onto the skull: no
            // convention to get right, and it holds for any mesh origin.
            Vector3 wantW = body.transform.TransformPoint(target);
            Vector3 haveW = mr.bounds.center;
            holder.transform.position += (wantW - haveW);
            // The copy of the prefab we instantiated to bake from is destroyed at the END of the
            // frame, and until then its own renderers are live. `hairscene` in build 20 counted
            // 58-65 hair renderers in the scene against roughly 20 that any character should own,
            // so the copies are surviving and floating. Switch them off before the deferred
            // destroy, so the frame they live in cannot show them.
            foreach (var rr in inst.GetComponentsInChildren<Renderer>(true)) rr.enabled = false;
            // Off is not enough. Object.Destroy only takes effect at the end of the frame, so the copy
            // is alive - countable by hairscene and drawable by the camera - for the whole frame it was
            // created in. Deactivating the GameObject takes it out of FindObjectsOfType and out of every
            // camera in that same frame, while leaving the bake above on a live renderer, which is the
            // only state BakeMesh is reliable in. DestroyImmediate would also work and is rejected on
            // purpose: this runs inside the cast build, and destroying an object in the middle of an
            // iteration is the kind of hazard that produces a build nobody can explain.
            inst.SetActive(false);
            Object.Destroy(inst);
            // Build 11 put hair on every character and no frame ever showed any. This line says
            // what the hair object actually became: how many renderers it carries, what material
            // and shader, whether Unity considers it visible, and where it sits in the world. A
            // hair that is built, named, positioned and invisible reads differently from a hair
            // that was never built, and only this separates the two.
            var hbw = mr.bounds;
            Debug.Log("[L7it] hairdraw " + look.id + " <- " + name
                      + " renderers=" + holder.GetComponentsInChildren<Renderer>(true).Length
                      + " mat=" + (mr.sharedMaterial != null ? mr.sharedMaterial.name : "none")
                      + " shader=" + (mr.sharedMaterial != null && mr.sharedMaterial.shader != null ? mr.sharedMaterial.shader.name : "none")
                      + " enabled=" + mr.enabled
                      + " readable=" + baked.isReadable + " verts=" + baked.vertexCount
                      + " wbC=" + hbw.center.ToString("F3") + " wbS=" + hbw.size.ToString("F3")
                      + " visibleAtBuild=" + mr.isVisible
                      + " wbToSkull=" + (hbw.center - body.transform.TransformPoint(skullC)).magnitude.ToString("F3")
                      + " capW=" + (width * scale).ToString("F3") + " skullD=" + (skullR * 2f).ToString("F3"));
            Debug.Log("[L7it] hair " + look.id + " <- " + name + " verts=" + mesh.vertexCount
                      + " hbC=" + hb.center.ToString("F3") + " hbS=" + hb.size.ToString("F3")
                      + " scale=" + scale.ToString("F3") + " skullC=" + skullC.ToString("F3")
                      + " skullR=" + skullR.ToString("F3") + " at=" + target.ToString("F3")
                      + (isBeard ? " beard" : " hair"));
            // isVisible means "a camera drew this in the last frame", so reading it in the frame
            // the object was created always says false and once sent three people chasing a
            // switch that does not exist. Read it a few frames later, once.
            var probe = holder.AddComponent<HairProbe>();
            probe.Target = mr;
            probe.Id = look.id + "/" + name;
            probe.ToSkull = (mr.bounds.center - body.transform.TransformPoint(skullC)).magnitude;
        }

        // Brows: the pack's brow mesh is two bars 55 mm wide and 38 mm tall on a 126 mm skull, drawn
        // in the flat hair material. Measured, not guessed - the vertex histogram has nothing between
        // x = -10 mm and +10 mm, so they are two separate brows with a 20 mm bridge gap, and 38 mm of
        // height is a visor where a human brow is about 10 mm of hair. At two metres the two bars
        // merge into one dark band across the face. Keep the upper 45% of each brow, measured off the
        // mesh's own up extent, and leave the original mesh untouched if anything about the bake
        // fails: a thin brow is a detail, a missing brow is a fault.
        static void ThinBrows(GameObject go, SkinnedMeshRenderer body)
        {
            SkinnedMeshRenderer brows = null;
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (r.name.ToLowerInvariant().Contains("brow")) { brows = r; break; }
            if (brows == null || brows.sharedMesh == null) return;
            var src = brows.sharedMesh;
            if (src.boneWeights == null || src.boneWeights.Length != src.vertexCount) return;
            if (src.bindposes == null || src.bindposes.Length == 0) return;

            var baked = new Mesh();
            brows.BakeMesh(baked);
            var v = baked.vertices;
            var nsrc = baked.normals;
            var uv = baked.uv;
            var tri = baked.triangles;
            if (v == null || v.Length == 0 || tri == null || tri.Length < 3) return;
            if (nsrc == null || nsrc.Length != v.Length) return;

            int up = UpAxisFromTransform(body);
            float lo = float.MaxValue, hi = float.MinValue;
            for (int i = 0; i < v.Length; i++) { float u = UpOf(v[i], up); if (u < lo) lo = u; if (u > hi) hi = u; }
            if (hi - lo < 0.004f) return;
            float cut = lo + (hi - lo) * 0.55f;

            var remap = new int[v.Length];
            for (int i = 0; i < remap.Length; i++) remap[i] = -1;
            var pos = new List<Vector3>();
            var nrm = new List<Vector3>();
            var uvs = new List<Vector2>();
            var bws = new List<BoneWeight>();
            var idx = new List<int>();
            for (int t = 0; t < tri.Length; t += 3)
            {
                int a = tri[t], b2 = tri[t + 1], c = tri[t + 2];
                var mid = (v[a] + v[b2] + v[c]) / 3f;
                if (UpOf(mid, up) < cut) continue;
                for (int k = 0; k < 3; k++)
                {
                    int vi = k == 0 ? a : (k == 1 ? b2 : c);
                    if (remap[vi] < 0)
                    {
                        remap[vi] = pos.Count;
                        pos.Add(v[vi]); nrm.Add(nsrc[vi]);
                        uvs.Add(uv != null && vi < uv.Length ? uv[vi] : Vector2.zero);
                        bws.Add(src.boneWeights[vi]);
                    }
                    idx.Add(remap[vi]);
                }
            }
            if (idx.Count < 12) return;
            var m = new Mesh { name = "brows_thin_" + go.name };
            m.SetVertices(pos);
            m.SetNormals(nrm);
            m.SetUVs(0, uvs);
            m.boneWeights = bws.ToArray();
            m.bindposes = src.bindposes;
            m.SetTriangles(idx, 0);
            m.RecalculateBounds();
            brows.sharedMesh = m;
            Debug.Log("[L7it] brows " + go.name + " band=" + (hi - lo).ToString("F3")
                      + " cut=" + cut.ToString("F3") + " tris=" + (idx.Count / 3) + "/" + (tri.Length / 3));
        }

        // Is there a face on this head, or only a skull? Two causes look identical from outside -
        // the body mesh has no nose and no mouth, or it has them and they are not drawn - so count
        // the vertices that would have to be a nose. Charart's own measurement says 403 midline
        // vertices sit more than 15 mm forward of the eye plane, so a correct build prints a few
        // hundred here. A near-zero count means the geometry is gone, not that the light is wrong.
        static void FaceReport(GameObject go, SkinnedMeshRenderer body, Transform head, Look look)
        {
            if (body == null || body.sharedMesh == null) { Debug.Log("[L7it] face " + look.id + " no body mesh"); return; }
            var mesh = body.sharedMesh;
            Vector3 skullC; float skullR;
            if (!HeadSphere(body, out skullC, out skullR)) { skullC = Vector3.zero; skullR = 0.13f; }
            // An imported FBX has Read/Write off, so mesh.vertices throws and 69 of 69 characters
            // reported "not readable" and measured nothing. BakeMesh is the readable path for
            // exactly this case - it is what the shells use - so measure through it instead of
            // giving up, and say which path answered.
            Vector3[] v; string path;
            if (mesh.isReadable) { v = mesh.vertices; path = "direct"; }
            else
            {
                Vector3[] nn; Vector2[] uu; int[] tt;
                if (!ReadBodyMesh(body, out v, out nn, out uu, out tt) || v == null || v.Length == 0)
                { Debug.Log("[L7it] face " + look.id + " body mesh not readable and the bake failed"); return; }
                path = "bake";
            }
            // On this mesh z is UP and the face looks along -y (the eyes sit at y = -0.079 against
            // a skull at -0.005). The old version compared z, which counted the whole body below
            // the brow line and reported 2,814 as if it were a nose count.
            float plane = skullC.y - skullR * 0.55f;
            int band = 0, forward = 0;
            float minY = float.MaxValue;
            for (int i = 0; i < v.Length; i++)
            {
                if (Mathf.Abs(v[i].z - skullC.z) > skullR * 0.60f) continue;
                band++;
                if (v[i].y < minY) minY = v[i].y;
                if (v[i].y < plane) forward++;
            }
            Debug.Log("[L7it] face " + look.id + " path=" + path + " verts=" + v.Length + " headband=" + band
                      + " forward=" + forward + " minY=" + minY.ToString("F3")
                      + " plane=" + plane.ToString("F3") + " skullC=" + skullC.ToString("F3")
                      + " skullR=" + skullR.ToString("F3"));
        }

        // The head's own bounds, taken from the vertices the skeleton says belong to the head.
        // Guessing the head centre from the bone position put Fatima's hijab inside her skull;
        // this measures the skull instead.
        public static bool HeadSphere(SkinnedMeshRenderer body, out Vector3 centre, out float radius)
        {
            centre = Vector3.zero; radius = 0.1f;
            var mesh = body != null ? body.sharedMesh : null;
            if (mesh == null) return false;
            Vector3[] verts; Vector3[] nrmTmp; Vector2[] uvTmp; int[] triTmp;
            if (!ReadBodyMesh(body, out verts, out nrmTmp, out uvTmp, out triTmp) || verts == null) return false;
            var dominant = DominantBones(body);
            var min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            var max = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            int n = 0;
            for (int i = 0; i < verts.Length; i++)
            {
                string b = dominant[i];
                if (string.IsNullOrEmpty(b) || !b.Contains("head")) continue;
                min = Vector3.Min(min, verts[i]);
                max = Vector3.Max(max, verts[i]);
                n++;
            }
            if (n < 20) return false;
            centre = (min + max) * 0.5f;
            radius = Mathf.Max(max.x - min.x, Mathf.Max(max.y - min.y, max.z - min.z)) * 0.5f;
            Debug.Log("[L7it] head bounds n=" + n + " centre=" + centre.ToString("F3") + " r=" + radius.ToString("F3"));
            return true;
        }

        // A hijab, cut from the head it has to cover.
        //
        // The first two attempts built it as a surface of revolution and guessed which way the
        // model faced; both put the opening at the back of the skull and left Fatima's face inside
        // the dome. This one copies the head bone's own vertices, pushes them out along their
        // normals and deletes the triangles whose middle falls inside the face oval, so the opening
        // is cut from the face itself. Everything is done in the body mesh's own space, which is
        // where the vertices already live: the previous attempt converted to world and then parented
        // to the head bone, and the hijab ended up floating a hand's width above her skull.
        public static void Hijab(SkinnedMeshRenderer body, Transform head, Vector3 headCentreWorld, float h, Color colour, Quaternion bodyRot)
        {
            if (body == null || head == null) return;
            var src = body.sharedMesh;
            if (src == null) return;
            Vector3[] verts; Vector3[] norms; Vector2[] uvsH; int[] tris;
            if (!ReadBodyMesh(body, out verts, out norms, out uvsH, out tris)) return;
            if (verts == null || norms == null || norms.Length != verts.Length || tris == null) return;

            Vector3 c;
            float r;
            if (!HeadSphere(body, out c, out r))
            {
                Debug.LogWarning("[L7it] hijab skipped: head could not be measured");
                return;
            }
            if (r < 0.07f || r > 0.135f)
            {
                Debug.LogWarning("[L7it] hijab skipped: measured head radius " + r.ToString("F3") + " is not a head");
                return;
            }

            int up = UpAxisFromTransform(body);
            Vector3 upv = UpVector(up);
            Vector3 ax = up == 0 ? Vector3.forward : Vector3.right;
            Vector3 bx = up == 2 ? Vector3.up : Vector3.forward;

            // Which way the face points, in the same space as the vertices: from the skull to the
            // eyebrows, which are a separate mesh bound to the same skeleton and cannot be confused
            // with the back of the head the way a "furthest vertex" measurement can.
            Vector3 fwd = Vector3.zero;
            string eyeSource = "none";
            foreach (var r2 in body.transform.root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (r2 == body || r2.sharedMesh == null) continue;
                string rn = r2.name.ToLowerInvariant();
                if (rn.Contains("brow")) continue;
                if (!rn.Contains("eye")) continue;
                var d = r2.localBounds.center - c;
                d -= upv * UpOf(d, up);
                if (d.sqrMagnitude > 1e-6f) { fwd = d.normalized; eyeSource = r2.name; break; }
            }
            if (fwd.sqrMagnitude < 0.5f)
            {
                foreach (var r2 in body.transform.root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (r2 == body || r2.sharedMesh == null) continue;
                    if (!r2.name.ToLowerInvariant().Contains("brow")) continue;
                    var d = r2.localBounds.center - c;
                    d -= upv * UpOf(d, up);
                    if (d.sqrMagnitude > 1e-6f) { fwd = d.normalized; eyeSource = r2.name + " (brow)"; break; }
                }
            }
            if (fwd.sqrMagnitude < 0.5f)
            {
                fwd = bx;   // the pack's models look along +Y in their own space
                eyeSource = "fallback +Y";
            }
            Vector3 right = Vector3.Cross(upv, fwd).normalized;

            var dominant = DominantBones(body);
            int kept = 0;

            // The face oval, in head radii, from the skull centre along fwd / right / up.
            const float faceHalfWidth = 0.68f;
            const float faceTop = 0.56f;
            const float faceBottom = -0.98f;   // down to the chin: the mouth has to be outside the cloth
            System.Func<Vector3, bool> inFace = v =>
            {
                var d = v - c;
                float q = Vector3.Dot(d, fwd);
                if (q < -0.05f * r) return false;
                float sx = Vector3.Dot(d, right) / r;
                float sy = Vector3.Dot(d, upv) / r;
                return Mathf.Abs(sx) < faceHalfWidth && sy < faceTop && sy > faceBottom;
            };

            var outV = new List<Vector3>();
            var outN = new List<Vector3>();
            var outUv = new List<Vector2>();
            var outT = new List<int>();
            var remap = new int[verts.Length];
            for (int i = 0; i < remap.Length; i++) remap[i] = -1;

            for (int t = 0; t < tris.Length; t += 3)
            {
                int a = tris[t], b = tris[t + 1], d0 = tris[t + 2];
                if (!IsHead(dominant[a]) || !IsHead(dominant[b]) || !IsHead(dominant[d0])) continue;
                var mid = (verts[a] + verts[b] + verts[d0]) / 3f;
                if (inFace(mid)) continue;
                kept++;
                for (int k = 0; k < 3; k++)
                {
                    int vi = k == 0 ? a : (k == 1 ? b : d0);
                    if (remap[vi] < 0)
                    {
                        remap[vi] = outV.Count;
                        outV.Add(verts[vi] + norms[vi].normalized * 0.013f);
                        outN.Add(norms[vi].normalized);
                        var d = verts[vi] - c;
                        outUv.Add(new Vector2(Vector3.Dot(d, right) / (2.6f * r) + 0.5f,
                                              Vector3.Dot(d, upv) / (2.6f * r) + 0.5f));
                    }
                    outT.Add(remap[vi]);
                }
            }
            if (kept < 20)
            {
                Debug.LogWarning("[L7it] hijab skipped: only " + kept + " head triangles kept");
                return;
            }

            // The drape: a ring from under the jaw down over the shoulders, so the neck and collar
            // are covered and the scarf reads as cloth rather than a cap.
            int firstDrape = outV.Count;
            const int seg = 28;
            // The front of the drape used to sit at -0.70r with another 0.30r of dip, which is a
            // cloth band straight across the mouth - Fatima read as wearing a face veil. The first
            // row now starts at the jawline and the front is RAISED, not dipped, so the cloth
            // frames the face and the sides still come forward to the shoulder.
            float[][] rows =
            {
                new[] { 0.96f, -0.98f }, new[] { 1.06f, -1.16f }, new[] { 1.18f, -1.46f },
                new[] { 1.32f, -1.84f }, new[] { 1.46f, -2.18f },
            };
            for (int i = 0; i < rows.Length; i++)
            {
                for (int k = 0; k <= seg; k++)
                {
                    float ang = (float)k / seg * Mathf.PI * 2f;
                    var dir = fwd * Mathf.Cos(ang) + right * Mathf.Sin(ang);
                    // The front of the drape dips below the chin, so the scarf frames the jaw instead
                    // of covering the mouth. The sides stay at the jawline.
                    float dip = -0.14f * Mathf.Max(0f, Mathf.Cos(ang)) * r;
                    outV.Add(c + dir * (rows[i][0] * r) + upv * (rows[i][1] * r - dip));
                    outN.Add(dir.normalized);
                    outUv.Add(new Vector2((float)k / seg * 2f, 1f - (float)i / (rows.Length - 1)));
                }
            }
            for (int i = 0; i < rows.Length - 1; i++)
            {
                for (int k = 0; k < seg; k++)
                {
                    int a = firstDrape + i * (seg + 1) + k, b = a + seg + 1;
                    outT.Add(a); outT.Add(b); outT.Add(a + 1);
                    outT.Add(a + 1); outT.Add(b); outT.Add(b + 1);
                }
            }

            var mesh = new Mesh { name = "hijab" };
            mesh.SetVertices(outV); mesh.SetNormals(outN); mesh.SetUVs(0, outUv);
            mesh.SetTriangles(outT, 0);
            mesh.RecalculateBounds();

            var holder = new GameObject("hijab");
            holder.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = holder.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Make("hijab_" + colour.ToString(), null, "Models/Cloth/fabric_normal", colour, 0.18f, 0.30f);
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;

            // The mesh is in the body mesh's space. Parent it to the head bone with exactly the
            // transform that maps mesh space into the head bone's space, so it sits on the skull at
            // spawn and then turns with the head.
            // Make the holder's WORLD transform identical to the body renderer's, then re-parent to
            // the head bone keeping that world pose. The mesh is in body-mesh space, so mapping it
            // exactly as the body maps it is the only thing that can be right, and the head still
            // carries the cloth when it turns.
            //
            // The old version decomposed `head.worldToLocalMatrix * body.localToWorldMatrix` into
            // position, rotation and scale. That is only valid for a rigid transform. The cast is
            // scaled non-uniformly per person (height, shoulders, torso), which puts shear in that
            // matrix, and Matrix4x4.rotation / lossyScale then return something that is neither a
            // rotation nor a scale. Fatima's hijab came out over her face with her crown bare.
            // Parent exactly the way the hair is parented, because that one is proven: the console
            // reports every hair cap 12-37 mm from its skull and visible. The mesh is in body-mesh
            // space, so an identity local transform under the body renderer puts it where the body
            // put its own vertices. Preserving a world pose and parenting to the head BONE was the
            // wrong shape: the bone is posed by the animator after this runs, and the cloth rode it
            // off the head - the three cream objects floating above the cast sheet.
            holder.transform.SetParent(body.transform, false);
            // The hijab mesh is built Z-up - its own log says the head is at c=(0, 0, 1.652) with
            // up=2 - and the body is Y-up, so an identity rotation lays its height along the
            // body's forward and the cloth gathers at the collar instead of on the skull. The
            // artist's Quaternion.Inverse(body.transform.rotation) could not fix that: the body's
            // rotation was never the problem, the mesh's up axis was.
            holder.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            holder.transform.localPosition = Vector3.zero;
            holder.transform.localScale = Vector3.one;
            // The holder's transform sits at the body's origin by design - the mesh vertices carry
            // the offset - so printing the holder's position described a transform, not a surface,
            // and read 1.55 m below a skull while the picture showed cloth at the collar. The
            // renderer's own world bounds are the thing that draws.
            var hijMr = holder.GetComponent<MeshRenderer>();
            // Measure where the cloth actually landed and move it onto the skull, rather than
            // trusting a mesh origin. Build 24 put it at Fatima's left hip at knee height, so the
            // origin assumption was wrong in yet another direction.
            if (hijMr != null)
            {
                Vector3 hijWant = body.transform.TransformPoint(c);
                holder.transform.position += (hijWant - hijMr.bounds.center);
            }
            Vector3 hijC = hijMr != null ? hijMr.bounds.center : holder.transform.position;
            Debug.Log("[L7it] hijabout meshY=" + hijC.y.ToString("F3")
                      + " holderY=" + holder.transform.position.y.ToString("F3")
                      + " skullY=" + body.transform.TransformPoint(c).y.ToString("F3")
                      + " dy=" + (hijC.y - body.transform.TransformPoint(c).y).ToString("F3")
                      + " meshC=" + hijC.ToString("F3"));

            Debug.Log("[L7it] hijab " + colour.ToString() + " r=" + r.ToString("F3") + " c=" + c.ToString("F3")
                      + " tris=" + kept + " fwd=" + fwd.ToString("F2") + " src=" + eyeSource
                      + " up=" + up + " drape=" + rows.Length);
        }

        static bool IsHead(string bone)
        {
            return !string.IsNullOrEmpty(bone) && bone.Contains("head");
        }

        // A wound turban: the one headwear in the street that is not a hijab and not hair, and a
        // completely different silhouette at a glance. It is a lathe around the measured skull -
        // a turban stands off the head, it does not fit it - with a slow wobble in the radius so
        // the bands read as cloth wound round rather than a bowl.
        public static void Turban(SkinnedMeshRenderer body, Transform head, Color colour)
        {
            if (body == null || head == null) return;
            var src = body.sharedMesh;
            if (src == null) return;

            Vector3 c;
            float r;
            if (!HeadSphere(body, out c, out r)) { Debug.LogWarning("[L7it] turban skipped: no head measurement"); return; }
            if (r < 0.07f || r > 0.135f) { Debug.LogWarning("[L7it] turban skipped: head radius " + r.ToString("F3")); return; }

            int up = UpAxisFromTransform(body);
            Vector3 upv = UpVector(up);
            Vector3 ax = up == 0 ? Vector3.forward : Vector3.right;
            Vector3 bx = up == 2 ? Vector3.up : Vector3.forward;

            Vector3 fwd = Vector3.zero;
            foreach (var r2 in body.transform.root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (r2 == body || r2.sharedMesh == null) continue;
                if (!r2.name.ToLowerInvariant().Contains("eye")) continue;
                var d = r2.localBounds.center - c; d -= upv * UpOf(d, up);
                if (d.sqrMagnitude > 1e-6f) { fwd = d.normalized; break; }
            }
            if (fwd.sqrMagnitude < 0.5f) fwd = -bx;
            Vector3 right = Vector3.Cross(upv, fwd).normalized;

            float[][] rows =
            {
                new[] { 0.30f, 0.96f }, new[] { 0.66f, 0.86f }, new[] { 0.88f, 0.70f },
                new[] { 1.00f, 0.52f }, new[] { 1.06f, 0.34f }, new[] { 1.09f, 0.16f },
                new[] { 1.10f, -0.02f }, new[] { 1.07f, -0.20f }, new[] { 1.02f, -0.36f },
            };
            const int seg = 26;
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int i = 0; i < rows.Length; i++)
            {
                float wob = 1f + 0.035f * Mathf.Sin(i * 2.1f);   // the winding, not a moulded bowl
                for (int k = 0; k <= seg; k++)
                {
                    float a = (float)k / seg * Mathf.PI * 2f;
                    var dir = fwd * Mathf.Cos(a) + right * Mathf.Sin(a);
                    verts.Add(c + dir * (rows[i][0] * r * wob) + upv * (rows[i][1] * r));
                    norms.Add((dir + upv * 0.22f).normalized);
                    uvs.Add(new Vector2((float)k / seg * 2f, (float)i / (rows.Length - 1)));
                }
            }
            for (int i = 0; i < rows.Length - 1; i++)
            {
                float rowUp = 0.5f * (rows[i][1] + rows[i + 1][1]);
                for (int k = 0; k < seg; k++)
                {
                    // Open at the face. A lathe round the whole skull is a dome that swallows the
                    // head and leaves Hassan with no face at all; the front is cut away below the
                    // brow so the turban reads as a wrap on the crown.
                    float a0 = ((float)k + 0.5f) / seg * Mathf.PI * 2f;
                    var faceDir = fwd * Mathf.Cos(a0) + right * Mathf.Sin(a0);
                    if (rowUp < 0.62f && Vector3.Dot(faceDir, fwd) > 0.42f) continue;
                    int a = i * (seg + 1) + k, b = a + seg + 1;
                    tris.Add(a); tris.Add(b); tris.Add(a + 1);
                    tris.Add(a + 1); tris.Add(b); tris.Add(b + 1);
                }
            }
            var mesh = new Mesh { name = "turban" };
            mesh.SetVertices(verts); mesh.SetNormals(norms); mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();

            var holder = new GameObject("turban");
            holder.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = holder.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Make("turban_" + colour.ToString(), null, "Models/Cloth/fabric_normal", colour, 0.16f, 0.30f);
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;
            // Parent exactly the way the hair is parented, because that one is proven: the console
            // reports every hair cap 12-37 mm from its skull and visible. The mesh is in body-mesh
            // space, so an identity local transform under the body renderer puts it where the body
            // put its own vertices. Preserving a world pose and parenting to the head BONE was the
            // wrong shape: the bone is posed by the animator after this runs, and the cloth rode it
            // off the head - the three cream objects floating above the cast sheet.
            holder.transform.SetParent(body.transform, false);
            // Same axis fix as the hijab: the turban is built Z-up and the body is Y-up.
            holder.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            holder.transform.localPosition = Vector3.zero;
            holder.transform.localScale = Vector3.one;
            // Same measure-and-shift as the hijab: put the wrap where its own bounds say it is,
            // then move it onto the skull.
            {
                var turWant = body.transform.TransformPoint(c);
                var turHave = mr.bounds.center;
                holder.transform.position += (turWant - turHave);
            }
            Debug.Log("[L7it] turban " + colour.ToString() + " r=" + r.ToString("F3") + " c=" + c.ToString("F3"));
        }

        static void Skirt(Transform pelvis, string name, float h, float topY, float bottomY, float rTop, float rBottom, Material mat, Quaternion rot)
        {
            const int seg = 18;
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = (float)i / seg * Mathf.PI * 2f;
                float cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                verts.Add(new Vector3(cs * rTop, topY, sn * rTop));
                verts.Add(new Vector3(cs * rBottom, bottomY, sn * rBottom));
                norms.Add(new Vector3(cs, 0.1f, sn).normalized);
                norms.Add(new Vector3(cs, 0.1f, sn).normalized);
                uvs.Add(new Vector2((float)i / seg, 1f));
                uvs.Add(new Vector2((float)i / seg, 0f));
                if (i < seg)
                {
                    int b0 = i * 2;
                    tris.Add(b0); tris.Add(b0 + 1); tris.Add(b0 + 2);
                    tris.Add(b0 + 2); tris.Add(b0 + 1); tris.Add(b0 + 3);
                }
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts); mesh.SetNormals(norms); mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();

            var go = new GameObject(name);
            go.transform.SetParent(pelvis, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.Inverse(pelvis.rotation) * rot;
            go.transform.localScale = Vector3.one;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;
        }
    }

    // Waits three frames so Renderer.isVisible means something, says it once, then goes away.
    public class HairProbe : MonoBehaviour
    {
        public Renderer Target;
        public string Id;
        public float ToSkull;
        int _frames;
        void LateUpdate()
        {
            if (++_frames < 3 || Target == null) return;
            Debug.Log("[L7it] hairvis " + Id + " visible=" + Target.isVisible
                      + " enabled=" + Target.enabled + " toSkull=" + ToSkull.ToString("F3"));
            // The plate shows a hair cap about a metre above a head while this probe says the cap
            // is 12 mm from the skull. Both are true if there is a SECOND cap in the scene that
            // belongs to nobody - a prefab copy that outlived the frame it was made in. So ask the
            // scene, not the character: every hair object in it, and where each one actually is.
            var all = Object.FindObjectsOfType<MeshRenderer>();
            int n = 0, en = 0;
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < all.Length; i++)
            {
                var rr = all[i];
                if (rr == null || !rr.gameObject.name.ToLowerInvariant().Contains("hair")) continue;
                n++;
                // total counts every hair renderer whether or not it can draw, so it cannot tell a
                // stray copy from a live one. enabled counts the ones that can.
                if (rr.enabled) en++;
                if (n <= 4) sb.Append(rr.gameObject.name).Append("@").Append(rr.transform.position.ToString("F2")).Append(" ");
            }
            Debug.Log("[L7it] hairscene total=" + n + " enabled=" + en + " first=" + sb);
            Destroy(this);
        }
    }
}
