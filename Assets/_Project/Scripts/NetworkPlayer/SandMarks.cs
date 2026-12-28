using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SporeSlop.NetworkPlay
{
    // One world-space batch for the static BrineRun shore. Clip each imprint
    // against the authored sand faces once, including at the foot of the ramp.
    internal sealed class SandMarks
    {
        const int Capacity = 256;
        readonly List<(Vector3 a, Vector3 b, Vector3 c, Plane plane, Bounds bounds)> _faces = new();
        readonly List<Vector3> _positions = new(Capacity * 9);
        readonly List<Vector4> _data = new(Capacity * 9);
        readonly List<int> _indices = new(Capacity * 9);
        readonly Queue<int> _counts = new(Capacity);
        readonly Mesh _mesh;
        readonly GameObject _view;
        bool _dirty;

        struct Corner
        {
            internal Vector3 Point;
            internal Vector2 UV;
        }

        // A quad clipped by a triangle has at most seven corners.
        readonly Corner[] _quad = new Corner[4], _first = new Corner[8], _second = new Corner[8];

        internal SandMarks(MeshCollider ground, Vector2 sand, Material material)
        {
            var mesh = ground.sharedMesh;
            var vertices = mesh.vertices;
            var triangles = mesh.triangles;
            // BrineRun keeps a constant surface tag per face in UV2. UV0 can
            // span a full texture on the beach or a palette cell on the ramp.
            var uv = mesh.uv2;
            Vector3 World(int index) => ground.transform.TransformPoint(vertices[triangles[index]]);
            for (int i = 0; i < triangles.Length; i += 3)
            {
                if (uv[triangles[i]] != sand) continue;
                var a = World(i);
                var b = World(i + 1);
                var c = World(i + 2);
                var plane = new Plane(a, b, c);
                if (plane.normal.y <= .7f) continue;
                var bounds = new Bounds(a, Vector3.zero);
                bounds.Encapsulate(b);
                bounds.Encapsulate(c);
                _faces.Add((a, b, c, plane, bounds));
            }

            _mesh = new Mesh { name = "Sand impressions" };
            _mesh.MarkDynamic();
            _view = new GameObject(_mesh.name);
            _view.transform.SetParent(ground.transform.parent, true);
            _view.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var renderer = _view.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.sharedMaterial = material;
        }

        // Corners run clockwise as seen from above. Preserve the texture coordinates
        // through a turn so two adjoining sections share exactly the same edge.
        internal void Stamp(Vector3 start, Vector3 end, Vector3 fromSide, Vector3 toSide, int kind, float until)
        {
            _quad[0] = new Corner { Point = start - fromSide, UV = new Vector2(-1, -1) };
            _quad[1] = new Corner { Point = end - toSide, UV = new Vector2(-1, 1) };
            _quad[2] = new Corner { Point = end + toSide, UV = new Vector2(1, 1) };
            _quad[3] = new Corner { Point = start + fromSide, UV = new Vector2(1, -1) };
            // The sloped approach has many small faces. Clip only nearby ones.
            var bounds = new Bounds(_quad[0].Point, Vector3.zero);
            for (int i = 1; i < 4; ++i) bounds.Encapsulate(_quad[i].Point);
            bounds.Expand(Vector3.up * .5f);
            int before = _positions.Count;
            foreach (var face in _faces)
            {
                if (!face.bounds.Intersects(bounds)) continue;
                int n = Clip(_quad, 4, _first, face.a, face.b);
                n = Clip(_first, n, _second, face.b, face.c);
                n = Clip(_second, n, _first, face.c, face.a);
                if (n < 3 || Mathf.Abs(face.plane.GetDistanceToPoint(_first[0].Point)) > .24f) continue;
                for (int i = 1; i < n - 1; ++i)
                {
                    Add(_first[0], face.plane, kind, until);
                    Add(_first[i], face.plane, kind, until);
                    Add(_first[i + 1], face.plane, kind, until);
                }
            }
            int added = _positions.Count - before;
            if (added == 0) return;
            if (_counts.Count == Capacity) Retire();
            _counts.Enqueue(added);
            _dirty = true;
        }

        static int Clip(Corner[] input, int count, Corner[] output, Vector3 a, Vector3 b)
        {
            if (count < 3) return 0;
            Vector3 inward = Vector3.Cross(Vector3.up, b - a);
            int n = 0;
            var prev = input[count - 1];
            float d = Vector3.Dot(prev.Point - a, inward);
            for (int i = 0; i < count; ++i)
            {
                var current = input[i];
                float next = Vector3.Dot(current.Point - a, inward);
                if ((d < 0f) != (next < 0f))
                {
                    float t = d / (d - next);
                    output[n++] = new Corner
                    {
                        Point = Vector3.Lerp(prev.Point, current.Point, t),
                        UV = Vector2.Lerp(prev.UV, current.UV, t)
                    };
                }
                if (next >= 0f) output[n++] = current;
                prev = current;
                d = next;
            }
            return n;
        }

        void Add(Corner corner, Plane plane, int kind, float until)
        {
            var p = corner.Point;
            p.y += .004f - plane.GetDistanceToPoint(p) / plane.normal.y;
            _positions.Add(p);
            _data.Add(new Vector4(corner.UV.x, corner.UV.y, kind, until));
        }

        void Retire()
        {
            int count = _counts.Dequeue();
            _positions.RemoveRange(0, count);
            _data.RemoveRange(0, count);
            _dirty = true;
        }

        internal void Flush()
        {
            while (_counts.Count > 0 && _data[0].w <= Time.time) Retire();
            if (!_dirty) return;
            _dirty = false;
            while (_indices.Count < _positions.Count) _indices.Add(_indices.Count);
            _mesh.Clear();
            _mesh.SetVertices(_positions);
            _mesh.SetUVs(0, _data);
            _mesh.SetIndices(_indices, 0, _positions.Count, MeshTopology.Triangles, 0);
        }

        internal void Clear()
        {
            _counts.Clear();
            _positions.Clear();
            _data.Clear();
            _mesh.Clear();
            _dirty = false;
        }

        internal void Release()
        {
            Object.Destroy(_view);
            Object.Destroy(_mesh);
        }
    }
}
