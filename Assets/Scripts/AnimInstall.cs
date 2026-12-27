using UnityEngine;

namespace L7it
{
    // Puts the animation rig on every character that spawns - the cast, the crowd, the player - so
    // no spawner has to remember, and prints the build-time animation report into the capture log
    // once, so the clip list travels out of the browser instead of being guessed at.
    public class AnimInstall : MonoBehaviour
    {
        float _tick;
        int _scans;
        bool _reported;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var go = new GameObject("AnimInstall");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<AnimInstall>();
        }

        void Update()
        {
            _tick += Time.deltaTime;
            if (_tick < 0.5f) return;
            _tick = 0f;

            if (!_reported)
            {
                _reported = true;
                PrintReport();
            }

            if (_scans++ > 120) { Destroy(gameObject); return; }   // a minute covers every spawn

#if UNITY_2022_2_OR_NEWER
            var anims = Object.FindObjectsByType<Animator>(FindObjectsSortMode.None);
#else
            var anims = Object.FindObjectsOfType<Animator>();
#endif
            for (int i = 0; i < anims.Length; i++)
            {
                var a = anims[i];
                if (a == null) continue;
                if (a.GetComponent<FootIK>() == null) a.gameObject.AddComponent<FootIK>();
                if (a.GetComponent<StrideMatch>() == null) a.gameObject.AddComponent<StrideMatch>();
                if (a.GetComponent<FaceRig>() == null) a.gameObject.AddComponent<FaceRig>();
                if (a.GetComponent<IdleLife>() == null) a.gameObject.AddComponent<IdleLife>();
                if (a.GetComponent<ScriptedBeat>() == null) a.gameObject.AddComponent<ScriptedBeat>();
                if (a.GetComponent<HandIK>() == null) a.gameObject.AddComponent<HandIK>();
            }
        }

        void PrintReport()
        {
            var txt = Resources.Load<TextAsset>("animreport");
            if (txt == null) { Debug.Log("[L7it] animreport missing"); return; }
            var lines = txt.text.Split('\n');
            for (int i = 0; i < lines.Length && i < 90; i++)
            {
                var line = lines[i].Trim();
                if (line.Length > 0) Debug.Log("[animreport] " + line);
            }
        }
    }
}
