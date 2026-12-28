using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace L7it.EditorTools
{
    // The shipped controller was built by BuildScript.BuildOuedController, which picks a clip by the
    // first name that contains a key. Out of the forty-three takes in the pack Unity was importing
    // three, and the one whose name contains "idle_loop" was the swim tread: that is why every
    // character in the build squatted with its arms out. This runs after BuildScript's Prepare and
    // rebuilds Resources/Oued.controller from the clips that are actually there, chosen by exact
    // name, with the IK pass on so feet can be placed on the ground.
    public class AnimSetup : IPreprocessBuildWithReport
    {
        public int callbackOrder { get { return 200; } }

        const string AnimDir = "Assets/Resources/Models/Anim";
        const string OutPath = "Assets/Resources/Oued.controller";
        const string ReportPath = "Assets/Resources/animreport.txt";
        const string ReportSource = "Assets/Scripts/AnimReportData.cs";
        // Eight-direction states stay off until the KayKit rig is proven to retarget; flipping this
        // to true is the whole switch.
        const bool EnableEightWay = true;
        // role = clip take name. The library grows by adding lines here and clips to the pack, not by
        // editing this file, so Mixamo or another CC0 pack can drop in later without a rewrite.
        const string RegistryPath = "Assets/Resources/animclips.txt";

        public void OnPreprocessBuild(BuildReport report)
        {
            try { Build(); }
            catch (System.Exception e)
            {
                // A failed rebuild must not fail the build: BuildScript's controller stays in place.
                Debug.LogError("[anim] controller rebuild failed, keeping the previous one: " + e);
            }
        }

        [MenuItem("L7it/Anim rig: rebuild the controller")]
        public static void Build()
        {
            var report = new StringBuilder();
            // Lines that have to reach the capture console. The report file never does, and an
            // editor Debug.Log never does either - console.txt is the player log - so the inventory
            // is written out as plain data and logged at runtime by AnimInstall.
            var runtime = new System.Collections.Generic.List<string>();
            string fbx = FindFbx();
            if (fbx == null)
            {
                Debug.LogWarning("[anim] no animation fbx under " + AnimDir);
                return;
            }
            report.AppendLine("fbx: " + fbx);

            var clips = LoadClips(fbx);
            report.AppendLine("clips: " + clips.Count);
            if (clips.Count < 10)
            {
                // A stale import leaves a handful of clips behind. One clean reimport, then look again.
                report.AppendLine("fewer than ten clips, forcing a clean reimport");
                AssetDatabase.ImportAsset(fbx, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                clips = LoadClips(fbx);
                report.AppendLine("clips after reimport: " + clips.Count);
            }

            // Mixamo motion-only clips are imported from their own files, not from the pack above, so a
            // registry line naming one would miss it and fall back to KayKit in silence. Merge them in,
            // keyed by the FILE they came from - Mx_<File> - because every Mixamo export carries the same
            // take name `mixamo.com`, and keying by take name would let idle.fbx answer for walk.fbx. The
            // import rule renames the take to Mx_<File> as well; this key holds whether or not that rename
            // took, which is the difference between the walk being wired and the registry falling back.
            var mxFiles = Directory.GetFiles("Assets/Art/Mixamo", "*.fbx", SearchOption.AllDirectories);
            int mxAdded = 0;
            for (int i = 0; i < mxFiles.Length; i++)
            {
                string fp = mxFiles[i].Replace('\\', '/');
                string mfile = Path.GetFileNameWithoutExtension(fp);
                string mrole = mfile.Length > 0 ? char.ToUpperInvariant(mfile[0]) + mfile.Substring(1) : "Clip";
                var mobjs = AssetDatabase.LoadAllAssetsAtPath(fp);
                if (mobjs == null) continue;
                int mindex = 0;
                for (int j = 0; j < mobjs.Length; j++)
                {
                    var mc = mobjs[j] as AnimationClip;
                    if (mc == null || mc.name.StartsWith("__preview__")) continue;
                    string key = "Mx_" + mrole + (mindex > 0 ? "_" + mindex : "");
                    if (!clips.ContainsKey(key))
                    {
                        clips[key] = mc;
                        mxAdded++;
                        report.AppendLine("mixamo key " + key + " <- " + Path.GetFileName(fp)
                                          + " take=" + mc.name
                                          + " len=" + mc.length.ToString("0.000", CultureInfo.InvariantCulture));
                    }
                    mindex++;
                }
            }
            runtime.Add("mixamo files=" + mxFiles.Length + " keys added=" + mxAdded);
            report.AppendLine("mixamo keys offered to the registry: " + mxAdded);

            var names = new List<string>(clips.Keys);
            names.Sort();
            for (int i = 0; i < names.Count; i++)
            {
                var c = clips[names[i]];
                report.AppendLine("  clip " + names[i] + " len=" + c.length.ToString("0.000", CultureInfo.InvariantCulture)
                                  + " empty=" + c.empty);
            }

            var idle = Pick(clips, "Idle_Loop", "Idle_Talking_Loop", "Idle_Torch_Loop", "Sword_Idle");
            var walk = Pick(clips, "Walk_Loop", "Walk_Formal_Loop");
            var run = Pick(clips, "Sprint_Loop", "Jog_Fwd_Loop");
            var talk = Pick(clips, "Idle_Talking_Loop");
            var sit = Pick(clips, "Sitting_Idle_Loop", "Sitting_Talking_Loop");
            var crouch = Pick(clips, "Crouch_Idle_Loop");
            var interact = Pick(clips, "Interact", "PickUp_Table");

            var registry = ReadRegistry();
            idle = Override(registry, "idle", clips, idle, runtime);
            walk = Override(registry, "walk", clips, walk, runtime);
            run = Override(registry, "run", clips, run, runtime);
            talk = Override(registry, "talk", clips, talk, runtime);
            sit = Override(registry, "sit", clips, sit, runtime);
            crouch = Override(registry, "crouch", clips, crouch, runtime);
            interact = Override(registry, "interact", clips, interact, runtime);
            report.AppendLine("registry entries: " + registry.Count);
            // What the build actually resolved, on the capture console, so the next judgement of the
            // walk can start from the clip that is playing instead of from what the registry meant.
            runtime.Add("role walk=" + Desc(walk) + " idle=" + Desc(idle) + " run=" + Desc(run)
                        + " talk=" + Desc(talk) + " sit=" + Desc(sit) + " crouch=" + Desc(crouch)
                        + " interact=" + Desc(interact));

            bool frozenIdle = false;
            if (idle == null && walk != null) { idle = walk; frozenIdle = true; }
            if (idle == null)
            {
                report.AppendLine("no standing idle and no walk: leaving the controller alone");
                WriteRuntimeReport(runtime);
            Write(report);
                return;
            }
            if (walk == null) walk = idle;
            if (run == null) run = walk;

            AssetDatabase.DeleteAsset(OutPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(OutPath);
            ctrl.AddParameter("speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("run", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("talking", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("sit", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("crouch", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("interact", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("moveX", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("moveZ", AnimatorControllerParameterType.Float);

            var sm = ctrl.layers[0].stateMachine;

            var sIdle = sm.AddState("Idle");
            sIdle.motion = idle;
            if (frozenIdle) sIdle.speed = 0f;
            sm.defaultState = sIdle;

            var sWalk = sm.AddState("Walk");
            sWalk.motion = walk;

            var sRun = sm.AddState("Run");
            sRun.motion = run;

            AnimatorState sTalk = null;
            if (talk != null && talk != idle) { sTalk = sm.AddState("Talk"); sTalk.motion = talk; }

            AnimatorState sSit = null;
            if (sit != null) { sSit = sm.AddState("Sit"); sSit.motion = sit; }

            AnimatorState sCrouch = null;
            if (crouch != null) { sCrouch = sm.AddState("Crouch"); sCrouch.motion = crouch; }

            AnimatorState sInteract = null;
            if (interact != null) { sInteract = sm.AddState("Interact"); sInteract.motion = interact; }

            // Locomotion: speed is 0..1 (the rig feeds Speed/RunSpeed), run is the boolean the rig sets.
            Speed(sIdle, sWalk, AnimatorConditionMode.Greater, 0.10f, 0.20f);
            Speed(sWalk, sIdle, AnimatorConditionMode.Less, 0.10f, 0.25f);
            Bool(sWalk, sRun, "run", AnimatorConditionMode.If, 0.15f);
            Bool(sRun, sWalk, "run", AnimatorConditionMode.IfNot, 0.20f);
            Bool(sIdle, sRun, "run", AnimatorConditionMode.If, 0.15f);
            Bool(sRun, sIdle, "run", AnimatorConditionMode.IfNot, 0.20f);

            if (sTalk != null)
            {
                Bool(sIdle, sTalk, "talking", AnimatorConditionMode.If, 0.25f);
                Bool(sTalk, sIdle, "talking", AnimatorConditionMode.IfNot, 0.25f);
            }
            if (sSit != null)
            {
                Bool(sIdle, sSit, "sit", AnimatorConditionMode.If, 0.30f);
                Bool(sSit, sIdle, "sit", AnimatorConditionMode.IfNot, 0.30f);
            }
            if (sCrouch != null)
            {
                Bool(sIdle, sCrouch, "crouch", AnimatorConditionMode.If, 0.25f);
                Bool(sCrouch, sIdle, "crouch", AnimatorConditionMode.IfNot, 0.25f);
            }
            if (sInteract != null)
            {
                var into = sIdle.AddTransition(sInteract);
                into.hasExitTime = false;
                into.duration = 0.12f;
                into.hasFixedDuration = true;
                into.AddCondition(AnimatorConditionMode.If, 0f, "interact");

                var back = sInteract.AddTransition(sIdle);
                back.hasExitTime = true;
                back.exitTime = 0.85f;
                back.duration = 0.20f;
                back.hasFixedDuration = true;
            }

            // Eight directions, when the CC0 library has the clips for them. KayKit carries the back-pedal
            // and the two strafes; without them these states simply do not exist and forward/back falls
            // back to the walk clip, which is honest rather than a strafe that looks like a walk.
            if (!EnableEightWay) report.AppendLine("eight-way: disabled until the KayKit rig is proven");
            var kk = EnableEightWay ? LoadClipsFrom("Assets/Art/AnimKayKit") : new Dictionary<string, AnimationClip>();
            var walkBack = Pick(kk, "Walking_Backwards");
            var strafeL = Pick(kk, "Running_Strafe_Left", "Walking_Strafe_Left");
            var strafeR = Pick(kk, "Running_Strafe_Right", "Walking_Strafe_Right");
            report.AppendLine("kaykit used: back=" + Name(walkBack) + " left=" + Name(strafeL) + " right=" + Name(strafeR));

            if (walkBack != null)
            {
                var sBack = sm.AddState("WalkBack"); sBack.motion = walkBack;
                Float(sWalk, sBack, "moveZ", AnimatorConditionMode.Less, -0.30f, 0.20f);
                Float(sBack, sWalk, "moveZ", AnimatorConditionMode.Greater, -0.20f, 0.20f);
            }
            if (strafeL != null)
            {
                var sL = sm.AddState("StrafeLeft"); sL.motion = strafeL;
                Float(sWalk, sL, "moveX", AnimatorConditionMode.Less, -0.30f, 0.20f);
                Float(sL, sWalk, "moveX", AnimatorConditionMode.Greater, -0.20f, 0.20f);
            }
            if (strafeR != null)
            {
                var sR = sm.AddState("StrafeRight"); sR.motion = strafeR;
                Float(sWalk, sR, "moveX", AnimatorConditionMode.Greater, 0.30f, 0.20f);
                Float(sR, sWalk, "moveX", AnimatorConditionMode.Less, 0.20f, 0.20f);
            }

            // Feet are placed in OnAnimatorIK, which only runs on a layer with the IK pass on.
            var layer = ctrl.layers[0];
            layer.iKPass = true;
            ctrl.layers = new[] { layer };

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            report.AppendLine("idle=" + Name(idle) + (frozenIdle ? " (held, no standing idle found)" : ""));
            report.AppendLine("walk=" + Name(walk));
            report.AppendLine("run=" + Name(run));
            report.AppendLine("talk=" + Name(talk));
            report.AppendLine("sit=" + Name(sit));
            report.AppendLine("crouch=" + Name(crouch));
            report.AppendLine("interact=" + Name(interact));
            report.AppendLine("ikpass=True");

            var built = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(OutPath);
            report.AppendLine("controller clips: " + (built != null && built.animationClips != null ? built.animationClips.Length : -1));
            if (built != null && built.animationClips != null)
                for (int i = 0; i < built.animationClips.Length && i < 20; i++)
                    report.AppendLine("  in controller " + built.animationClips[i].name
                                      + " len=" + built.animationClips[i].length.ToString("0.000", CultureInfo.InvariantCulture));

            // KayKit inventory, so the next build says out loud whether its rig retargeted.
            string kkDir = "Assets/Art/AnimKayKit";
            if (Directory.Exists(kkDir))
            {
                var files = Directory.GetFiles(kkDir, "*.fbx", SearchOption.AllDirectories);
                int total = 0;
                for (int i = 0; i < files.Length; i++)
                {
                    string fp = files[i].Replace('\\', '/');
                    var cs = AssetDatabase.LoadAllAssetsAtPath(fp);
                    Avatar av = null;
                    for (int k = 0; k < cs.Length; k++) { av = cs[k] as Avatar; if (av != null) break; }
                    int n = 0;
                    for (int j = 0; j < cs.Length; j++)
                    {
                        var c = cs[j] as AnimationClip;
                        if (c == null || c.name.StartsWith("__preview__")) continue;
                        n++; total++;
                        if (total <= 40) report.AppendLine("  kaykit " + c.name + " len=" + c.length.ToString("0.000", CultureInfo.InvariantCulture));
                    }
                    report.AppendLine("kaykit file " + Path.GetFileName(files[i]) + " clips=" + n
                                      + " avatar=" + (av != null) + " human=" + (av != null && av.isHuman)
                                      + " valid=" + (av != null && av.isValid));
                }
                report.AppendLine("kaykit total clips=" + total);
            }

            // Mixamo inventory. The point of this block is the retarget answer per clip: human=true
            // says Unity built a humanoid avatar from the mixamorig skeleton, humanMotion=true says the
            // clip actually retargeted onto it. Anything false here is a clip that will not drive a body.
            string mxDir = "Assets/Art/Mixamo";
            if (Directory.Exists(mxDir))
            {
                var files = Directory.GetFiles(mxDir, "*.fbx", SearchOption.AllDirectories);
                int mxTotal = 0;
                for (int i = 0; i < files.Length; i++)
                {
                    string fp = files[i].Replace('\\', '/');
                    var cs = AssetDatabase.LoadAllAssetsAtPath(fp);
                    Avatar av = null;
                    for (int k = 0; k < cs.Length; k++) { av = cs[k] as Avatar; if (av != null) break; }
                    int n = 0;
                    for (int j = 0; j < cs.Length; j++)
                    {
                        var c = cs[j] as AnimationClip;
                        if (c == null || c.name.StartsWith("__preview__")) continue;
                        n++; mxTotal++;
                        string mx = "mixamo " + Path.GetFileName(files[i])
                                    + " clip=" + c.name
                                    + " len=" + c.length.ToString("0.000", CultureInfo.InvariantCulture)
                                    + " humanMotion=" + c.isHumanMotion;
                        report.AppendLine(mx);
                        runtime.Add(mx);
                    }
                    string mxFile = "mixamo file " + Path.GetFileName(files[i]) + " clips=" + n
                                    + " avatar=" + (av != null) + " human=" + (av != null && av.isHuman)
                                    + " valid=" + (av != null && av.isValid);
                    report.AppendLine(mxFile);
                    runtime.Add(mxFile);
                }
                report.AppendLine("mixamo total clips=" + mxTotal);
                runtime.Add("mixamo total clips=" + mxTotal);
            }

            WriteRuntimeReport(runtime);
            Write(report);
            Debug.Log("[anim] controller rebuilt: idle=" + Name(idle) + " walk=" + Name(walk) + " run=" + Name(run));
        }

        static void Float(AnimatorState from, AnimatorState to, string param, AnimatorConditionMode mode, float threshold, float duration)
        {
            var t = from.AddTransition(to);
            t.hasExitTime = false;
            t.exitTime = 0f;
            t.duration = duration;
            t.hasFixedDuration = true;
            t.AddCondition(mode, threshold, param);
        }

        static void Speed(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float threshold, float duration)
        {
            var t = from.AddTransition(to);
            t.hasExitTime = false;
            t.exitTime = 0f;
            t.duration = duration;
            t.hasFixedDuration = true;
            t.AddCondition(mode, threshold, "speed");
        }

        static void Bool(AnimatorState from, AnimatorState to, string param, AnimatorConditionMode mode, float duration)
        {
            var t = from.AddTransition(to);
            t.hasExitTime = false;
            t.exitTime = 0f;
            t.duration = duration;
            t.hasFixedDuration = true;
            t.AddCondition(mode, 0f, param);
        }

        static string Name(AnimationClip c) { return c == null ? "none" : c.name; }

        static string Desc(AnimationClip c)
        {
            if (c == null) return "none";
            return c.name + ":" + c.length.ToString("0.000", CultureInfo.InvariantCulture);
        }

        static Dictionary<string, string> ReadRegistry()
        {
            var map = new Dictionary<string, string>();
            if (!File.Exists(RegistryPath)) return map;
            var lines = File.ReadAllLines(RegistryPath);
            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string role = line.Substring(0, eq).Trim().ToLowerInvariant();
                string clip = line.Substring(eq + 1).Trim();
                if (clip.Length > 0) map[role] = clip;
            }
            return map;
        }

        static AnimationClip Override(Dictionary<string, string> registry, string role,
                                     Dictionary<string, AnimationClip> clips, AnimationClip fallback,
                                     List<string> runtime)
        {
            string name;
            if (!registry.TryGetValue(role, out name)) return fallback;
            AnimationClip c;
            if (clips.TryGetValue(name, out c) && c != null && !c.empty && c.length > 0.05f)
            {
                runtime.Add("registry role " + role + "=" + name + " len=" + c.length.ToString("0.000", CultureInfo.InvariantCulture));
                return c;
            }
            // A miss used to be an editor warning only, and an editor log never reaches the capture
            // console, so a registry line that silently lost its clip looked exactly like success.
            Debug.LogWarning("[anim] registry wants " + name + " for " + role + " but it is not in the pack");
            runtime.Add("registry miss " + role + "=" + name);
            return fallback;
        }

        static AnimationClip Pick(Dictionary<string, AnimationClip> clips, params string[] names)
        {
            for (int i = 0; i < names.Length; i++)
            {
                AnimationClip c;
                if (clips.TryGetValue(names[i], out c) && c != null && !c.empty && c.length > 0.05f) return c;
            }
            return null;
        }

        static Dictionary<string, AnimationClip> LoadClips(string fbx)
        {
            var map = new Dictionary<string, AnimationClip>();
            var objs = AssetDatabase.LoadAllAssetsAtPath(fbx);
            if (objs == null) return map;
            for (int i = 0; i < objs.Length; i++)
            {
                var c = objs[i] as AnimationClip;
                if (c == null) continue;
                if (c.name.StartsWith("__preview__")) continue;
                string n = c.name;
                int bar = n.LastIndexOf('|');
                if (bar >= 0) n = n.Substring(bar + 1);
                if (!map.ContainsKey(n)) map[n] = c;
            }
            return map;
        }

        // Clips from any folder, keyed by short take name: used for the CC0 library packs.
        static Dictionary<string, AnimationClip> LoadClipsFrom(string dir)
        {
            var map = new Dictionary<string, AnimationClip>();
            if (!Directory.Exists(dir)) return map;
            var files = Directory.GetFiles(dir, "*.fbx", SearchOption.AllDirectories);
            for (int i = 0; i < files.Length; i++)
            {
                var objs = AssetDatabase.LoadAllAssetsAtPath(files[i].Replace('\\', '/'));
                if (objs == null) continue;
                for (int j = 0; j < objs.Length; j++)
                {
                    var c = objs[j] as AnimationClip;
                    if (c == null || c.name.StartsWith("__preview__")) continue;
                    string n = c.name;
                    int bar = n.LastIndexOf('|');
                    if (bar >= 0) n = n.Substring(bar + 1);
                    if (!map.ContainsKey(n)) map[n] = c;
                }
            }
            return map;
        }

        static string FindFbx()
        {
            if (!Directory.Exists(AnimDir)) return null;
            var files = Directory.GetFiles(AnimDir, "*.fbx", SearchOption.AllDirectories);
            return files.Length > 0 ? files[0].Replace('\\', '/') : null;
        }

        // The same report, compiled into the player, so it reaches the capture console even when a
        // Resources text file does not survive the build.
        static void WriteSource(StringBuilder report)
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("namespace L7it");
                sb.AppendLine("{");
                sb.AppendLine("    public static class AnimReportData");
                sb.AppendLine("    {");
                sb.Append("        public const string Text = \"");
                sb.Append(report.ToString().Replace("\\", "/").Replace("\"", "'").Replace("\r", "").Replace("\n", "|"));
                sb.AppendLine("\";");
                sb.AppendLine("    }");
                sb.AppendLine("}");
                File.WriteAllText(ReportSource, sb.ToString());
                AssetDatabase.ImportAsset(ReportSource, ImportAssetOptions.ForceUpdate);
            }
            catch (System.Exception e) { Debug.LogWarning("[anim] report source not written: " + e.Message); }
        }

        // Plain data, no UnityEditor, no logic: a static string array the runtime can log. An empty
        // array rather than no file, so the absence is visible in the console instead of silent.
        static void WriteRuntimeReport(System.Collections.Generic.List<string> lines)
        {
            var sb = new StringBuilder();
            sb.AppendLine("// Generated by AnimSetup at build time. Plain data only: no UnityEditor, no logic.");
            sb.AppendLine("namespace L7it");
            sb.AppendLine("{");
            sb.AppendLine("    public static class AnimReportData");
            sb.AppendLine("    {");
            if (lines == null || lines.Count == 0)
            {
                sb.AppendLine("        public static readonly string[] Lines = new string[0];");
            }
            else
            {
                sb.AppendLine("        public static readonly string[] Lines = new string[]");
                sb.AppendLine("        {");
                for (int i = 0; i < lines.Count; i++)
                    sb.AppendLine("            \"" + Escape(lines[i]) + "\",");
                sb.AppendLine("        };");
            }
            sb.AppendLine("    }");
            sb.AppendLine("}");
            try { File.WriteAllText("Assets/Scripts/AnimReportData.cs", sb.ToString()); }
            catch (System.Exception e) { Debug.LogWarning("[anim] could not write AnimReportData.cs: " + e.Message); }
        }

        static string Escape(string s)
        {
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        static void Write(StringBuilder report)
        {
            try
            {
                Directory.CreateDirectory("Assets/Resources");
                File.WriteAllText(ReportPath, report.ToString());
                AssetDatabase.ImportAsset(ReportPath, ImportAssetOptions.ForceUpdate);
                AssetDatabase.Refresh();
            }
            catch (System.Exception e) { Debug.LogWarning("[anim] report not written: " + e.Message); }
        }
    }
}
