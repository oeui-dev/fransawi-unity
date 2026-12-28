using UnityEngine;
using UnityEngine.UI;

namespace L7it
{
    // The dialogue panel was a fixed 1120x300 box with unbounded text, so a long scene
    // pushed its last line out of the panel and over the control legend. This sizes the
    // panel to what it has to hold, and keeps the buttons on the floor of it.
    public class Art2DDialogueFit : MonoBehaviour
    {
        RectTransform _panel;
        Text _body;
        float _baseBody, _basePanel;

        void Start()
        {
            if (Game.Hud == null) return;
            var all = Game.Hud.transform.GetComponentsInChildren<Transform>(true);
            Transform panel = null, body = null;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == "dialogue") panel = all[i];
                if (panel != null && body == null && all[i].name == "label")
                {
                    var t = all[i].GetComponent<Text>();
                    if (t != null && t.fontSize >= 26 && t.fontSize <= 30) body = all[i];
                }
            }
            if (panel == null)
            {
                Art2D.Say("dialogue", 0, "no dialogue panel in the HUD");
                return;
            }
            _panel = panel.GetComponent<RectTransform>();
            _basePanel = _panel.sizeDelta.y;
            if (body != null)
            {
                _body = body.GetComponent<Text>();
                _baseBody = _body.rectTransform.rect.height;
            }
            Art2D.Say("dialogue", _body != null ? 1 : 0,
                _body != null ? "panel and body found" : "panel found, no body label");
        }

        void LateUpdate()
        {
            if (_panel == null || _body == null) return;
            if (!_panel.gameObject.activeInHierarchy) return;

            float need = _body.preferredHeight;
            float bodyArea = _baseBody;
            float extra = Mathf.Max(0f, need - bodyArea);
            float h = Mathf.Clamp(_basePanel + extra + 8f, _basePanel, 760f);
            if (Mathf.Abs(_panel.sizeDelta.y - h) > 1f)
            {
                var size = _panel.sizeDelta;
                size.y = h;
                _panel.sizeDelta = size;
            }
        }
    }
}
