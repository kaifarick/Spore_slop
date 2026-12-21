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
        public ulong HolderClientId => _grip.Value.ClientId;

        public override void OnNetworkSpawn()
        {
            _prop = GetComponent<Grabbable>();
            if (IsServer)
                _prop.HolderChanged += PublishHolder;
            else
            {
                _grip.OnValueChanged += UpdateReplica;
                Apply(_grip.Value, true);
            }
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer)
                _prop.HolderChanged -= PublishHolder;
            else
            {
                _grip.OnValueChanged -= UpdateReplica;
                _pending = false;
                _prop.Present(null, false, default, default);
            }
        }

        void PublishHolder(PlayerGrab holder, bool thrown)
        {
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
