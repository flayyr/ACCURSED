using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static class ShadowBatcher
{
    public class Batch
    {
        public Mesh mesh;
        public readonly List<Vector3> verts = new();   // offset from the object's pivot
        public readonly List<Vector3> pivots = new();  // world-space pivot (UV1)
        public readonly List<Vector2> uvs = new();
        public readonly List<int> tris = new();
    }

    public static readonly Dictionary<Texture2D, Batch> Batches = new();
    static readonly Dictionary<Sprite, (Vector2[] v, Vector2[] uv, ushort[] t)> cache = new();

    public static void Build()
    {
        foreach (var b in Batches.Values)
        {
            b.verts.Clear();
            b.pivots.Clear();
            b.uvs.Clear();
            b.tris.Clear();
        }

        foreach (var r in CustomDynamicLit.ShadowCasters)
        {
            if (r == null || !r.enabled) continue;

            var s = r.sprite;
            if (s == null) continue;

            if (!cache.TryGetValue(s, out var g))
                cache[s] = g = (s.vertices, s.uv, s.triangles);

            if (!Batches.TryGetValue(s.texture, out var b))
                Batches[s.texture] = b = new Batch();

            Matrix4x4 m = r.transform.localToWorldMatrix;
            Vector3 pivot = r.transform.position;
            int start = b.verts.Count;

            foreach (var v in g.v)
            {
                var local = new Vector3(r.flipX ? -v.x : v.x, r.flipY ? -v.y : v.y);
                // rotation and scale only; the shader adds the pivot after skewing
                b.verts.Add(m.MultiplyVector(local));
                b.pivots.Add(pivot);
            }

            b.uvs.AddRange(g.uv);
            foreach (var i in g.t) b.tris.Add(start + i);
        }

        foreach (var b in Batches.Values)
        {
            // Unity can destroy the mesh (for example when play mode stops)
            if (b.mesh == null)
            {
                b.mesh = new Mesh
                {
                    hideFlags = HideFlags.HideAndDontSave,
                    indexFormat = IndexFormat.UInt32
                };
                b.mesh.MarkDynamic();
            }

            b.mesh.Clear();
            b.mesh.SetVertices(b.verts);
            b.mesh.SetUVs(0, b.uvs);
            b.mesh.SetUVs(1, b.pivots);
            b.mesh.SetTriangles(b.tris, 0);
        }
    }
}