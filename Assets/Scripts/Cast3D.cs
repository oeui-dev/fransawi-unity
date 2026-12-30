using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace L7it
{
    public enum HairStyle { Buzz = 0, ShortCurls = 1, LooseCurls = 2, Crop = 3, Long = 4, Bun = 5, Bald = 6 }
    public enum Beard { None = 0, Moustache = 1, Chin = 2, Both = 3, Full = 4 }
    public enum Top { Sweater = 0, Overcoat = 1, Hoodie = 2, Knit = 3, Djellaba = 4, Apron = 5, Kaftan = 6, Tee = 7 }
    public enum Headwear { None = 0, Hijab = 1, Turban = 2 }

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
        // How this person stands, in degrees of extra body turn at spawn. Two people of the same
        // height still read as two people when one faces the room and the other faces away from it.
        public float stance = 0f;
        public Top top = Top.Sweater;
        public Color topColor = new Color(0.52f, 0.40f, 0.30f);
        public Color bottomColor = new Color(0.14f, 0.16f, 0.21f);
        public Color collarColor = new Color(0.90f, 0.91f, 0.90f);
        // Shoes are a silhouette and a colour, not a default: worn trainers are a different object
        // from black leather, and the player's pair is the one the camera looks at most.
        public Color shoeColor = new Color(0.10f, 0.09f, 0.085f);
        public bool collar = true;
        public float age = 0.3f;
        public Headwear headwear = Headwear.None;
        public Color headwearColor = new Color(0.10f, 0.10f, 0.11f);

        // The CC0 pack's own meshes. hairMesh / beardMesh are file names under
        // Resources/Models/Hair; skirt is how far a robe hangs toward the ankles (0 = none).
        public bool female = false;
        public string hairMesh = "Hair_Buzzed";
        public string beardMesh = "";
        public float skirt = 0f;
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
                height = 1.05f, shoulders = 1.12f, torso = 1.07f, stance = -7f, top = Top.Overcoat,
                // Off beige on purpose: 0.70,0.66,0.58 is a warm mid tone that, lit by this grade, is
                // the same family as skin, so an overcoat read as a bare torso from four metres. A
                // cool blue-grey cannot be mistaken for a body at any distance.
                topColor = new Color(0.24f, 0.29f, 0.38f), bottomColor = new Color(0.14f, 0.14f, 0.15f),
                collarColor = new Color(0.84f, 0.80f, 0.68f), collar = true, age = 0.28f },

            // Photo 1 again, different cut and clothes: a student, not a clone.
            new Look { id = "mehdi", skin = new Color(0.54f, 0.38f, 0.27f), hair = HairStyle.Crop,
                hairColor = new Color(0.06f, 0.05f, 0.045f), beard = Beard.Moustache, headWidth = 1.03f, headLength = 0.99f,
                height = 0.93f, shoulders = 0.90f, torso = 0.90f, stance = 6f, top = Top.Knit,
                topColor = new Color(0.30f, 0.36f, 0.44f), bottomColor = new Color(0.16f, 0.16f, 0.18f),
                collar = true, collarColor = new Color(0.90f, 0.91f, 0.90f), age = 0.15f },

            new Look { id = "bennis", skin = new Color(0.55f, 0.40f, 0.31f), hair = HairStyle.Crop,
                hairColor = new Color(0.42f, 0.41f, 0.39f), beard = Beard.Moustache, headWidth = 1.02f, headLength = 1.04f,
                height = 1.00f, shoulders = 1.02f, torso = 1.02f, top = Top.Knit,
                topColor = new Color(0.13f, 0.27f, 0.27f), bottomColor = new Color(0.30f, 0.22f, 0.15f),
                collarColor = new Color(0.92f, 0.93f, 0.94f), collar = true, age = 0.72f },

            new Look { id = "larbi", skin = new Color(0.58f, 0.44f, 0.34f), hair = HairStyle.Crop,
                hairColor = new Color(0.55f, 0.54f, 0.52f), beard = Beard.Both, headWidth = 1.04f, headLength = 1.02f, jaw = 1.05f,
                height = 1.01f, shoulders = 1.07f, torso = 1.08f, top = Top.Overcoat,
                // He was slate on grey and read as a black silhouette in the plate, which the user
                // forbade in those words. Slate blue over sand trousers: the coat is a colour, and
                // the light trousers break the mass at the bottom of the frame.
                topColor = new Color(0.30f, 0.33f, 0.46f), bottomColor = new Color(0.60f, 0.57f, 0.50f),
                collarColor = new Color(0.86f, 0.87f, 0.88f), collar = true, age = 0.82f },

            new Look { id = "joundy", skin = new Color(0.48f, 0.34f, 0.25f), hair = HairStyle.Buzz,
                hairColor = new Color(0.72f, 0.71f, 0.69f), beard = Beard.Full, headWidth = 1.03f, headLength = 1.0f, jaw = 1.06f,
                height = 0.99f, shoulders = 1.06f, torso = 1.05f, top = Top.Apron,
                topColor = new Color(0.24f, 0.28f, 0.26f), bottomColor = new Color(0.14f, 0.14f, 0.15f),
                collar = false, age = 0.88f },

            new Look { id = "hassan", skin = new Color(0.56f, 0.42f, 0.32f), hair = HairStyle.Crop,
                hairColor = new Color(0.78f, 0.77f, 0.74f), beard = Beard.Full, headWidth = 1.0f, headLength = 1.03f,
                height = 0.96f, shoulders = 0.98f, torso = 1.0f, top = Top.Djellaba,
                topColor = new Color(0.93f, 0.92f, 0.88f), bottomColor = new Color(0.88f, 0.86f, 0.80f),
                collar = false, age = 0.95f , headwear = Headwear.Turban, headwearColor = new Color(0.62f, 0.64f, 0.58f)},

            // The player, from photo 1: warm mid-brown skin, black short curls, thin moustache and
            // stubble, oval face, medium build. His head is one entry: swap these numbers for
            // another photograph and the player changes face.
            new Look { id = "oued", skin = new Color(0.54f, 0.38f, 0.27f), hair = HairStyle.ShortCurls,
                hairColor = new Color(0.06f, 0.05f, 0.045f), beard = Beard.Both, headWidth = 1.0f, headLength = 1.0f, jaw = 1.0f,
                height = 1.00f, shoulders = 1.00f, torso = 1.0f, top = Top.Tee,
                // The player, per the brief: natural skin, hair, a t-shirt, trousers and worn
                // trainers. He is on screen more than anyone, so he is the one who must never be a
                // dark silhouette: cream tee, olive trousers, off-white trainers.
                topColor = new Color(0.84f, 0.82f, 0.76f), bottomColor = new Color(0.34f, 0.34f, 0.27f),
                shoeColor = new Color(0.76f, 0.74f, 0.69f),
                collar = true, collarColor = new Color(0.88f, 0.89f, 0.90f), age = 0.20f },

            // Salma, from the editorial shoot (4972/4971/4970/4969): long straight black hair with
            // a half-up section, strong arched brows, almond eyes, full lips, warm tan skin,
            // dark red velvet tracksuit. The most finished woman in the cast on purpose.
            new Look { id = "salma", skin = new Color(0.66f, 0.44f, 0.33f), hair = HairStyle.Long,
                hairColor = new Color(0.06f, 0.05f, 0.045f), beard = Beard.None, headWidth = 0.94f, headLength = 1.0f, jaw = 0.94f,
                height = 0.96f, shoulders = 0.90f, torso = 0.92f, top = Top.Knit,
                // Deep madder, not primary red: the street is lime, ochre and terracotta, and a
                // neon dress was the only saturated thing in the frame.
                topColor = new Color(0.30f, 0.10f, 0.095f), bottomColor = new Color(0.16f, 0.19f, 0.27f),
                collar = false, age = 0.24f },

            // Nadia, from 4975 (the mother on the marina): auburn-brown curls to the shoulder,
            // warm mid-brown skin #8d6947, sunglasses in the photograph so her eye shape is not
            // invented, grey tee and jeans, mid-fifties.
            new Look { id = "nadia", skin = new Color(0.55f, 0.41f, 0.28f), hair = HairStyle.LooseCurls,
                hairColor = new Color(0.28f, 0.16f, 0.11f), beard = Beard.None, headWidth = 1.0f, headLength = 0.98f, jaw = 1.02f,
                height = 0.99f, shoulders = 0.99f, torso = 1.01f, stance = -4f, top = Top.Knit,
                topColor = new Color(0.60f, 0.54f, 0.44f), bottomColor = new Color(0.28f, 0.34f, 0.44f),
                collar = false, age = 0.62f },

            // Zineb, from 4976, the close-up with the best facial detail in the set: black headscarf
            // with a copper sequin band, heavy lower lids, strong straight brows, almond eyes, full
            // lips with a slight downturn, metallic rose kaftan. Skin #936651.
            new Look { id = "zineb", skin = new Color(0.58f, 0.40f, 0.32f), hair = HairStyle.Bun,
                hairColor = new Color(0.10f, 0.07f, 0.05f), beard = Beard.None, headWidth = 0.99f, headLength = 0.97f, jaw = 1.0f,
                height = 0.95f, shoulders = 0.94f, torso = 1.06f, stance = 3f, top = Top.Kaftan,
                topColor = new Color(0.62f, 0.34f, 0.30f), bottomColor = new Color(0.58f, 0.31f, 0.28f),
                collar = true, collarColor = new Color(0.80f, 0.72f, 0.55f), age = 0.58f,
                headwear = Headwear.Hijab, headwearColor = new Color(0.90f, 0.89f, 0.85f) },

            // Lina, from 4977 (the youngest of the three on stage) with 4967 for her hair: long
            // straight dark hair, slim, dark pinafore over a light tee, 20-25.
            new Look { id = "lina", skin = new Color(0.66f, 0.46f, 0.36f), hair = HairStyle.Long,
                hairColor = new Color(0.09f, 0.07f, 0.06f), beard = Beard.None, headWidth = 0.95f, headLength = 0.98f, jaw = 0.93f,
                height = 0.92f, shoulders = 0.87f, torso = 0.90f, stance = -6f, top = Top.Knit,
                topColor = new Color(0.20f, 0.19f, 0.24f), bottomColor = new Color(0.13f, 0.13f, 0.15f),
                collar = true, collarColor = new Color(0.86f, 0.86f, 0.84f), age = 0.18f },

            // Fatima, from 4973/4974: teal headscarf worn over the head and shoulders, white
            // traditional dress with silver embroidery, skin #ba867b, a broad settled face with a
            // low straight brow and a mouth set in a line. Age is built in the geometry (jowls,
            // throat, brow, mouth line), not painted on: see BuildAge.
            new Look { id = "fatima", skin = new Color(0.68f, 0.50f, 0.45f), hair = HairStyle.Bun,
                hairColor = new Color(0.72f, 0.71f, 0.68f), beard = Beard.None, headWidth = 1.06f, headLength = 0.97f, jaw = 1.07f,
                height = 0.94f, shoulders = 0.97f, torso = 1.03f, top = Top.Djellaba,
                // Same reason as Karim's coat: 0.74,0.63,0.56 is skin with a different name. A deep
                // green djellaba is cloth at a glance and is a colour a flower seller would wear.
                topColor = new Color(0.19f, 0.28f, 0.23f), bottomColor = new Color(0.16f, 0.20f, 0.17f),
                collar = true, collarColor = new Color(0.76f, 0.77f, 0.79f),
                age = 0.92f, headwear = Headwear.Hijab, headwearColor = new Color(0.13f, 0.30f, 0.24f) },

            // Amina, from 4975 (the daughter on the marina) and 4964: long straight dark hair, red
            // bandana top, white shorts, 20-25. Both photographs have sunglasses, so her eye shape
            // is not invented either.
            new Look { id = "amina", skin = new Color(0.62f, 0.45f, 0.33f), hair = HairStyle.Long,
                hairColor = new Color(0.08f, 0.06f, 0.05f), beard = Beard.None, headWidth = 0.94f, headLength = 0.99f, jaw = 0.93f,
                height = 0.98f, shoulders = 0.96f, torso = 0.94f, stance = 5f, top = Top.Knit,
                topColor = new Color(0.62f, 0.12f, 0.10f), bottomColor = new Color(0.85f, 0.85f, 0.83f),
                collar = false, age = 0.14f },

        };
        // The crowd. Eight ordinary people, one outfit each, no two sharing a garment colour or a
        // garment type. They are not story characters and they are not in the cast sheet: they
        // exist so the street is a street. Ids are stable because the crowd spawner cycles them.
        public static readonly Look[] Pedestrians =
        {
            // 1: a boy in a grey hoodie and black jeans, white trainers.
            new Look { id = "ped_hoodie", skin = new Color(0.64f, 0.46f, 0.32f), hair = HairStyle.Crop,
                hairColor = new Color(0.09f, 0.08f, 0.07f), height = 0.97f, shoulders = 0.94f, torso = 0.95f,
                top = Top.Hoodie, topColor = new Color(0.52f, 0.53f, 0.55f), bottomColor = new Color(0.12f, 0.12f, 0.14f),
                shoeColor = new Color(0.86f, 0.86f, 0.84f), collar = false, age = 0.10f, hairMesh = "Hair_Buzzed" },

            // 2: an older man in a brown djellaba and dark slippers.
            new Look { id = "ped_djellaba", skin = new Color(0.50f, 0.35f, 0.24f), hair = HairStyle.Crop,
                hairColor = new Color(0.30f, 0.28f, 0.26f), beard = Beard.Full, height = 0.99f, shoulders = 1.02f,
                top = Top.Djellaba, topColor = new Color(0.42f, 0.31f, 0.20f), bottomColor = new Color(0.38f, 0.28f, 0.18f),
                shoeColor = new Color(0.22f, 0.16f, 0.11f), collar = true, collarColor = new Color(0.80f, 0.78f, 0.70f),
                age = 0.86f, hairMesh = "Hair_Buzzed" },

            // 3: an older woman in a teal kaftan with a matching headscarf.
            new Look { id = "ped_kaftan", skin = new Color(0.60f, 0.42f, 0.31f), hair = HairStyle.Bun, female = true,
                height = 0.94f, shoulders = 0.94f, torso = 1.04f, top = Top.Kaftan,
                topColor = new Color(0.16f, 0.36f, 0.34f), bottomColor = new Color(0.14f, 0.32f, 0.30f),
                collar = true, collarColor = new Color(0.78f, 0.66f, 0.30f), age = 0.78f,
                headwear = Headwear.Hijab, headwearColor = new Color(0.16f, 0.34f, 0.32f), hairMesh = "Hair_Buns" },

            // 4: a young woman, mustard knit and blue jeans.
            new Look { id = "ped_jeans", skin = new Color(0.70f, 0.50f, 0.36f), hair = HairStyle.Long, female = true,
                hairColor = new Color(0.16f, 0.11f, 0.08f), height = 0.95f, shoulders = 0.88f, torso = 0.92f,
                stance = -5f, top = Top.Knit, topColor = new Color(0.68f, 0.52f, 0.18f),
                bottomColor = new Color(0.20f, 0.28f, 0.42f), shoeColor = new Color(0.72f, 0.70f, 0.66f),
                collar = false, age = 0.18f, hairMesh = "Hair_Long" },

            // 5: a shopkeeper in an olive apron over a pale shirt.
            new Look { id = "ped_apron", skin = new Color(0.56f, 0.40f, 0.28f), hair = HairStyle.Crop,
                hairColor = new Color(0.12f, 0.10f, 0.09f), beard = Beard.Moustache, height = 0.98f,
                shoulders = 1.00f, torso = 1.02f, top = Top.Apron,
                topColor = new Color(0.32f, 0.36f, 0.26f), bottomColor = new Color(0.24f, 0.22f, 0.20f),
                collar = true, collarColor = new Color(0.88f, 0.87f, 0.83f), age = 0.44f, hairMesh = "Hair_Buzzed" },

            // 6: a woman in a camel coat and a soft headscarf.
            new Look { id = "ped_coat", skin = new Color(0.62f, 0.44f, 0.33f), hair = HairStyle.Bun, female = true,
                height = 0.97f, shoulders = 0.96f, torso = 1.0f, stance = 4f, top = Top.Overcoat,
                topColor = new Color(0.58f, 0.46f, 0.32f), bottomColor = new Color(0.30f, 0.26f, 0.22f),
                collar = true, collarColor = new Color(0.86f, 0.84f, 0.78f), age = 0.52f,
                headwear = Headwear.Hijab, headwearColor = new Color(0.72f, 0.66f, 0.58f), hairMesh = "Hair_Buns" },

            // 7: a teenager in a red tee and grey joggers.
            new Look { id = "ped_tee", skin = new Color(0.58f, 0.40f, 0.27f), hair = HairStyle.ShortCurls,
                hairColor = new Color(0.10f, 0.09f, 0.08f), height = 0.94f, shoulders = 0.90f, torso = 0.90f,
                top = Top.Tee, topColor = new Color(0.62f, 0.16f, 0.14f), bottomColor = new Color(0.44f, 0.45f, 0.47f),
                shoeColor = new Color(0.80f, 0.79f, 0.76f), collar = false, age = 0.06f, hairMesh = "Hair_Buzzed" },

            // 8: a working man in a navy sweater and grey work trousers.
            new Look { id = "ped_work", skin = new Color(0.52f, 0.37f, 0.26f), hair = HairStyle.Buzz,
                hairColor = new Color(0.14f, 0.12f, 0.10f), beard = Beard.Chin, height = 1.01f, shoulders = 1.05f,
                torso = 1.03f, top = Top.Sweater, topColor = new Color(0.18f, 0.24f, 0.36f),
                bottomColor = new Color(0.46f, 0.46f, 0.44f), shoeColor = new Color(0.20f, 0.18f, 0.16f),
                collar = true, collarColor = new Color(0.70f, 0.70f, 0.66f), age = 0.40f, hairMesh = "Hair_Buzzed" },
        };


        // Which body and which pack mesh each person wears. Kept here, keyed by id, so the
        // roster above stays a readable table of people rather than a list of file names.
        static Cast3D()
        {
            for (int i = 0; i < Roster.Length; i++) Dress(Roster[i]);
        }

        static void Dress(Look l)
        {
            l.female = l.id == "salma" || l.id == "lina" || l.id == "fatima"
                    || l.id == "nadia" || l.id == "amina" || l.id == "zineb";
            switch (l.id)
            {
                case "omar":   l.hairMesh = "Hair_SimpleParted"; break;
                case "karim":  l.hairMesh = "Hair_Buzzed";  l.beardMesh = "Hair_Beard"; break;
                case "mehdi":  l.hairMesh = "Hair_Buzzed"; break;
                case "bennis": l.hairMesh = "Hair_SimpleParted"; break;
                case "larbi":  l.hairMesh = "Hair_SimpleParted"; l.beardMesh = "Hair_Beard"; l.skirt = 0.55f; break;
                case "joundy": l.hairMesh = "Hair_Buzzed";  l.beardMesh = "Hair_Beard"; l.skirt = 0.30f; break;
                case "hassan": l.hairMesh = "Hair_SimpleParted"; l.beardMesh = "Hair_Beard"; l.skirt = 0.95f; break;
                case "oued":   l.hairMesh = "Hair_Buzzed";  l.beardMesh = "Hair_Beard"; break;
                case "salma":  l.hairMesh = "Hair_Long"; break;
                case "nadia":  l.hairMesh = "Hair_Buns"; break;
                case "zineb":  l.hairMesh = "Hair_Buns"; l.skirt = 0.92f; break;
                case "lina":   l.hairMesh = "Hair_Long"; break;
                case "fatima": l.hairMesh = "Hair_Buns"; l.skirt = 0.95f; break;
                case "amina":  l.hairMesh = "Hair_Long"; break;
            }

            // Value separation. A dark coat on a dark figure on a dark floor is unreadable at any
            // distance, which is why Larbi and Bennis read as silhouettes in the plates. Colour is
            // the roster's business; value is this: every top clears the plate's floor, and no top
            // sits within a tenth of a stop of its own trousers.
            float lt = Lum(l.topColor), lb = Lum(l.bottomColor);
            if (lt < 0.24f) l.topColor = ToValue(l.topColor, 0.24f + (l.age > 0.7f ? 0.03f : 0f));
            lt = Lum(l.topColor);
            if (Mathf.Abs(lt - lb) < 0.10f)
                l.bottomColor = ToValue(l.bottomColor, lt > lb ? Mathf.Max(0.05f, lt - 0.10f) : Mathf.Min(0.88f, lt + 0.10f));
        }

        static float Lum(Color c) { return 0.30f * c.r + 0.59f * c.g + 0.11f * c.b; }

        // Same hue, a different value: multiply until the luminance reaches the target.
        static Color ToValue(Color c, float target)
        {
            float l = Mathf.Max(0.01f, Lum(c));
            float k = target / l;
            return new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), 1f);
        }

        // The CC0 body is centred on its hips, so its feet sit below the root. Every spawn
        // lifts the whole model by this, which is the only thing that works on a skinned mesh.
        // The last character's foot offset. Kept because Bootstrap and Life read it immediately
        // after their own Spawn call, which is the only moment it is correct: ten characters spawn
        // in sequence and they do not share a body. Everything inside this file uses the local
        // value or the per-instance CharacterFoot, never this field, so a stale read can only come
        // from a caller that spawns one character and measures another.
        // One body's renderer list per run is enough to attribute a bad sole; sixty copies of it
        // is noise in a log that already carries a line per character.
        static bool boundsDumped;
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
            // Quaternius' Animated Man and Animated Woman are downloaded and imported, and they are
            // OFF: the rig has 51 bones, three of them head, and NO hand or finger bones at all
            // (`hand=0 fingers=0` in the rig inventory), so the garment predicates that cut sleeves
            // and hems cannot work on it, and the head measurement returns a 4 mm radius, which
            // skips the hijab and the turban entirely. The men do not even reach "clothed". They
            // stay in the tree behind this flag so the next attempt does not have to re-fetch them.
            const bool UseRealBodies = false;
            GameObject prefab = null;
            string bodySrc = "superhero";
            if (UseRealBodies) prefab = Resources.Load<GameObject>("Models/Character/" + (look.female ? "real_woman" : "real_man"));
            if (prefab != null) bodySrc = look.female ? "real_woman" : "real_man";
            if (prefab == null)
            {
                if (UseRealBodies)
                    Debug.LogWarning("[L7it] real body missing for " + look.id + ": falling back to the superhero mesh. "
                                     + "The build is NOT shipping the realistic bodies.");
                prefab = Resources.Load<GameObject>("Models/Character/" + (look.female ? "body_f" : "body"));
                // The fallback is silent no more. Every female character in every frame of the night
                // rendered on SuperHero_Male because street3d's fetch never downloaded body_f and
                // this line took the male mesh without saying so. A fallback that changes the
                // subject of the picture has to be audible.
                if (look.female && prefab == null)
                    Debug.LogWarning("[L7it] no female body: " + look.id + " is rendering on the male mesh");
            }
            if (prefab == null) prefab = Resources.Load<GameObject>("Models/Character/body");
            if (prefab == null) { Debug.LogError("[L7it] character model missing at Resources/Models/Character/body"); return null; }

            var go = UnityEngine.Object.Instantiate(prefab);
            go.name = "Cast_" + look.id;
            go.transform.position = pos;   // corrected below once the bounds are known
            go.transform.rotation = Quaternion.Euler(0f, yaw + look.stance, 0f);

            foreach (var sk in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) sk.updateWhenOffscreen = true;
            // The pack ships the body, the eyes and the eyebrows as three skinned meshes. The
            // tallest one is the body, and its bounds are the only ones that measure a person.
            var smr = CharacterArt.MainBody(go);
            float h = 1.75f;
            if (smr != null)
            {
                // The body mesh is Z-up: b.size.y is its DEPTH (0.44 m), not its height, so
                // `Max(0.5f, b.size.y)` reported every character as 0.50 m tall and the log line
                // said so all night. Height and sole both come off the up axis now.
                int upAxis = CharacterArt.UpAxisFromTransform(smr);
                var b = smr.localBounds;
                float rawH = b.size[upAxis];
                if (rawH < 0.6f || rawH > 2.5f)
                    Debug.LogWarning("[L7it] body height " + rawH.ToString("F2") + " m on " + look.id
                                     + " with up axis " + upAxis + " - the up axis is probably wrong, and every"
                                     + " clothing band is being placed off it");
                h = Mathf.Clamp(rawH, 0.5f, 2.5f);
                FootOffset = -b.min[upAxis];
                // The sole is the number every clothing band hangs off, and 92 mm of it is
                // unexplained: the top of this body measures 1.818 against an expected 1.82 while
                // the sole comes out at -0.102 against an expected -0.010. A height that is right
                // and a floor that is 9 cm low is not an up axis and not a clamp - something inside
                // the bounds reaches below the feet. So the bounds are printed whole, with the
                // renderer that owns them, and the next reading says which.
                Debug.Log("[L7it] bounds " + look.id
                          + " mesh=" + (smr.sharedMesh != null ? smr.sharedMesh.name : "null")
                          + " lo=" + b.min[upAxis].ToString("F3") + " hi=" + b.max[upAxis].ToString("F3")
                          + " h=" + rawH.ToString("F3") + " up=" + upAxis
                          + " centre=" + b.center[upAxis].ToString("F3") + " ext=" + b.extents[upAxis].ToString("F3")
                          + " renderers=" + go.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length);
                // Once per run, for the first body only: every renderer on it with its own bounds on
                // the up axis. If a garment mesh, a shadow plane or anything else parented under the
                // feet is what drags min to -0.102, this line names it. If the body mesh's own min is
                // -0.102, then the asset is authored 92 mm below its own origin and the fix is in the
                // file, not in this code.
                if (!boundsDumped)
                {
                    boundsDumped = true;
                    var all = go.GetComponentsInChildren<Renderer>(true);
                    for (int ri = 0; ri < all.Length; ri++)
                    {
                        var r = all[ri];
                        var lb = r.localBounds;
                        var sm2 = r as SkinnedMeshRenderer;
                        var mr = r as MeshRenderer;
                        string meshName = sm2 != null && sm2.sharedMesh != null ? sm2.sharedMesh.name
                                        : (mr != null && mr.GetComponent<MeshFilter>() != null && mr.GetComponent<MeshFilter>().sharedMesh != null
                                           ? mr.GetComponent<MeshFilter>().sharedMesh.name : "null");
                        int verts = sm2 != null && sm2.sharedMesh != null ? sm2.sharedMesh.vertexCount
                                  : (mr != null && mr.GetComponent<MeshFilter>() != null && mr.GetComponent<MeshFilter>().sharedMesh != null
                                     ? mr.GetComponent<MeshFilter>().sharedMesh.vertexCount : 0);
                        Debug.Log("[L7it] rbounds " + look.id + " " + ri + "/" + all.Length
                                  + " name=" + r.name + " mesh=" + meshName
                                  + " skinned=" + (sm2 != null) + " enabled=" + r.enabled
                                  + " lo=" + lb.min[upAxis].ToString("F3") + " hi=" + lb.max[upAxis].ToString("F3")
                                  + " worldLo=" + r.bounds.min.y.ToString("F3") + " worldHi=" + r.bounds.max.y.ToString("F3")
                                  + " verts=" + verts);
                    }
                }
                var foot = go.GetComponent<CharacterFoot>();
                if (foot == null) foot = go.AddComponent<CharacterFoot>();
                foot.Offset = FootOffset;   // per instance: this body's own sole, not the last one's
                // Materials and clothes are the pack's own art, applied once the bones are known
                // (see CharacterArt.Dress below). Nothing procedural paints the body any more.
            }

            go.transform.position = pos + Vector3.up * (FootOffset * Mathf.Clamp(look.height, 0.85f, 1.12f));
            // Placement first, then the acceptance line. The world bounds are meaningless before the
            // foot offset is applied, and a reading taken two lines early already cost one wrong
            // report tonight: it said every character floated 5.8 cm when it was only showing the
            // underhang through a transform that had not been placed yet. So this prints after the
            // move, per character, with the ground that character stands on beside it.
            //   worldLo must equal ground to the millimetre
            //   aboveGround must be about 1.81 for the male body and 1.77 for the female
            // If aboveGround reads 1.92 the underhang is being counted as height.
            var wb = smr != null ? smr.bounds : new Bounds(go.transform.position, Vector3.zero);
            // upAxis is scoped to the block above, and reaching for it here is a compile error - which
            // is exactly what the first attempt at this line did and what turned a build red. Asked
            // again from the same helper, which is cheap and has no state.
            int meshUp = smr != null ? CharacterArt.UpAxisFromTransform(smr) : 2;
            Debug.Log("[L7it] place " + look.id
                      + " ground=" + pos.y.ToString("F3")
                      + " y=" + go.transform.position.y.ToString("F3")
                      + " worldLo=" + wb.min.y.ToString("F3")
                      + " worldHi=" + wb.max.y.ToString("F3")
                      + " soleOff=" + (wb.min.y - pos.y).ToString("F4")
                      + " aboveGround=" + (wb.max.y - pos.y).ToString("F3")
                      // The bands are fed h, which is the RENDERER's local bounds extent. A skinned
                      // renderer's localBounds is a hand-set box and is often padded well beyond the
                      // vertices, and the offline measurement of this same body said its sole is at
                      // -0.010 while the renderer says -0.102. If the mesh's own bounds say -0.010,
                      // then 92 mm of the 102 is padding: the lift is 92 mm too high and the bands
                      // are 92 mm too tall. Both numbers are printed so the next reading settles it
                      // instead of arguing about it.
                      + " bandH=" + h.ToString("F3")
                      + " meshLo=" + (smr != null && smr.sharedMesh != null ? smr.sharedMesh.bounds.min[meshUp].ToString("F3") : "na")
                      + " meshHi=" + (smr != null && smr.sharedMesh != null ? smr.sharedMesh.bounds.max[meshUp].ToString("F3") : "na")
                      + " meshH=" + (smr != null && smr.sharedMesh != null ? smr.sharedMesh.bounds.size[meshUp].ToString("F3") : "na"));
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

            // The pack's own art: skin, eyes, hair, beard, and clothes cut from the body's skin.
            CharacterArt.Dress(go, look, h, head, pelvis, spine);
            // A hijab is headwear on the same rig and stays geometry: it covers the hair anyway.
            if (look.headwear == Headwear.Hijab)
                CharacterArt.Hijab(CharacterArt.MainBody(go), head, headCentre, h, look.headwearColor, go.transform.rotation);
            if (look.headwear == Headwear.Turban)
                CharacterArt.Turban(CharacterArt.MainBody(go), head, look.headwearColor);

            // Hands, measured rather than argued about - but measured on the pose that renders.
            // This block used to run here, at spawn, which is the bind pose: it reported hands
            // 1.19 m apart and 0.41 m above the pelvis while the frame showed them fused in a knot
            // at the crotch. A diagnostic that measures a different state from the one on screen
            // is worse than none. RigProbe waits for the animator, then measures.
            // Both poses, every time, labelled. The animated number alone looked like a fix to the
            // diagnostic when it was only the pose changing: bind 1.19 m apart, animated 0.46 m,
            // same mesh, same build. Printing both makes that difference visible instead of
            // letting a number improve on its own.
            {
                var hl = Find(bones, "hand_l"); var hr = Find(bones, "hand_r");
                float bgap = (hl != null && hr != null) ? Vector3.Distance(hl.position, hr.position) : -1f;
                float bpelvis = (hl != null && pelvis != null) ? Vector3.Distance(hl.position, pelvis.position) : -1f;
                Debug.Log("[L7it] hands " + look.id + " pose=bind gap=" + bgap.ToString("F3")
                          + " handToPelvis=" + bpelvis.ToString("F3"));
            }
            go.AddComponent<RigProbe>().Init(look.id);
            // The rig inventory, once, so the garment predicates can be checked against the body
            // that is actually loaded rather than the one they were written for.
            if (look.id == "oued")
            {
                int hands = 0, fingers = 0, heads = 0, spines = 0;
                foreach (var kv in bones)
                {
                    string n = kv.Key;
                    if (n.StartsWith("hand")) hands++;
                    if (n.StartsWith("index") || n.StartsWith("middle") || n.StartsWith("ring") || n.StartsWith("pinky") || n.StartsWith("thumb")) fingers++;
                    if (n.Contains("head")) heads++;
                    if (n.StartsWith("spine")) spines++;
                }
                var sample = new System.Text.StringBuilder();
                int shown = 0;
                foreach (var kv in bones) { if (shown++ >= 14) break; sample.Append(kv.Key).Append(' '); }
                Debug.Log("[L7it] rig body=" + bodySrc + " bones=" + bones.Count + " hand=" + hands
                          + " fingers=" + fingers + " head=" + heads + " spine=" + spines
                          + " names: " + sample);
            }

            Debug.Log("[L7it] cast " + look.id + " h=" + h.ToString("F2") + " up=" + (smr != null ? CharacterArt.UpAxisFromTransform(smr) : -1) + " foot=" + FootOffset.ToString("F3") + " head=" + (head != null) + " spine=" + (spine != null) +
                      " neck=" + (neck != null) + " hair=" + look.hair + " top=" + look.top);
            // What this character actually hangs off, and what the footplant guard will walk. Every
            // cast member reports a renderer whose mesh is "Combined Mesh (root: Street) N", which
            // cannot be read, so the guard cannot measure its feet - and nothing in the project
            // says how a street batch ends up inside a character. The parent chain answers it in
            // one line whether it reads "< Street" or "< scene root".
            var chain = new System.Text.StringBuilder();
            for (var tr = go.transform; tr != null; tr = tr.parent) chain.Append(tr.name).Append(" < ");
            chain.Append("end");
            var meshes = new System.Text.StringBuilder();
            int nr = 0;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                nr++;
                string mn = "none";
                var mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) mn = mf.sharedMesh.name;
                else if (r is SkinnedMeshRenderer s2 && s2.sharedMesh != null) mn = s2.sharedMesh.name;
                meshes.Append(mn).Append(';');
            }
            Debug.Log("[L7it] casttree " + look.id + " chain=" + chain + " renderers=" + nr + " meshes=" + meshes);
            YCheck("cast3d", go, pos, plant);
            return go;
        }

        // One line per object: where it actually is, what its own renderers span, the ground it was
        // asked to stand on, and the ground a ray finds under it at its own XZ. Build 43's cast sheet
        // showed heads with no bodies and shadows away from the feet, and not one number in the log
        // said how high anything was: the footplant line only fires once a character settles, and
        // nothing at y=400 ever settled. This prints the height at the moment of creation, so the
        // question "is it floating, or is it half-built" has an answer instead of a theory.
        // It reads only. It moves nothing, fixes nothing and returns nothing.
        public static void YCheck(string tag, GameObject go, Vector3 want, FootPlant plant)
        {
            if (go == null) { Debug.Log("[L7it] ycheck " + tag + " null"); return; }
            var p = go.transform.position;

            float ray = float.NaN;
            var hits = Physics.RaycastAll(new Vector3(p.x, p.y + 30f, p.z), Vector3.down, 200f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i];
                if (h.transform == null) continue;
                if (h.transform == go.transform || h.transform.IsChildOf(go.transform)) continue;
                if (float.IsNaN(ray) || h.point.y > ray) ray = h.point.y;
            }

            float minY = float.NaN, maxY = float.NaN;
            int rends = 0, skins = 0;
            var parts = new System.Text.StringBuilder();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                rends++;
                if (r is SkinnedMeshRenderer) skins++;
                if (rends <= 6) parts.Append(r.gameObject.name).Append(r is SkinnedMeshRenderer ? ":skin;" : ":mesh;");
                var b = r.bounds;
                if (float.IsNaN(minY) || b.min.y < minY) minY = b.min.y;
                if (float.IsNaN(maxY) || b.max.y > maxY) maxY = b.max.y;
            }

            Debug.Log("[L7it] ycheck " + tag + " " + go.name
                      + " want=(" + want.x.ToString("F2") + "," + want.y.ToString("F3") + "," + want.z.ToString("F2") + ")"
                      + " root=" + p.y.ToString("F3")
                      + " bounds=" + (float.IsNaN(minY) ? "none" : minY.ToString("F3") + ".." + maxY.ToString("F3"))
                      + " groundAsked=" + (plant != null ? plant.GroundY.ToString("F3") : "none")
                      + " groundRay=" + (float.IsNaN(ray) ? "none" : ray.ToString("F3"))
                      + " feet=" + (float.IsNaN(ray) || float.IsNaN(minY) ? "none" : (minY - ray).ToString("F3"))
                      + " renderers=" + rends
                      + " skinned=" + skins
                      + " hasRenderer=" + (rends > 0)
                      + " parts=" + (rends == 0 ? "none" : parts.ToString()));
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
    // Measures the hands on the frame that renders, not the bind pose. The animator writes the
    // idle pose during Update, so a probe added at spawn sees the rest pose; this one waits for a
    // few LateUpdate ticks, by which time the pose the camera photographs is the pose it measures.
    // One character's own sole height. The static Cast3D.FootOffset is a convenience for callers
    // that spawn and then measure in the same breath; this is the value that belongs to the body.
    public class CharacterFoot : MonoBehaviour
    {
        public float Offset;
    }

    public class RigProbe : MonoBehaviour
    {
        string id = "";
        int ticks;
        bool done;

        public void Init(string who) { id = who; }

        void LateUpdate()
        {
            if (done) return;
            if (++ticks < 3) return;
            done = true;

            var bones = new Dictionary<string, Transform>();
            foreach (var t in GetComponentsInChildren<Transform>())
            {
                string n = t.name.ToLowerInvariant();
                if (!bones.ContainsKey(n)) bones[n] = t;
            }
            Transform hl = Get(bones, "hand_l"), hr = Get(bones, "hand_r");
            Transform pelvis = Get(bones, "pelvis");
            int fingerBones = 0;
            foreach (var kv in bones)
            {
                string n = kv.Key;
                if (n.StartsWith("index") || n.StartsWith("middle") || n.StartsWith("ring")
                    || n.StartsWith("pinky") || n.StartsWith("thumb")) fingerBones++;
            }
            float gap = (hl != null && hr != null) ? Vector3.Distance(hl.position, hr.position) : -1f;
            float pelvisDist = (hl != null && pelvis != null) ? Vector3.Distance(hl.position, pelvis.position) : -1f;
            // What the renderer reports, not what the code set. The face was still an atlas
            // collage after FlatSkin was switched on, so this prints the material, the shader and
            // the texture the draw call is actually using, once, for one character.
            if (id == "oued")
            {
                foreach (var r in GetComponentsInChildren<Renderer>(true))
                {
                    var m = r.sharedMaterial;
                    string tex = (m != null && m.mainTexture != null) ? m.mainTexture.name : "none";
                    string col = (m != null && m.HasProperty("_Color"))
                        ? (m.GetColor("_Color").r.ToString("F2") + "," + m.GetColor("_Color").g.ToString("F2") + "," + m.GetColor("_Color").b.ToString("F2"))
                        : "no-color";
                    Debug.Log("[L7it] facemat " + r.gameObject.name
                              + " mat=" + (m != null ? m.name : "none")
                              + " shader=" + (m != null && m.shader != null ? m.shader.name : "none")
                              + " mainTex=" + tex
                              + " color=" + col);
                }
            }
            {
                Transform cl = Get(bones, "clavicle_l"), cr = Get(bones, "clavicle_r");
                Vector3 hc; float headR;
                var body = CharacterArt.MainBody(gameObject);
                if (cl != null && cr != null && body != null && CharacterArt.HeadSphere(body, out hc, out headR) && headR > 0.01f)
                {
                    float shoulders = Vector3.Distance(cl.position, cr.position);
                    Debug.Log("[L7it] proportions " + id + " shoulders=" + shoulders.ToString("F3")
                              + " headWidth=" + (2f * headR).ToString("F3")
                              + " ratio=" + (shoulders / (2f * headR)).ToString("F2"));
                }
            }
            Debug.Log("[L7it] hands " + id + " pose=animated"
                      + " L=" + (hl != null ? hl.position.ToString("F2") : "none")
                      + " R=" + (hr != null ? hr.position.ToString("F2") : "none")
                      + " gap=" + gap.ToString("F3")
                      + " handToPelvis=" + pelvisDist.ToString("F3")
                      + " fingerBones=" + fingerBones
                      + " pelvis=" + (pelvis != null ? pelvis.position.ToString("F2") : "none"));
        }

        static Transform Get(Dictionary<string, Transform> d, string k)
        {
            Transform t;
            return d.TryGetValue(k, out t) ? t : null;
        }
    }

}
