using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    // One stationary bed on the shared forage object. Only the host chooses which
    // cups opened. Late joiners get the same expiry times as current observers.
    [DisallowMultipleComponent]
    public sealed class ReedLanterns : NetworkBehaviour
    {
        public const int Capacity = 32; // ReedLanterns.shader, one bit per cup
        [SerializeField] MeshRenderer bed;
        [SerializeField] Vector3[] roots;
        [SerializeField, Range(.15f, .5f)] float touchRadius = .29f;
        [SerializeField, Range(1f, 10f)] float glowSeconds = 6f;
        [SerializeField, Min(.05f)] float retriggerSeconds = .45f;

        struct Contact
        {
            internal Vector3 Point;
            internal uint Inside;
        }

        // XZ = brush direction, Y = server time when this light goes out.
        NetworkList<Vector3> _flashes;
        readonly Collider[] _nearby = new Collider[48];
        Dictionary<Collider, Contact> _previous = new(12), _current = new(12);
        readonly Vector4[] _pose = new Vector4[Capacity];
        static readonly int Cups = Shader.PropertyToID("_Cups");
        MaterialPropertyBlock _block;
        Bounds _area;
        bool _lit;

        void Awake() => _flashes = new NetworkList<Vector3>();

        public override void OnNetworkSpawn()
        {
            if (!bed || roots == null || roots.Length == 0 || roots.Length > Capacity)
            {
                Debug.LogError("Missing or invalid reed bed", this);
                enabled = false;
                return;
            }

            _block = new MaterialPropertyBlock();
            _area = new Bounds(bed.transform.TransformPoint(roots[0]), Vector3.zero);
            foreach (var root in roots) _area.Encapsulate(bed.transform.TransformPoint(root));
            // Include the approach so the first crossing has a previous sample.
            _area.Expand(new Vector3(3.6f, 2.8f, 3.6f));
            if (IsServer) ResetBed();
        }

        internal void ResetBed()
        {
            _previous.Clear();
            _current.Clear();
            if (_flashes.Count == 0)
                foreach (var root in roots) _flashes.Add(default);
            else
                for (int i = 0; i < _flashes.Count; i++)
                    if (_flashes[i].y != 0) _flashes[i] = default;
        }

        void ClearLocal()
        {
            _previous.Clear();
            _current.Clear();
            if (bed) bed.SetPropertyBlock(null);
            _lit = false;
        }

        void OnDisable() => ClearLocal();
        public override void OnNetworkDespawn() => ClearLocal();

        static bool Sample(Collider shape, out Vector3 point, out float radius)
        {
            point = default;
            radius = 0;
            if (shape is CharacterController player)
            {
                if (!player.TryGetComponent(out NetworkGenes genes) || !genes.Alive) return false;
                point = genes.Feet;
                radius = player.radius;
                return true;
            }

            var body = shape.attachedRigidbody;
            if (!body || body.isKinematic) return false;
            var bounds = shape.bounds;
            if (body.TryGetComponent(out RollingStone stone))
            {
                if (stone.Returning) return false;
                radius = stone.Radius;
            }
            else
            {
                if (!body.TryGetComponent(out NetworkGrabbable prop) ||
                    prop.HolderClientId != NetworkGrabbable.NoHolder) return false;
                radius = Mathf.Max(bounds.extents.x, bounds.extents.z);
            }
            point = bounds.center;
            point.y = bounds.min.y;
            return true;
        }

        void FixedUpdate()
        {
            if (!IsSpawned || !IsServer) return;
            int count = Physics.OverlapBoxNonAlloc(_area.center, _area.extents, _nearby,
                Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float now = (float)NetworkManager.ServerTime.Time;
            _current.Clear();
            for (int j = 0; j < count; ++j)
            {
                var shape = _nearby[j];
                if (!Sample(shape, out var world, out float radius)) continue;
                var point = bed.transform.InverseTransformPoint(world);
                var contact = new Contact { Point = point };
                if (_previous.TryGetValue(shape, out var last))
                {
                    var delta = point - last.Point;
                    // Ignore resting objects, teleports, sea recovery and respawns.
                    float minimum = .08f * Time.fixedDeltaTime;
                    if (delta.sqrMagnitude < minimum * minimum) contact.Inside = last.Inside;
                    else if (delta.sqrMagnitude < 1f)
                        contact.Inside = Sweep(last, delta, radius + touchRadius, now);
                }
                _current[shape] = contact;
            }
            (_previous, _current) = (_current, _previous);
        }

        uint Sweep(Contact from, Vector3 delta, float reach, float now)
        {
            uint inside = 0;
            var heading = new Vector3(delta.x, 0, delta.z).normalized;
            float distanceSq = delta.sqrMagnitude;
            for (int i = 0; i < roots.Length; i++)
            {
                // A fast rolling prop can pass over a cup between fixed steps.
                var offset = roots[i] - from.Point;
                offset -= delta * Mathf.Clamp01(Vector3.Dot(offset, delta) / distanceSq);
                if (offset.y < -.22f || offset.y > .18f ||
                    offset.x * offset.x + offset.z * offset.z > reach * reach) continue;
                uint bit = 1u << i;
                inside |= bit;
                if ((from.Inside & bit) != 0 || _flashes[i].y > now + glowSeconds - Mathf.Min(glowSeconds, retriggerSeconds))
                    continue;
                _flashes[i] = new Vector3(heading.x, now + glowSeconds, heading.z);
            }
            return inside;
        }

        void LateUpdate()
        {
            if (!IsSpawned || _block == null) return;
            float now = (float)NetworkManager.ServerTime.Time;
            bool lit = false;
            for (int i = 0; i < _flashes.Count; ++i)
            {
                var flash = _flashes[i];
                float remaining = flash.y - now;
                if (flash.y == 0 || remaining <= 0)
                {
                    _pose[i] = default;
                    continue;
                }
                lit = true;
                float age = Mathf.Max(0, glowSeconds - remaining);
                float bend = Mathf.Sin(10f * age) * Mathf.Exp(-4f * age);
                float open = Mathf.SmoothStep(0, 1, age / .21f) * Mathf.SmoothStep(0, 1, remaining / .86f);
                float light = open * (.42f + .58f * remaining / glowSeconds + .6f * Mathf.Exp(-4f * age));
                _pose[i] = new Vector4(flash.x * bend, flash.z * bend, open, light);
            }
            if (!lit && !_lit) return;
            _lit = lit;
            _block.SetVectorArray(Cups, _pose);
            bed.SetPropertyBlock(_block);
        }
    }
}
