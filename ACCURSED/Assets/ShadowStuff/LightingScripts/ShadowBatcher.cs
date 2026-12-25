using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;

public static class ShadowBatcher
{
    class Batch
    {
        public Mesh mesh;
        public readonly List<Vector3> verts = new();   // offset from the object's pivot
        public readonly List<Vector3> pivots = new();  // world-space pivot (UV1)
        public readonly List<Vector2> uvs = new();
        public readonly List<int> tris = new();
    }

    class Group
    {
        public readonly HashSet<SpriteRenderer> casters = new();
        public readonly Dictionary<Texture2D, Batch> batches = new();
        public bool dirty = true;

        int lastHash;
        public bool Changed()
        {
            var h = new System.HashCode();
            foreach (var r in casters)
            {
                if (r == null) continue;
                h.Add(r.sprite);
                h.Add(r.transform.localToWorldMatrix);
                h.Add(r.flipX);
                h.Add(r.flipY);
                h.Add(r.enabled);
            }
            int hash = h.ToHashCode();
            bool changed = hash != lastHash;
            lastHash = hash;
            return changed;
        }

        public void Build()
        {
            foreach (var b in batches.Values)
            {
                b.verts.Clear();
                b.pivots.Clear();
                b.uvs.Clear();
                b.tris.Clear();
            }

            foreach (var r in casters)
            {
                if (r == null || !r.enabled) continue;

                var s = r.sprite;
                if (s == null) continue;

                if (!cache.TryGetValue(s, out var g))
                    cache[s] = g = new Geometry(s);

                if (!batches.TryGetValue(g.texture, out var b))
                    batches[g.texture] = b = new Batch();

                Transform t = r.transform;
                Matrix4x4 m = t.localToWorldMatrix;
                Vector3 pivot = t.position;
                float fx = r.flipX ? -1f : 1f;
                float fy = r.flipY ? -1f : 1f;
                int start = b.verts.Count;

                foreach (var v in g.verts)
                {
                    b.verts.Add(m.MultiplyVector(new Vector3(v.x * fx, v.y * fy)));
                    b.pivots.Add(pivot);
                }

                b.uvs.AddRange(g.uvs);
                foreach (var i in g.tris) b.tris.Add(start + i);
            }

            foreach (var b in batches.Values)
            {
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

            dirty = false;
        }

        public void Draw(RasterCommandBuffer cmd, Material material)
        {
            foreach (var pair in batches)
            {
                var b = pair.Value;
                if (b.mesh == null || b.verts.Count == 0) continue;
                block.SetTexture("_MainTex", pair.Key);
                cmd.DrawMesh(b.mesh, Matrix4x4.identity, material, 0, 0, block);
            }
        }
    }

    // sprite data is copied once per sprite, not once per frame
    class Geometry
    {
        public readonly Vector2[] verts, uvs;
        public readonly ushort[] tris;
        public readonly Texture2D texture;

        public Geometry(Sprite s)
        {
            verts = s.vertices;
            uvs = s.uv;
            tris = s.triangles;
            texture = s.texture;
        }
    }

    static readonly Dictionary<Sprite, Geometry> cache = new();
    static readonly Group still = new(), moving = new();
    static readonly MaterialPropertyBlock block = new();
    static int builtFrame = -1;


    static readonly ProfilerMarker stillMarker = new("Shadows.BuildStill");
    static readonly ProfilerMarker movingMarker = new("Shadows.BuildMoving");

    public static void Add(SpriteRenderer r, bool isDynamic)
    {
        var group = isDynamic ? moving : still;
        group.casters.Add(r);
        group.dirty = true;
    }

    public static void Remove(SpriteRenderer r)
    {
        if (still.casters.Remove(r)) still.dirty = true;
        if (moving.casters.Remove(r)) moving.dirty = true;
    }

    // call this if a non-moving caster changes sprite, flip or transform
    public static void SetStaticDirty() => still.dirty = true;

    public static void Build()
    {
        if (builtFrame == Time.frameCount) return;  // once per frame, not per camera
        builtFrame = Time.frameCount;

        if (still.dirty)
            Debug.Log($"static rebuild: {still.casters.Count} still, {moving.casters.Count} moving");

        if (still.dirty)
            using (stillMarker.Auto()) still.Build();

        bool changed = moving.Changed();
        if (moving.dirty || changed)
            using (movingMarker.Auto()) moving.Build();
    }

    public static void Draw(RasterCommandBuffer cmd, Material material)
    {
        still.Draw(cmd, material);
        moving.Draw(cmd, material);
    }
}