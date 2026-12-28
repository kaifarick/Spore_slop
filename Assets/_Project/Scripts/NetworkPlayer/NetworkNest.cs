using System;
using System.Collections.Generic;
using SporeSlop.Genetics;
using SporeSlop.NetworkPickup;
using SporeSlop.Player;
using Unity.Netcode;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    internal enum NestAction : byte { None, Invite, Waiting, Answer, Declined, Accepted, Expired, Alone, Cancelled, Choosing }
    internal enum EggAction : byte { Browse, Previous, Next, Cancel, Confirm }

    // Only the two owners receive a request. Each change of partner or action gets a new token.
    internal struct NestPrompt : INetworkSerializeByMemcpy
    {
        public NestAction Action;
        public uint Token;
        public Guid Partner;
        public double Deadline;
        public int Index, Slot, Generation;
    }

    [DisallowMultipleComponent]
    public sealed class NetworkNest : NetworkBehaviour
    {
        [SerializeField, Min(1f)] float invitationSeconds = 12f;
        [SerializeField, Min(.5f)] float pairReach = 2.5f;

        sealed class Invitation
        {
            public NetworkGenes Sender, Recipient;
            public double Deadline;

            public bool Includes(NetworkGenes actor) => Sender == actor || Recipient == actor;
        }

        readonly List<Invitation> _offers = new();
        readonly List<NetworkGenes> _players = new(4);
        // A world slot is public. Each hidden result belongs to one individual on one connection.
        readonly Dictionary<ulong, List<(int slot, CreatureRecord child)>> _eggs = new();
        NetworkList<byte> _shells;
        NestShells _display;
        const byte Ready = 1, Spent = 2;

        readonly NetworkVariable<int> _conceived = new();
        public int Conceived => _conceived.Value;

        ForageRoute _route;
        PickupSession _session;
        readonly Dictionary<ulong, uint> _waiting = new();
        internal uint Choice { get; private set; }
        internal bool NewRun { get; private set; }
        internal bool WaitingFor(ulong owner) => _waiting.ContainsKey(owner);
        System.Random _random;
        uint _ticket;
        double Now => NetworkManager.ServerTime.Time;

        void Awake() => _shells = new NetworkList<byte>();

        public override void OnNetworkSpawn()
        {
            _route = NetworkManager.GetComponent<ForageRoute>();
            _session = NetworkManager.GetComponent<PickupSession>();
            _route.Nest = this;
            if (IsClient)
            {
                _display = new NestShells(_route.NestPoint);
                _shells.OnListChanged += _display.Changed;
            }
            if (IsServer)
            {
                _conceived.Value = 0;
                NetworkManager.OnClientDisconnectCallback += Forget;
                _random = new System.Random(Guid.NewGuid().GetHashCode());
            }
        }

        public override void OnNetworkDespawn()
        {
            if (_route != null && _route.Nest == this)
                _route.Nest = null;
            if (_display != null)
            {
                _shells.OnListChanged -= _display.Changed;
                _display.Dispose();
            }
            _display = null;
            _offers.Clear();
            _players.Clear();
            _waiting.Clear();
            Choice = 0;
            NetworkManager.OnClientDisconnectCallback -= Forget;
            _eggs.Clear();
            _random = null;
        }

        void Forget(ulong owner)
        {
            _waiting.Remove(owner);
            Retire(owner, -1);
        }

        // The nest stays spawned while the owner has no player object.
        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        void OfferFounderRpc(uint token, bool newRun, RpcParams target = default)
        {
            Choice = token;
            NewRun = newRun;
            if (newRun) _session.Profiles.ResetTrial();
        }

        internal void ChooseFounder(int index) => ChooseFounderRpc(Choice, index);

        [Rpc(SendTo.Server)]
        void ChooseFounderRpc(uint token, int index, RpcParams rpc = default)
        {
            ulong owner = rpc.Receive.SenderClientId;
            if (!IsSpawned || NetworkManager.ShutdownInProgress || token == 0 ||
                !_waiting.TryGetValue(owner, out var expected) || token != expected ||
                !NetworkManager.ConnectedClients.TryGetValue(owner, out var peer) || peer.PlayerObject != null ||
                (uint)index >= _session.Profiles.Forms.Length)
                return;
            _waiting.Remove(owner);
            _session.Profiles.SpawnFounder(owner, index);
            OfferFounderRpc(0, false, RpcTarget.Single(owner, RpcTargetUse.Temp));
        }

        void PromptAfterDeaths(bool newRun)
        {
            if (newRun)
            {
                _offers.Clear();
                _eggs.Clear();
                _shells.Clear();
                _conceived.Value = 0;
                _session.ResetSpores();
                _route.Run.Restart();
            }
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                ulong id = client.ClientId;
                if (!_waiting.TryGetValue(id, out var token) || (!newRun && token != 0)) continue;
                // Invalidate confirmations still in flight from the previous world.
                _waiting[id] = ++_ticket;
                OfferFounderRpc(_ticket, newRun, RpcTarget.Single(id, RpcTargetUse.Temp));
            }
        }

        void Retire(ulong owner, int hatched)
        {
            if (!_eggs.Remove(owner, out var eggs))
                return;
            _conceived.Value -= eggs.Count;
            foreach (var egg in eggs)
                _shells[egg.slot] = egg.slot == hatched ? (byte)0 : Spent;
        }

        bool Current(NetworkGenes actor)
        {
            return actor != null && actor.IsSpawned && actor.NetworkObject.IsPlayerObject &&
                   NetworkManager.ConnectedClients.TryGetValue(actor.OwnerClientId, out var owner) &&
                   owner.PlayerObject == actor.NetworkObject;
        }

        bool Present(NetworkGenes actor)
        {
            return Current(actor) && actor.Alive && !actor.GetComponent<ShoulderRide>().Paired &&
                   actor.GetComponent<LedgeRescue>().Phase == LedgePhase.Free &&
                   _route.AtNest(actor.transform.position);
        }

        bool PairAllowed(NetworkGenes first, NetworkGenes second)
        {
            return first != second && Present(first) && Present(second) &&
                   (first.transform.position - second.transform.position).sqrMagnitude <= pairReach * pairReach;
        }

        Invitation Pending(NetworkGenes actor)
        {
            foreach (var invitation in _offers)
                if (invitation.Includes(actor))
                    return invitation;
            return null;
        }

        // Walking up to a different partner changes the prompt before a new invitation is possible.
        NetworkGenes Nearest(NetworkGenes actor)
        {
            NetworkGenes candidate = null;
            float closest = float.PositiveInfinity;
            foreach (var other in _players)
            {
                if (!PairAllowed(actor, other) || Pending(other) != null ||
                    other.Prompt.Action == NestAction.Choosing || other.Prompt.Deadline > Now)
                    continue;
                float distance = (actor.transform.position - other.transform.position).sqrMagnitude;
                if (distance < closest)
                {
                    closest = distance;
                    candidate = other;
                }
            }
            return candidate;
        }

        void Show(NetworkGenes actor, NestAction action, NetworkGenes partner = null, double until = 0)
        {
            if (actor == null || !actor.IsSpawned)
                return;
            Guid peer = partner != null && partner.IsSpawned ? partner.CreatureId : Guid.Empty;
            var old = actor.Prompt;
            if (old.Action == action && old.Partner == peer && old.Deadline == until)
                return;
            actor.Prompt = new NestPrompt { Action = action, Partner = peer, Deadline = until, Token = ++_ticket };
        }

        void Close(Invitation request, NestAction result)
        {
            _offers.Remove(request);
            double until = Now + 2;
            Show(request.Sender, result, request.Recipient, until);
            Show(request.Recipient, result, request.Sender, until);
        }

        internal void Respond(NetworkGenes actor, uint token, bool decline)
        {
            if (!IsServer || !IsSpawned || actor == null || !actor.IsSpawned || actor.Prompt.Token != token)
                return;
            var pending = Pending(actor);
            if (pending != null)
            {
                if (Now >= pending.Deadline || !PairAllowed(pending.Sender, pending.Recipient))
                {
                    Close(pending, NestAction.Expired);
                    return;
                }
                if (decline)
                {
                    Close(pending, actor == pending.Sender ? NestAction.Cancelled : NestAction.Declined);
                    return;
                }
                if (actor != pending.Recipient || actor.Prompt.Action != NestAction.Answer)
                    return;
                Conceive(pending.Sender, actor);
                Close(pending, NestAction.Accepted);
                return;
            }
            if (decline || actor.Prompt.Action != NestAction.Invite || !Present(actor))
                return;
            var target = Nearest(actor);
            if (target == null || target.CreatureId != actor.Prompt.Partner)
                return;
            var request = new Invitation { Sender = actor, Recipient = target, Deadline = Now + invitationSeconds };
            _offers.Add(request);
            Show(actor, NestAction.Waiting, target, request.Deadline);
            Show(target, NestAction.Answer, actor, request.Deadline);
        }

        void Conceive(NetworkGenes first, NetworkGenes second)
        {
            if (!_eggs.TryGetValue(first.OwnerClientId, out var eggs))
                _eggs.Add(first.OwnerClientId, eggs = new List<(int, CreatureRecord)>());
            eggs.Add((_shells.Count, first.ConceiveWith(second, _random)));
            _shells.Add(Ready);
            first.EggCount = eggs.Count;
            ++_conceived.Value;
        }

        internal void Choose(NetworkGenes actor, uint token, EggAction action)
        {
            if (!IsServer || !IsSpawned || NetworkManager.ShutdownInProgress || !Present(actor) ||
                Pending(actor) != null || actor.Prompt.Token != token ||
                !_eggs.TryGetValue(actor.OwnerClientId, out var eggs) || eggs.Count == 0)
                return;

            var old = actor.Prompt;
            int index;
            if (action == EggAction.Browse)
            {
                if (old.Action is not (NestAction.Alone or NestAction.Invite or NestAction.Accepted))
                    return;
                index = 0;
            }
            else
            {
                if (old.Action != NestAction.Choosing || (uint)old.Index >= eggs.Count)
                    return;
                var selected = eggs[old.Index];
                if (old.Slot != selected.slot || selected.child.Family.First.Id != actor.CreatureId)
                    return;
                switch (action)
                {
                    case EggAction.Cancel:
                        Show(actor, NestAction.None);
                        return;
                    case EggAction.Confirm:
                        Retire(actor.OwnerClientId, selected.slot);
                        Replace(actor, selected.child);
                        return;
                    case EggAction.Next:
                        index = (old.Index + 1) % eggs.Count;
                        break;
                    case EggAction.Previous:
                        index = (old.Index + eggs.Count - 1) % eggs.Count;
                        break;
                    default:
                        return;
                }
            }

            var egg = eggs[index];
            var family = egg.child.Family;
            if (family.First.Id != actor.CreatureId)
                return;
            actor.Prompt = new NestPrompt
            {
                Token = ++_ticket, Action = NestAction.Choosing, Partner = family.Second.Id,
                Generation = family.Generation, Index = index, Slot = egg.slot
            };
        }

        internal int SecondsLeft(NestPrompt prompt) =>
            // The guest's estimate of server time can trail the host by part of a tick.
            Mathf.Clamp(Mathf.CeilToInt((float)(prompt.Deadline - Now)), 0, Mathf.CeilToInt(invitationSeconds));

        internal static string Describe(NestPrompt prompt, string label, int seconds, int personal, Guid owner)
        {
            string partner = NetworkGenes.Short(prompt.Partner);
            if (prompt.Action == NestAction.Choosing)
            {
                string browse = personal > 1 ? "Z/X   Листать     " : "";
                string warning = personal > 1 ? "Остальные яйца погаснут" : "Переход необратим";
                return $"<color=#F6CF83>Яйцо №{prompt.Slot + 1}   ·   {NetworkGenes.Short(owner)} + {partner}   ·   Поколение {prompt.Generation}</color>\n" +
                    $"<size=17>Признаки скрыты. {warning}</size>\n{browse}Y   Переродиться     G   Назад";
            }
            string action = prompt.Action switch
            {
                NestAction.Invite => $"F   Пригласить {partner}  ·  Яйцо получите вы",
                NestAction.Waiting => $"Ждём ответа от {partner}   ·   {seconds} с   ·   G   Отменить",
                NestAction.Answer => $"Яйцо получит Плюх {partner}   ·   {seconds} с\nF   Согласиться       G   Отказаться",
                NestAction.Declined => "Приглашение отклонено",
                NestAction.Cancelled => "Приглашение отменено",
                NestAction.Expired => "Приглашение больше не действует",
                NestAction.Accepted => "Зачатие состоялось. Признаки скрыты.",
                NestAction.Alone when personal > 0 => "Яйцо готово. Напарник не требуется.",
                _ => "Подойдите друг к другу в гнезде"
            };
            if (personal > 0 && prompt.Action is NestAction.Alone or NestAction.Invite or NestAction.Accepted)
                action += "\nB   Осмотреть яйца";
            return $"<color=#F6CF83>{label}</color>\n{action}";
        }

        // Replace the player object once. Despawn interrupts rescue, releases held items
        // and unbinds input. Spawn binds the same connection to a fresh body and HUD.
        void Replace(NetworkGenes previous, CreatureRecord child, bool oldAge = false)
        {
            ulong owner = previous.OwnerClientId;
            var pending = Pending(previous);
            if (pending != null)
                Close(pending, NestAction.Expired);

            var start = _session.PlayerStart(owner);
            var position = child == null ? start.position : previous.transform.position;
            var rotation = child == null ? start.rotation : previous.GetComponent<PlayerMovement>().Facing;
            var next = Instantiate(NetworkManager.NetworkConfig.PlayerPrefab, position, rotation);
            var genes = next.GetComponent<NetworkGenes>();
            if (child != null)
            {
                genes.PrepareBirth(child);
                next.GetComponent<PlayerRespawn>().KeepInitialPosition();
            }
            previous.NetworkObject.Despawn();
            next.GetComponent<NetworkObject>().SpawnAsPlayerObject(owner, true);
            genes.AnnounceBirth(child != null, oldAge);
        }

        void LateUpdate()
        {
            if (IsSpawned && _display != null)
            {
                var local = NetworkManager.LocalClient?.PlayerObject;
                var prompt = local != null ? local.GetComponent<NetworkGenes>().Prompt : default;
                _display.Draw(_shells, prompt.Action == NestAction.Choosing ? prompt.Slot : -1);
            }
            if (!IsSpawned || !IsServer || NetworkManager.ShutdownInProgress)
                return;
            _players.Clear();
            foreach (var client in NetworkManager.ConnectedClientsList)
                if (client.PlayerObject != null && client.PlayerObject.TryGetComponent<NetworkGenes>(out var player))
                    _players.Add(player);
            for (int i = _offers.Count - 1; i >= 0; --i)
            {
                var request = _offers[i];
                if (Now >= request.Deadline || !PairAllowed(request.Sender, request.Recipient))
                    Close(request, NestAction.Expired);
            }
            bool died = false, survivor = false;
            foreach (var player in _players)
            {
                if (!Current(player))
                    continue;
                if (!player.Alive)
                {
                    Forget(player.OwnerClientId);
                    if (_session.Profiles.Persistent)
                        Replace(player, null, player.Expired);
                    else
                    {
                        _waiting[player.OwnerClientId] = 0;
                        player.NetworkObject.Despawn();
                        died = true;
                    }
                    continue;
                }
                survivor = true;
                if (Pending(player) != null || player.Prompt.Deadline > Now)
                    continue;
                if (!Present(player))
                    Show(player, NestAction.None);
                else if (player.Prompt.Action != NestAction.Choosing)
                {
                    var candidate = Nearest(player);
                    Show(player, candidate != null ? NestAction.Invite : NestAction.Alone, candidate);
                }
            }
            if (died) PromptAfterDeaths(!survivor);
        }
    }
}
