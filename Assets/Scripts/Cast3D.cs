using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace L7it
{
    public enum HairStyle { Buzz = 0, ShortCurls = 1, LooseCurls = 2, Crop = 3, Long = 4, Bun = 5, Bald = 6 }
    public enum Beard { None = 0, Moustache = 1, Chin = 2, Both = 3, Full = 4 }
    public enum Top { Sweater = 0, Overcoat = 1, Hoodie = 2, Knit = 3, Djellaba = 4, Apron = 5, Kaftan = 6 }
    public enum Headwear { None = 0, Hijab = 1 }

    // One person's build, read off the reference photographs. Every field is a separate
    // swappable part: skin, head shape, height, build, hair, facial hair, clothes.
    [Serializable]
    public class Look
    {
        public string id = "";
        public Color skin = new Color(0.62f, 0.44f, 0.30f);
        public HairStyle hair = HairStyle.ShortCurls;
        public Color hairColor = new Color(0.07f, 0.06f, 0.05f);
        public Beard beard = Beard.None;
        public float headWidth = 1f, headLength = 1f, jaw = 1f;
        public float height = 1f, shoulders = 1f, torso = 1f;
        public Top top = Top.Sweater;
        public Color topColor = new Color(0.52f, 0.40f, 0.30f);
        public Color bottomColor = new Color(0.14f, 0.16f, 0.21f);
        public Color collarColor = new Color(0.90f, 0.91f, 0.90f);
        public bool collar = true;
        public float age = 0.3f;
        public Headwear headwear = Headwear.None;
        public Color headwearColor = new Color(0.10f, 0.10f, 0.11f);
    }

    // The modular cast. Skin, head shape, height, build, hair, facial hair and clothing are
    // separate parts, so ten people are visibly different. Individual nose/brow/eye shapes are
    // NOT varied: there is no face rig and no sculpting in this pipeline.
    public static class Cast3D
    {
        // Skin values sampled from the three photographs: #5c3f2c (shadow) .. #c99274 (light).
        public static readonly Look[] Roster =
        {
            // Photo 3: loose brown-black curls, lighter pink-tan skin, slim, hoodie. Omar.
            new Look { id = "omar", skin = new Color(0.73f, 0.49f, 0.44f), hair = HairStyle.LooseCurls,
                hairColor = new Color(0.13f, 0.10f, 0.09f), beard = Beard.None, headWidth = 0.97f, headLength = 0.98f, jaw = 0.95f,
                height = 0.98f, shoulders = 0.95f, torso = 0.95f, top = Top.Hoodie,
                topColor = new Color(0.70f, 0.71f, 0.70f), bottomColor = new Color(0.10f, 0.10f, 0.11f),
                collar = false, age = 0.12f },

            new Look { id = "karim", skin = new Color(0.62f, 0.44f, 0.24f), hair = HairStyle.Buzz,
                hairColor = new Color(0.07f, 0.06f, 0.05f), beard = Beard.Both, headWidth = 1.06f, headLength = 1.02f, jaw = 1.08f,
                height = 1.03f, shoulders = 1.09f, torso = 1.06f, top = Top.Overcoat,
                topColor = new Color(0.33f, 0.33f, 0.30f), bottomColor = new Color(0.14f, 0.14f, 0.15f),
                collarColor = new Color(0.84f, 0.80f, 0.68f), collar = true, age = 0.28f },

            // Photo 1 again, different cut and clothes: a student, not a clone.
            new Look { id = "mehdi", skin = new Color(0.54f, 0.38f, 0.27f), hair = HairStyle.Crop,
                hairColor = new Color(0.06f, 0.05f, 0.045f), beard = Beard.Moustache, headWidth = 1.03f, headLength = 0.99f,
                height = 0.99f, shoulders = 0.98f, torso = 0.98f, top = Top.Knit,
                topColor = new Color(0.30f, 0.36f, 0.44f), bottomColor = new Color(0.16f, 0.16f, 0.18f),
                collar = true, collarColor = new Color(0.90f, 0.91f, 0.90f), age = 0.15f },

            new Look { id = "bennis", skin = new Color(0.55f, 0.40f, 0.31f), hair = HairStyle.Crop,
                hairColor = new Color(0.42f, 0.41f, 0.39f), beard = Beard.Moustache, headWidth = 1.02f, headLength = 1.04f,
                height = 1.00f, shoulders = 1.02f, torso = 1.02f, top = Top.Knit,
                topColor = new Color(0.16f, 0.18f, 0.22f), bottomColor = new Color(0.10f, 0.10f, 0.12f),
                collarColor = new Color(0.92f, 0.93f, 0.94f), collar = true, age = 0.72f },

            new Look { id = "larbi", skin = new Color(0.58f, 0.44f, 0.34f), hair = HairStyle.Crop,
                hairColor = new Color(0.55f, 0.54f, 0.52f), beard = Beard.Both, headWidth = 1.04f, headLength = 1.02f, jaw = 1.05f,
                height = 1.01f, shoulders = 1.07f, torso = 1.08f, top = Top.Overcoat,
                topColor = new Color(0.18f, 0.18f, 0.20f), bottomColor = new Color(0.12f, 0.12f, 0.13f),
                collarColor = new Color(0.86f, 0.87f, 0.88f), collar = true, age = 0.82f },

            new Look { id = "joundy", skin = new Color(0.48f, 0.34f, 0.25f), hair = HairStyle.Buzz,
                hairColor = new Color(0.72f, 0.71f, 0.69f), beard = Beard.Full, headWidth = 1.03f, headLength = 1.0f, jaw = 1.06f,
                height = 0.99f, shoulders = 1.06f, torso = 1.05f, top = Top.Apron,
                topColor = new Color(0.24f, 0.28f, 0.26f), bottomColor = new Color(0.14f, 0.14f, 0.15f),
                collar = false, age = 0.88f },

            new Look { id = "hassan", skin = new Color(0.56f, 0.42f, 0.32f), hair = HairStyle.Crop,
                hairColor = new Color(0.78f, 0.77f, 0.74f), beard = Beard.Full, headWidth = 1.0f, headLength = 1.03f,
                height = 0.96f, shoulders = 0.98f, torso = 1.0f, top = Top.Djellaba,
                topColor = new Color(0.72f, 0.70f, 0.62f), bottomColor = new Color(0.66f, 0.64f, 0.58f),
                collar = false, age = 0.95f },

            // The player, from photo 1: warm mid-brown skin, black short curls, thin moustache and
            // stubble, oval face, medium build. His head is one entry: swap these numbers for
            // another photograph and the player changes face.
            new Look { id = "oued", skin = new Color(0.54f, 0.38f, 0.27f), hair = HairStyle.ShortCurls,
                hairColor = new Color(0.06f, 0.05f, 0.045f), beard = Beard.Both, headWidth = 1.0f, headLength = 1.0f, jaw = 1.0f,
                height = 1.00f, shoulders = 1.00f, torso = 1.0f, top = Top.Sweater,
                topColor = new Color(0.10f, 0.11f, 0.13f), bottomColor = new Color(0.13f, 0.15f, 0.20f),
                collar = true, collarColor = new Color(0.88f, 0.89f, 0.90f), age = 0.20f },

            // Salma, from the editorial shoot (4972/4971/4970/4969): long straight black hair with
            // a half-up section, strong arched brows, almond eyes, full lips, warm tan skin,
            // dark red velvet tracksuit. The most finished woman in the cast on purpose.
            new Look { id = "salma", skin = new Color(0.66f, 0.44f, 0.33f), hair = HairStyle.Long,
                hairColor = new Color(0.06f, 0.05f, 0.045f), beard = Beard.None, headWidth = 0.94f, headLength = 1.0f, jaw = 0.94f,
                height = 0.96f, shoulders = 0.90f, torso = 0.92f, top = Top.Knit,
                topColor = new Color(0.42f, 0.10f, 0.12f), bottomColor = new Color(0.36f, 0.09f, 0.11f),
                collar = false, age = 0.24f },

            // Nadia, from 4975 (the mother on the marina): auburn-brown curls to the shoulder,
            // warm mid-brown skin #8d6947, sunglasses in the photograph so her eye shape is not
            // invented, grey tee and jeans, mid-fifties.
            new Look { id = "nadia", skin = new Color(0.55f, 0.41f, 0.28f), hair = HairStyle.LooseCurls,
                hairColor = new Color(0.28f, 0.16f, 0.11f), beard = Beard.None, headWidth = 1.0f, headLength = 0.98f, jaw = 1.02f,
                height = 0.96f, shoulders = 0.96f, torso = 1.0f, top = Top.Knit,
                topColor = new Color(0.55f, 0.56f, 0.57f), bottomColor = new Color(0.28f, 0.34f, 0.44f),
                collar = false, age = 0.62f },

            // Zineb, from 4976, the close-up with the best facial detail in the set: black headscarf
            // with a copper sequin band, heavy lower lids, strong straight brows, almond eyes, full
            // lips with a slight downturn, metallic rose kaftan. Skin #936651.
            new Look { id = "zineb", skin = new Color(0.58f, 0.40f, 0.32f), hair = HairStyle.Bun,
                hairColor = new Color(0.10f, 0.07f, 0.05f), beard = Beard.None, headWidth = 0.99f, headLength = 0.97f, jaw = 1.0f,
                height = 0.96f, shoulders = 0.93f, torso = 0.96f, top = Top.Kaftan,
                topColor = new Color(0.62f, 0.34f, 0.30f), bottomColor = new Color(0.58f, 0.31f, 0.28f),
                collar = true, collarColor = new Color(0.80f, 0.72f, 0.55f), age = 0.58f,
                headwear = Headwear.Hijab, headwearColor = new Color(0.07f, 0.06f, 0.06f) },

            // Lina, from 4977 (the youngest of the three on stage) with 4967 for her hair: long
            // straight dark hair, slim, dark pinafore over a light tee, 20-25.
            new Look { id = "lina", skin = new Color(0.66f, 0.46f, 0.36f), hair = HairStyle.Long,
                hairColor = new Color(0.09f, 0.07f, 0.06f), beard = Beard.None, headWidth = 0.95f, headLength = 0.98f, jaw = 0.93f,
                height = 0.95f, shoulders = 0.90f, torso = 0.92f, top = Top.Knit,
                topColor = new Color(0.14f, 0.15f, 0.18f), bottomColor = new Color(0.13f, 0.13f, 0.15f),
                collar = true, collarColor = new Color(0.86f, 0.86f, 0.84f), age = 0.18f },

            // Fatima, from 4973/4974: teal headscarf worn over the head and shoulders, white
            // traditional dress with silver embroidery, skin #ba867b, a broad settled face with a
            // low straight brow and a mouth set in a line. Age is built in the geometry (jowls,
            // throat, brow, mouth line), not painted on: see BuildAge.
            new Look { id = "fatima", skin = new Color(0.68f, 0.50f, 0.45f), hair = HairStyle.Bun,
                hairColor = new Color(0.72f, 0.71f, 0.68f), beard = Beard.None, headWidth = 1.06f, headLength = 0.97f, jaw = 1.07f,
                height = 0.94f, shoulders = 0.97f, torso = 1.03f, top = Top.Djellaba,
                topColor = new Color(0.88f, 0.87f, 0.83f), bottomColor = new Color(0.84f, 0.83f, 0.79f),
                collar = true, collarColor = new Color(0.76f, 0.77f, 0.79f),
                age = 0.92f, headwear = Headwear.Hijab, headwearColor = new Color(0.13f, 0.30f, 0.24f) },

            // Amina, from 4975 (the daughter on the marina) and 4964: long straight dark hair, red
            // bandana top, white shorts, 20-25. Both photographs have sunglasses, so her eye shape
            // is not invented either.
            new Look { id = "amina", skin = new Color(0.62f, 0.45f, 0.33f), hair = HairStyle.Long,
                hairColor = new Color(0.08f, 0.06f, 0.05f), beard = Beard.None, headWidth = 0.94f, headLength = 0.99f, jaw = 0.93f,
                height = 0.95f, shoulders = 0.91f, torso = 0.92f, top = Top.Knit,
                topColor = new Color(0.62f, 0.12f, 0.10f), bottomColor = new Color(0.85f, 0.85f, 0.83f),
                collar = false, age = 0.14f },

        };

        // The CC0 body is centred on its hips, so its feet sit below the root. Every spawn
        // lifts the whole model by this, which is the only thing that works on a skinned mesh.
        public static float FootOffset = 0f;

        static string HasParam(Animator a, string name)
        {
            if (a == null || a.runtimeAnimatorController == null) return "no-ctrl";
            var ps = a.parameters;
            for (int i = 0; i < ps.Length; i++) if (ps[i].name == name) return "yes";
            return "no";
        }

        public static Look Get(string id)
        {
            for (int i = 0; i < Roster.Length; i++)
                if (Roster[i].id == id) return Roster[i];
            Debug.LogWarning("[L7it] no look named " + id + ", using omar");
            return Roster[0];
        }

        public static GameObject Spawn(string lookId, Vector3 pos, float yaw)
        {
            return Spawn(Get(lookId), pos, yaw);
        }

        public static GameObject Spawn(Look look, Vector3 pos, float yaw)
        {
            var prefab = Resources.Load<GameObject>("Models/Character/body");
            if (prefab == null) { Debug.LogError("[L7it] character model missing at Resources/Models/Character/body"); return null; }

            var go = UnityEngine.Object.Instantiate(prefab);
            go.name = "Cast_" + look.id;
            go.transform.position = pos;   // corrected below once the bounds are known
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            foreach (var sk in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) sk.updateWhenOffscreen = true;
            var smr = go.GetComponentInChildren<SkinnedMeshRenderer>();
            float h = 1.75f;
            if (smr != null)
            {
                var b = smr.localBounds;
                h = Mathf.Max(0.5f, b.size.y);
                FootOffset = -b.min.y;
                var baseMat = Resources.Load<Material>("Materials/Char");
                var mat = baseMat != null ? new Material(baseMat) : new Material(Shader.Find("Standard"));
                if (mat.HasProperty("_ClothColor")) mat.SetColor("_ClothColor", look.topColor);
                if (mat.HasProperty("_PantsColor")) mat.SetColor("_PantsColor", look.bottomColor);
                if (mat.HasProperty("_CapColor")) mat.SetColor("_CapColor", look.hairColor);
                if (mat.HasProperty("_SkinTint")) mat.SetColor("_SkinTint", SkinTint(look.skin));
                if (mat.HasProperty("_CapAmount")) mat.SetFloat("_CapAmount", look.hair == HairStyle.Bald ? 1f : 0f);
                mat.SetFloat("_PantsY", b.min.y + 0.50f * h);
                mat.SetFloat("_CollarY", b.min.y + 0.79f * h);
                mat.SetFloat("_CapY", b.min.y + 0.925f * h);
                mat.SetFloat("_Radius", 0.16f * h);
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                {
                    r.sharedMaterial = mat;
                    r.shadowCastingMode = ShadowCastingMode.On;
                    r.receiveShadows = true;
                }
                // Name the material and its texture once per character: a wrong texture here is
                // invisible in code and obvious in a frame, so the log has to say which one it took.
                var tex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
                Debug.Log("[L7it] castmat " + look.id + " mat=" + mat.name
                          + " shader=" + (mat.shader != null ? mat.shader.name : "NULL")
                          + " tex=" + (tex != null ? tex.name : "none")
                          + " renderers=" + go.GetComponentsInChildren<Renderer>().Length);
            }

            go.transform.position = pos + Vector3.up * FootOffset;
            var plant = go.AddComponent<FootPlant>();
            plant.GroundY = pos.y;

            var anim = go.GetComponent<Animator>();
            if (anim == null) anim = go.AddComponent<Animator>();
            var ctrl = Resources.Load<RuntimeAnimatorController>("Oued");
            if (anim.avatar == null)
            {
                // Without an avatar the controller cannot drive anything and the body holds its
                // bind pose. These bodies are generic rigs, so build one from the model itself.
                var av = AvatarBuilder.BuildGenericAvatar(go, "root");
                if (av != null) { av.name = look.id + "_avatar"; anim.avatar = av; }
            }
            if (ctrl != null) anim.runtimeAnimatorController = ctrl;
            else Debug.LogError("[L7it] animator controller missing at Resources/Oued");
            if (anim.avatar == null && ctrl != null) Debug.LogWarning("[L7it] animator has no avatar on " + look.id);

            // Facts, not guesses: what the animator actually has, printed so the capture log can
            // carry them out of the browser.
            Debug.Log("[L7it] anim " + look.id
                      + " animator=" + (anim != null)
                      + " controller=" + (anim.runtimeAnimatorController != null ? anim.runtimeAnimatorController.name : "NULL")
                      + " avatar=" + (anim.avatar != null)
                      + " human=" + (anim.avatar != null && anim.avatar.isHuman)
                      + " valid=" + (anim.avatar != null && anim.avatar.isValid)
                      + " speedParam=" + HasParam(anim, "speed"));
            if (anim.runtimeAnimatorController != null)
            {
                var cs = anim.runtimeAnimatorController.animationClips;
                Debug.Log("[L7it] animclips " + look.id + " count=" + (cs != null ? cs.Length : -1));
                if (cs != null)
                {
                    for (int ci = 0; ci < cs.Length && ci < 4; ci++)
                        Debug.Log("[L7it] animclip " + look.id + " #" + ci + " name=" + cs[ci].name
                                  + " len=" + cs[ci].length.ToString("0.000")
                                  + " empty=" + cs[ci].empty
                                  + " legacy=" + cs[ci].legacy);
                }
            }
            var probe = go.AddComponent<AnimProbe>();
            probe.Anim = anim;
            go.AddComponent<IdlePose>();   // arms down even if nothing is driving the skeleton
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            // Height is the whole skeleton, so every part stays in proportion.
            float hs = Mathf.Clamp(look.height, 0.85f, 1.12f);
            go.transform.localScale = new Vector3(hs * (0.97f + 0.03f * look.shoulders), hs, hs * (0.97f + 0.03f * look.torso));

            var bones = new Dictionary<string, Transform>();
            foreach (var t in go.GetComponentsInChildren<Transform>())
            {
                string n = t.name.ToLowerInvariant();
                if (!bones.ContainsKey(n)) bones[n] = t;
            }
            Transform head = Find(bones, "head");
            Transform spine = Find(bones, "spine_03");
            if (spine == null) spine = Find(bones, "spine_02");
            Transform neck = Find(bones, "neck");
            Transform clavL = Find(bones, "clavicle_l"), clavR = Find(bones, "clavicle_r");
            Transform pelvis = Find(bones, "pelvis");

            // Head shape: the only face variation this rig allows. Non-uniform bone scale
            // deforms the skinned head into wider, longer or narrower faces.
            if (head != null)
                head.localScale = Vector3.Scale(head.localScale, new Vector3(look.headWidth, look.headLength, look.headWidth * look.jaw));
            if (clavL != null) clavL.localScale = Vector3.Scale(clavL.localScale, Vector3.one * look.shoulders);
            if (clavR != null) clavR.localScale = Vector3.Scale(clavR.localScale, Vector3.one * look.shoulders);
            if (spine != null) spine.localScale = Vector3.Scale(spine.localScale, new Vector3(look.torso, 1f, look.torso));
            if (pelvis != null) pelvis.localScale = Vector3.Scale(pelvis.localScale, new Vector3(1f + (look.shoulders - 1f) * 0.5f, 1f, look.torso));

            Vector3 up = go.transform.up, right = go.transform.right, fwd = go.transform.forward;
            Vector3 headCentre = head != null ? head.position + up * (0.085f * h) : go.transform.position + up * (0.90f * h);

            if (look.headwear == Headwear.Hijab) BuildHijab(go, head, look, h, headCentre, up, fwd);
            else BuildHair(go, head, look, h, headCentre, up, right, fwd);
            BuildBeard(go, head, look, h, headCentre, up, fwd);
            if (look.age >= 0.6f) BuildAge(go, head, look, h, headCentre, up, right, fwd);
            BuildTop(go, spine, neck, look, h, up, fwd);

            Debug.Log("[L7it] cast " + look.id + " h=" + h.ToString("F2") + " head=" + (head != null) + " spine=" + (spine != null) +
                      " neck=" + (neck != null) + " hair=" + look.hair + " top=" + look.top);
            return go;
        }

        static Transform Find(Dictionary<string, Transform> bones, string name)
        {
            if (bones.TryGetValue(name, out var t)) return t;
            foreach (var kv in bones)
                if (kv.Key.Contains(name)) return kv.Value;
            return null;
        }

        // The body texture already carries a skin tone; a multiply brings it into the range
        // measured on the photographs without repainting the texture.
        static Color SkinTint(Color skin)
        {
            float lum = 0.3f * skin.r + 0.59f * skin.g + 0.11f * skin.b;
            float k = Mathf.Clamp(0.55f / Mathf.Max(0.08f, lum), 0.55f, 1.45f);
            return new Color(Mathf.Clamp(skin.r * k, 0.2f, 1f), Mathf.Clamp(skin.g * k, 0.18f, 1f), Mathf.Clamp(skin.b * k, 0.15f, 1f));
        }

        static void Blob(Transform parent, Material mat, Vector3 worldPos, Vector3 worldSize, Quaternion rot)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var col = g.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.Destroy(col);
            g.name = "blob";
            g.transform.SetParent(parent, true);
            g.transform.rotation = rot;
            g.transform.position = worldPos;
            var s = parent.lossyScale;
            g.transform.localScale = new Vector3(worldSize.x / Mathf.Max(0.01f, s.x), worldSize.y / Mathf.Max(0.01f, s.y), worldSize.z / Mathf.Max(0.01f, s.z));
            var r = g.GetComponent<Renderer>();
            if (r != null) { r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.On; }
        }

        static void Box(Transform parent, Material mat, Vector3 worldPos, Vector3 worldSize, Quaternion rot)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var col = g.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.Destroy(col);
            g.name = "panel";
            g.transform.SetParent(parent, true);
            g.transform.rotation = rot;
            g.transform.position = worldPos;
            var s = parent.lossyScale;
            g.transform.localScale = new Vector3(worldSize.x / Mathf.Max(0.01f, s.x), worldSize.y / Mathf.Max(0.01f, s.y), worldSize.z / Mathf.Max(0.01f, s.z));
            var r = g.GetComponent<Renderer>();
            if (r != null) { r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.On; }
        }

        // Hair is built from blobs on a cap around the head centre: the shape of the cut is
        // the difference between the people, so it is geometry, not a texture.
        static void BuildHair(GameObject go, Transform head, Look look, float h, Vector3 c, Vector3 up, Vector3 right, Vector3 fwd)
        {
            if (head == null || look.hair == HairStyle.Bald) return;
            var root = new GameObject("hair");
            root.transform.SetParent(head, true);
            root.transform.position = c;
            root.transform.rotation = go.transform.rotation;

            var mat = Mats.Flat("Hair_" + look.id, look.hairColor, 0.12f, 0f);
            float r = 0.082f * h;
            float size = 0.050f * h;
            var rnd = new System.Random(StableHash(look.id));

            switch (look.hair)
            {
                case HairStyle.Buzz:
                    Blob(root.transform, mat, c + up * (0.012f * h), new Vector3(r * 1.86f, r * 1.30f, r * 1.95f), go.transform.rotation);
                    break;

                case HairStyle.Crop:
                    Blob(root.transform, mat, c + up * (0.020f * h), new Vector3(r * 1.90f, r * 1.55f, r * 1.98f), go.transform.rotation);
                    Blob(root.transform, mat, c + fwd * (0.055f * h) + up * (0.045f * h), new Vector3(r * 1.30f, r * 0.45f, r * 0.55f), go.transform.rotation);
                    break;

                case HairStyle.ShortCurls:
                case HairStyle.LooseCurls:
                {
                    int n = look.hair == HairStyle.ShortCurls ? 16 : 22;
                    float capAngle = look.hair == HairStyle.ShortCurls ? 52f : 62f;
                    for (int i = 0; i < n; i++)
                    {
                        float th = Mathf.Lerp(4f, capAngle, (float)rnd.NextDouble()) * Mathf.Deg2Rad;
                        float ph = (float)rnd.NextDouble() * Mathf.PI * 2f;
                        Vector3 dir = (up * Mathf.Cos(th)) + (right * Mathf.Sin(th) * Mathf.Cos(ph)) + (fwd * Mathf.Sin(th) * Mathf.Sin(ph));
                        float rr = r * (look.hair == HairStyle.ShortCurls ? 0.98f : 1.06f);
                        float bs = size * (look.hair == HairStyle.ShortCurls ? 0.9f : 1.25f) * Mathf.Lerp(0.8f, 1.15f, (float)rnd.NextDouble());
                        Blob(root.transform, mat, c + dir * rr, Vector3.one * bs, go.transform.rotation);
                    }
                    break;
                }

                case HairStyle.Long:
                {
                    Blob(root.transform, mat, c + up * (0.015f * h), new Vector3(r * 1.96f, r * 1.62f, r * 2.02f), go.transform.rotation);
                    Box(root.transform, mat, c - fwd * (0.045f * h) - up * (0.185f * h), new Vector3(r * 1.75f, 0.42f * h, r * 0.72f), go.transform.rotation);
                    for (int i = 0; i < 10; i++)
                    {
                        float th = Mathf.Lerp(30f, 78f, (float)rnd.NextDouble()) * Mathf.Deg2Rad;
                        float ph = (float)rnd.NextDouble() * Mathf.PI * 2f;
                        Vector3 dir = (up * Mathf.Cos(th)) + (right * Mathf.Sin(th) * Mathf.Cos(ph)) + (fwd * Mathf.Sin(th) * Mathf.Sin(ph));
                        Blob(root.transform, mat, c + dir * (r * 1.02f), Vector3.one * (size * 1.15f), go.transform.rotation);
                    }
                    break;
                }

                case HairStyle.Bun:
                    Blob(root.transform, mat, c + up * (0.020f * h), new Vector3(r * 1.92f, r * 1.58f, r * 1.98f), go.transform.rotation);
                    Blob(root.transform, mat, c - fwd * (0.085f * h) + up * (0.010f * h), Vector3.one * (r * 0.95f), go.transform.rotation);
                    break;
            }
        }

        // A hijab is headwear on the same rig: a shell over the hair, a drape to the chest.
        static void BuildHijab(GameObject go, Transform head, Look look, float h, Vector3 c, Vector3 up, Vector3 fwd)
        {
            if (head == null) return;
            var root = new GameObject("hijab");
            root.transform.SetParent(head, true);
            root.transform.position = c;
            root.transform.rotation = go.transform.rotation;
            var mat = Mats.Flat("Hijab_" + look.id, look.headwearColor, 0.22f, 0f);
            float r = 0.086f * h;
            Blob(root.transform, mat, c + up * (0.010f * h), new Vector3(r * 2.05f, r * 1.72f, r * 2.05f), go.transform.rotation);
            Blob(root.transform, mat, c - fwd * (0.055f * h) - up * (0.135f * h), new Vector3(r * 1.95f, 0.34f * h, r * 0.95f), go.transform.rotation);
            Blob(root.transform, mat, c + fwd * (0.030f * h) - up * (0.020f * h), new Vector3(r * 1.15f, r * 1.05f, r * 0.55f), go.transform.rotation);
        }

        static void BuildBeard(GameObject go, Transform head, Look look, float h, Vector3 c, Vector3 up, Vector3 fwd)
        {
            if (head == null || look.beard == Beard.None) return;
            var root = new GameObject("beard");
            root.transform.SetParent(head, true);
            root.transform.position = c;
            root.transform.rotation = go.transform.rotation;
            var mat = Mats.Flat("Beard_" + look.id, look.hairColor, 0.1f, 0f);

            bool moustache = look.beard == Beard.Moustache || look.beard == Beard.Both || look.beard == Beard.Full;
            bool chin = look.beard == Beard.Chin || look.beard == Beard.Both || look.beard == Beard.Full;

            if (moustache)
                Box(root.transform, mat, c + fwd * (0.072f * h) - up * (0.030f * h),
                    new Vector3(0.052f * h, 0.010f * h, 0.014f * h), go.transform.rotation);
            if (chin)
                Box(root.transform, mat, c + fwd * (0.058f * h) - up * (0.072f * h),
                    new Vector3((look.beard == Beard.Full ? 0.062f : 0.034f) * h, (look.beard == Beard.Full ? 0.075f : 0.030f) * h, 0.030f * h),
                    go.transform.rotation);
        }

        // Age, in the geometry: the jaw loses its line, the throat thickens, the brow sits lower
        // and the mouth settles. Not a wrinkle texture on a young head.
        static void BuildAge(GameObject go, Transform head, Look look, float h, Vector3 c, Vector3 up, Vector3 right, Vector3 fwd)
        {
            if (head == null) return;
            var root = new GameObject("age");
            root.transform.SetParent(head, true);
            root.transform.position = c;
            root.transform.rotation = go.transform.rotation;

            var skin = Mats.Flat("Skin_" + look.id, look.skin, 0.14f, 0f);
            var dark = Mats.Flat("SkinDark_" + look.id, new Color(look.skin.r * 0.72f, look.skin.g * 0.66f, look.skin.b * 0.64f), 0.1f, 0f);
            var brow = Mats.Flat("Brow_" + look.id, look.hairColor, 0.1f, 0f);

            // jowls: the jaw softened outward and down
            Blob(root.transform, skin, c + right * (0.052f * h) - up * (0.052f * h) + fwd * (0.020f * h), new Vector3(0.058f * h, 0.070f * h, 0.052f * h), go.transform.rotation);
            Blob(root.transform, skin, c - right * (0.052f * h) - up * (0.052f * h) + fwd * (0.020f * h), new Vector3(0.058f * h, 0.070f * h, 0.052f * h), go.transform.rotation);
            // throat and the fold under the chin
            Blob(root.transform, skin, c - up * (0.125f * h) + fwd * (0.010f * h), new Vector3(0.105f * h, 0.090f * h, 0.095f * h), go.transform.rotation);
            // the brow sits lower and straighter
            Box(root.transform, brow, c + fwd * (0.068f * h) - up * (0.004f * h), new Vector3(0.088f * h, 0.013f * h, 0.020f * h), go.transform.rotation);
            // the mouth set in a line
            Box(root.transform, dark, c + fwd * (0.070f * h) - up * (0.050f * h), new Vector3(0.046f * h, 0.007f * h, 0.010f * h), go.transform.rotation);
        }

        // Clothing that changes the silhouette, not only the colour: a coat, a hood, a collar.
        static void BuildTop(GameObject go, Transform spine, Transform neck, Look look, float h, Vector3 up, Vector3 fwd)
        {
            if (spine == null) return;
            var mat = Mats.Flat("Top_" + look.id, look.topColor, 0.16f, 0f);
            Vector3 c = spine.position;

            switch (look.top)
            {
                case Top.Overcoat:
                    Box(spine, mat, c + fwd * (0.10f * h) - up * (0.16f * h), new Vector3(0.42f * h, 0.60f * h, 0.16f * h), go.transform.rotation);
                    Box(spine, mat, c + fwd * (0.06f * h) + up * (0.10f * h), new Vector3(0.40f * h, 0.16f * h, 0.22f * h), go.transform.rotation);
                    break;
                case Top.Hoodie:
                    Box(spine, mat, c + fwd * (0.09f * h) - up * (0.10f * h), new Vector3(0.34f * h, 0.40f * h, 0.16f * h), go.transform.rotation);
                    if (neck != null)
                        Blob(neck, mat, neck.position - fwd * (0.06f * h) - up * (0.02f * h), new Vector3(0.20f * h, 0.14f * h, 0.14f * h), go.transform.rotation);
                    break;
                case Top.Djellaba:
                    Box(spine, mat, c + fwd * (0.02f * h) - up * (0.28f * h), new Vector3(0.40f * h, 0.78f * h, 0.22f * h), go.transform.rotation);
                    if (look.collar)
                        Box(spine, Mats.Flat("Trim_" + look.id, look.collarColor, 0.45f, 0.55f),
                            c + fwd * (0.125f * h) - up * (0.28f * h), new Vector3(0.030f * h, 0.72f * h, 0.010f * h), go.transform.rotation);
                    break;
                case Top.Kaftan:
                    Box(spine, mat, c + fwd * (0.02f * h) - up * (0.30f * h), new Vector3(0.36f * h, 0.80f * h, 0.20f * h), go.transform.rotation);
                    if (look.collar)
                        Box(spine, Mats.Flat("Trim_" + look.id, look.collarColor, 0.45f, 0.55f),
                            c + fwd * (0.115f * h) - up * (0.30f * h), new Vector3(0.026f * h, 0.74f * h, 0.010f * h), go.transform.rotation);
                    break;
                case Top.Apron:
                    Box(spine, mat, c + fwd * (0.10f * h) - up * (0.18f * h), new Vector3(0.30f * h, 0.46f * h, 0.10f * h), go.transform.rotation);
                    break;
                case Top.Sweater:
                case Top.Knit:
                    if (look.collar)
                        Box(spine, Mats.Flat("Collar_" + look.id, look.collarColor, 0.2f, 0f),
                            c + up * (0.235f * h), new Vector3(0.13f * h, 0.05f * h, 0.13f * h), go.transform.rotation);
                    break;
            }
        }

        static int StableHash(string s)
        {
            int hh = 17;
            for (int i = 0; i < s.Length; i++) hh = hh * 31 + s[i];
            return Math.Abs(hh) % 100000;
        }
    }
}
