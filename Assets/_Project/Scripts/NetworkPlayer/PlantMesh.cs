using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SporeSlop.NetworkPlay
{
    // One writable copy per existing Blender batch. Weld UV/normal seams for
    // indexing only. The source mesh and shared palette material stay intact.
    internal sealed class PlantMesh
    {
        internal enum Kind { Fan, Flower, Crown }

        internal sealed class Plant
        {
            internal readonly Vector3 Root, Tip;
            internal readonly float Height;
            internal readonly Kind Type;
            internal Vector3 Bend, Velocity, Pressure, RenderedBend;
            internal float Flattened, NextPollen;
            internal bool Active, Shaken;
            internal Vector3 Pulse;
            internal float Delay;
            internal readonly List<int> Vertices = new();

            internal Plant(Kind type, Vector3 bottom, Vector3 top)
            {
                Root = bottom;
                Tip = top;
                Height = Mathf.Max(.1f, top.y - bottom.y);
                Type = type;
            }
        }

        static readonly int Wind = Shader.PropertyToID("_ShoreWind");
        readonly MeshRenderer _renderer;
        readonly Material _originalMaterial, _windMaterial;
        readonly MeshFilter _filter;
        readonly Mesh _original, _copy;
        readonly Vector3[] _rest, _restNormals, _points, _normals;
        readonly Matrix4x4 _toWorld, _toMesh;
        readonly List<Plant> _plants = new();

        internal PlantMesh(MeshFilter filter, Kind type, List<Plant> all, Shader breezeShader)
        {
            _filter = filter;
            _original = filter.sharedMesh;
            _copy = Object.Instantiate(_original);
            _copy.MarkDynamic();
            var bounds = _copy.bounds;
            _toMesh = filter.transform.worldToLocalMatrix;
            _toWorld = filter.transform.localToWorldMatrix;
            bounds.Expand(4f * _toMesh.MultiplyVector(Vector3.up).magnitude);
            _copy.bounds = bounds;
            _points = _copy.vertices;
            _normals = _copy.normals;
            _rest = (Vector3[])_points.Clone();
            _restNormals = (Vector3[])_normals.Clone();
            Index(type);
            all.AddRange(_plants);
            if (breezeShader && breezeShader.isSupported)
            {
                _renderer = filter.GetComponent<MeshRenderer>();
                _originalMaterial = _renderer.sharedMaterial;
                _windMaterial = new Material(_originalMaterial) { shader = breezeShader };
                _renderer.sharedMaterial = _windMaterial;
                BakeWind();
            }
            filter.sharedMesh = _copy;
        }

        // All pieces of a flower use the same pivot. Unassigned ground markings
        // get zero weight. Keep the rest positions for fading wind during contact.
        void BakeWind()
        {
            var pivots = new Vector4[_rest.Length];
            foreach (var p in _plants)
            {
                float strength = p.Type == Kind.Crown ? .35f : 1f;
                foreach (int i in p.Vertices)
                {
                    float height = _toWorld.MultiplyPoint3x4(_rest[i]).y - p.Root.y;
                    float weight = Mathf.Clamp01(height * 1.55f / p.Height);
                    pivots[i] = new Vector4(p.Root.x, p.Root.y, p.Root.z, strength * weight);
                }
            }
            _copy.SetUVs(3, pivots);
            _copy.SetUVs(4, _rest);
        }

        internal void SetWind(Vector4 wind)
        {
            if (_windMaterial) _windMaterial.SetVector(Wind, wind);
        }

        // Each fan is one island. A flower has three disconnected pieces
        // (stem, bud and bright tip). The large crown shares a single trunk.
        void Index(Kind type)
        {
            var parent = new int[_rest.Length];
            int Find(int i)
            {
                while (i != parent[i])
                {
                    parent[i] = parent[parent[i]];
                    i = parent[i];
                }
                return i;
            }

            var seam = new Dictionary<Vector3, int>();
            for (int i = 0; i < _rest.Length; i++)
            {
                if (!seam.TryGetValue(_rest[i], out int first))
                {
                    first = i;
                    seam.Add(_rest[i], first);
                }
                parent[i] = first;
            }
            var indices = _original.triangles;
            for (int i = 0; i < indices.Length; i += 3)
            {
                int root = Find(indices[i]);
                parent[Find(indices[i + 1])] = root;
                parent[Find(indices[i + 2])] = root;
            }

            var parts = new Dictionary<int, List<int>>();
            for (int i = 0; i < _rest.Length; i++)
            {
                int id = Find(i);
                if (!parts.TryGetValue(id, out var group)) parts[id] = group = new List<int>();
                group.Add(i);
            }
            Vector3 World(int i) => _toWorld.MultiplyPoint3x4(_rest[i]);
            var buds = new List<(List<int> vertices, Bounds bounds)>();
            var caps = new List<(List<int> vertices, Bounds bounds)>();
            var trunk = new List<int>();
            foreach (var group in parts.Values)
            {
                var bounds = new Bounds(World(group[0]), Vector3.zero);
                foreach (int i in group) bounds.Encapsulate(World(i));
                if (type == Kind.Crown)
                {
                    if (bounds.size.y > .05f) trunk.AddRange(group); // Skip the flat ground markings.
                    continue;
                }
                if (type == Kind.Flower && bounds.size.y < 3f * Mathf.Max(bounds.size.x, bounds.size.z))
                {
                    if (bounds.size.y < .01f) caps.Add((group, bounds));
                    else buds.Add((group, bounds));
                    continue;
                }
                var plant = new Plant(type, End(group, bounds.min.y), End(group, bounds.max.y));
                plant.Vertices.AddRange(group);
                _plants.Add(plant);
            }
            if (trunk.Count > 0)
            {
                var bounds = new Bounds(World(trunk[0]), Vector3.zero);
                foreach (int i in trunk) bounds.Encapsulate(World(i));
                var crown = new Plant(type, End(trunk, bounds.min.y), End(trunk, bounds.max.y));
                crown.Vertices.AddRange(trunk);
                _plants.Add(crown);
            }
            // The flat bright disk sits just above its bud. On the arch one
            // disk is nearer to a taller neighbour's stem than to its own.
            foreach (var cap in caps)
            {
                List<int> nearest = null;
                float best = float.MaxValue;
                foreach (var bud in buds)
                {
                    Vector3 top = bud.bounds.center + Vector3.up * bud.bounds.extents.y;
                    float d = (cap.bounds.center - top).sqrMagnitude;
                    if (d >= best) continue;
                    nearest = bud.vertices;
                    best = d;
                }
                nearest?.AddRange(cap.vertices);
            }
            foreach (var piece in buds)
            {
                Plant nearest = null;
                float best = float.MaxValue;
                foreach (var p in _plants)
                {
                    float d = (piece.bounds.center - p.Tip).sqrMagnitude;
                    if (d >= best) continue;
                    nearest = p;
                    best = d;
                }
                nearest?.Vertices.AddRange(piece.vertices);
            }

            Vector3 End(List<int> group, float y)
            {
                Vector3 sum = Vector3.zero;
                int count = 0;
                foreach (int i in group)
                {
                    Vector3 v = World(i);
                    if (Mathf.Abs(v.y - y) > .015f) continue;
                    sum += v;
                    count++;
                }
                return sum / count;
            }
        }

        internal void Render()
        {
            bool dirty = false;
            foreach (var p in _plants)
            {
                if (!p.Active) continue;
                // A resting stone can keep a plant active indefinitely. Compare
                // with the last uploaded bend so tiny changes still accumulate.
                // Always restore the exact rest vertices after release or reset.
                const float minimumDegrees = .01f;
                bool resting = p.Bend.sqrMagnitude == 0f;
                if (resting) p.Active = false;
                else if ((p.Bend - p.RenderedBend).sqrMagnitude < minimumDegrees * minimumDegrees) continue;
                p.RenderedBend = p.Bend;
                dirty = true;
                float angle = p.Bend.magnitude;
                Vector3 axis = Vector3.Cross(Vector3.up, p.Bend);
                Quaternion rotation = Quaternion.AngleAxis(angle, axis);
                Quaternion normal = Quaternion.AngleAxis(angle, _toMesh.MultiplyVector(axis));
                foreach (int i in p.Vertices)
                {
                    if (angle == 0f)
                    {
                        _points[i] = _rest[i];
                        _normals[i] = _restNormals[i];
                        continue;
                    }
                    var offset = _toWorld.MultiplyPoint3x4(_rest[i]) - p.Root;
                    float weight = Mathf.Clamp01(offset.y * 1.55f / p.Height);
                    var moved = Vector3.LerpUnclamped(offset, rotation * offset, weight);
                    moved.y = Mathf.Max(moved.y, offset.y * .12f);
                    _points[i] = _toMesh.MultiplyPoint3x4(p.Root + moved);
                    _normals[i] = Vector3.LerpUnclamped(_restNormals[i], normal * _restNormals[i], weight).normalized;
                }
            }
            if (!dirty) return;
            _copy.SetVertices(_points, 0, _points.Length, MeshUpdateFlags.DontRecalculateBounds);
            _copy.SetNormals(_normals, 0, _normals.Length, MeshUpdateFlags.DontRecalculateBounds);
        }

        internal void Release()
        {
            if (_filter && _filter.sharedMesh == _copy) _filter.sharedMesh = _original;
            if (_renderer && _renderer.sharedMaterial == _windMaterial) _renderer.sharedMaterial = _originalMaterial;
            if (_windMaterial) Object.Destroy(_windMaterial);
            Object.Destroy(_copy);
        }
    }
}
