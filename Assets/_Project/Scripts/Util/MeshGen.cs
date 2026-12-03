using System.Collections.Generic;
using UnityEngine;

namespace ZombieEscape
{
    /// <summary>Generates box meshes whose UVs are in world metres, so one tiling texture works on any box size.</summary>
    public static class MeshGen
    {
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();
        static readonly Dictionary<PrimitiveType, Mesh> prims = new Dictionary<PrimitiveType, Mesh>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { cache.Clear(); prims.Clear(); }

        public static Mesh Box(Vector3 size, float uvScale = 1f)
        {
            string key = $"{size.x:F3}_{size.y:F3}_{size.z:F3}_{uvScale:F2}";
            if (cache.TryGetValue(key, out var cached) && cached) return cached;

            var m = new Mesh { name = "Box_" + key };
            var h = size * 0.5f;
            var verts = new List<Vector3>(24);
            var norms = new List<Vector3>(24);
            var uvs = new List<Vector2>(24);
            var tris = new List<int>(36);

            void Face(Vector3 n, Vector3 u, Vector3 v, float hu, float hv, float hn)
            {
                int i = verts.Count;
                Vector3 c = n * hn;
                verts.Add(c - u * hu - v * hv);
                verts.Add(c - u * hu + v * hv);
                verts.Add(c + u * hu + v * hv);
                verts.Add(c + u * hu - v * hv);
                for (int k = 0; k < 4; k++)
                {
                    var q = verts[i + k];
                    norms.Add(n);
                    uvs.Add(new Vector2(Vector3.Dot(q, u), Vector3.Dot(q, v)) * uvScale);
                }
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 1);
                tris.Add(i); tris.Add(i + 3); tris.Add(i + 2);
            }

            Face(Vector3.forward, Vector3.right, Vector3.up, h.x, h.y, h.z);
            Face(Vector3.back, Vector3.left, Vector3.up, h.x, h.y, h.z);
            Face(Vector3.right, Vector3.back, Vector3.up, h.z, h.y, h.x);
            Face(Vector3.left, Vector3.forward, Vector3.up, h.z, h.y, h.x);
            Face(Vector3.up, Vector3.forward, Vector3.right, h.z, h.x, h.y);
            Face(Vector3.down, Vector3.right, Vector3.forward, h.x, h.z, h.y);

            m.SetVertices(verts);
            m.SetNormals(norms);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            m.RecalculateTangents();
            cache[key] = m;
            return m;
        }

        /// <summary>Quad with 0..1 UVs whose front faces local -Z (readable, not mirrored, when viewed from -Z).</summary>
        public static Mesh Quad(float w, float h)
        {
            string key = $"quad_{w:F3}_{h:F3}";
            if (cache.TryGetValue(key, out var cached) && cached) return cached;
            var m = new Mesh { name = key };
            m.vertices = new[]
            {
                new Vector3(-w / 2, -h / 2, 0), new Vector3(w / 2, -h / 2, 0),
                new Vector3(-w / 2, h / 2, 0), new Vector3(w / 2, h / 2, 0)
            };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            m.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            m.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            m.RecalculateBounds();
            m.RecalculateTangents();
            cache[key] = m;
            return m;
        }

        /// <summary>Unity's built-in primitive meshes (cube 1m, sphere d=1, cylinder h=2 d=1, capsule h=2 d=1).</summary>
        public static Mesh Primitive(PrimitiveType t)
        {
            if (prims.TryGetValue(t, out var m) && m) return m;
            var go = GameObject.CreatePrimitive(t);
            m = go.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(go);
            prims[t] = m;
            return m;
        }
    }
}
