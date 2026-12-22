using SporeSlop.Interaction;
using SporeSlop.Player;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    // One instance per outing, spawned by PickupSession at the fruiting plant.
    public sealed class NetworkForage : NetworkBehaviour
    {
        [SerializeField] NetworkGrabbable fruitPrefab;
        [SerializeField] float waterLevel = -5f;

        readonly NetworkVariable<int> _delivered = new();
        readonly NetworkVariable<bool> _juiceTaken = new();
        public bool JuiceTaken => _juiceTaken.Value;
        readonly NetworkVariable<NetworkObjectReference> _target = new();
        ForageRoute _route;
        Grabbable _fruit;

        public int Delivered => _delivered.Value;
        public NetworkGrabbable Target => _target.Value.TryGet(out var item, NetworkManager)
            ? item.GetComponent<NetworkGrabbable>() : null;

        public override void OnNetworkSpawn()
        {
            _route = NetworkManager.GetComponent<ForageRoute>();
            _route.Run = this;
            if (IsServer)
                Grow();
        }

        public override void OnNetworkDespawn()
        {
            if (_route != null && _route.Run == this)
                _route.Run = null;
        }

        internal void Restart()
        {
            if (Target != null) Target.NetworkObject.Despawn();
            _delivered.Value = 0;
            _juiceTaken.Value = false;
            Grow();
        }

        void Grow()
        {
            var next = Instantiate(fruitPrefab, transform.position, transform.rotation);
            next.NetworkObject.Spawn();
            _target.Value = next.NetworkObject;
            _fruit = next.GetComponent<Grabbable>();
        }

        internal bool HoldingFruit(PlayerGrab carrier) =>
            IsServer && IsSpawned && carrier.isActiveAndEnabled && _fruit != null &&
            _fruit.Holder == carrier && carrier.Held == _fruit;

        // Only the juice is consumed. The seed can still be passed, dropped or recovered.
        internal bool TryDrink(PlayerGrab carrier, NetworkGenes actor)
        {
            if (JuiceTaken || !HoldingFruit(carrier) || carrier.gameObject != actor.gameObject ||
                !actor.Alive || !actor.Individual.TryExtend())
                return false;
            _juiceTaken.Value = true;
            return true;
        }

        internal bool TryDeliver(PlayerGrab carrier)
        {
            if (!HoldingFruit(carrier) || !_route.AtNest(carrier.transform.position))
                return false;

            var consumed = _fruit.GetComponent<NetworkObject>();
            _fruit = null;
            carrier.ForceRelease();
            consumed.Despawn();
            _delivered.Value++;
            if (Delivered < _route.Goal)
                Grow();
            return true;
        }

        void FixedUpdate()
        {
            if (!IsServer || !IsSpawned || _fruit == null || _fruit.transform.position.y >= waterLevel)
                return;

            if (_fruit.IsHeld)
                _fruit.Holder.ForceRelease();
            else
                _fruit.SetHolder(null);
            var body = _fruit.Body;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.position = transform.position;
            body.rotation = transform.rotation;
            _fruit.GetComponent<NetworkTransform>().Teleport(transform.position, transform.rotation, _fruit.transform.localScale);
        }
    }
}
