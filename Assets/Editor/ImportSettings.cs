using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace L7it.EditorTools
{
    // Import rules for the CC0 art that scripts/fetch-assets.py drops into the project.
    //
    // The animation pack holds forty-three takes and Unity was importing three of them, so the only
    // clip whose name contained "idle_loop" was the swim tread and the whole cast squatted in the
    // street. Assets/Resources/animtakes.txt lists every take with its real length in seconds (read
    // straight out of the FBX), and this builds the clip list from it, so every take is imported
    // with its true length and the loops loop.
    public class ImportSettings : AssetPostprocessor
    {
        const string TakeList = "Assets/Resources/animtakes.txt";
        const string ImportNote = "Assets/Resources/animimport.txt";

        // Bump this whenever the import rules change. Unity only runs OnPreprocessModel when it
        // (re)imports an asset, and an asset imported before a rule existed keeps the old settings
        // for ever - which is why the eight Mixamo files imported as one-frame clips and kept the
        // take name `mixamo.com` instead of the Mx_ name the rule gives them. The animation
        // director found this; the 2K normal rule in this same file needs the same bump, so one
        // version covers both and the next build reimports every model once.
        public override uint GetVersion() { return 5; }

        void OnPreprocessModel()
        {
            var mi = (ModelImporter)assetImporter;
            string p = assetPath.Replace('\\', '/');

            if (p.Contains("/AnimKayKit/"))
            {
                SetupKayKit(mi);
            }
            else if (p.Contains("/Mixamo/"))
            {
                SetupMixamo(mi);
            }
            else if (p.Contains("/Models/Character/"))
            {
                // Rigged humanoid body (Quaternius Universal Base Characters, CC0).
                mi.animationType = ModelImporterAnimationType.Human;
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                mi.importAnimation = false;
                mi.importBlendShapes = false;
                mi.importCameras = false;
                mi.importLights = false;
                mi.importVisibility = false;
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                // The game reads this mesh's vertices at runtime: FaceReport counts the ones forward
                // of the eye plane, FootPlant measures the lowest one, HeadSphere measures the skull.
                // With Read/Write off every one of those throws or gives up, which is why 69 of 69
                // characters logged "body mesh not readable" and why the face pass never ran. It
                // costs memory, and .data is 46% smaller since the 2K normals, so this is affordable.
                mi.isReadable = true;
            }
            else if (p.Contains("/Models/Hair/") || p.Contains("/Models/Cloth/"))
            {
                // Hair, hijab, turban, beards and the garment meshes are measured and re-parented by
                // CharacterArt, and FootPlant walks every renderer on a character. A mesh the game
                // inspects must be readable, and the importer is where that is decided.
                mi.animationType = ModelImporterAnimationType.None;
                mi.importAnimation = false;
                mi.importCameras = false;
                mi.importLights = false;
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.isReadable = true;
            }
            else if (p.Contains("/Models/Anim/"))
            {
                SetupAnimation(mi);
            }
            else if (p.Contains("/Models/Cars/"))
            {
                mi.animationType = ModelImporterAnimationType.None;
                mi.importAnimation = false;
                mi.importCameras = false;
                mi.importLights = false;
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
            }
        }

        // KayKit Character Animations (CC0). Its own rig, its own take names, one take per animation.
        // Unity maps that skeleton to the humanoid slots by name (hips, spine, chest, head, upperarm.l
        // and so on), which is what makes the clips usable on our bodies at all.
        static void SetupKayKit(ModelImporter mi)
        {
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.importAnimation = true;
            mi.importBlendShapes = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importVisibility = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.animationCompression = ModelImporterAnimationCompression.Optimal;
            mi.resampleCurves = true;

            ModelImporterClipAnimation[] auto = null;
            try { auto = mi.defaultClipAnimations; } catch (System.Exception) { auto = null; }
            if (auto == null || auto.Length < 6) return;   // let Unity import everything rather than restrict

            var list = new List<ModelImporterClipAnimation>();
            for (int i = 0; i < auto.Length; i++)
            {
                var c = auto[i];
                string n = ShortName(c.takeName);
                if (n.Length == 0 || n.ToLowerInvariant().Contains("t-pose")) continue;
                c.name = n;
                bool loop = n.Contains("Idle") || n.Contains("Walking") || n.Contains("Running")
                            || n.Contains("Crouching") || n.Contains("Sneaking") || n.Contains("Crawling")
                            || n.Contains("Strafe") || n.Contains("Shooting") || n.Contains("Blocking")
                            || n.Contains("Aiming") || n.Contains("Chop") || n.Contains("Lie_Idle")
                            || n.Contains("Sit_Chair_Idle") || n.Contains("Sit_Floor_Idle");
                c.loopTime = loop;
                c.loopPose = loop;
                list.Add(c);
            }
            if (list.Count > 0) mi.clipAnimations = list.ToArray();
        }

        // Mixamo motion-only exports: one motion per file, mixamorig skeleton, no mesh. Imported as
        // humanoid so Unity retargets them onto our bodies, and named Mx_<file> so they can never be
        // picked up by the role registry by accident (the registry matches exact take names).
        static void SetupMixamo(ModelImporter mi)
        {
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.importAnimation = true;
            mi.importBlendShapes = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importVisibility = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.animationCompression = ModelImporterAnimationCompression.Optimal;
            mi.resampleCurves = true;

            ModelImporterClipAnimation[] auto = null;
            try { auto = mi.defaultClipAnimations; } catch (System.Exception) { auto = null; }
            if (auto == null || auto.Length == 0) return;

            string file = Path.GetFileNameWithoutExtension(mi.assetPath);
            string role = file.Length > 0 ? char.ToUpperInvariant(file[0]) + file.Substring(1) : "Clip";
            string low = file.ToLowerInvariant();
            bool loop = low.Contains("walk") || low.Contains("run") || low.Contains("sprint")
                        || low.Contains("idle") || low.Contains("strafe");

            var list = new List<ModelImporterClipAnimation>();
            for (int i = 0; i < auto.Length; i++)
            {
                var c = auto[i];
                c.name = "Mx_" + role + (auto.Length > 1 ? "_" + i : "");
                c.loopTime = loop;
                c.loopPose = loop;
                list.Add(c);
            }
            if (list.Count > 0) mi.clipAnimations = list.ToArray();
        }

        static void SetupAnimation(ModelImporter mi)
        {
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.importAnimation = true;
            mi.importBlendShapes = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importVisibility = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.animationCompression = ModelImporterAnimationCompression.Optimal;
            mi.resampleCurves = true;

            var takes = ReadTakes();
            var note = new System.Text.StringBuilder();
            note.AppendLine("take list: " + takes.Count);

            ModelImporterClipAnimation[] auto = null;
            try { auto = mi.defaultClipAnimations; }
            catch (System.Exception e) { note.AppendLine("defaultClipAnimations threw: " + e.Message); }
            if (auto != null)
            {
                note.AppendLine("unity default clips: " + auto.Length);
                for (int i = 0; i < auto.Length && i < 60; i++)
                    note.AppendLine("  default " + i + " take=" + auto[i].takeName
                                    + " first=" + auto[i].firstFrame.ToString("0.###", CultureInfo.InvariantCulture)
                                    + " last=" + auto[i].lastFrame.ToString("0.###", CultureInfo.InvariantCulture));
            }

            var clips = BuildClips(takes, auto, note);
            note.AppendLine("requested clips: " + clips.Count);
            for (int i = 0; i < clips.Count; i++)
                note.AppendLine("  clip " + clips[i].name + " last=" + clips[i].lastFrame.ToString("0.###", CultureInfo.InvariantCulture)
                                + " loop=" + clips[i].loopTime);

            if (clips.Count > 0) mi.clipAnimations = clips.ToArray();
            else note.AppendLine("no take list and no default clips: leaving Unity's own import alone");

            try { File.WriteAllText(ImportNote, note.ToString()); } catch (System.Exception) { }
        }

        static List<ModelImporterClipAnimation> BuildClips(List<KeyValuePair<string, float>> takes,
                                                           ModelImporterClipAnimation[] auto,
                                                           System.Text.StringBuilder note)
        {
            var result = new List<ModelImporterClipAnimation>();

            // Unity's own clips carry the take's real frame range, so they also tell us the frame
            // rate of the file: lastFrame over the take's length in seconds.
            float fps = 30f;
            var byName = new Dictionary<string, ModelImporterClipAnimation>();
            if (auto != null)
            {
                for (int i = 0; i < auto.Length; i++)
                {
                    string n = ShortName(auto[i].takeName);
                    if (n.Length == 0) continue;
                    if (!byName.ContainsKey(n)) byName[n] = auto[i];
                    float sec;
                    if (fps <= 30.001f && Lookup(takes, n, out sec) && sec > 0.05f && auto[i].lastFrame > 1f)
                    {
                        float f = auto[i].lastFrame / sec;
                        if (f > 5f && f < 120f) fps = f;
                    }
                }
            }
            note.AppendLine("frame rate: " + fps.ToString("0.###", CultureInfo.InvariantCulture));

            if (takes.Count == 0)
            {
                // No manifest: keep whatever Unity offers, but never restrict the import.
                if (auto != null && auto.Length >= 20) result.AddRange(auto);
                return result;
            }

            for (int i = 0; i < takes.Count; i++)
            {
                string name = takes[i].Key;
                if (name.Length == 0 || name.Contains("TPose")) continue;

                ModelImporterClipAnimation c;
                if (!byName.TryGetValue(name, out c))
                {
                    c = new ModelImporterClipAnimation();
                    c.takeName = "Armature|" + name;
                    c.firstFrame = 0f;
                    c.lastFrame = Mathf.Max(1f, Mathf.Round(takes[i].Value * fps));
                }
                c.name = name;
                bool loop = name.Contains("Loop");
                c.loopTime = loop;
                c.loopPose = loop;
                result.Add(c);
            }
            return result;
        }

        static bool Lookup(List<KeyValuePair<string, float>> takes, string name, out float seconds)
        {
            for (int i = 0; i < takes.Count; i++)
                if (takes[i].Key == name) { seconds = takes[i].Value; return true; }
            seconds = 0f;
            return false;
        }

        static string ShortName(string take)
        {
            if (string.IsNullOrEmpty(take)) return "";
            int bar = take.LastIndexOf('|');
            return bar >= 0 ? take.Substring(bar + 1) : take;
        }

        static List<KeyValuePair<string, float>> ReadTakes()
        {
            var list = new List<KeyValuePair<string, float>>();
            if (!File.Exists(TakeList)) return list;
            var lines = File.ReadAllLines(TakeList);
            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                var parts = line.Split('\t');
                if (parts.Length < 2) continue;
                float sec;
                if (!float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out sec)) continue;
                list.Add(new KeyValuePair<string, float>(ShortName(parts[0].Trim()), sec));
            }
            return list;
        }

        void OnPreprocessTexture()
        {
            var ti = (TextureImporter)assetImporter;
            string p = assetPath.Replace('\\', '/');

            bool art = p.Contains("/Art/") || p.Contains("/Models/") || p.Contains("/Resources/Textures/");
            if (!art) return;

            ti.mipmapEnabled = true;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.anisoLevel = 4;
            ti.maxTextureSize = 4096;   // the art goes to 4K: this is the change the build is measured on

            if (p.EndsWith(".hdr"))
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = false;
                ti.maxTextureSize = 2048;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.mipmapEnabled = false;
            }
            else if (p.Contains("_Normal") || p.Contains("NormalGL") || p.EndsWith("_n.jpg") || p.EndsWith("_n.png"))
            {
                // 2K, not 4K. The first packed-asset table off build 11 said the top thirty assets
                // were all normal maps at 21.3 MB and 10.6 MB, 554 MB of a 974 MB build, and a 4K
                // normal on a 3 m wall read at 2 m is detail nobody sees - it shows up as the
                // stretched paving in 16-day-hud. Albedo stays at 4K: colour is what the eye reads.
                ti.textureType = TextureImporterType.NormalMap;
                ti.sRGBTexture = false;
                ti.maxTextureSize = 2048;
                ti.anisoLevel = 8;
            }
            else if (p.Contains("_Roughness") || p.Contains("_Displacement"))
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = false;
                ti.maxTextureSize = 512;
            }
            else
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
            }
        }
    }
}
