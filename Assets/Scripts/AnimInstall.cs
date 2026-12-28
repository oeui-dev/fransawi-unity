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
            // The build writes the animation inventory into AnimReportData as plain data. It cannot
            // come from an editor log: console.txt is the player log, and an editor Debug.Log never
            // reaches it. An empty array is logged as such, so the absence is visible, not silent.
            var lines = AnimReportData.Lines;
            if (lines == null || lines.Length == 0)
            {
                Debug.Log("[L7it] animreport inventory empty - AnimReportData has no lines");
                return;
            }
            for (int i = 0; i < lines.Length && i < 120; i++)
            {
                if (lines[i] != null && lines[i].Length > 0) Debug.Log("[animreport] " + lines[i]);
            }
        }
    }
}
