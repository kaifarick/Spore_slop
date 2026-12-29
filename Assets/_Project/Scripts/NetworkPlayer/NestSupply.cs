using SporeSlop.Interaction;
using SporeSlop.Player;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    internal enum NestStage : byte { Empty, Fork, Grass, Ready }

    [RequireComponent(typeof(NetworkGrabbable))]
    public sealed class NestSupply : NetworkBehaviour
    {
        [SerializeField] NestStage kind;
        [SerializeField, Min(.01f)] float restHeight = .13f;
        internal NestStage Kind => kind;
        internal Grabbable Prop { get; private set; }
        NestBuild _foundation;
        Vector3 _source;
        ForageRoute _route;

        public override void OnNetworkSpawn()
        {
            _route = NetworkManager.GetComponent<ForageRoute>();
            Prop = GetComponent<Grabbable>();
            if (!IsServer) return;
            _source = transform.position;
            Prop.HolderChanged += OnGrab;
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer) Prop.HolderChanged -= OnGrab;
            _foundation = null;
        }

        internal bool HeldBy(PlayerGrab grip) =>
            grip && grip.isActiveAndEnabled && grip.Held == Prop && Prop.Holder == grip;

        // Leave the actual grabbable at the centre. Ordinary E undoes this placement.
        internal void Place(NestBuild build, Vector3 centre)
        {
            Prop.Holder.ForceRelease();
            _foundation = build;
            Prop.SetKinematic(true);
            MoveTo(centre + Vector3.up * restHeight);
        }

        void OnGrab(PlayerGrab holder, bool thrown)
        {
            if (!holder || !_foundation) return;
            _foundation.Lift(this);
            _foundation = null;
        }

        internal void Remove()
        {
            if (Prop.IsHeld) Prop.Holder.ForceRelease();
            NetworkObject.Despawn();
        }

        void FixedUpdate()
        {
            if (!IsSpawned || !IsServer || _foundation || Prop.IsHeld || !_route.Run ||
                Prop.Body.position.y >= _route.Run.WaterLevel) return;
            Prop.SetHolder(null);
            Prop.Body.linearVelocity = Prop.Body.angularVelocity = Vector3.zero;
            MoveTo(_source);
        }

        void MoveTo(Vector3 point)
        {
            Prop.Body.position = point;
            Prop.Body.rotation = Quaternion.identity;
            GetComponent<NetworkTransform>().Teleport(point, Quaternion.identity, transform.localScale);
        }
    }
}
