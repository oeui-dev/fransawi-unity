using UnityEngine;

namespace L7it
{
    // Closed loop, every frame, so it cannot drift or accumulate.
    //
    // The imported CC0 bodies do not stand on their own root, and no single measurement taken
    // once has proved trustworthy: renderer bounds can be a stale bind-pose AABB, and the model
    // can hold more than one renderer. So this measures the lowest real vertex across every
    // renderer under the model, then corrects the root by the difference, and measures again
    // next frame. If the character already stands the correction is zero and nothing moves.
    public class FootPlant : MonoBehaviour
    {
        public float GroundY;
        public bool Done;
        public float LastDrop;
        public float LastMin;
        public float LastHeight;
        public float LastScale;
        public int LastVerts;
        public int LastRenderers;
        public string Note = "";

        int _frames, _stable;
        Mesh _baked;
        readonly System.Collections.Generic.HashSet<string> _unreadable = new System.Collections.Generic.HashSet<string>();

        void LateUpdate()
        {
            if (Done) return;
            _frames++;
            if (_frames < 2) return;                       // let the animator pose it first

            if (_baked == null) _baked = new Mesh();

            float minY = float.MaxValue, maxY = float.MinValue;
            int verts = 0, renderers = 0;

            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r is SkinnedMeshRenderer smr)
                {
                    smr.updateWhenOffscreen = true;        // otherwise the AABB is a stale bind pose
                    smr.BakeMesh(_baked);
                    var v = _baked.vertices;
                    if (v == null || v.Length == 0) continue;
                    var m = smr.transform.localToWorldMatrix;
                    for (int i = 0; i < v.Length; i++)
                    {
                        float y = m.MultiplyPoint3x4(v[i]).y;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                    verts += v.Length; renderers++;
                }
                else if (r is MeshRenderer)
                {
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) continue;
                    // A mesh from a non-readable FBX throws on .vertices, and the throw aborts this
                    // whole LateUpdate - so that character never settles and nobody is told. Hair and
                    // the stand-in bodies were exactly this: 3,707 throws in one console, and only two
                    // of twelve characters ever reached "settled". Skip it, and say so once.
                    if (!mf.sharedMesh.isReadable)
                    {
                        // A warning, not a log, and it says what was not done. A guard that gives up
                        // quietly is a guard that reports success by not measuring: six characters
                        // printed "skip" on the street plates while their plates were called settled.
                        if (_unreadable.Add(mf.sharedMesh.name))
                            Debug.LogWarning("[L7it] footplant skip " + mf.sharedMesh.name
                                             + " on " + name + " - mesh is not readable, the foot was NOT measured for this character");
                        continue;
                    }
                    var v = mf.sharedMesh.vertices;
                    if (v == null || v.Length == 0) continue;
                    var m = r.transform.localToWorldMatrix;
                    for (int i = 0; i < v.Length; i++)
                    {
                        float y = m.MultiplyPoint3x4(v[i]).y;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                    verts += v.Length; renderers++;
                }
            }

            if (renderers == 0 || minY == float.MaxValue)
            {
                if (_frames > 30) { Done = true; Note = "no geometry"; }
                return;
            }

            LastMin = minY;
            LastHeight = maxY - minY;
            LastScale = transform.lossyScale.y;
            LastVerts = verts;
            LastRenderers = renderers;

            float corr = GroundY - minY;
            if (Mathf.Abs(corr) < 0.004f)                      // close enough: stop, do not jitter
            {
                if (++_stable >= 3)
                {
                    Done = true;
                    Note = "settled";
                    // ground= and posY= are here because one character settled at min=400.002 while
                    // every other settled at 0.160, and nothing in the line said which ground it had
                    // been asked to stand on. Now the line carries the question and the answer.
                    Debug.Log("[L7it] footplant " + name + " settled min=" + minY.ToString("0.000")
                              + " h=" + LastHeight.ToString("0.000") + " scale=" + LastScale.ToString("0.000")
                              + " verts=" + verts + " renderers=" + renderers
                              + " ground=" + GroundY.ToString("0.000") + " posY=" + transform.position.y.ToString("0.000"));
                }
                return;
            }

            _stable = 0;
            corr = Mathf.Clamp(corr, -1.5f, 1.5f);
            transform.position += Vector3.up * corr;
            LastDrop = corr;

            if (_frames > 120) { Done = true; Note = "gave up after 120 frames"; }
        }
    }
}
