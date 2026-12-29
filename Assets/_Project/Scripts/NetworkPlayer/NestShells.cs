using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SporeSlop.NetworkPlay
{
    // Both the travelling shell and its place on the rim use the parent's mark, never the child.
    internal sealed partial class NestShells : System.IDisposable
    {
        readonly ForageRoute _route;
        readonly NetworkPlayerView _view;
        readonly Transform _nest;
        readonly ClutchLabels _labels;
        static readonly Color[] Colors =
        {
            new(.38f, .34f, .30f), new(1f, .71f, .24f), new(.26f, .93f, .85f),
            new(1f, .46f, .39f), new(.74f, .62f, 1f)
        };
        readonly MeshRenderer[] _bands = new MeshRenderer[Colors.Length];
        readonly Mesh[] _meshes = new Mesh[Colors.Length];
        readonly int[] _counts = new int[Colors.Length], _positions = new int[Colors.Length];
        readonly List<MeshRenderer> _views = new();
        readonly MaterialPropertyBlock _tint = new();
        static readonly int ColorId = Shader.PropertyToID("_BaseColor");
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        Material _shell, _veins;
        int _selection = -1;
        bool _dirty = true;

        public NestShells(ForageRoute route, NetworkPlayerView view)
        {
            _route = route;
            _nest = route.NestPoint;
            _view = view;
            _labels = new ClutchLabels(view, _nest, _counts);
        }

        internal static Color Accent(int mark) => Color.Lerp(Colors[mark], Color.white, .25f);
        internal static string Ink(int mark) => ColorUtility.ToHtmlStringRGB(Accent(mark));
        internal static Quaternion Sector(int mark) => Quaternion.Euler(0, 45f + 90f * (mark - 1), 0);
        public void Changed(NetworkListEvent<byte> _) => _dirty = true;

        public void Draw(NetworkList<byte> shells, NetworkObject local, int selection)
        {
            bool ready = _route.Build && _route.Build.Ready;
            for (int mark = 1; mark < _bands.Length; ++mark)
            {
                bool show = ready && _view.Clutches[mark];
                if (show && !_bands[mark])
                {
                    var band = MakeView(_nest, $"Clutch {mark}", Weave(mark));
                    band.transform.localRotation = Sector(mark);
                    Paint(band, mark, false);
                    _bands[mark] = band;
                }
                if (_bands[mark] && _bands[mark].enabled != show) _bands[mark].enabled = show;
            }
            _labels.Visible = ready && local && _view.ShowClutches && _route.Nest.Flock.EndsAt == 0 &&
                (local.transform.position - _nest.position).sqrMagnitude <= 36f;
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
            System.Array.Clear(_counts, 0, _counts.Length);
            System.Array.Clear(_positions, 0, _positions.Length);
            for (int i = 0; i < shells.Count; i++)
                if (shells[i] != 0) ++_counts[Mark(shells[i])];
            for (int i = 0; i < shells.Count; i++)
            {
                if (i == _views.Count)
                    _views.Add(null);
                if (shells[i] == 0)
                {
                    if (_views[i] != null) Object.Destroy(_views[i].gameObject);
                    _views[i] = null;
                    continue;
                }
                int mark = Mark(shells[i]);
                var view = _views[i];
                if (!view) _views[i] = view = MakeView(_nest, $"Nest egg {i + 1}", Shell(mark));
                else view.GetComponent<MeshFilter>().sharedMesh = Shell(mark);
                bool selected = i == _selection && mark != 0;
                Place(view.transform, mark, _positions[mark]++, _counts[mark], selected);
                Paint(view, mark, selected);
            }
        }

        static int Mark(byte value) => value == NetworkNest.Spent ? 0 : value;

        static void Place(Transform item, int mark, int index, int count, bool selected)
        {
            if (mark == 0)
            {
                // Retired shells stay in the bowl, clear of the next generation's four places.
                float radius = .34f * Mathf.Sqrt((index + .5f) / count);
                var spin = Quaternion.Euler(0, index * 137.5f, 0);
                item.localPosition = spin * new Vector3(0, .08f, radius);
                item.localRotation = spin * Quaternion.Euler(0, 0, 42);
                item.localScale = new Vector3(1, .55f, 1) * Mathf.Min(.58f, 1.25f / Mathf.Sqrt(count));
                return;
            }
            // Only a crowded quarter shrinks. Keep subsequent rows inside the same arc.
            int rows = Mathf.CeilToInt(Mathf.Sqrt(count / 4f));
            int columns = Mathf.CeilToInt((float)count / rows);
            int row = index / columns;
            int width = Mathf.Min(columns, count - row * columns);
            float r = rows == 1 ? 1.06f : 1.18f - .52f * row / (rows - 1);
            float step = Mathf.Min(.41f / r, 1.36f / width);
            float offset = (index % columns - .5f * (width - 1)) * step;
            var turn = Sector(mark) * Quaternion.Euler(0, offset * Mathf.Rad2Deg, 0);
            float size = Mathf.Min(1f, Mathf.Min(1.42f / Mathf.Max(1, rows - 1), 3.64f * r / columns));
            item.localPosition = turn * new Vector3(0, .15f, r);
            item.localRotation = turn * Quaternion.Euler(0, 0, index % 2 == 0 ? 5 : -5);
            item.localScale = Vector3.one * (selected ? 1.13f : size);
        }

        internal void AttachTo(Transform grip, byte mark)
        {
            var shell = MakeView(grip, "Shell", Shell(mark));
            Paint(shell, mark, false);
            shell.transform.localPosition = Vector3.down * .231f;
        }

        void Paint(MeshRenderer view, int mark, bool selected)
        {
            var color = Colors[mark];
            _tint.SetColor(ColorId, selected ? Accent(mark) : color);
            _tint.SetColor(Emission, mark == 0 ? Color.black : color * (selected ? .65f : .16f));
            view.SetPropertyBlock(_tint, 0);
        }

        MeshRenderer MakeView(Transform parent, string name, Mesh mesh)
        {
            if (_shell == null)
            {
                _shell = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                _shell.EnableKeyword("_EMISSION");
                _shell.SetFloat("_Smoothness", .36f);
                _veins = new Material(_shell) { color = new Color(.28f, .20f, .16f) };
            }
            var egg = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            egg.transform.SetParent(parent, false);
            egg.GetComponent<MeshFilter>().sharedMesh = mesh;
            var view = egg.GetComponent<MeshRenderer>();
            view.sharedMaterials = new[] { _shell, _veins };
            return view;
        }

        Mesh Shell(int mark) => _meshes[mark] ??= BuildMesh(mark);

        static bool Pattern(int mark, int x, int y) => mark switch
        {
            1 => y is 8 or 9 && x % 6 < 2,                       // spots
            2 => y is 6 or 10,                                  // two rings
            3 => y >= 5 && y <= 11 && (x + y / 2) % 6 < 2,     // slanted bars
            4 => Mathf.Abs(y - 8) + Mathf.Abs(x % 6 - 3) <= 2,   // diamonds
            _ => false
        };

        static Vector3 EggPoint(int x, float y)
        {
            float t = Mathf.PI * y / 16;
            float a = Mathf.PI * 2 * x / 24 + .14f * Mathf.Sin(t);
            float r = .167f * Mathf.Sin(t) * (1f + .17f * Mathf.Cos(t)) * (1f + .042f * Mathf.Cos(a * 6f));
            return new Vector3(r * Mathf.Sin(a), .231f * (1f - Mathf.Cos(t)), r * Mathf.Cos(a));
        }

        static Mesh BuildMesh(int mark)
        {
            const int around = 24, levels = 16;
            var vertices = new Vector3[(levels + 1) * around];
            var surface = new List<int>();
            var markings = new List<int>();
            for (int y = 0; y <= levels; y++)
            {
                for (int x = 0; x < around; x++)
                {
                    int v = y * around + x;
                    vertices[v] = EggPoint(x, y);
                    if (y == levels) continue;
                    int w = y * around + (x + 1) % around;
                    var triangles = y < 3 || y == 12 && x % 4 == 0 || Pattern(mark, x, y)
                        ? markings : surface;
                    triangles.Add(v); triangles.Add(w); triangles.Add(v + around);
                    triangles.Add(w); triangles.Add(w + around); triangles.Add(v + around);
                }
            }
            return Finish($"Plyukh shell {mark}", vertices, surface, markings);
        }

        // A raised, curved binding of reeds. Repeat the shell motif around the outer lip.
        static Mesh Weave(int mark)
        {
            const int steps = 30, sides = 8;
            var vertices = new Vector3[(steps + 1) * sides];
            var surface = new List<int>();
            var markings = new List<int>();
            for (int i = 0; i <= steps; i++)
            {
                float angle = Mathf.Lerp(-40, 40, (float)i / steps);
                var turn = Quaternion.Euler(0, angle, 0);
                float taper = Mathf.Clamp01(Mathf.Min(i, steps - i) / 2f);
                for (int j = 0; j < sides; j++)
                {
                    float a = j * Mathf.PI * 2 / sides;
                    int v = i * sides + j;
                    vertices[v] = turn * new Vector3(0, .22f + .012f * Mathf.Cos(i * 2f) +
                        .071f * Mathf.Sin(a) * taper, 1.435f + .092f * Mathf.Cos(a) * taper);
                    if (i == steps) continue;
                    int w = i * sides + (j + 1) % sides;
                    var faces = Pattern(mark, i, 6 + j * 2) ? markings : surface;
                    faces.Add(v); faces.Add(v + sides); faces.Add(w);
                    faces.Add(w); faces.Add(v + sides); faces.Add(w + sides);
                }
            }
            return Finish($"Woven rim {mark}", vertices, surface, markings);
        }

        static Mesh Finish(string name, Vector3[] vertices, List<int> surface, List<int> markings)
        {
            var mesh = new Mesh { name = name, vertices = vertices, subMeshCount = 2 };
            mesh.SetTriangles(surface, 0);
            mesh.SetTriangles(markings, 1);
            mesh.RecalculateNormals();
            return mesh;
        }

        public void Dispose()
        {
            ClearHatches();
            foreach (var view in _views)
                if (view != null) Object.Destroy(view.gameObject);
            _labels.Dispose();
            foreach (var band in _bands)
                if (band)
                {
                    Object.Destroy(band.GetComponent<MeshFilter>().sharedMesh);
                    Object.Destroy(band.gameObject);
                }
            foreach (var mesh in _meshes) Object.Destroy(mesh);
            Object.Destroy(_shell);
            Object.Destroy(_veins);
        }
    }
}
