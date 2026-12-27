using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Fransawi
{
    // Assembles the Prologue (Dar Hassan) from code. His scripts reach for objects by
    // name and tag, so everything they expect is created here, in the order they need
    // it: the player first (his Awake calls FindGameObjectWithTag("Player")), then the
    // managers, then the room and its hotspots, then IntroSequence last.
    public static class PrologueBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }

            // 1. Player first: his Awake() methods look it up by tag.
            var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Player";
            player.tag = "Player";
            player.transform.position = new Vector3(0f, 0.1f, -2f);
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.35f; cc.center = new Vector3(0f, 0.9f, 0f);
            // His PlayerController drives an Animator every frame (SetFloat "Speed",
            // SetBool "Running"). There is no rig yet, so give the capsule an empty
            // Animator: those calls then land on a real component instead of throwing
            // a NullReferenceException in Update on every frame.
            player.AddComponent<Animator>();
            player.AddComponent<PlayerController>();

            cam.transform.SetParent(player.transform, false);
            cam.transform.localPosition = new Vector3(0f, 1.6f, -3.2f);
            var follow = cam.gameObject.AddComponent<ThirdPersonCamera>();
            follow.target = player.transform;

            // 2. UI canvas: fade, letter, cutscene, objectives, prompt.
            var canvasGo = new GameObject("UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGo.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1280, 720);

            var fade = MakeImage(canvasGo.transform, "Fade", new Color(0f, 0f, 0f, 1f), Vector2.zero, Vector2.one);

            var letterPanel = MakePanel(canvasGo.transform, "LetterPanel", new Color(0.05f, 0.05f, 0.07f, 0.94f));
            var letterText = MakeText(letterPanel.transform, "LetterText", "", 22, TextAlignmentOptions.TopLeft);
            Stretch(letterText.rectTransform, 60, 60, 60, 60);
            letterPanel.SetActive(false);

            var cutPanel = MakePanel(canvasGo.transform, "CutscenePanel", new Color(0f, 0f, 0f, 0.78f));
            var cutRect = cutPanel.GetComponent<RectTransform>();
            cutRect.anchorMin = new Vector2(0f, 0f);
            cutRect.anchorMax = new Vector2(1f, 0.3f);
            cutRect.offsetMin = Vector2.zero; cutRect.offsetMax = Vector2.zero;
            var speaker = MakeText(cutPanel.transform, "Speaker", "", 26, TextAlignmentOptions.TopLeft);
            speaker.rectTransform.anchorMin = new Vector2(0f, 0.68f);
            speaker.rectTransform.anchorMax = new Vector2(1f, 1f);
            speaker.rectTransform.offsetMin = new Vector2(40, 0);
            speaker.rectTransform.offsetMax = new Vector2(-40, -10);
            var body = MakeText(cutPanel.transform, "Body", "", 24, TextAlignmentOptions.TopLeft);
            Stretch(body.rectTransform, 40, 40, 10, 10);
            cutPanel.SetActive(false);

            var objectiveText = MakeText(canvasGo.transform, "ObjectiveText", "", 22, TextAlignmentOptions.TopRight);
            var oRect = objectiveText.rectTransform;
            oRect.anchorMin = new Vector2(0.45f, 0.86f); oRect.anchorMax = new Vector2(0.98f, 1f);
            oRect.offsetMin = Vector2.zero; oRect.offsetMax = Vector2.zero;

            var promptText = MakeText(canvasGo.transform, "PromptText", "", 22, TextAlignmentOptions.Center);
            var pRect = promptText.rectTransform;
            pRect.anchorMin = new Vector2(0.2f, 0.38f); pRect.anchorMax = new Vector2(0.8f, 0.46f);
            pRect.offsetMin = Vector2.zero; pRect.offsetMax = Vector2.zero;

            // 3. Managers his scripts look up through their static I.
            var cut = new GameObject("CutscenePlayer").AddComponent<CutscenePlayer>();
            cut.panel = cutPanel;
            cut.speakerText = speaker;
            cut.bodyText = body;

            var legacy = new GameObject("LegacyManager").AddComponent<LegacyManager>();

            var chapterPanel = MakePanel(canvasGo.transform, "ChapterPanel", new Color(0.05f, 0.05f, 0.07f, 0.94f));
            var chapterText = MakeText(chapterPanel.transform, "ChapterText", "", 24, TextAlignmentOptions.TopLeft);
            Stretch(chapterText.rectTransform, 50, 50, 50, 50);
            chapterPanel.SetActive(false);

            var markerUi = MakeImage(canvasGo.transform, "ObjectiveMarker", new Color(1f, 0.85f, 0.3f, 0.9f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            markerUi.rectTransform.sizeDelta = new Vector2(18, 18);
            markerUi.gameObject.SetActive(false);
            var marker = new WorldMarker { ui = markerUi.rectTransform, label = "" };

            var chapters = new GameObject("HassanChapterManager").AddComponent<HassanChapterManager>();
            chapters.player = player.transform;
            chapters.objectiveText = objectiveText;
            chapters.chapterText = chapterText;
            chapters.chapterPanel = chapterPanel;
            chapters.marker = marker;
            // His StartChapter() walks quartierGates and looks up locations by index;
            // both were null here, which is the NullReferenceException it threw on
            // Start(). The Prologue only uses location 0 (the house) and 1 (the street).
            chapters.quartierGates = new GameObject[0];
            chapters.locations = new[]
            {
                player.transform,                                   // 0 - inside the house
                new GameObject("StreetAnchor").transform            // 1 - outside
            };

            // 4. The house: floor, walls, desk, door.
            var house = new GameObject("DarHassan").transform;
            Box(house, "Floor", new Vector3(0, -0.05f, 0), new Vector3(9, 0.1f, 9), new Color(0.32f, 0.26f, 0.2f));
            Box(house, "Ceiling", new Vector3(0, 3f, 0), new Vector3(9, 0.1f, 9), new Color(0.5f, 0.48f, 0.44f));
            Box(house, "WallN", new Vector3(0, 1.5f, 4.5f), new Vector3(9, 3, 0.2f), new Color(0.72f, 0.68f, 0.6f));
            Box(house, "WallS", new Vector3(0, 1.5f, -4.5f), new Vector3(9, 3, 0.2f), new Color(0.72f, 0.68f, 0.6f));
            Box(house, "WallE", new Vector3(4.5f, 1.5f, 0), new Vector3(0.2f, 3, 9), new Color(0.68f, 0.64f, 0.56f));
            Box(house, "WallW", new Vector3(-4.5f, 1.5f, 0), new Vector3(0.2f, 3, 9), new Color(0.68f, 0.64f, 0.56f));

            var desk = Box(house, "Desk", new Vector3(2.4f, 0.45f, 3.2f), new Vector3(1.8f, 0.9f, 0.8f), new Color(0.36f, 0.24f, 0.16f));
            var key = Box(house, "KeyObject", new Vector3(1.9f, 0.98f, 3.2f), new Vector3(0.12f, 0.06f, 0.28f), new Color(0.85f, 0.72f, 0.25f));
            var dictionary = Box(house, "DictionaryObject", new Vector3(2.7f, 0.98f, 3.2f), new Vector3(0.42f, 0.12f, 0.3f), new Color(0.2f, 0.35f, 0.55f));
            dictionary.SetActive(false);

            // 5. World text: the tableau inside, the golden word outside.
            var tableau = MakeWorldCanvasText("Tableau", new Vector3(-4.3f, 1.7f, 0f), Quaternion.Euler(0, 90, 0),
                "Une langue ne vit pas dans les livres, elle vit...", 42, new Color(0.95f, 0.93f, 0.85f));
            var golden = MakeWorldText("GoldenBonjour", new Vector3(0f, 1.7f, -4.36f), Quaternion.identity,
                "bonjour", 0.75f, new Color(1f, 0.86f, 0.32f));
            var wall = golden.gameObject.AddComponent<GoldenWordWall>();
            wall.wordFr = "bonjour";
            wall.isTutorial = true;
            wall.text3D = golden;
            wall.wallRenderer = golden.GetComponent<Renderer>();
            golden.gameObject.SetActive(false);

            // 6. IntroSequence last, then the hotspots that call into it.
            var intro = new GameObject("Intro").AddComponent<IntroSequence>();
            intro.fade = fade;
            intro.letterPanel = letterPanel;
            intro.letterText = letterText;
            intro.keyObject = key;
            intro.dictionaryObject = dictionary;
            intro.goldenBonjour = golden.gameObject;
            intro.tableauText = tableau;

            Hotspot(desk, "Bureau", intro.OpenDesk);
            Hotspot(key, "Miftah", intro.PickKey);
            Hotspot(tableau.gameObject, "Tableau", intro.ReadTableau);

            var letterSpot = new GameObject("LetterHotspot");
            letterSpot.transform.position = new Vector3(0.2f, 1.1f, 2.6f);
            var lc = letterSpot.AddComponent<BoxCollider>();
            lc.size = new Vector3(0.8f, 0.5f, 0.8f);
            Hotspot(letterSpot, "Lettre", intro.ReadLetter);

            var door = new GameObject("DoorTrigger");
            door.transform.position = new Vector3(0f, 1f, -4.3f);
            var dc = door.AddComponent<BoxCollider>();
            dc.size = new Vector3(1.6f, 2f, 1.2f);
            dc.isTrigger = true;
            door.AddComponent<PrologueDoor>().intro = intro;

            // 7. Interaction + chapter wiring.
            var interactions = new GameObject("InteractionSystem").AddComponent<InteractionSystem>();
            interactions.prompt = promptText;

            legacy.tableauTexts = new[] { tableau };
            chapters.locations = new[] { new GameObject("LocHouse").transform, new GameObject("LocStreet").transform };
            chapters.locations[0].position = Vector3.zero;
            chapters.locations[1].position = new Vector3(0, 0, -8);

            // Deterministic state for CI screenshots: ?shot=wake|letter|key|desk|tableau|exit|bonjour
            var shot = ShotState();
            if (!string.IsNullOrEmpty(shot)) ApplyShot(shot, intro, golden);

            Debug.Log("[fransawi] Prologue assembled");
        }

        static string ShotState()
        {
            var url = Application.absoluteURL;
            if (string.IsNullOrEmpty(url)) return null;
            int i = url.IndexOf("shot=", System.StringComparison.Ordinal);
            if (i < 0) return null;
            int start = i + 5;
            int end = url.IndexOf('&', start);
            return end < 0 ? url.Substring(start) : url.Substring(start, end - start);
        }

        static void ApplyShot(string shot, IntroSequence intro, TextMeshPro golden)
        {
            Debug.Log("[fransawi] shot state: " + shot);
            switch (shot)
            {
                case "letter": intro.ReadLetter(); break;
                case "key": intro.PickKey(); break;
                case "desk": intro.PickKey(); intro.OpenDesk(); break;
                case "tableau": intro.PickKey(); intro.OpenDesk(); intro.ReadTableau(); break;
                case "exit": intro.PickKey(); intro.OpenDesk(); intro.ReadTableau(); intro.ExitHouse(); break;
                case "bonjour":
                    intro.PickKey(); intro.OpenDesk(); intro.ReadTableau(); intro.ExitHouse();
                    var wall = golden.GetComponent<GoldenWordWall>();
                    if (wall) wall.ReadAloud();
                    break;
            }
        }

        static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material.color = color;
            return go;
        }

        static void Hotspot(GameObject go, string prompt, System.Action action)
        {
            var h = go.AddComponent<PrologueHotspot>();
            h.promptText = prompt;
            h.onInteract = action;
        }

        static Image MakeImage(Transform parent, string name, Color color, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            var rt = img.rectTransform;
            rt.anchorMin = min; rt.anchorMax = max;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return img;
        }

        static GameObject MakePanel(Transform parent, string name, Color color)
        {
            return MakeImage(parent, name, color, Vector2.zero, Vector2.one).gameObject;
        }

        static TextMeshProUGUI MakeText(Transform parent, string name, string content, float size, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            t.text = content;
            t.fontSize = size;
            t.alignment = align;
            t.color = new Color(0.96f, 0.95f, 0.9f);
            return t;
        }

        static TextMeshProUGUI MakeWorldCanvasText(string name, Vector3 pos, Quaternion rot, string content, float size, Color color)
        {
            var go = new GameObject(name, typeof(Canvas));
            go.transform.position = pos;
            go.transform.rotation = rot;
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(4.5f, 1.4f);
            go.transform.localScale = Vector3.one * 0.01f;

            var textGo = new GameObject("Text", typeof(TextMeshProUGUI));
            textGo.transform.SetParent(go.transform, false);
            var t = textGo.GetComponent<TextMeshProUGUI>();
            t.text = content;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            var trt = t.rectTransform;
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            return t;
        }

        static TextMeshPro MakeWorldText(string name, Vector3 pos, Quaternion rot, string content, float size, Color color)
        {
            var go = new GameObject(name, typeof(TextMeshPro));
            go.transform.position = pos;
            go.transform.rotation = rot;
            var t = go.GetComponent<TextMeshPro>();
            t.text = content;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            return t;
        }

        static void Stretch(RectTransform rt, float left, float right, float top, float bottom)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }
    }
}
