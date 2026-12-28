using System.Reflection;
using UnityEngine;

namespace L7it
{
    // The walls that change across the story.
    //
    // Two standing rules decide everything in this file:
    //   1. A prop's state is DERIVED from the trace log at load, never stored as its own flag.
    //      A save reloaded on day 200 shows the right wall because the traces say so, not because
    //      a separate bool happened to be written at the time.
    //   2. One scene owns one flip. Nothing else calls these.
    //
    // The state is applied through EnvArt's own methods, because the geometry is the environment
    // artist's: SetCafeSign(bool) and SetClassroomPage(bool). Until that part lands on street3d the
    // calls go through reflection and say so in the log; the derivation below does not change when
    // they become direct calls.
    //
    // Correction, 27 December: the derivation reads TRACES first and flags second, because the
    // story writes traces. [TRACE:enseigne-tombee:...] and [TRACE:bennis-defendu:...] go into
    // Game.State.traces through StoryBridge, and HasFlag alone would answer false for both - the
    // log would say applied=sign/page while the wall stayed at state 0 forever. A flag is still
    // accepted, because something else may set one later; the trace is the newer mechanism.
    public static class StoryWalls
    {
        static bool _signAsserted;
        static bool _pageAsserted;

        // 0 blank plate, 1 lettered plate, 2 the plate has fallen and the 1974 paint shows.
        public static int CafeSign(PlayerState g)
        {
            if (Seen(g, "enseigne-tombee")) return 2;
            if (Seen(g, "al-amal-ouvert")) return 1;   // scene 8 has opened
            return 0;
        }

        // false: a nail and a paler rectangle. true: the page, pinned, with « ensemble » circled.
        public static bool ClassroomPage(PlayerState g)
        {
            return Seen(g, "bennis-defendu");
        }

        // A trace or a flag, whichever the story left behind.
        static bool Seen(PlayerState g, string id)
        {
            if (g == null || string.IsNullOrEmpty(id)) return false;
            return g.HasTrace(id) || g.HasFlag(id);
        }

        // Idempotent, and safe to call at load and again after any scene.
        public static void ApplyAll(PlayerState g)
        {
            int sign = CafeSign(g);
            bool page = ClassroomPage(g);
            bool signOk = Call("SetCafeSign", sign != 0);
            bool pageOk = Call("SetClassroomPage", page);

            AssertOnce(ref _signAsserted, signOk, "SetCafeSign");
            AssertOnce(ref _pageAsserted, pageOk, "SetClassroomPage");

            Debug.Log("[L7it] walls cafe=" + sign + " page=" + (page ? 1 : 0)
                + " applied=" + (signOk ? "sign" : "no-sign") + "/" + (pageOk ? "page" : "no-page"));
        }

        // One loud error per missing method, once, naming the type and the signature. A status line
        // that says "no-sign" reads like a state; an error reads like a failure, and a missing
        // method is a failure. This is the assertion that would have caught the two dead walls.
        static void AssertOnce(ref bool already, bool ok, string method)
        {
            if (ok || already) return;
            already = true;
            Debug.LogError("[L7it] StoryWalls: EnvArt." + method + "(bool) was not found on the static type. "
                + "The wall it drives will never change. Is env-art merged into street3d?");
        }

        static bool Call(string method, bool value)
        {
            var t = typeof(EnvArt);
            var m = t.GetMethod(method, BindingFlags.Public | BindingFlags.Static);
            if (m == null) return false;

            var ps = m.GetParameters();
            if (ps.Length != 1 || ps[0].ParameterType != typeof(bool))
            {
                Debug.LogError("[L7it] StoryWalls: EnvArt." + method + " exists but is not (bool).");
                return false;
            }

            // A boot-time call into geometry is exactly where a null reference lives. If it throws,
            // the exception must not escape ApplyAll and take the boot path with it.
            try
            {
                m.Invoke(null, new object[] { value });
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogError("[L7it] StoryWalls: EnvArt." + method + "(bool) threw: " + e.Message);
                return false;
            }
        }
    }
}
