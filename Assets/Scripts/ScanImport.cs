using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// Part 219 - phone scans.
//
// The Poly Haven props read as objects because they are photogrammetry, so the next step is his own
// scans: KIRI Engine on his phone, OBJ out, and the file dropped into Assets/Resources/Scans/<id>/.
//
// A phone scan has no trustworthy units any more than a Poly Haven scan does, and guessing from the
// mesh bounds is how a chair arrives two metres tall. So every scan carries a sidecar that states
// its real height in metres, written by the person who shot it, and the loader fits the mesh to that
// number and logs the factor. No sidecar, no placement: a scan that cannot say how big it is does
// not go in the street.
//
// OBJ rather than GLB on purpose: Unity cannot read a GLB at runtime without a glTF package, and a
// dependency for a format he might not use is a bad trade. An OBJ reader is a hundred lines.
//
// The baked texture goes through the same path as every other prop surface - one Standard material
// per scan, main texture, gloss and metal stated rather than invented - so a scan does not arrive
// looking like a different renderer than the rest of the street.
public static class ScanImport
{
    public class Sidecar
    {
        public float height;      // real height in metres, stated by whoever shot the scan
        public float gloss;       // optional; default 0.4
        public float metal;       // optional; default 0
        public string note;
    }

    static readonly Dictionary<string, GameObject> Built = new Dictionary<string, GameObject>();
    static readonly HashSet<string> Reported = new HashSet<string>();

    // Assets/Resources/Scans/<id>/<id>.json   - the sidecar with the real height
    // Assets/Resources/Scans/<id>/<id>_mesh.bytes - the OBJ, renamed so Unity imports it as text
    // Assets/Resources/Scans/<id>/<id>_diff_1k.png - the baked texture
    public static Sidecar ReadSidecar(string id)
    {
        var ta = Resources.Load<TextAsset>("Scans/" + id + "/" + id);
        if (ta == null)
        {
            if (Reported.Add(id)) Debug.Log("[L7it] scan " + id + " has no sidecar - not placed");
            return null;
        }
        var s = new Sidecar();
        s.height = 0f; s.gloss = 0.4f; s.metal = 0f;
        string t = ta.text;
        s.height = Num(t, "height", 0f);
        s.gloss = Num(t, "gloss", 0.4f);
        s.metal = Num(t, "metal", 0f);
        s.note = Str(t, "note");
        if (s.height < 0.02f || s.height > 6f)
        {
            Debug.Log("[L7it] scan " + id + " sidecar height=" + s.height.ToString("F2")
                      + "m is not a believable object height - not placed");
            return null;
        }
        return s;
    }

    // Tiny JSON reader for the two numbers and the note; the sidecar is written by hand.
    static float Num(string json, string key, float fallback)
    {
        int i = json.IndexOf("\"" + key + "\"");
        if (i < 0) return fallback;
        int c = json.IndexOf(':', i);
        if (c < 0) return fallback;
        int end = c + 1;
        while (end < json.Length && (char.IsDigit(json[end]) || json[end] == '.' || json[end] == '-' || json[end] == '+' || json[end] == 'e' || json[end] == 'E')) end++;
        string raw = json.Substring(c + 1, end - c - 1).Trim();
        float v;
        if (float.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return v;
        return fallback;
    }

    static string Str(string json, string key)
    {
        int i = json.IndexOf("\"" + key + "\"");
        if (i < 0) return null;
        int q = json.IndexOf('"', json.IndexOf(':', i) + 1);
        if (q < 0) return null;
        int e = json.IndexOf('"', q + 1);
        if (e < 0) return null;
        return json.Substring(q + 1, e - q - 1);
    }

    // The mesh, built once per id and shared by every instance.
    public static GameObject Template(string id, out int verts, out int tris)
    {
        verts = 0; tris = 0;
        GameObject cached;
        if (Built.TryGetValue(id, out cached)) return cached;

        var ta = Resources.Load<TextAsset>("Scans/" + id + "/" + id + "_mesh");   // the OBJ saved as .bytes: Unity imports .obj as a model, not as text
        if (ta == null)
        {
            if (Reported.Add(id)) Debug.Log("[L7it] scan " + id + " has no mesh at Scans/" + id + "/" + id + "_mesh.bytes (KIRI OBJ renamed to .bytes so Unity loads it as text)");
            return null;
        }

        var v = new List<Vector3>();
        var nrm = new List<Vector3>();
        var uv = new List<Vector2>();
        var tri = new List<int>();
        var vIdx = new List<int>();
        var nIdx = new List<int>();
        var tIdx = new List<int>();

        string[] lines = ta.text.Split('\n');
        for (int li = 0; li < lines.Length; li++)
        {
            string line = lines[li].Trim();
            if (line.Length < 2) continue;
            if (line[0] == 'v' && line[1] == ' ')
            {
                string[] p = line.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (p.Length < 4) continue;
                v.Add(new Vector3(F(p[1]), F(p[2]), F(p[3])));
            }
            else if (line[0] == 'v' && line[1] == 't')
            {
                string[] p = line.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (p.Length < 3) continue;
                uv.Add(new Vector2(F(p[1]), F(p[2])));
            }
            else if (line[0] == 'v' && line[1] == 'n')
            {
                string[] p = line.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (p.Length < 4) continue;
                nrm.Add(new Vector3(F(p[1]), F(p[2]), F(p[3])));
            }
            else if (line[0] == 'f' && line[1] == ' ')
            {
                string[] p = line.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (p.Length < 4) continue;
                int n = p.Length - 1;                 // corners in this face
                int start = vIdx.Count;
                for (int k = 1; k <= n; k++)
                {
                    string[] parts = p[k].Split('/');
                    vIdx.Add(I(parts[0], v.Count));
                    tIdx.Add(parts.Length > 1 && parts[1].Length > 0 ? I(parts[1], uv.Count) : -1);
                    nIdx.Add(parts.Length > 2 && parts[2].Length > 0 ? I(parts[2], nrm.Count) : -1);
                }
                // fan triangulation, so a quad or an n-gon comes out as triangles
                for (int k = 1; k + 1 < n; k++)
                {
                    tri.Add(start); tri.Add(start + k); tri.Add(start + k + 1);
                }
            }
        }

        if (v.Count == 0 || tri.Count == 0)
        {
            Debug.Log("[L7it] scan " + id + " OBJ parsed to nothing (" + v.Count + " verts, " + tri.Count + " indices)");
            return null;
        }

        var mesh = new Mesh();
        mesh.name = "scan-" + id;
        mesh.indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
        mesh.SetVertices(v);
        if (nrm.Count == v.Count) mesh.SetNormals(nrm);
        if (uv.Count > 0)
        {
            // OBJ indexes uv separately from position; give the mesh one uv per vertex where it can.
            var per = new Vector2[v.Count];
            for (int i = 0; i < per.Length; i++) per[i] = tIdx.Count == v.Count && tIdx[i] >= 0 && tIdx[i] < uv.Count ? uv[tIdx[i]] : Vector2.zero;
            mesh.SetUVs(0, per);
        }
        mesh.SetTriangles(tri, 0);
        if (nrm.Count != v.Count) mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        var go = new GameObject("scan-" + id);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = ScanMaterial(id);
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        mr.receiveShadows = true;
        verts = v.Count; tris = tri.Count / 3;
        Built[id] = go;
        return go;
    }

    static float F(string s)
    {
        float v;
        return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : 0f;
    }

    static int I(string s, int count)
    {
        int v;
        if (!int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) return -1;
        if (v < 0) v = count + v; else v -= 1;   // OBJ is 1-based, and negative means from the end
        return v;
    }

    static readonly Dictionary<string, Material> ScanMats = new Dictionary<string, Material>();

    static Material ScanMaterial(string id)
    {
        Material m;
        if (ScanMats.TryGetValue(id, out m)) return m;
        m = new Material(Shader.Find("Standard"));
        m.name = "scan_" + id;
        var diff = Resources.Load<Texture2D>("Scans/" + id + "/" + id + "_diff_1k");
        var side = ReadSidecar(id);
        float gloss = side != null ? side.gloss : 0.4f;
        float metal = side != null ? side.metal : 0f;
        if (diff != null) m.mainTexture = diff;
        m.SetFloat("_Glossiness", gloss);
        m.SetFloat("_Metallic", metal);
        Debug.Log("[L7it] scan material " + id + (diff != null ? " texture " + diff.width + "x" + diff.height : " NO TEXTURE")
                  + " gloss=" + gloss.ToString("0.00") + " metal=" + metal.ToString("0.00"));
        ScanMats[id] = m;
        return m;
    }

    // Place one instance, fitted to the sidecar height, standing on pos.
    public static GameObject Place(Transform parent, string id, Vector3 pos, float yaw)
    {
        var side = ReadSidecar(id);
        if (side == null) return null;
        int verts, tris;
        var tpl = Template(id, out verts, out tris);
        if (tpl == null) return null;

        var go = UnityEngine.Object.Instantiate(tpl, parent);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        var mf = go.GetComponent<MeshFilter>();
        float h = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds.size.y : 0f;
        float fit = h > 0.0001f ? side.height / h : 1f;
        go.transform.localScale = Vector3.one * fit;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        float half = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds.min.y * fit : 0f;
        go.transform.position = new Vector3(pos.x, pos.y - half, pos.z);

        Debug.Log("[L7it] scan placed " + id + " fit=" + fit.ToString("F4")
                  + " height=" + side.height.ToString("F2") + "m verts=" + verts + " tris=" + tris
                  + (string.IsNullOrEmpty(side.note) ? "" : " note=" + side.note));
        return go;
    }
}
