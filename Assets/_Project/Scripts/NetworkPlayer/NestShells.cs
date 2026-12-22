using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SporeSlop.NetworkPlay
{
    // Visuals only. Slot numbers, never alleles, determine the pattern and location.
    internal sealed class NestShells : System.IDisposable
    {
        readonly Transform _nest;
        readonly List<MeshRenderer> _views = new();
        readonly MaterialPropertyBlock _tint = new();
        readonly List<int> _visible = new();
        static readonly int ColorId = Shader.PropertyToID("_BaseColor");
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        Material _shell, _veins;
        Mesh _mesh;
        int _selection = -1;
        bool _dirty = true;

        public NestShells(Transform nest) => _nest = nest;
        public void Changed(NetworkListEvent<byte> _) => _dirty = true;

        public void Draw(NetworkList<byte> shells, int selection)
        {
            if (_dirty || _selection != selection)
            {
                _selection = selection;
                _dirty = false;
                Layout(shells);
            }
            if (selection < 0 || selection >= _views.Count || _views[selection] == null)
                return;
            var target = _views[selection].transform;
            var pos = target.localPosition;
            pos.y = .43f + .035f * Mathf.Sin(Time.time * 4f);
            target.localPosition = pos;
        }

        void Layout(NetworkList<byte> shells)
        {
            for (int i = _views.Count - 1; i >= shells.Count; i--)
            {
                if (_views[i] != null) Object.Destroy(_views[i].gameObject);
                _views.RemoveAt(i);
            }
            _visible.Clear();
            for (int i = 0; i < shells.Count; i++)
            {
                if (i == _views.Count)
                    _views.Add(null);
                if (shells[i] == 0)
                {
                    if (_views[i] != null) Object.Destroy(_views[i].gameObject);
                    continue;
                }
                if (_views[i] == null)
                    _views[i] = MakeShell(i);
                _visible.Add(i);
            }

            // Fill the rim in successive pairs. Shrink crowded clutches without limiting game state.
            int rows = Mathf.Max(1, Mathf.CeilToInt(_visible.Count / 18f));
            float size = Mathf.Min(1f, 3f / rows);
            for (int i = 0; i < _visible.Count; i++)
            {
                int slot = _visible[i];
                bool spent = shells[slot] == 2;
                bool selected = slot == _selection;
                var view = _views[slot];
                float angle = (i % 18 * 7 + .5f * (i / 18)) * 2f * Mathf.PI / 18;
                float radius = 1.15f - .35f * size * (i / 18);
                view.transform.localPosition = new Vector3(Mathf.Sin(angle) * radius, .13f,
                    Mathf.Cos(angle) * radius);
                view.transform.localRotation = Quaternion.Euler(0, angle * Mathf.Rad2Deg, spent ? 26f : 5f);
                view.transform.localScale = new Vector3(1, spent ? .6f : 1f, 1) * (selected ? 1.16f : size);
                _tint.SetColor(ColorId, selected ? new Color(.86f, 1f, .85f) :
                    spent ? new Color(.29f, .28f, .22f) : new Color(.96f, .69f, .30f));
                _tint.SetColor(Emission, selected ? new Color(.17f, .48f, .34f) :
                    spent ? Color.black : new Color(.14f, .058f, .008f));
                view.SetPropertyBlock(_tint, 0);
            }
        }

        MeshRenderer MakeShell(int slot)
        {
            if (_mesh == null)
            {
                _mesh = BuildMesh();
                _shell = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                _shell.EnableKeyword("_EMISSION");
                _shell.SetFloat("_Smoothness", .36f);
                _veins = new Material(_shell) { color = new Color(.37f, .26f, .13f) };
            }
            var egg = new GameObject($"Nest egg {slot + 1}", typeof(MeshFilter), typeof(MeshRenderer));
            egg.transform.SetParent(_nest, false);
            egg.GetComponent<MeshFilter>().sharedMesh = _mesh;
            var view = egg.GetComponent<MeshRenderer>();
            view.sharedMaterials = new[] { _shell, _veins };
            return view;
        }

        // A tapered, ribbed shell with a dark basal band and interrupted flecks near its crown.
        static Mesh BuildMesh()
        {
            const int around = 24, levels = 16;
            var vertices = new Vector3[(levels + 1) * around];
            var surface = new List<int>();
            var markings = new List<int>();
            for (int y = 0; y <= levels; y++)
            {
                float t = Mathf.PI * y / levels;
                float r = .167f * Mathf.Sin(t) * (1f + .17f * Mathf.Cos(t));
                for (int x = 0; x < around; x++)
                {
                    float a = Mathf.PI * 2 * x / around + .14f * Mathf.Sin(t);
                    float radius = r * (1f + .042f * Mathf.Cos(a * 6f));
                    int v = y * around + x;
                    vertices[v] = new Vector3(radius * Mathf.Sin(a), .231f * (1f - Mathf.Cos(t)), radius * Mathf.Cos(a));
                    if (y == levels) continue;
                    int w = y * around + (x + 1) % around;
                    var triangles = y < 3 || y == 4 && x % 4 != 0 || (y == 11 || y == 12) && x % 4 == 0
                        ? markings : surface;
                    triangles.Add(v); triangles.Add(w); triangles.Add(v + around);
                    triangles.Add(w); triangles.Add(w + around); triangles.Add(v + around);
                }
            }
            var mesh = new Mesh { name = "Plyukh shell", vertices = vertices, subMeshCount = 2 };
            mesh.SetTriangles(surface, 0);
            mesh.SetTriangles(markings, 1);
            mesh.RecalculateNormals();
            return mesh;
        }

        public void Dispose()
        {
            foreach (var view in _views)
                if (view != null) Object.Destroy(view.gameObject);
            Object.Destroy(_mesh);
            Object.Destroy(_shell);
            Object.Destroy(_veins);
        }
    }
}
