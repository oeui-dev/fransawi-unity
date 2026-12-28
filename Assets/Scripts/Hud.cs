using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace L7it
{
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public bool Held;
        public void OnPointerDown(PointerEventData e) { Held = true; }
        public void OnPointerUp(PointerEventData e) { Held = false; }
    }

    public class Hud : MonoBehaviour
    {
        public Vector2 MoveInput;
        public bool RunHeld;

        Canvas _canvas;
        RectTransform _root;
        GameObject _hudGroup, _photoPanel, _dialoguePanel, _joyGroup, _promptGroup;
        void Warp(Vector3 p, float yaw = 0f)
        {
            if (Game.Player == null || p == Vector3.zero) return;
            Game.Player.transform.position = p;
            Game.Player.Yaw = yaw;
            Game.Player.Pitch = 0f;
            Game.Player.Dist = 2.2f;   // a room is small: keep the camera inside it
            Debug.Log("[L7it] warp pos=" + p.x.ToString("0.00") + "," + p.y.ToString("0.00") + "," + p.z.ToString("0.00")
                      + " yaw=" + yaw.ToString("0.0"));
        }

        OptionsPanel _options;

        Text _dayText;
        Text _moneyText, _promptText, _dTitle, _dBody, _distVal, _rotVal, _fovVal, _hintText;
        float _moneyShown = -999f;
        RectTransform _joyKnob;
        RawImage _minimap;
        Camera _miniCam;
        RenderTexture _miniRt;
        Slider _distSlider, _rotSlider, _fovSlider;
        HoldButton _runBtn;
        Button _readBtn;
        GameObject _readBtnGo;
        Button[] _choiceBtns = new Button[3];
        GameObject _continueGo;
        Text _toast;
        float _toastTimer;

        bool _photo;
        bool _uiHidden;
        bool _dialogueOpen;
        Interactable _near;
        bool _joyActive;
        int _joyFinger = -1;
        Vector2 _joyOrigin;
        int _lookFinger = -1;
        Vector2 _lookPrev;
        float _promptTimer;

        static Font F => Sign.Font;

        void Awake()
        {
            Build();
        }

        // ---------------------------------------------------------------- build

        void Build()
        {
            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            var go = new GameObject("Canvas");
            go.transform.SetParent(transform, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 20;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            _root = go.GetComponent<RectTransform>();

            _hudGroup = new GameObject("hud");
            var hg = _hudGroup.AddComponent<RectTransform>();
            hg.SetParent(_root, false);
            Stretch(hg);

            BuildMoney();
            BuildMinimap();
            BuildPrompt();
            BuildButtons();
            BuildJoystick();
            BuildPhotoPanel();
            BuildDialogue();

            // The shell: a real options screen with tabs, opened with Echap.
            _options = gameObject.AddComponent<OptionsPanel>();
            _options.Build();
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        RectTransform Panel(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color color, bool raycast = false)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            if (color.a > 0f)
            {
                var img = go.AddComponent<Image>();
                img.color = color;
                img.raycastTarget = raycast;
            }
            return rt;
        }

        Text Label(Transform parent, string text, int size, Color color, TextAnchor anchor, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject("label");
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            Stretch(rt);
            var t = go.AddComponent<Text>();
            t.font = F;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        void BuildMoney()
        {
            var p = Panel(_hudGroup.transform, "money", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -26f), new Vector2(196f, 62f), new Color(0.04f, 0.05f, 0.06f, 0.72f));
            var coin = Panel(p, "coin", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(30f, 0f), new Vector2(26f, 26f), new Color(0.95f, 0.76f, 0.25f, 1f));
            coin.localRotation = Quaternion.Euler(0f, 0f, 45f);

            _dayText = Label(_hudGroup.transform, "", 22, new Color(0.95f, 0.93f, 0.86f), TextAnchor.UpperLeft, FontStyle.Bold);
            _dayText.rectTransform.offsetMin = new Vector2(30f, -100f);
            _dayText.rectTransform.offsetMax = new Vector2(0f, -70f);

            float start = Game.State != null ? Game.State.flous : 20f;
            var t = Label(p, start.ToString("0.##") + " DH", 30, new Color(0.97f, 0.97f, 0.95f), TextAnchor.MiddleLeft, FontStyle.Bold);
            t.rectTransform.offsetMin = new Vector2(58f, 0f);
            _moneyText = t;
            _moneyShown = start;
        }

        void BuildMinimap()
        {
            var frame = Panel(_hudGroup.transform, "mapframe", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(26f, 26f), new Vector2(216f, 216f), new Color(0.88f, 0.87f, 0.82f, 0.85f));

            var mapGo = new GameObject("map");
            var rt = mapGo.AddComponent<RectTransform>();
            rt.SetParent(frame, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(5f, 5f);
            rt.offsetMax = new Vector2(-5f, -5f);
            _minimap = mapGo.AddComponent<RawImage>();
            _minimap.raycastTarget = false;

            _miniRt = new RenderTexture(256, 256, 16, RenderTextureFormat.ARGB32);
            _miniRt.Create();
            _minimap.texture = _miniRt;

            var camGo = new GameObject("MinimapCam");
            camGo.transform.SetParent(transform, false);
            _miniCam = camGo.AddComponent<Camera>();
            _miniCam.orthographic = true;
            _miniCam.orthographicSize = 34f;
            _miniCam.clearFlags = CameraClearFlags.SolidColor;
            _miniCam.backgroundColor = new Color(0.10f, 0.11f, 0.12f, 1f);
            _miniCam.nearClipPlane = 0.5f;
            _miniCam.farClipPlane = 90f;
            _miniCam.depth = -10;
            _miniCam.allowMSAA = false;
            _miniCam.targetTexture = _miniRt;
            _miniCam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            var n = Label(frame, "N", 20, new Color(0.15f, 0.15f, 0.15f), TextAnchor.UpperCenter, FontStyle.Bold);
            n.rectTransform.offsetMax = new Vector2(0f, -6f);
        }

        void BuildPrompt()
        {
            var p = Panel(_hudGroup.transform, "prompt", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 190f), new Vector2(620f, 56f), new Color(0.04f, 0.05f, 0.06f, 0.78f), true);
            var btn = p.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(Interact);
            var t = Label(p, "", 26, new Color(0.98f, 0.96f, 0.9f), TextAnchor.MiddleCenter);
            _promptText = t;
            _promptGroup = p.gameObject;
            _promptGroup.SetActive(false);
        }

        void BuildButtons()
        {
            _runBtn = MakeHoldButton(_hudGroup.transform, "COURIR", new Vector2(1f, 0f), new Vector2(-30f, 30f), new Vector2(170f, 84f));

            var photoBtn = MakeButton(_hudGroup.transform, "PHOTO", new Vector2(1f, 1f), new Vector2(-30f, -26f), new Vector2(150f, 56f), TogglePhoto);

            _hintText = Label(_hudGroup.transform, "", 20, new Color(1f, 1f, 1f, 0.55f), TextAnchor.LowerLeft);
            _hintText.rectTransform.offsetMin = new Vector2(30f, 250f);
            _hintText.text = "ZQSD / WASD  marcher     MAJ  courir     E  regarder     F  mode photo";
        }

        Button MakeButton(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction action)
        {
            var rt = Panel(parent, "btn_" + label, anchor, anchor, pos, size, new Color(0.06f, 0.07f, 0.08f, 0.78f), true);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(action);
            var t = Label(rt, label, 24, new Color(0.96f, 0.95f, 0.9f), TextAnchor.MiddleCenter, FontStyle.Bold);
            return btn;
        }

        HoldButton MakeHoldButton(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rt = Panel(parent, "hold_" + label, anchor, anchor, pos, size, new Color(0.10f, 0.30f, 0.24f, 0.55f), true);
            var hb = rt.gameObject.AddComponent<HoldButton>();
            Label(rt, label, 24, new Color(0.96f, 0.95f, 0.9f), TextAnchor.MiddleCenter, FontStyle.Bold);
            return hb;
        }

        void BuildJoystick()
        {
            var baseRt = Panel(_hudGroup.transform, "joy", new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(230f, 230f), new Vector2(220f, 220f), new Color(0.08f, 0.09f, 0.1f, 0.28f));
            _joyKnob = Panel(baseRt, "knob", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96f, 96f), new Color(0.92f, 0.91f, 0.86f, 0.35f));
            _joyGroup = baseRt.gameObject;
            _joyGroup.SetActive(false);
        }

        void BuildPhotoPanel()
        {
            var p = Panel(_root, "photo", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-28f, 0f), new Vector2(400f, 520f), new Color(0.04f, 0.06f, 0.07f, 0.86f));

            var title = Label(p, "MODE PHOTO", 30, new Color(0.98f, 0.96f, 0.9f), TextAnchor.UpperCenter, FontStyle.Bold);
            title.rectTransform.offsetMax = new Vector2(0f, -18f);

            _distSlider = MakeSlider(p, 96f, "DISTANCE CAMÉRA", 2f, 18f, 5f, v => { if (Game.Player != null) Game.Player.PhotoDist = v; }, out _distVal);
            _rotSlider = MakeSlider(p, 190f, "ROTATION CAMÉRA", -180f, 180f, 0f, v => { if (Game.Player != null) Game.Player.PhotoYaw = v; }, out _rotVal);
            _fovSlider = MakeSlider(p, 284f, "CHAMP DE VISION", 20f, 85f, 60f, v => { if (Game.Player != null) Game.Player.PhotoFov = v; }, out _fovVal);

            MakeButton(p, "SORTIR", new Vector2(0f, 0f), new Vector2(24f, 24f), new Vector2(160f, 58f), TogglePhoto);
            var free = MakeButton(p, "CAMÉRA LIBRE", new Vector2(0f, 0f), new Vector2(196f, 24f), new Vector2(184f, 58f), ToggleFreeCamera);
            MakeButton(p, "MASQUER L'INTERFACE", new Vector2(0f, 0f), new Vector2(24f, 92f), new Vector2(356f, 54f), ToggleUi);

            _photoPanel = p.gameObject;
            _photoPanel.SetActive(false);
        }

        Slider MakeSlider(Transform parent, float y, string label, float min, float max, float val, UnityEngine.Events.UnityAction<float> cb, out Text valueText)
        {
            var holder = Panel(parent, "sl_" + label, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -y), new Vector2(352f, 78f), new Color(0f, 0f, 0f, 0f));

            var lab = Label(holder, label, 20, new Color(0.86f, 0.88f, 0.9f), TextAnchor.UpperLeft);
            lab.rectTransform.offsetMin = new Vector2(0f, 46f);
            valueText = Label(holder, val.ToString("0"), 20, new Color(0.95f, 0.78f, 0.30f), TextAnchor.UpperRight);
            valueText.rectTransform.offsetMin = new Vector2(0f, 46f);

            var bg = Panel(holder, "bg", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 12f), new Vector2(352f, 10f), new Color(0.20f, 0.22f, 0.25f, 1f), true);
            var fillArea = Panel(bg, "fill", new Vector2(0f, 0f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(352f, 10f), new Color(0f, 0f, 0f, 0f));
            Stretch(fillArea);
            var fill = Panel(fillArea, "fillimg", new Vector2(0f, 0f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(352f, 10f), new Color(0.92f, 0.70f, 0.26f, 1f));
            Stretch(fill);
            var handleArea = Panel(holder, "handlearea", new Vector2(0f, 0f), new Vector2(0f, 0.5f), new Vector2(0f, 12f), new Vector2(352f, 34f), new Color(0f, 0f, 0f, 0f));
            var handle = Panel(handleArea, "handle", new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28f, 28f), new Color(0.98f, 0.96f, 0.90f, 1f), true);
            handle.SetAsLastSibling();

            var slider = holder.gameObject.AddComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = val;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.direction = Slider.Direction.LeftToRight;
            var shown = valueText;
            slider.onValueChanged.AddListener(v =>
            {
                if (shown != null) shown.text = v.ToString("0");
                cb(v);
            });
            return slider;
        }

        void BuildDialogue()
        {
            var p = Panel(_root, "dialogue", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(1120f, 300f), new Color(0.03f, 0.04f, 0.05f, 0.92f));

            _dTitle = Label(p, "", 40, new Color(0.98f, 0.80f, 0.32f), TextAnchor.UpperLeft, FontStyle.Bold);
            _dTitle.rectTransform.offsetMin = new Vector2(36f, 210f);
            _dTitle.rectTransform.offsetMax = new Vector2(-36f, -20f);

            _dBody = Label(p, "", 28, new Color(0.95f, 0.94f, 0.90f), TextAnchor.UpperLeft);
            _dBody.rectTransform.offsetMin = new Vector2(36f, 76f);
            _dBody.rectTransform.offsetMax = new Vector2(-36f, -80f);
            _dBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            _dBody.verticalOverflow = VerticalWrapMode.Overflow;
            _dBody.lineSpacing = 1.15f;

            var cont = MakeButton(p, "CONTINUER", new Vector2(1f, 0f), new Vector2(-24f, 20f), new Vector2(230f, 56f), CloseDialogue);
            _continueGo = cont.gameObject;
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var b = MakeButton(p, "", new Vector2(0f, 0f), new Vector2(36f + i * 330f, 20f), new Vector2(310f, 56f), () => PickChoice(idx));
                _choiceBtns[i] = b;
                b.gameObject.SetActive(false);
            }
            _readBtn = MakeButton(p, "LIRE À VOIX HAUTE", new Vector2(1f, 0f), new Vector2(-270f, 20f), new Vector2(330f, 56f), DoRead);
            _readBtnGo = _readBtn.gameObject;
            _readBtnGo.SetActive(false);

            _dialoguePanel = p.gameObject;
            _dialoguePanel.SetActive(false);

            var toast = Panel(_root, "toast", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(760f, 62f), new Color(0.05f, 0.06f, 0.07f, 0.86f));
            _toast = Label(toast, "", 26, new Color(1f, 0.90f, 0.55f), TextAnchor.MiddleCenter);
            toast.gameObject.SetActive(false);
            _toast.transform.parent.gameObject.SetActive(false);
        }

        public void ToastPublic(string msg) { Toast(msg); }

        void Toast(string msg)
        {
            _toast.text = msg;
            _toast.transform.parent.gameObject.SetActive(true);
            _toastTimer = 3f;
        }

        void PickChoice(int i)
        {
            var it = _near;
            CloseDialogue();
            if (it != null && it.OnChoice != null) it.OnChoice(i);
        }

        void DoRead()
        {
            if (_near != null && _near.OnRead != null)
            {
                _near.OnRead();
                Toast("« Bonjour. » Le mot reste sur le mur.");
            }
            CloseDialogue();
        }

        // ---------------------------------------------------------------- interaction

        public void ShowDialogue(string title, string body)
        {
            _dTitle.text = title;
            _dBody.text = body;
            _dialoguePanel.SetActive(true);

            // A panel that cannot hold its own text puts the last line under the panel, which is the
            // most visible defect in the game because it happens in every conversation. Measure the
            // text and grow the panel instead of guessing a font size.
            var prt = _dialoguePanel.GetComponent<RectTransform>();
            if (prt != null && _dBody != null)
            {
                bool choices = _near != null && _near.Choices != null && _near.Choices.Length > 0;
                float need = _dBody.preferredHeight + 76f + 96f + (choices ? 96f : 0f);   // body + buttons + title + choice row
                float h = Mathf.Clamp(need, 300f, 660f);
                prt.sizeDelta = new Vector2(prt.sizeDelta.x, h);
                if (h >= 660f) Debug.LogWarning("[L7it] dialogue text is very long, the panel is at its ceiling: " + body.Length + " characters");
            }
            if (_readBtnGo != null) _readBtnGo.SetActive(_near != null && _near.OnRead != null);
            bool hasChoices = _near != null && _near.Choices != null && _near.Choices.Length > 0;
            if (_continueGo != null) _continueGo.SetActive(!hasChoices);
            for (int i = 0; i < _choiceBtns.Length; i++)
            {
                if (_choiceBtns[i] == null) continue;
                bool on = hasChoices && i < _near.Choices.Length;
                _choiceBtns[i].gameObject.SetActive(on);
                if (on)
                {
                    var label = _choiceBtns[i].GetComponentInChildren<Text>();
                    if (label != null) label.text = _near.Choices[i];
                }
            }
            _dialogueOpen = true;
            _promptGroup.SetActive(false);
            Time.timeScale = 0f;

            // One camera for every scene: frame whoever is speaking. It runs on unscaled time
            // because the world is paused while a line is on screen.
            if (Game.Player != null && _near != null) Game.Player.Focus(_near.transform);
        }

        public void CloseDialogue()
        {
            _dialoguePanel.SetActive(false);
            _dialogueOpen = false;
            Time.timeScale = 1f;
            if (Game.Player != null) Game.Player.Clear();
        }

        public void TogglePhoto()
        {
            if (Game.Player == null) return;
            _photo = !_photo;
            _photoPanel.SetActive(_photo);
            if (_photo)
            {
                Game.Player.EnterPhotoMode();
                _distSlider.value = Game.Player.PhotoDist;
                _rotSlider.value = Game.Player.PhotoYaw;
                _fovSlider.value = Game.Player.PhotoFov;
            }
            else
            {
                Game.Player.ExitPhotoMode();
            }
        }

        void ToggleFreeCamera()
        {
            if (Game.Player == null) return;
            Game.Player.FreeCamera = !Game.Player.FreeCamera;
            if (Game.Player.FreeCamera) Game.Player.FreePos = Game.Player.Cam.transform.position;
        }

        void ToggleUi()
        {
            _uiHidden = !_uiHidden;
            _hudGroup.SetActive(!_uiHidden);
            // The photo panel is not inside the HUD group, so hiding the HUD left it up and the
            // button looked broken. Hide it too, and say how to come back, because the button that
            // would bring the interface back is on the panel that just went away.
            if (_photoPanel != null) _photoPanel.SetActive(!_uiHidden && _photo);
            if (_uiHidden) Toast("H pour revenir");
        }

        void Interact()
        {
            if (_near == null || _dialogueOpen) return;
            ShowDialogue(_near.Title, _near.Body);
        }

        // ---------------------------------------------------------------- loop

        void Update()
        {
            // The money label was built once and never refreshed: the player spent money and the
            // number never moved. One form, DH, and it now follows the state.
            if (_moneyText != null && Game.State != null && !Mathf.Approximately(Game.State.flous, _moneyShown))
            {
                _moneyShown = Game.State.flous;
                _moneyText.text = _moneyShown.ToString("0.##") + " DH";
            }

            if (Game.Player == null) return;

            var move = Vector2.zero;
            bool run = false;
            var look = Vector2.zero;

            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.Z)) move.y += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) move.y -= 1f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.Q)) move.x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) move.x += 1f;
            if (move.sqrMagnitude > 1f) move.Normalize();
            run = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

            if (Input.GetKeyDown(KeyCode.F)) TogglePhoto();
            if (Input.GetKeyDown(KeyCode.E)) Interact();
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (CastSheet.IsOpen) CastSheet.Hide();
                else if (_dialogueOpen) CloseDialogue();
                else if (_photo) TogglePhoto();
                else if (_options != null) _options.Toggle();
            }
            if (Input.GetKeyDown(KeyCode.H)) ToggleUi();
            if (_photo)
            {
                if (Input.GetKey(KeyCode.LeftBracket)) _fovSlider.value -= 30f * Time.unscaledDeltaTime;
                if (Input.GetKey(KeyCode.RightBracket)) _fovSlider.value += 30f * Time.unscaledDeltaTime;
                if (Input.GetKey(KeyCode.Comma)) _distSlider.value -= 6f * Time.unscaledDeltaTime;
                if (Input.GetKey(KeyCode.Period)) _distSlider.value += 6f * Time.unscaledDeltaTime;
            }

            if (Input.GetMouseButton(1))
                look += new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 3.2f;

            HandleTouches(ref move, ref look, ref run);

            if (_runBtn != null && _runBtn.Held) run = true;

            if (_dialogueOpen)
            {
                // The game is for a phone, but a choice must answer a key too: 1 to 4 pick, and the
                // mouse keeps working.
                if (_near != null && _near.Choices != null && _near.Choices.Length > 0)
                {
                    for (int i = 0; i < _near.Choices.Length && i < 4; i++)
                        if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i))) { PickChoice(i); return; }
                }
                Game.Player.Tick(Vector2.zero, false, Vector2.zero, Time.unscaledDeltaTime);
                return;
            }

            Game.Player.Tick(move, run, look, Time.deltaTime);
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.deltaTime;
                if (_toastTimer <= 0f) _toast.transform.parent.gameObject.SetActive(false);
            }
            UpdateNearby();

            // Capture and debug: 1, 2, 3 jump to the three beats of day 1.
            if (Input.GetKeyDown(KeyCode.Alpha1)) Warp(World.BeatMatin, World.BeatMatinYaw);
            if (Input.GetKeyDown(KeyCode.Alpha2)) Warp(World.BeatApresMidi);
            if (Input.GetKeyDown(KeyCode.Alpha3)) Warp(World.BeatSoir);
            if (Input.GetKeyDown(KeyCode.F10)) CastSheet.Toggle();
            if (_dayText != null && Game.State != null)
            {
                string beat = Game.State.phase == 0 ? "Matin — le centre" : Game.State.phase == 1 ? "Apres-midi — la rue" : "Soir — le biro";
                _dayText.text = "Jour " + Game.State.day + "  ·  " + beat;
            }
            UpdateMinimap();
        }

        void HandleTouches(ref Vector2 move, ref Vector2 look, ref bool run)
        {
            float joystickRange = Screen.height * 0.11f;
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.touches[i];
                bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(t.fingerId);

                if (t.phase == TouchPhase.Began)
                {
                    if (t.position.x < Screen.width * 0.45f && !overUi && _joyFinger < 0)
                    {
                        _joyFinger = t.fingerId;
                        _joyActive = true;
                        _joyOrigin = t.position;
                        _joyGroup.SetActive(true);
                        var rt = (RectTransform)_joyGroup.transform;
                        rt.position = new Vector3(t.position.x, t.position.y, 0f);
                    }
                    else if (_lookFinger < 0 && !overUi)
                    {
                        _lookFinger = t.fingerId;
                        _lookPrev = t.position;
                    }
                }
                else if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                {
                    if (t.fingerId == _joyFinger)
                    {
                        var d = (t.position - _joyOrigin) / joystickRange;
                        move = Vector2.ClampMagnitude(d, 1f);
                        _joyKnob.anchoredPosition = Vector2.ClampMagnitude(d, 1f) * joystickRange * 0.5f;
                        MoveInput = move;
                    }
                    else if (t.fingerId == _lookFinger)
                    {
                        look += (t.position - _lookPrev) * 0.11f;
                        _lookPrev = t.position;
                    }
                }
                else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    if (t.fingerId == _joyFinger)
                    {
                        _joyFinger = -1;
                        _joyActive = false;
                        _joyGroup.SetActive(false);
                        MoveInput = Vector2.zero;
                    }
                    if (t.fingerId == _lookFinger) _lookFinger = -1;
                }
            }
        }

        void UpdateNearby()
        {
            Interactable best = null;
            float bestD = float.MaxValue;
            var p = Game.Player.transform.position;
            for (int i = 0; i < Game.Interactables.Count; i++)
            {
                var it = Game.Interactables[i];
                if (it == null) continue;
                float d = Vector3.Distance(p, it.transform.position);
                if (d < it.Radius && d < bestD) { bestD = d; best = it; }
            }
            _near = best;

            if (best != null && !_photo)
            {
                _promptGroup.SetActive(true);
                _promptText.text = best.OnRead != null
                    ? "E   Lire « " + best.Title + " » a voix haute"
                    : "E   Regarder « " + best.Title + " »";
            }
            else
            {
                _promptGroup.SetActive(false);
            }
        }

        void UpdateMinimap()
        {
            if (_miniCam == null || Game.Player == null) return;
            var p = Game.Player.transform.position;
            _miniCam.transform.position = new Vector3(p.x, 62f, p.z);
        }
    }
}
