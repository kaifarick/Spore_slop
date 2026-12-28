using SporeSlop.Interaction;
using SporeSlop.Player;
using Unity.Netcode;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    [RequireComponent(typeof(Grabbable))]
    public sealed class NetworkGrabbable : NetworkBehaviour
    {
        public const ulong NoHolder = ulong.MaxValue;
        // A single change carries the pose before the authoritative snap to HoldPoint.
        // Interpolated NetworkTransform samples may already be partway through that snap.
        struct Grip : INetworkSerializeByMemcpy
        {
            public ulong ClientId, PlayerId;
            public Vector3 Start;
            public Quaternion Rotation;
            public bool Thrown;
        }

        readonly NetworkVariable<Grip> _grip = new(new Grip { ClientId = NoHolder });
        Grabbable _prop;
        bool _pending;
        ForageRoute _route;
        Collider _sole;
        PhysicsMaterial _dry;
        float _drag, _spin;
        bool _sliding;
        public ulong HolderClientId => _grip.Value.ClientId;

        public override void OnNetworkSpawn()
        {
            _prop = GetComponent<Grabbable>();
            _route = NetworkManager.GetComponent<ForageRoute>();
            if (_route && _route.Brook) _route.Brook.Track(transform);
            if (IsServer)
            {
                _sole = GetComponent<Collider>();
                _prop.HolderChanged += PublishHolder;
            }
            else
            {
                _grip.OnValueChanged += UpdateReplica;
                Apply(_grip.Value, true);
            }
        }

        public override void OnNetworkDespawn()
        {
            if (_route && _route.Brook) _route.Brook.Forget(transform);
            if (IsServer)
            {
                RestoreGrip();
                _prop.HolderChanged -= PublishHolder;
            }
            else
            {
                _grip.OnValueChanged -= UpdateReplica;
                _pending = false;
                _prop.Present(null, false, default, default);
            }
        }

        // Only free bodies near the clay use the low-friction material. Use
        // the current hull, since the nut switches meshes when it is eaten.
        void FixedUpdate()
        {
            if (!IsSpawned || !IsServer || !_sole) return;
            var body = _prop.Body;
            if (!_sole.enabled || body.isKinematic ||
                _prop.IsHeld || _prop.WaistCarry != null)
            {
                RestoreGrip();
                return;
            }
            var bounds = _sole.bounds;
            if (_route && _route.Brook) _route.Brook.Float(body, bounds);
            var clay = _route ? _route.Clay : null;
            if (!clay || !clay.Sliding)
            {
                RestoreGrip();
                return;
            }
            if (!_sliding && body.IsSleeping()) return;
            var bottom = bounds.center - Vector3.up * bounds.extents.y;
            // Anticipate one physics step so a low throw can skim on first contact.
            float descent = Mathf.Max(0f, -body.linearVelocity.y * Time.fixedDeltaTime);
            if (clay.Coverage(bottom, descent) < .5f)
            {
                RestoreGrip();
                return;
            }
            if (_sliding) return;
            _dry = _sole.sharedMaterial;
            _drag = body.linearDamping;
            _spin = body.angularDamping;
            _sole.sharedMaterial = clay.Sliding;
            body.linearDamping *= clay.PropDrag;
            body.angularDamping *= clay.PropDrag;
            _sliding = true;
        }

        void RestoreGrip()
        {
            if (!_sliding) return;
            _sliding = false;
            if (_sole) _sole.sharedMaterial = _dry;
            if (!_prop || !_prop.Body) return;
            _prop.Body.linearDamping = _drag;
            _prop.Body.angularDamping = _spin;
        }

        void OnDisable() => RestoreGrip();

        void PublishHolder(PlayerGrab holder, bool thrown)
        {
            RestoreGrip();
            if (holder == null)
            {
                _grip.Value = new Grip { ClientId = NoHolder, Thrown = thrown };
                return;
            }
            var actor = holder.GetComponent<NetworkObject>();
            _grip.Value = new Grip
            {
                ClientId = actor.OwnerClientId, PlayerId = actor.NetworkObjectId,
                Start = transform.position, Rotation = transform.rotation
            };
        }

        void UpdateReplica(Grip previous, Grip current) => Apply(current, false);

        void Apply(Grip grip, bool settled)
        {
            foreach (var col in _prop.Colliders)
                col.enabled = grip.ClientId == NoHolder;
            _pending = false;
            PlayerGrab holder = null;
            if (grip.ClientId != NoHolder)
            {
                if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(grip.PlayerId, out var player))
                    holder = player.GetComponent<PlayerGrab>();
                else
                    _pending = true;
            }
            // The reliable pickup may arrive after the interpolated player
            // has left the ground. Never replay a reach back to that floor.
            if (!settled && holder && grip.Start.y < holder.transform.position.y &&
                holder.TryGetComponent<PlayerMovement>(out var motion) && !motion.HasGripSupport(anticipateRecoil: false))
                settled = true;
            _prop.Present(holder, grip.Thrown, grip.Start, grip.Rotation, settled);
        }

        void Update()
        {
            // A late join can receive the prop before the player that already holds it.
            if (_pending && NetworkManager.SpawnManager.SpawnedObjects.ContainsKey(_grip.Value.PlayerId))
                Apply(_grip.Value, true);
        }
    }
}
