using SporeSlop.Genetics;
using UnityEngine;

namespace SporeSlop.Player
{
    // Cosmetic only. Neither the spring nor the gust adds physics to the common rig.
    internal sealed class MutationDisplay
    {
        readonly PlyukhAppearance _rig;
        readonly PlyukhSound _sound;
        readonly Transform _left, _right;
        readonly TailMesh _folded;
        TailMesh _coil;
        internal Transform Spring { get; }
        readonly MaterialPropertyBlock _tint = new();
        LineRenderer _gust;
        MutationActions _actor;
        Vector3 _cheekSize, _origin, _forward, _release;
        float _radius, _reach, _opened, _fired = -1f, _popped = -1f;
        bool _armed;
        internal Transform Cheeks { get; }

        internal MutationDisplay(PlyukhAppearance rig)
        {
            _rig = rig;
            _sound = rig.GetComponent<PlyukhSound>();
            var mount = System.Array.Find(rig.sockets, s => s.id == "tail").root;
            Spring = new GameObject("Coiled tail").transform;
            Spring.SetParent(mount.parent, false);
            Spring.localPosition = mount.localPosition;
            Spring.localRotation = mount.localRotation;
            Spring.gameObject.SetActive(false);
            _folded = new TailMesh(this, Spring, "Resting curl", 36);
            for (int i = 0; i < _folded.Path.Length; i++)
            {
                float t = i / (float)(_folded.Path.Length - 1);
                float a = t * 3f * Mathf.PI;
                float r = Mathf.Lerp(.25f, .045f, t);
                _folded.Path[i] = new Vector3(.1f * t, -Mathf.Sin(a) * r, -.31f + Mathf.Cos(a) * r);
            }
            _folded.Build(.07f, Vector3.right);
            var head = rig.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head);
            Cheeks = new GameObject("Air sacs").transform;
            Cheeks.SetParent(head, false);
            Cheeks.gameObject.SetActive(false);
            _left = Cheek("Left cheek");
            _right = Cheek("Right cheek");
        }

        Transform Cheek(string name)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(Cheeks, false);
            part.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            Tint(part.GetComponent<MeshRenderer>(), new Color(.97f, .43f, .27f));
            return part.transform;
        }

        void Tint(Renderer renderer, Color color)
        {
            renderer.sharedMaterial = _rig.Skin.sharedMaterial;
            _tint.SetTexture("_BaseMap", Texture2D.whiteTexture);
            _tint.SetColor("_BaseColor", color);
            renderer.SetPropertyBlock(_tint);
        }

        internal void Fit(CreatureForm form)
        {
            var size = form.headHalfSize;
            Vector3 center = form.headCenter + new Vector3(0, -.27f * size.y, .45f * size.z);
            _left.localPosition = center - Vector3.right * (.78f * size.x);
            _right.localPosition = center + Vector3.right * (.78f * size.x);
            _cheekSize = new Vector3(size.x * .38f, size.y * .46f, size.z * .42f);
            _left.localScale = _right.localScale = _cheekSize;
        }

        LineRenderer Line(string name, Color color, int points)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(_rig.transform, false);
            line.useWorldSpace = true;
            line.generateLightingData = true;
            line.numCapVertices = 4;
            line.numCornerVertices = 2;
            line.positionCount = points;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Tint(line, color);
            return line;
        }

        internal void SetTail(bool open, MutationActions actor, float radius)
        {
            _actor = actor;
            _radius = radius;
            _armed = open;
            _folded.Visible = !open;
            if (open)
            {
                _coil ??= new TailMesh(this, _rig.transform, "Spring", 55);
                _coil.Visible = true;
                _opened = Time.time;
            }
            else if (_coil != null) _coil.Visible = false;
        }

        internal void Pulse(MutationAction action, MutationActions actor, float reach)
        {
            _actor = actor;
            _sound?.MutationPulse(action == MutationAction.Sneeze);
            if (action == MutationAction.Sneeze)
            {
                _gust ??= Line("Gust", new Color(.77f, .95f, 1f), 38);
                _gust.enabled = true;
                _fired = Time.time;
                _forward = actor.Forward;
                _origin = actor.transform.position + Vector3.up * .52f;
                _reach = reach;
            }
            else
            {
                // A contact can start and consume the pad in a single network tick.
                _coil ??= new TailMesh(this, _rig.transform, "Spring", 55);
                _coil.Visible = true;
                _popped = Time.time;
                _release = actor.Pad;
            }
        }

        internal void Dispose()
        {
            _folded.Dispose();
            _coil?.Dispose();
        }

        // Reuse a low-poly tube. Only the deployed spring needs a moving centreline.
        sealed class TailMesh
        {
            const int Sides = 9;
            readonly Mesh _mesh;
            readonly MeshRenderer _renderer;
            readonly Vector3[] _points, _normals;
            public readonly Vector3[] Path;
            public bool Visible { get => _renderer.enabled; set => _renderer.enabled = value; }

            public TailMesh(MutationDisplay owner, Transform parent, string name, int count)
            {
                var obj = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                obj.transform.SetParent(parent, false);
                _renderer = obj.GetComponent<MeshRenderer>();
                owner.Tint(_renderer, new Color(.22f, .8f, .66f));
                Path = new Vector3[count];
                _points = new Vector3[count * Sides];
                _normals = new Vector3[_points.Length];
                _mesh = new Mesh { name = name };
                _mesh.MarkDynamic();
                obj.GetComponent<MeshFilter>().sharedMesh = _mesh;
                int[] triangles = new int[(count - 1) * Sides * 6];
                for (int i = 0; i < (count - 1) * Sides; i++)
                {
                    int next = (i + 1) % Sides == 0 ? i + 1 - Sides : i + 1;
                    int k = i * 6;
                    triangles[k] = i;
                    triangles[k + 1] = next;
                    triangles[k + 2] = i + Sides;
                    triangles[k + 3] = i + Sides;
                    triangles[k + 4] = next;
                    triangles[k + 5] = next + Sides;
                }
                _mesh.vertices = _points;
                _mesh.triangles = triangles;
            }

            public void Build(float thickness, Vector3 normal)
            {
                for (int i = 0; i < Path.Length; ++i)
                {
                    Vector3 tangent = (Path[Mathf.Min(i + 1, Path.Length - 1)] - Path[Mathf.Max(0, i - 1)]).normalized;
                    if (tangent == Vector3.zero) tangent = Vector3.forward;
                    Vector3.OrthoNormalize(ref tangent, ref normal);
                    Vector3 binormal = Vector3.Cross(tangent, normal);
                    float t = i / (float)(Path.Length - 1);
                    float radius = thickness * (1f - .42f * t);
                    if (i == Path.Length - 1 || i == 0) radius = 0f;
                    for (int j = 0; j < Sides; ++j)
                    {
                        float angle = j * (2f * Mathf.PI / Sides);
                        int k = i * Sides + j;
                        _normals[k] = normal * Mathf.Cos(angle) + binormal * Mathf.Sin(angle);
                        _points[k] = Path[i] + radius * _normals[k];
                    }
                }
                _mesh.vertices = _points;
                _mesh.normals = _normals;
                _mesh.RecalculateBounds();
            }

            public void Dispose() => Object.Destroy(_mesh);
        }

        internal void Reset()
        {
            _armed = false;
            _folded.Visible = true;
            _fired = _popped = -1f;
            if (_coil != null) _coil.Visible = false;
            if (_gust != null) _gust.enabled = false;
        }

        internal void Tick()
        {
            if (_gust != null && _gust.enabled)
            {
                float t = Mathf.Clamp01((Time.time - _fired) / .32f);
                _left.localScale = _right.localScale = _cheekSize * (1f + .85f * (1f - t) * (1f - t));
                _gust.enabled = t < 1f;
                _gust.widthMultiplier = .068f * (1f - t);
                Vector3 side = Vector3.Cross(Vector3.up, _forward);
                for (int i = 0; i < _gust.positionCount; i++)
                {
                    float u = i / (float)(_gust.positionCount - 1);
                    float a = u * 4.5f * Mathf.PI + t * 5f;
                    Vector3 rim = Mathf.Sin(a) * side + Mathf.Cos(a) * Vector3.up;
                    _gust.SetPosition(i, _origin + _forward * (.35f + (_reach - .35f) * t * u)
                        + rim * (.045f + (.08f + .65f * u) * t));
                }
            }

            if (_coil == null || !_coil.Visible) return;
            float pop = Mathf.Clamp01((Time.time - _popped) / .28f);
            if (!_armed && pop >= 1f)
            {
                _coil.Visible = false;
                return;
            }
            Vector3 forward = _actor.Forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 pad = _armed ? _actor.Pad : _release;
            float spread = _armed ? Mathf.SmoothStep(0f, 1f, (Time.time - _opened) / .12f) : 1f;
            float lift = _armed ? 0f : Mathf.Sin(pop * Mathf.PI) * .68f;
            float thickness = .076f * (_armed ? 1f : Mathf.Sqrt(1f - pop));
            Vector3 start = Spring.position;
            Vector3 bend = _actor.Feet + right * 1.05f + Vector3.up * .2f - forward * .35f;
            Vector3 edge = pad + right * (_radius * .91f) + Vector3.up * .085f;
            for (int i = 0; i < _coil.Path.Length; ++i)
            {
                Vector3 point;
                if (i < 10)
                {
                    float t = i * .1f;
                    point = Vector3.Lerp(Vector3.Lerp(start, bend, t), Vector3.Lerp(bend, edge, t), t);
                }
                else
                {
                    float t = (i - 10) / (float)(_coil.Path.Length - 11);
                    float angle = t * 5.3f * Mathf.PI;
                    float r = _radius * Mathf.Lerp(.91f, .1f, t);
                    point = pad + (Mathf.Cos(angle) * right + Mathf.Sin(angle) * forward) * r
                        + Vector3.up * (.085f + t * (.13f + lift + .024f * Mathf.Sin(Time.time * 12f)));
                }
                _coil.Path[i] = _rig.transform.InverseTransformPoint(Vector3.Lerp(start, point, spread));
            }
            _coil.Build(thickness, _rig.transform.InverseTransformDirection(Vector3.up));
        }
    }
}
