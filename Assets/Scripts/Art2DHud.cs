using UnityEngine;
using UnityEngine.UI;

namespace L7it
{
    // The HUD was built out of flat colour panels. This puts a face on the three that
    // carry the most weight: the prompt, the money chip and the run button.
    public static class Art2DHud
    {
        public static int Skin()
        {
            if (Game.Hud == null) return Art2D.Say("hud", 0, "no HUD object");
            Transform root = Game.Hud.transform;

            var pill = SpriteFor("HUD/hud_prompt");
            var run = SpriteFor("HUD/hud_run");
            var frame = SpriteFor("HUD/hud_mapframe");
            var coin = SpriteFor("HUD/hud_coin");

            int n = 0;
            n += Apply(root, "prompt", pill);
            n += Apply(root, "money", pill);
            n += Apply(root, "hold_COURIR", run);
            n += Apply(root, "btn_PHOTO", pill);
            n += Apply(root, "mapframe", frame);

            if (coin != null)
            {
                foreach (var img in root.GetComponentsInChildren<Image>(true))
                {
                    if (img.gameObject.name != "coin") continue;
                    img.sprite = coin;
                    img.type = Image.Type.Simple;
                    img.color = Color.white;
                    img.rectTransform.localRotation = Quaternion.identity;
                    img.rectTransform.sizeDelta = new Vector2(34f, 34f);
                    n++;
                }
            }
            return Art2D.Say("hud", n, "images re-skinned: prompt, money, run, photo, map, coin");
        }

        static Sprite SpriteFor(string path)
        {
            var t = Art2D.Tex(path);
            if (t == null) return null;
            t.wrapMode = TextureWrapMode.Clamp;
            return UnityEngine.Sprite.Create(t, new Rect(0f, 0f, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
        }

        static int Apply(Transform root, string name, Sprite s)
        {
            if (s == null) return 0;
            int n = 0;
            foreach (var img in root.GetComponentsInChildren<Image>(true))
            {
                if (img.gameObject.name != name) continue;
                img.sprite = s;
                img.type = Image.Type.Simple;
                img.color = Color.white;
                n++;
            }
            return n;
        }
    }

    // Capture views: ?artshot=<name> drops the player in front of one piece of the art so a
    // frame of it can be taken from the real build. Never active in normal play.
    public static class Art2DShot
    {
        public static void Apply(Vector3 cafe, Vector3 boulangerie, Vector3 pharmacie, Vector3 posterWall)
        {
            string url = Application.absoluteURL;
            if (string.IsNullOrEmpty(url)) return;
            int i = url.IndexOf("artshot=");
            if (i < 0) return;
            string key = url.Substring(i + 8);
            int amp = key.IndexOf('&');
            if (amp >= 0) key = key.Substring(0, amp);

            Vector3 target;
            if (key == "cafe" && cafe != Vector3.zero) target = cafe;
            else if (key == "boulangerie" && boulangerie != Vector3.zero) target = boulangerie;
            else if (key == "pharmacie" && pharmacie != Vector3.zero) target = pharmacie;
            else if (key == "posters" && posterWall != Vector3.zero) target = posterWall;
            else
            {
                Debug.LogWarning("[Art2D] artshot " + key + ": no target in the scene, skipping");
                return;
            }

            var p = Game.Player;
            if (p == null) return;
            if (Game.Hud != null) Game.Hud.gameObject.SetActive(false);
            if (p.Body != null) p.Body.gameObject.SetActive(false);

            Vector3 stand;
            if (key == "posters") stand = new Vector3(0.4f, 1.55f, World.ZMin + 5.6f);
            else
            {
                // eye height, and far enough back that the whole board is in frame: a shot that
                // cannot see the thing it is named after is worse than no shot
                float side = target.x >= 0f ? 1f : -1f;
                stand = new Vector3(side * (World.FacadeX - 4.2f), 1.55f, target.z + 3.2f);
            }

            Vector3 aim = target;
            if (key == "cafe") aim = new Vector3(target.x, 2.25f, target.z);
            Vector3 dir = aim - new Vector3(stand.x, 1.65f, stand.z);
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(aim.y - 1.65f, new Vector2(dir.x, dir.z).magnitude) * Mathf.Rad2Deg;

            p.transform.position = stand;
            p.Yaw = yaw;
            p.Pitch = Mathf.Clamp(pitch, -25f, 20f);
            p.Dist = 0.4f;
            Debug.Log("[Art2D] artshot " + key + " from " + stand.x.ToString("0.0") + "," + stand.z.ToString("0.0")
                + " yaw " + yaw.ToString("0"));
        }
    }
}
