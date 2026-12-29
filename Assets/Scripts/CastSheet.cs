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

        // Hud.cs drives the sheet with IsOpen / Hide / Toggle (F10). This class only ever had
        // Show / ShowClose / ShowRoster, which is what a fork from an older street3d snapshot
        // looks like: the HUD grew a toggle after I forked and my copy never learned about it.
        public static bool IsOpen { get; private set; }

        public static void Hide()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (Game.Player != null) { Game.Player.PhotoMode = false; Game.Player.FreeCamera = false; }
            if (Game.Hud != null) Game.Hud.gameObject.SetActive(true);
            Debug.Log("[L7it] cast sheet hidden");
        }

        public static void Toggle()
        {
            if (IsOpen) { Hide(); return; }
            Show();
        }

        // The six the brief names, in one row, so two shots a week apart can be held side by side.
        static readonly string[] Lineup = { "oued", "salma", "larbi", "fatima", "bennis", "hassan" };
        public static bool LineupBuilt;

        public static void Show() { ShowLineup(); }

        public static void ShowLineup()
        {
            if (Game.Player == null) return;
            var origin = new Vector3(0f, 400f, 0f);
            if (!LineupBuilt) BuildLineup(origin);
            LineupBuilt = true;

            var cam = Game.Player.Cam;
            if (cam == null) return;
            Game.Player.PhotoMode = true;
            Game.Player.FreeCamera = true;
            Game.Player.FreezeCamera(origin + new Vector3(0f, 1.58f, 7.4f), origin + new Vector3(0f, 1.02f, 0f), 34f);
            if (Game.Hud != null) Game.Hud.gameObject.SetActive(false);
            IsOpen = true;
            // The capture reads this line to prove the camera is where the lineup is. Build 21
            // built and showed the lineup, then photographed it from y = 1.58 - a street camera -
            // because PlayerRig does not tick while the lineup is up, so no [L7it] cam line ever
            // described this camera and the harness inherited the previous plate's. The lineup
            // stages at y = 400 and a camera below y = 100 cannot contain it, so this plate asserts
            // on this number instead of being exempt from the rule that caught everything else.
            Debug.Log("[L7it] castsheet cam pos=" + cam.transform.position.ToString("F3")
                      + " fov=" + cam.fieldOfView.ToString("F1")
                      + " lineup=" + Lineup.Length + " staged=400");
            Debug.Log("[L7it] lineup shown, six=" + Lineup.Length);
            // Name whatever floats above this lineup. One frame later, so the rays are cast through
            // the camera the sheet just set rather than the street one.
            if (Game.Player != null) Game.Player.ProbeSheetBandNextFrame();
        }

        static void BuildLineup(Vector3 o)
        {
            var root = new GameObject("CastLineupRoot");
            root.transform.position = o;
            Stage(root.transform, o);

            const float gap = 0.92f;
            float left = -gap * (Lineup.Length - 1) * 0.5f;
            for (int i = 0; i < Lineup.Length; i++)
            {
                var look = Cast3D.Get(Lineup[i]);
                if (look == null) { Debug.LogWarning("[L7it] lineup: no look " + Lineup[i]); continue; }
                var p = o + new Vector3(left + gap * i, 0f, 0f);
                Cast3D.Spawn(look, p, 0f);
                Label(root.transform, look.id, p + new Vector3(0f, 2.04f, 0f), i == 0);
            }
            Debug.Log("[L7it] lineup built, gap=" + gap);
        }

        // Three heads, close, so a face can actually be judged. Fourteen people across one frame
        // at fourteen metres says nothing about whether a face reads.
        public static bool CloseBuilt;

        public static void ShowClose() { ShowCloseAt(0f); }

        // The same plate from three-quarters: a hijab that reads from the front can still be a
        // cone from the side, and a face is judged from both.
        public static void ShowClose3Q() { ShowCloseAt(38f); }

        static void ShowCloseAt(float yawDeg)
        {
            if (Game.Player == null) return;
            var origin = new Vector3(0f, 400f, 60f);
            if (!CloseBuilt) BuildClose(origin);
            CloseBuilt = true;
            // A close plate is not the place to photograph a painted fallback: at three metres it
            // reads as a costume failure rather than a missing mesh. If any of the three is not in
            // real geometry, leave the camera where it is and say so in the log.
            if (!AllClothed()) { Debug.Log("[L7it] close plate skipped: garments are not on"); return; }

            var cam = Game.Player.Cam;
            if (cam == null) return;
            Game.Player.PhotoMode = true;
            Game.Player.FreeCamera = true;
            float a = yawDeg * Mathf.Deg2Rad;
            var camPos = origin + new Vector3(Mathf.Sin(a) * 2.35f, 1.55f, Mathf.Cos(a) * 2.35f);
            Game.Player.FreezeCamera(camPos + new Vector3(0f, 0.1f, 0f), origin + new Vector3(0f, 1.42f, -0.45f), 38f);
            if (Game.Hud != null) Game.Hud.gameObject.SetActive(false);
            IsOpen = true;
            Debug.Log("[L7it] close cast plate shown");
        }

        // The whole cast on one stage: thirteen people, because six of the scenes' characters
        // were carried in the data and not in the build. Height, build and palette have to do the
        // work at this distance, so the labels are there to name a mistake, not to hide it.
        public static bool RosterBuilt;

        public static void ShowRoster()
        {
            if (Game.Player == null) return;
            var origin = new Vector3(0f, 400f, 60f);
            if (!RosterBuilt) BuildRoster(origin);
            RosterBuilt = true;
            if (!AllClothed()) { Debug.Log("[L7it] roster plate skipped: garments are not on"); return; }
            var cam = Game.Player.Cam;
            if (cam == null) return;
            Game.Player.PhotoMode = true;
            Game.Player.FreeCamera = true;
            Game.Player.FreezeCamera(origin + new Vector3(0f, 1.55f, RosterCamDist), origin + new Vector3(0f, 1.15f, -0.60f), 42f);
            if (Game.Hud != null) Game.Hud.gameObject.SetActive(false);
            IsOpen = true;
            Debug.Log("[L7it] roster plate shown, count=" + Cast3D.Roster.Length);
        }

        // Rows are spaced in angle, not on the floor: a back row at the same floor spacing lands
        // behind the front row's heads, because the perspective shrinks it toward the centre. Each
        // row's spacing is multiplied by its own distance to the camera, and the back row is
        // shifted half a slot so every head sits in a gap. The back row also stands one step up.
        const float RosterCamDist = 5.7f;
        const float RosterBase = 0.92f;
        const float RosterRowGap = 0.95f;
        const float RosterRiser = 0.15f;

        static void BuildRoster(Vector3 o)
        {
            var root = new GameObject("CastRosterRoot");
            root.transform.position = o;
            Stage(root.transform, o);

            string[][] rows =
            {
                new[] { "oued", "salma", "fatima", "karim", "hassan", "nadia", "amina" },
                new[] { "bennis", "larbi", "joundy", "omar", "mehdi", "lina", "zineb" },
            };

            // the step the back row stands on
            var step = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var sc = step.GetComponent<Collider>(); if (sc != null) Object.Destroy(sc);
            step.name = "castroster_step";
            step.transform.SetParent(root.transform, true);
            step.transform.position = o + new Vector3(0f, RosterRiser * 0.5f, -RosterRowGap - 0.1f);
            step.transform.localScale = new Vector3(RosterBase * 9f, RosterRiser, 1.2f);
            var sr = step.GetComponent<Renderer>();
            if (sr != null) sr.sharedMaterial = Mats.Flat("CastFloor", new Color(0.22f, 0.23f, 0.25f), 0.1f, 0f);

            for (int r = 0; r < rows.Length; r++)
            {
                int n = rows[r].Length;
                float dist = RosterCamDist + r * RosterRowGap;
                float spacing = RosterBase * dist / RosterCamDist;
                float xo = r == 0 ? 0f : spacing * 0.5f;     // half a slot, so heads interleave
                float y = r * RosterRiser;
                for (int i = 0; i < n; i++)
                {
                    var look = Cast3D.Get(rows[r][i]);
                    var p = o + new Vector3((i - (n - 1) * 0.5f) * spacing + xo, y, -r * RosterRowGap);
                    Cast3D.Spawn(look, p, 0f);
                    Label(root.transform, look.id, p + new Vector3(0f, r == 0 ? 2.00f : 2.26f, 0f), false);
                }
            }
            Debug.Log("[L7it] roster plate built rows=2 camDist=" + RosterCamDist + " riser=" + RosterRiser);
        }

        static bool AllClothed()
        {
            var found = Object.FindObjectsOfType<CharacterDress>();
            if (found == null || found.Length == 0) return false;
            for (int i = 0; i < found.Length; i++) if (!found[i].Clothed) return false;
            return true;
        }

        static void BuildClose(Vector3 o)
        {
            var root = new GameObject("CastCloseRoot");
            root.transform.position = o;
            Stage(root.transform, o);
            // Six of the named cast, front row and back row, so one plate can be checked for the
            // same defects across more than three people.
            // Three, in one row. Six put the back row behind the front row's heads at 2.9 m and
            // in the plate's shadow, so it photographed three silhouettes and three faces. The
            // plate exists to show faces, so it shows three faces.
            string[][] rows =
            {
                new[] { "oued", "fatima", "salma" },
            };
            for (int r = 0; r < rows.Length; r++)
            {
                for (int i = 0; i < rows[r].Length; i++)
                {
                    var look = Cast3D.Get(rows[r][i]);
                    var p = o + new Vector3((i - 1) * 0.58f, 0f, -r * 0.95f);
                    Cast3D.Spawn(look, p, 0f);
                    Label(root.transform, look.id, p + new Vector3(0f, 2.02f + (r == 1 ? 0.30f : 0f), 0f), r == 0 && i == 0);
                }
            }
        }

        // Floor, backdrop and one key light: the same stage both plates stand on.
        static void Stage(Transform parent, Vector3 o)
        {
        // Whatever ambient this scene was lit by belongs to the scene, not to the cast sheet.
        // Build 27 flipped ambientMode to Flat and left it there, so the mode changed between
        // plates inside one capture and every later probe read ambMode=Flat with no way to know
        // whether that was the cast sheet's doing or the lighting's.
        var ambModeBefore = RenderSettings.ambientMode;
        var ambLightBefore = RenderSettings.ambientLight;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            var fc = floor.GetComponent<Collider>(); if (fc != null) Object.Destroy(fc);
            floor.name = "castsheet_floor";
            floor.transform.SetParent(parent, true);
            floor.transform.position = o + new Vector3(0f, -0.02f, 0f);
            floor.transform.localScale = new Vector3(2.8f, 1f, 2.4f);
            var fr = floor.GetComponent<Renderer>();
            if (fr != null) fr.sharedMaterial = Mats.Flat("CastFloor", new Color(0.22f, 0.23f, 0.25f), 0.1f, 0f);
            Cast3D.YCheck("castsheet-floor", floor, floor.transform.position, null);

            var back = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var bc = back.GetComponent<Collider>(); if (bc != null) Object.Destroy(bc);
            back.name = "castsheet_back";
            back.transform.SetParent(parent, true);
            back.transform.position = o + new Vector3(0f, 2.8f, -7.8f);
            back.transform.localScale = new Vector3(30f, 10f, 0.1f);
            var br = back.GetComponent<Renderer>();
            if (br != null) br.sharedMaterial = Mats.Flat("CastBack", new Color(0.16f, 0.17f, 0.19f), 0.05f, 0f);

            var lightGo = new GameObject("castsheet_light");
            lightGo.transform.SetParent(parent, true);
            lightGo.transform.position = o + new Vector3(2.2f, 3.4f, 3.2f);
            lightGo.transform.rotation = Quaternion.Euler(48f, -28f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            light.color = new Color(1f, 0.97f, 0.92f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.46f, 0.50f);
        
        // Put it back at the end of the same method: the sheet is built and the scene gets its
        // own ambient back before anything else is rendered or probed.
        // The rebuild that stood here was taken out: it cost frames and the probe still read
        // sh=0.0032 with ambMode=Flat afterwards, so the probe was never this file's doing.
        // What stands here now names the mode being restored, so the log says who wrote Flat.
        Debug.Log("[L7it] castsheet restore mode=" + ambModeBefore + " light=" + ambLightBefore.r.ToString("F2"));
        RenderSettings.ambientMode = ambModeBefore;
        RenderSettings.ambientLight = ambLightBefore;
    }

        static void Build(Vector3 o)
        {
        // Whatever ambient this scene was lit by belongs to the scene, not to the cast sheet.
        // Build 27 flipped ambientMode to Flat and left it there, so the mode changed between
        // plates inside one capture and every later probe read ambMode=Flat with no way to know
        // whether that was the cast sheet's doing or the lighting's.
        var ambModeBefore = RenderSettings.ambientMode;
        var ambLightBefore = RenderSettings.ambientLight;
            var root = new GameObject("CastSheetRoot");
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
            Cast3D.YCheck("castsheet-floor", floor, floor.transform.position, null);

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
        
        // Put it back at the end of the same method: the sheet is built and the scene gets its
        // own ambient back before anything else is rendered or probed.
        // The rebuild that stood here was taken out: it cost frames and the probe still read
        // sh=0.0032 with ambMode=Flat afterwards, so the probe was never this file's doing.
        // What stands here now names the mode being restored, so the log says who wrote Flat.
        Debug.Log("[L7it] castsheet restore mode=" + ambModeBefore + " light=" + ambLightBefore.r.ToString("F2"));
        RenderSettings.ambientMode = ambModeBefore;
        RenderSettings.ambientLight = ambLightBefore;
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
            Cast3D.YCheck("castsheet-label", go, worldPos, null);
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
    // The capture script presses 9 for the cast plate and the HUD has no binding for it, so the
    // binding lives next to the plate it opens rather than in another agent's HUD.
    public class CastSheetHotkey : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            var go = new GameObject("CastSheetHotkey");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<CastSheetHotkey>();
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Alpha9))
            {
                if (CastSheet.IsOpen) CastSheet.Hide(); else CastSheet.Show();
            }
            if (Input.GetKeyDown(KeyCode.Alpha8)) CastSheet.ShowClose();
        }
    }

}
