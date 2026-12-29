using System.Collections.Generic;
using SporeSlop.Player;
using Unity.Netcode;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    // One project for the island, independent of the player who started it.
    [DisallowMultipleComponent]
    public sealed class NestBuild : NetworkBehaviour
    {
        internal struct Plot : INetworkSerializeByMemcpy
        {
            public uint Revision;
            public NestStage Stage;
            public Vector3 Point;
        }

        [SerializeField] NestSupply fork, grass;
        [SerializeField] Vector3[] forkStarts, grassStarts;
        readonly NetworkVariable<Plot> _plot = new();
        readonly List<NestSupply> _pieces = new();
        NestSupply _first;
        NetworkNest _nest;
        ForageRoute _route;
        NestSite _site;
        internal Plot State => _plot.Value;
        internal bool Ready => State.Stage == NestStage.Ready;
        internal bool Started => State.Stage != NestStage.Empty;

        public override void OnNetworkSpawn()
        {
            _route = NetworkManager.GetComponent<ForageRoute>();
            _site = NetworkManager.GetComponent<NestSite>();
            _nest = GetComponent<NetworkNest>();
            _route.Build = this;
            _plot.OnValueChanged += Changed;
            if (IsServer) Restart();
            else _site.Apply(State);
        }

        public override void OnNetworkDespawn()
        {
            _plot.OnValueChanged -= Changed;
            if (_route && _route.Build == this)
            {
                _route.Build = null;
                if (_site) _site.Clear();
            }
            if (IsServer && !NetworkManager.ShutdownInProgress) ClearPieces();
            _pieces.Clear();
            _first = null;
        }

        void Changed(Plot before, Plot after) => _site.Apply(after);

        void Publish(NestStage stage, Vector3 point) =>
            _plot.Value = new Plot { Stage = stage, Revision = State.Revision + 1, Point = point };

        internal void Restart()
        {
            ClearPieces();
            // The optional legacy fruit-delivery scenario still starts at the authored nest.
            Publish(_route.isActiveAndEnabled ? NestStage.Ready : NestStage.Empty, _site.Home);
            if (Ready) return;
            Spawn(fork, forkStarts);
            Spawn(grass, grassStarts);
        }

        void Spawn(NestSupply prefab, Vector3[] starts)
        {
            foreach (var near in starts)
            {
                if (!_site.Floor(near, out var hit))
                {
                    Debug.LogError($"Missing nest supply ground at {near}", this);
                    continue;
                }
                var item = Instantiate(prefab, hit.point + Vector3.up * .32f, Quaternion.identity);
                item.NetworkObject.Spawn();
                _pieces.Add(item);
            }
        }

        void ClearPieces()
        {
            _first = null;
            foreach (var piece in _pieces)
                if (piece && piece.IsSpawned) piece.Remove();
            _pieces.Clear();
        }

        internal void Lift(NestSupply piece)
        {
            if (!IsServer || _first != piece) return;
            _first = null;
            Publish(NestStage.Empty, _site.Home);
        }

        internal bool IsFirst(NestSupply piece) => _first == piece;

        internal bool CanFinish(Vector3 from, NestStage kind) =>
            Started && !Ready && State.Stage != kind && _route.InRange(from);

        internal string Place(NetworkGenes actor, ulong expected, uint revision, Vector3 target)
        {
            if (!IsServer || !IsSpawned || NetworkManager.ShutdownInProgress || !_nest.Present(actor) ||
                actor.Prompt.Action == NestAction.Choosing || !actor.GetComponent<PlayerMovement>().StableForRide)
                return "Сначала встаньте на землю";
            if (Ready || revision != State.Revision) return "Место уже изменилось";
            var grip = actor.GetComponent<PlayerGrab>();
            if (!grip.Held || !grip.Held.TryGetComponent<NestSupply>(out var piece) || !piece.IsSpawned ||
                piece.NetworkObjectId != expected || !_pieces.Contains(piece) || !piece.HeldBy(grip))
                return "Возьмите материал в лапы";

            var from = actor.transform.position;
            if (!Started)
            {
                var reason = _site.Check(from, target, out var point);
                if (reason != NestSite.Reason.Clear) return NestSite.Explain(reason);
                piece.Place(this, point);
                _first = piece;
                Publish(piece.Kind, point);
            }
            else
            {
                if (!CanFinish(from, piece.Kind) || !_first || !_first.IsSpawned || _first.Prop.IsHeld)
                    return "Нужен другой материал у гнезда";
                var reason = _site.Check(from, State.Point, out _);
                if (reason != NestSite.Reason.Clear) return NestSite.Explain(reason);
                var first = _first;
                _first = null;
                Publish(NestStage.Ready, State.Point);
                first.Remove();
                piece.Remove();
            }
            return null;
        }
    }
}
