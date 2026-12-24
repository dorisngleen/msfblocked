using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace ChildPOV
{
    /// <summary>
    /// Loads the project's own smooth meshes (hands, Daddy's grip, laces) from Resources/Meshes/*.txt.
    /// Each file is a simple OBJ (v / vn / f lines) already in Unity's coordinates.
    /// </summary>
    public static class MeshLib
    {
        static readonly Dictionary<string, Mesh> _cache = new Dictionary<string, Mesh>();

        public static Mesh Get(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (_cache.TryGetValue(name, out var m) && m) return m;
            var ta = Resources.Load<TextAsset>("Meshes/" + name);
            if (ta == null) { Debug.LogWarning("[MeshLib] missing Resources/Meshes/" + name + ".txt"); return null; }
            m = Parse(ta.text, name);
            _cache[name] = m;
            return m;
        }

        static Mesh Parse(string text, string name)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var f = new List<int>();
            var inv = CultureInfo.InvariantCulture;
            foreach (var raw in text.Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length < 2) continue;
                var p = line.Split(' ');
                if (p[0] == "v") v.Add(new Vector3(float.Parse(p[1], inv), float.Parse(p[2], inv), float.Parse(p[3], inv)));
                else if (p[0] == "vn") n.Add(new Vector3(float.Parse(p[1], inv), float.Parse(p[2], inv), float.Parse(p[3], inv)));
                else if (p[0] == "f") { f.Add(int.Parse(p[1]) - 1); f.Add(int.Parse(p[2]) - 1); f.Add(int.Parse(p[3]) - 1); }
            }
            var m = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v);
            if (n.Count == v.Count) m.SetNormals(n);
            m.SetTriangles(f, 0);
            if (n.Count != v.Count) m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
