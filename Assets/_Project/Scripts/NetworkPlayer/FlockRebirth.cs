using System.Collections.Generic;
using SporeSlop.Genetics;
using Unity.Netcode;

namespace SporeSlop.NetworkPlay
{
    // Bit positions are the four public marks on the rim. Only the owner receives
    // the selected egg number. No child data is replicated until the group commits.
    internal struct FlockState : INetworkSerializeByMemcpy
    {
        public int Total, Ready, AtNest, Delivered;
        public float Duration;
        public double EndsAt;
        public bool Chosen(int mark) => (Ready & (1 << mark)) != 0;
        public bool Present(int mark) => (AtNest & (1 << mark)) != 0;
        public bool HasEgg(int mark) => (Delivered & (1 << mark)) != 0;
    }

    public sealed partial class NetworkNest
    {
        readonly NetworkVariable<FlockState> _flock = new();
        internal FlockState Flock => _flock.Value;
        FlockPanel _panel;
        internal bool ShowingBirth => _panel?.ShowingBirth == true;

        void Interrupt()
        {
            var state = Flock;
            if (state.EndsAt == 0) return;
            state.EndsAt = 0;
            _flock.Value = state;
        }

        void Withdraw(NetworkGenes actor)
        {
            if (actor.Choice.Number != 0) Interrupt();
            actor.Choice = new EggChoice { Ticket = ++_ticket };
        }

        void Disconnected(ulong owner)
        {
            Forget(owner);
            RosterChanged(owner);
        }

        void RosterChanged(ulong _)
        {
            if (!IsSpawned || NetworkManager.ShutdownInProgress) return;
            bool notify = Flock.Ready != 0;
            foreach (var peer in NetworkManager.ConnectedClientsList)
            {
                if (!peer.PlayerObject || !peer.PlayerObject.TryGetComponent<NetworkGenes>(out var player)) continue;
                notify |= player.Choice.Number != 0;
                if (player.Choice.Number != 0) player.ResumeEgg = player.Choice.Number;
                else if (player.Prompt.Action == NestAction.Choosing) player.ResumeEgg = player.Prompt.Slot + 1;
                player.Choice = new EggChoice { Ticket = ++_ticket };
                // Reject a previous roster's confirmation even if it is still in flight.
                if (player.Prompt.Action == NestAction.Choosing) Show(player, NestAction.None);
            }
            _flock.Value = default;
            if (notify) RosterNoticeRpc();
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        void RosterNoticeRpc() => _panel?.Changed();

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        void DawnRpc() => _panel?.Dawn();

        // Run after deaths and invitation expiry. Missing player objects (including
        // players choosing a new founder) still count towards the required roster.
        void TickFlock()
        {
            if (!_route.Build || !_route.Build.Ready) return;
            var state = new FlockState { Total = NetworkManager.ConnectedClientsList.Count, Duration = transitionSeconds };
            int votes = 0;
            foreach (var actor in _players)
            {
                if (!Current(actor) || !actor.Alive) continue;
                int bit = 1 << actor.Clutch;
                if (actor.StoredEggs > 0) state.Delivered |= bit;
                if (Present(actor) && _route.AtNest(actor.transform.position)) state.AtNest |= bit;
                if (actor.Choice.Number == 0) continue;
                state.Ready |= bit;
                ++votes;
            }

            bool unanimous = state.Total >= 2 && votes == state.Total && _waiting.Count == 0 &&
                _offers.Count == 0 && state.Ready == state.AtNest;
            if (unanimous)
                state.EndsAt = Flock.EndsAt > 0 ? Flock.EndsAt : Now + transitionSeconds;
            _flock.Value = state;
            if (state.EndsAt > 0 && Now >= state.EndsAt) StartNextRun();
        }

        // Snapshot every validated child before despawning any parent. This method
        // runs synchronously on the host. No client can supply a child or trigger it.
        void StartNextRun()
        {
            var births = new List<(ulong owner, CreatureRecord child)>(_players.Count);
            foreach (var actor in _players)
            {
                if (!Current(actor) || !actor.Alive || actor.Choice.Number == 0 ||
                    !_eggs.TryGetValue(actor.OwnerClientId, out var clutch)) return;
                int slot = actor.Choice.Number - 1;
                var entry = clutch.Find(egg => egg.slot == slot);
                if (entry.child == null || entry.child.Family.First.Id != actor.CreatureId ||
                    _shells[slot] != actor.Clutch || _inTransit.ContainsKey(slot))
                {
                    Withdraw(actor);
                    return;
                }
                births.Add((actor.OwnerClientId, entry.child));
            }

            // Despawn releases both ends of any hold before moving island props.
            foreach (var actor in _players) actor.NetworkObject.Despawn();
            _players.Clear();
            ResetIsland();
            foreach (var birth in births) SpawnNext(birth.owner, birth.child);
            DawnRpc();
        }
    }
}
