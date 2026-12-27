using System.Collections.Generic;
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
    public static class StoryWalls
    {
        // 0 blank plate, 1 lettered plate, 2 the plate has fallen and the 1974 paint shows.
        public static int CafeSign(PlayerState g)
        {
            if (g != null && g.HasFlag("enseigne-tombee")) return 2;
            if (g != null && g.HasFlag("al-amal-ouvert")) return 1;   // scene 8 has opened
            return 0;
        }

        // false: a nail and a paler rectangle. true: the page, pinned, with « ensemble » circled.
        public static bool ClassroomPage(PlayerState g)
        {
            return g != null && g.HasFlag("bennis-defendu");
        }

        // Idempotent, and safe to call at load and again after any scene.
        public static void ApplyAll(PlayerState g)
        {
            int sign = CafeSign(g);
            bool page = ClassroomPage(g);
            bool signOk = Call("SetCafeSign", sign != 0);
            bool pageOk = Call("SetClassroomPage", page);
            Debug.Log("[L7it] walls cafe=" + sign + " page=" + (page ? 1 : 0)
                + " applied=" + (signOk ? "sign" : "no-sign") + "/" + (pageOk ? "page" : "no-page"));
        }

        static bool Call(string method, bool value)
        {
            var t = typeof(EnvArt);
            var m = t.GetMethod(method, BindingFlags.Public | BindingFlags.Static);
            if (m == null || m.GetParameters().Length != 1) return false;
            m.Invoke(null, new object[] { value });
            return true;
        }
    }
}
