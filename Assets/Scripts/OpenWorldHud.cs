using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace L7it
{
    // The three things that turn a street into an open world: a map with a marker on it,
    // a shape over the head of the person you must talk to, and one sentence in the corner.
    // It reads Places.cs and the player's transform. It does not read the dialogue system.
    public class OpenWorldHud : MonoBehaviour
    {
        public static OpenWorldHud I;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            var go = new GameObject("OpenWorldHud");
            go.AddComponent<OpenWorldHud>();
        }

        public const float MarkerRange = 30f;   // the marker is visible from thirty metres

        Camera _mapCam;
        RectTransform _map;
        Image[] _dots;
        Image _playerDot;
        Image _waypoint;
        Text _distance;
        Text _objective;

        Transform _marker;      // the world diamond above the mission giver
        Vector3 _markerBase;
        float _bob;

        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            Build();
        }

        void Start()
        {
            StartCoroutine(AttachMarker());
        }

        void Build()
        {
            UiKit.EnsureEventSystem();
            var canvas = UiKit.NewCanvas("OpenWorldCanvas", 22);

            // The map sits exactly over the camera minimap that Hud already draws, and covers it.
            var frame = UiKit.Panel(canvas.transform, "mapframe", new Vector2(0f, 0f), new Vector2(0f, 0f),
                                    new Vector2(26f, 26f), new Vector2(216f, 216f), new Color(0f, 0f, 0f, 0f), true);
            _map = UiKit.Panel(frame, "map", new Vector2(0f, 0f), new Vector2(0f, 0f),
                               new Vector2(5f, 5f), new Vector2(206f, 206f), new Color(0f, 0f, 0f, 0.12f), true);

            _dots = new Image[Places.All.Count];
            for (int i = 0; i < Places.All.Count; i++)
            {
                var d = UiKit.Panel(_map, "dot-" + Places.All[i].id, new Vector2(0f, 0f), new Vector2(0.5f, 0.5f),
                                    Vector2.zero, new Vector2(9f, 9f), new Color(0.88f, 0.87f, 0.82f, 0.95f), false);
                _dots[i] = d.GetComponent<Image>();
            }

            var wp = UiKit.Panel(_map, "waypoint", new Vector2(0f, 0f), new Vector2(0.5f, 0.5f),
                                 Vector2.zero, new Vector2(15f, 15f), new Color(0.98f, 0.80f, 0.32f, 1f), false);
            _waypoint = wp.GetComponent<Image>();
            wp.localRotation = Quaternion.Euler(0f, 0f, 45f);

            var pl = UiKit.Panel(_map, "player", new Vector2(0f, 0f), new Vector2(0.5f, 0.5f),
                                 Vector2.zero, new Vector2(11f, 11f), new Color(0.95f, 0.95f, 0.95f, 1f), false);
            _playerDot = pl.GetComponent<Image>();

            _distance = UiKit.Label(canvas.transform, "", 22, new Color(0.98f, 0.80f, 0.32f), TextAnchor.LowerLeft, FontStyle.Bold);
            _distance.rectTransform.anchorMin = new Vector2(0f, 0f);
            _distance.rectTransform.anchorMax = new Vector2(0f, 0f);
            _distance.rectTransform.anchoredPosition = new Vector2(30f, 250f);
            _distance.rectTransform.sizeDelta = new Vector2(360f, 30f);

            _objective = UiKit.Label(canvas.transform, "", 26, new Color(0.96f, 0.95f, 0.90f), TextAnchor.UpperCenter);
            _objective.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            _objective.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            _objective.rectTransform.anchoredPosition = new Vector2(0f, -34f);
            _objective.rectTransform.sizeDelta = new Vector2(900f, 40f);
        }

        IEnumerator AttachMarker()
        {
            // The cast spawns in the first frames. Wait for Fatima, then hang the diamond on her.
            GameObject fatima = null;
            for (int i = 0; i < 120 && fatima == null; i++)
            {
                fatima = GameObject.Find("Cast_fatima");
                if (fatima == null) yield return null;
            }
            if (fatima == null)
            {
                Debug.LogWarning("[L7it] open world: no Cast_fatima, no marker");
                yield break;
            }

            var go = new GameObject("MissionMarker");
            go.transform.SetParent(fatima.transform, false);
            _markerBase = new Vector3(0f, 2.15f, 0f);
            go.transform.localPosition = _markerBase;

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = Camera.main;
            var rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(64f, 64f);
            rt.localScale = new Vector3(0.006f, 0.006f, 0.006f);

            var img = new GameObject("diamond").AddComponent<Image>();
            img.transform.SetParent(go.transform, false);
            var irt = img.GetComponent<RectTransform>();
            irt.anchorMin = new Vector2(0.5f, 0.5f);
            irt.anchorMax = new Vector2(0.5f, 0.5f);
            irt.sizeDelta = new Vector2(44f, 44f);
            irt.anchoredPosition = Vector2.zero;
            irt.localRotation = Quaternion.Euler(0f, 0f, 45f);
            img.color = new Color(0.98f, 0.80f, 0.32f, 0.95f);
            img.raycastTarget = false;

            _marker = go.transform;
            Debug.Log("[L7it] open world: mission marker over Fatima");
        }

        void LateUpdate()
        {
            if (Game.Player == null) return;
            var pp = Game.Player.transform.position;

            if (_mapCam == null)
            {
                var camGo = GameObject.Find("MinimapCam");
                if (camGo != null) _mapCam = camGo.GetComponent<Camera>();
            }

            Place obj = Places.Objective;
            float objDist = obj != null ? Vector3.Distance(pp, obj.pos) : 0f;

            if (_objective != null) _objective.text = Places.ObjectiveLine;
            if (_distance != null)
                _distance.text = obj == null ? "" : obj.label + " · " + Mathf.RoundToInt(objDist) + " m";

            // The map: every place that is in the camera's view becomes a dot.
            for (int i = 0; i < Places.All.Count; i++)
            {
                if (_dots[i] == null) continue;
                bool show = false;
                Vector2 at = Vector2.zero;
                if (_mapCam != null)
                {
                    var vp = _mapCam.WorldToViewportPoint(Places.All[i].pos);
                    if (vp.z > 0f && vp.x >= 0f && vp.x <= 1f && vp.y >= 0f && vp.y <= 1f)
                    {
                        show = true;
                        at = new Vector2(vp.x * 206f, vp.y * 206f);
                    }
                }
                _dots[i].gameObject.SetActive(show);
                if (show) ((RectTransform)_dots[i].transform).anchoredPosition = at;
            }

            // The player, on the map, pointing where he looks.
            if (_playerDot != null)
            {
                if (_mapCam != null)
                {
                    var vp = _mapCam.WorldToViewportPoint(pp);
                    ((RectTransform)_playerDot.transform).anchoredPosition = new Vector2(vp.x * 206f, vp.y * 206f);
                    _playerDot.transform.localRotation = Quaternion.Euler(0f, 0f, -Game.Player.Yaw);
                }
            }

            // The waypoint: clamped to the edge of the map when it is off it, so it always points.
            if (_waypoint != null && obj != null && _mapCam != null)
            {
                var vp = _mapCam.WorldToViewportPoint(obj.pos);
                float x = vp.x, y = vp.y;
                bool outside = vp.z <= 0f || x < 0f || x > 1f || y < 0f || y > 1f;
                if (outside)
                {
                    Vector2 dir = new Vector2(x - 0.5f, y - 0.5f);
                    if (dir.sqrMagnitude < 0.0001f) dir = Vector2.up;
                    dir.Normalize();
                    float m = Mathf.Max(Mathf.Abs(dir.x), Mathf.Abs(dir.y));
                    dir /= m;
                    x = 0.5f + dir.x * 0.46f;
                    y = 0.5f + dir.y * 0.46f;
                }
                ((RectTransform)_waypoint.transform).anchoredPosition = new Vector2(x * 206f, y * 206f);
                _waypoint.color = new Color(0.98f, 0.80f, 0.32f, outside ? 0.55f : 1f);
            }

            // The diamond over the head: bobbing, facing the camera, gone beyond thirty metres.
            if (_marker != null)
            {
                float d = Vector3.Distance(pp, _marker.position);
                bool near = d <= MarkerRange;
                _marker.gameObject.SetActive(near);
                if (near)
                {
                    _bob += Time.deltaTime;
                    _marker.localPosition = _markerBase + new Vector3(0f, Mathf.Sin(_bob * 2.2f) * 0.08f, 0f);
                    if (Camera.main != null)
                        _marker.rotation = Quaternion.LookRotation(_marker.position - Camera.main.transform.position);
                }
            }
        }
    }
}
