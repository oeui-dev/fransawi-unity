using System.Collections.Generic;
using UnityEngine;

namespace L7it
{
    // The cast sheet: every look in the roster, one image, same light, same three-quarter
    // turn, each labelled, so the modular parts can be compared side by side. Built far from
    // the street so nothing of the world shows behind them.
    public static class CastSheet
    {
        public static bool Built;
        static GameObject _root;

        public static bool IsOpen { get { return _root != null && _root.activeSelf; } }

        // It opens by accident and must close by itself: a diagnostic that traps the player is a
        // soft-lock, and this one sits on a key a hand can find in the first minute.
        public static void Hide()
        {
            if (_root != null) _root.SetActive(false);
            if (Game.Player != null)
            {
                Game.Player.PhotoMode = false;
                Game.Player.FreeCamera = false;
                Game.Player.Clear();
            }
            if (Game.Hud != null) Game.Hud.gameObject.SetActive(true);
            Debug.Log("[L7it] cast sheet hidden");
        }

        public static void Toggle()
        {
            if (IsOpen) Hide();
            else Show();
        }

        public static void Show()
        {
            if (Game.Player == null) return;
            var origin = new Vector3(0f, 400f, 0f);
            if (!Built) Build(origin);
            Built = true;

            var cam = Game.Player.Cam;
            if (cam == null) return;
            // Freeze the camera on the grid: photo mode with the free camera, placed once.
            Game.Player.PhotoMode = true;
            Game.Player.FreeCamera = true;
            Game.Player.FreezeCamera(origin + new Vector3(0f, 2.5f, 14.2f), origin + new Vector3(0f, 1.05f, -1.2f), 36f);
            if (Game.Hud != null) Game.Hud.gameObject.SetActive(false);   // no HUD in the sheet
            if (_root != null) _root.SetActive(true);
            // Say both numbers: the sheet draws bodies, the data holds records, and the difference
            // has already cost one false alarm tonight.
            Debug.Log("[L7it] cast sheet shown, looks=" + Cast3D.Roster.Length + " records=" + Cast.All.Count);
        }

        static void Build(Vector3 o)
        {
            var root = new GameObject("CastSheetRoot");
            _root = root;
            root.transform.position = o;

            // neutral floor and backdrop, so nothing of the street reads behind the heads
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            var fc = floor.GetComponent<Collider>(); if (fc != null) Object.Destroy(fc);
            floor.name = "castsheet_floor";
            floor.transform.SetParent(root.transform, true);
            floor.transform.position = o + new Vector3(0f, -0.02f, 0f);
            floor.transform.localScale = new Vector3(2.8f, 1f, 2.4f);
            var fr = floor.GetComponent<Renderer>();
            if (fr != null) fr.sharedMaterial = Mats.Flat("CastFloor", new Color(0.22f, 0.23f, 0.25f), 0.1f, 0f);

            var back = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var bc = back.GetComponent<Collider>(); if (bc != null) Object.Destroy(bc);
            back.name = "castsheet_back";
            back.transform.SetParent(root.transform, true);
            back.transform.position = o + new Vector3(0f, 2.8f, -7.8f);
            back.transform.localScale = new Vector3(30f, 10f, 0.1f);
            var br = back.GetComponent<Renderer>();
            if (br != null) br.sharedMaterial = Mats.Flat("CastBack", new Color(0.16f, 0.17f, 0.19f), 0.05f, 0f);

            var lightGo = new GameObject("castsheet_light");
            lightGo.transform.SetParent(root.transform, true);
            lightGo.transform.position = o + new Vector3(2.2f, 3.4f, 3.2f);
            lightGo.transform.rotation = Quaternion.Euler(48f, -28f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            light.color = new Color(1f, 0.97f, 0.92f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.46f, 0.50f);

            // the roster: men first with Oued at the head, women after with Salma at the head
            var men = new List<Look>();
            var women = new List<Look>();
            for (int i = 0; i < Cast3D.Roster.Length; i++)
            {
                var look = Cast3D.Roster[i];
                bool isWoman = look.id == "salma" || look.id == "lina" || look.id == "fatima"
                            || look.id == "nadia" || look.id == "amina" || look.id == "zineb";
                if (isWoman) women.Add(look); else men.Add(look);
            }
            men.Sort((a, b) => a.id == "oued" ? -1 : b.id == "oued" ? 1 : 0);
            women.Sort((a, b) => a.id == "salma" ? -1 : b.id == "salma" ? 1 : 0);

            const float gap = 1.30f;
            int perRow = 8;   // all eight men in one row, so no name sits behind another
            for (int i = 0; i < men.Count; i++)
            {
                int row = i / perRow, col = i % perRow;
                int inRow = Mathf.Min(perRow, men.Count - row * perRow);
                float x = (col - (inRow - 1) * 0.5f) * gap;
                var p = o + new Vector3(x, 0f, -row * 3.0f);
                var go = Cast3D.Spawn(men[i], p, 22f);
                if (i == 0) Diag(root.transform, o, go);
                Label(root.transform, men[i].id, p + new Vector3(0f, 2.2f, 0f), i == 0);
            }
            for (int i = 0; i < women.Count; i++)
            {
                int inRow = women.Count;
                float x = (i - (inRow - 1) * 0.5f) * gap;
                var p = o + new Vector3(x, 0f, -3.2f);
                Cast3D.Spawn(women[i], p, 22f);
                Label(root.transform, women[i].id, p + new Vector3(0f, 2.75f, 0f), i == 0);
            }
        }

        // The frame has to carry the numbers: if a character is in the wrong place, the reason
        // should be readable in the screenshot instead of guessed at from pixels. Drawn as a
        // screen overlay so it cannot fall outside the camera's frame.
        static void Diag(Transform parent, Vector3 o, GameObject first)
        {
            var go = new GameObject("castsheet_diag");
            go.transform.SetParent(parent, true);
            var d = go.AddComponent<CastDiag>();
            d.Plant = first != null ? first.GetComponent<FootPlant>() : null;
            d.RootY = first != null ? first.transform.position.y : 0f;
            d.FloorY = o.y - 0.02f;
            d.Model = first != null ? first.name : "none";
            d.First = first;
        }

        static void Label(Transform parent, string text, Vector3 worldPos, bool highlight)
        {
            var font = Resources.Load<Font>("Fonts/Main");
            var go = new GameObject("label_" + text);
            go.transform.SetParent(parent, true);
            go.transform.position = worldPos;
            // One label only. Two back-to-back copies showed the mirrored one through the
            // other, which is what made the sheet unreadable. 180 degrees reads correctly
            // from this camera; zero degrees is the mirrored one.
            go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            if (font != null) { tm.font = font; go.GetComponent<MeshRenderer>().sharedMaterial = font.material; }
            tm.fontSize = 72;
            tm.characterSize = 0.026f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = highlight ? new Color(0.98f, 0.80f, 0.32f) : new Color(0.94f, 0.94f, 0.92f);
        }
    }

    // Keeps the diagnostic line current once the characters have been planted.
    public class CastDiag : MonoBehaviour
    {
        public FootPlant Plant;
        public float RootY;
        public float FloorY;
        public string Model;
        public GameObject First;

        void OnGUI()
        {
            string text = "CAST SHEET DIAGNOSTIC\n"
                + "model " + Model + "   rootY " + RootY.ToString("0.000") + "   floorY " + FloorY.ToString("0.000");
            if (Plant == null) text += "\nno footplant component";
            else text += "\nminY " + Plant.LastMin.ToString("0.000")
                + "   h " + Plant.LastHeight.ToString("0.000")
                + "   scale " + Plant.LastScale.ToString("0.000")
                + "\nverts " + Plant.LastVerts + "   renderers " + Plant.LastRenderers
                + "   drop " + Plant.LastDrop.ToString("0.000")
                + "   done " + Plant.Done + "   " + Plant.Note;

            if (First != null)
            {
                var an = First.GetComponent<Animator>();
                if (an == null) text += "\nanimator NONE";
                else
                {
                    var ctrl = an.runtimeAnimatorController;
                    text += "\nanim ctrl " + (ctrl != null ? ctrl.name : "NULL")
                        + "   avatar " + (an.avatar != null)
                        + "   human " + (an.avatar != null && an.avatar.isHuman)
                        + "   clips " + (ctrl != null && ctrl.animationClips != null ? ctrl.animationClips.Length : -1);
                    if (ctrl != null && ctrl.animationClips != null && ctrl.animationClips.Length > 0)
                    {
                        var c0 = ctrl.animationClips[0];
                        text += "   clip0 " + c0.name + " len " + c0.length.ToString("0.00") + " empty " + c0.empty;
                    }
                    var st = an.GetCurrentAnimatorStateInfo(0);
                    text += "\nstate " + st.fullPathHash + " t " + st.normalizedTime.ToString("0.00");
                }
            }

            GUI.Box(new Rect(10f, 10f, 620f, 108f), "");
            var style = new GUIStyle(GUI.skin.label);
            style.fontSize = 18;
            style.normal.textColor = new Color(1f, 0.85f, 0.35f);
            GUI.Label(new Rect(18f, 18f, 900f, 120f), text, style);
        }
    }
}
