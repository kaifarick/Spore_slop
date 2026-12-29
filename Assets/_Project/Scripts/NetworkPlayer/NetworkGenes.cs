using SporeSlop.Genetics;
using SporeSlop.Interaction;
using SporeSlop.Player;
using SporeSlop.NetworkPickup;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    [DisallowMultipleComponent]
    public sealed class NetworkGenes : NetworkBehaviour
    {
        enum Offer : byte { None, Absorb, Exhausted, Drink, AlreadyExtended, Empty, PickNut, PickShell, Eat, Shell, PickCone, Cone, Shake, TakeLog, PivotLog, CarryLog, CatchCrab, CarryCrab, FeedCrab, PickEgg, CarryEgg, DepositEgg, PickFork, PickGrass, LiftFirst, CarryFork, CarryGrass }
        struct Appearance : INetworkSerializeByMemcpy
        {
            public FixedString32Bytes Form;
            public BodyExpression Traits;
            public byte Clutch;
        }

        [SerializeField] LocusDefinition[] loci;
        [SerializeField, Min(0.05f)] float growthSeconds = 0.65f;
        readonly NetworkVariable<ulong> _copies = new(0, NetworkVariableReadPermission.Owner);
        readonly NetworkVariable<Offer> _offer = new(default, NetworkVariableReadPermission.Owner);
        readonly NetworkVariable<Appearance> _look = new();
        internal byte Clutch => _look.Value.Clutch;
        NetworkPlayerView _view;
        System.Random _draws;
        DiploidGenome _rules;
        CreatureRecord _individual;
        readonly NetworkVariable<int> _eggCount = new(0, NetworkVariableReadPermission.Owner);
        internal int EggCount { get => _eggCount.Value; set => _eggCount.Value = value; }
        readonly NetworkVariable<int> _stored = new(0, NetworkVariableReadPermission.Owner);
        internal int StoredEggs { get => _stored.Value; set => _stored.Value = value; }
        // Readiness survives normal interactions and changing invitation prompts.
        // The egg number and cancellation ticket are private to the voter.
        readonly NetworkVariable<EggChoice> _choice = new(default, NetworkVariableReadPermission.Owner);
        internal EggChoice Choice { get => _choice.Value; set => _choice.Value = value; }
        // Server-only bookmark after a roster interruption. It grants no consent.
        internal int ResumeEgg { get; set; }
        // Private hint only. The sign tells the viewer whether this is their egg.
        readonly NetworkVariable<int> _nearEgg = new(0, NetworkVariableReadPermission.Owner);
        readonly NetworkVariable<byte> _nearClutch = new(0, NetworkVariableReadPermission.Owner);
        readonly NetworkVariable<ulong> _supply = new(0, NetworkVariableReadPermission.Owner);
        internal ulong Supply => _supply.Value;
        internal NestPlacement Placement { get; private set; }
        readonly NetworkVariable<NestPrompt> _prompt = new(default, NetworkVariableReadPermission.Owner);
        readonly NetworkVariable<Origin> _origin = new(default, NetworkVariableReadPermission.Owner);
        ForageRoute _route;
        ShorePlants _plants;
        internal bool HasReefPlates { get; private set; }
        internal Vector3 Feet => _actions.Feet;
        PlayerGrab _grab;
        CreatureVitals _vitals;
        PlayerMovement _movement;
        MutationActions _actions;
        readonly NetworkVariable<bool> _tail = new();
        MutationAction KnownActions { get; set; }
        internal int MyCopies(MutationAction action) =>
            IsSpawned && IsOwner ? _rules.ActionCopies(_copies.Value, action) : 0;
        internal bool ActionsEnabled => IsSpawned && _rules is { ActiveMutations: true };
        internal bool CanTestMutations => ActionsEnabled && IsOwner &&
            NetworkManager.GetComponent<PickupSession>().Profiles is { Persistent: false };
        PlayerInteraction _interaction;
        PlyukhAppearance _appearance;
        string _message;
        float _start, _messageUntil;
        bool _growing;

        internal PlyukhAppearance AppearanceRig => GetComponentInChildren<PlyukhAppearance>(true);
        internal float GrowthSeconds => growthSeconds;
        // Profile decoding and the standalone workbench use the complete genome.
        string[] ModelIds() => System.Array.ConvertAll(AppearanceRig.forms, f => f.id);
        internal DiploidGenome CreateRules() => new(loci, ModelIds());
        public string ModelId => _look.Value.Form.ToString();

        public Genotype OwnGenotype => IsOwner && IsSpawned ? _rules.FromCopies(_copies.Value) : null;

        struct Origin : INetworkSerializeByMemcpy
        {
            public System.Guid Id, First, Second;
            public int Generation;
        }

        internal CreatureRecord Individual => _individual;
        internal bool Expired => _individual != null && _individual.AgeSeconds >= _individual.LifespanSeconds;
        internal bool Alive => _individual != null && _vitals.Health > 0 && !Expired;
        internal NestPrompt Prompt { get => _prompt.Value; set => _prompt.Value = value; }
        public int Generation => _origin.Value.Generation;
        // The controller binds before this component's OnNetworkSpawn on the host.
        internal bool IsDescendant => (_individual?.Family.Generation ?? Generation) > 1;
        public System.Guid CreatureId => _origin.Value.Id;

        internal void PrepareBirth(CreatureRecord child)
        {
            if (IsSpawned || _individual != null)
                throw new System.InvalidOperationException("Birth requires a fresh player.");
            _individual = child ?? throw new System.ArgumentNullException(nameof(child));
        }

        internal CreatureRecord ConceiveWith(NetworkGenes other, System.Random inheritance) =>
            _individual.Offspring(other.Individual, _rules, inheritance);

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void NestRpc(uint token, bool decline)
        {
            GetComponent<NetworkPlayerVitals>().Activity();
            if (_route != null && _route.Nest != null)
                _route.Nest.Respond(this, token, decline);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void EggRpc(uint token, EggAction action)
        {
            GetComponent<NetworkPlayerVitals>().Activity();
            if (_route != null && _route.Nest != null)
                _route.Nest.Choose(this, token, action);
        }

        internal void UseHeld()
        {
            if (_offer.Value is Offer.CarryFork or Offer.CarryGrass) Placement.Use();
            else if (_offer.Value == Offer.DepositEgg) DepositRpc(Mathf.Abs(_nearEgg.Value));
            else ConsumeRpc();
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        internal void BuildRpc(ulong item, uint revision, Vector3 point)
        {
            if (!IsSpawned || !_route || !_route.Build || NetworkManager.ShutdownInProgress) return;
            string error = _route.Build.Place(this, item, revision, point);
            if (error == null) GetComponent<NetworkPlayerVitals>().Activity();
            else BuildRejectedRpc(error);
        }

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        void BuildRejectedRpc(string message) => Placement?.Reject(message);

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void DepositRpc(int number)
        {
            if (IsSpawned && _route && _route.Nest && _grab.Held &&
                _grab.Held.TryGetComponent<PhysicalEgg>(out var item))
                _route.Nest.Deposit(this, item, number);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        internal void ConsumeRpc()
        {
            if (!IsSpawned || NetworkManager.ShutdownInProgress || _route == null || _route.Run == null ||
                !Alive || Prompt.Action == NestAction.Choosing || GetComponent<LedgeRescue>().Busy) return;
            if (_grab.Held != null && _grab.Held.TryGetComponent<SaltNut>(out var nut))
            {
                if (nut.TryEat(_grab, _vitals)) GetComponent<NetworkPlayerVitals>().Activity();
                return;
            }
            if (!_route.Run.TryDrink(_grab, this)) return;
            GetComponent<NetworkPlayerVitals>().Activity();
            NetworkManager.GetComponent<PickupSession>().Profiles?.Confirm(OwnerClientId, _individual);
            DrankRpc();
        }

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        void DrankRpc()
        {
            _message = $"Жизнь продлена на {Longevity.Extension / 60} мин\n<size=16>Семя можно передать дальше</size>";
            _messageUntil = Time.time + 3.5f;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        internal void TestMutationRpc(MutationAction action)
        {
            if (!ActionsEnabled || !Alive || Prompt.Action == NestAction.Choosing ||
                NetworkManager.GetComponent<PickupSession>().Profiles is not { Persistent: false } ||
                action is not (MutationAction.Sneeze or MutationAction.SpringTail)) return;
            foreach (var locus in _rules.Loci)
            {
                if (locus.Action != action) continue;
                // Same one-copy rule as a fresh spore. Never turn Aa into AA here.
                if (TryAbsorb(locus, System.Array.Empty<LocusDefinition>())) GetComponent<NetworkPlayerVitals>().Activity();
                return;
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        internal void UseMutationRpc(MutationAction action)
        {
            if (ActionsEnabled && Alive && Prompt.Action != NestAction.Choosing && _actions.TryUse(action))
                GetComponent<NetworkPlayerVitals>().Activity();
        }

        void SetTail(bool open) => _tail.Value = open;

        void OnMutationFired(MutationAction action)
        {
            var at = action == MutationAction.Sneeze ? _actions.GustOrigin : _actions.Pad;
            if (_plants) _plants.Pulse(_actions, action, at, _actions.Forward);
            MutationPulseRpc(action, at, _actions.Forward);
        }
        void ObserveTail(bool previous, bool open) => _actions.ShowTail(open);

        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server)]
        void MutationPulseRpc(MutationAction action, Vector3 at, Vector3 forward)
        {
            _actions.ShowPulse(action);
            if (_plants) _plants.Pulse(_actions, action, at, forward);
        }

        internal void UseEgg(EggAction action)
        {
            if (IsSpawned && IsLocalPlayer && StoredEggs > 0)
                EggRpc(EggTicket(action), action);
        }

        // Nearby partners change the invitation token. They must not invalidate B or G
        // while the player is editing their own choice over a delayed connection.
        internal uint EggTicket(EggAction action) =>
            action is EggAction.Browse or EggAction.Withdraw ? Choice.Ticket : Prompt.Token;

        // Send only after the new body exists. A hatch is not a new spore mutation.
        internal void AnnounceBirth(bool inherited, bool oldAge) => BirthRpc(inherited, oldAge);

        internal string[] BirthTraits { get; private set; }
        internal float CrackTime { get; set; }
        internal PlyukhGait Gait { get; private set; }
        internal PlyukhSound Voice { get; private set; }
        internal string FormName => _appearance.Form.displayName;

        // Snapshot only the public phenotype. A subsequent spore and an unexpressed
        // opposite copy must never change what friends see in this birth summary.
        internal static string[] ExpressedNames(DiploidGenome rules, BodyExpression look)
        {
            var names = new System.Collections.Generic.List<string>();
            foreach (var locus in rules.Loci)
            {
                int bit = rules.VisibleBit(locus);
                if ((look.Visible & bit) == 0) continue;
                string label = (look.Opposite & bit) != 0 ? locus.OppositeName : locus.DisplayName;
                names.Add((look.Strong & bit) == 0 ? label : label + " ×2");
            }
            return names.ToArray();
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        void BirthRpc(bool inherited, bool oldAge)
        {
            if (inherited && IsClient)
            {
                BirthTraits = ExpressedNames(_rules, _look.Value.Traits);
                _route.Nest.Hatch(this);
            }
            if (!IsOwner)
                return;
            var family = _origin.Value;
            _message = inherited
                ? $"Плюх {Short(family.Id)}   ·   Поколение {family.Generation}\n<size=16>Родители  {Short(family.First)} + {Short(family.Second)}</size>"
                : (oldAge ? "Плюх умер от старости" : "Плюх погиб") +
                  $"\n<size=16>Новая линия   ·   Плюх {Short(family.Id)}</size>";
            _messageUntil = Time.time + 4f;
        }

        internal void AnswerNest(bool decline)
        {
            if (!IsSpawned || !IsLocalPlayer)
                return;
            if (Prompt.Action is NestAction.Invite or NestAction.Answer or NestAction.Waiting)
                NestRpc(Prompt.Token, decline);
        }

        (uint ticket, int seconds, int count, int personal, int stored, bool atNest, int chosen) _displayed;
        string _nestMessage;

        internal string NestMessage()
        {
            if (!IsSpawned || !IsLocalPlayer || _route == null || _route.Nest == null)
                return null;
            if (Prompt.Action is NestAction.None or NestAction.Alone or NestAction.Invite &&
                Placement?.Locate() is string location) return location;
            if (Prompt.Action == NestAction.None) return null;

            var nest = _route.Nest;
            // Delay the next invitation hint, but show an actual request immediately.
            if (nest.Flock.EndsAt > 0 || (nest.ShowingBirth && Prompt.Action == NestAction.Invite)) return null;
            bool atNest = _route.AtNest(transform.position);
            var key = (Prompt.Token, nest.SecondsLeft(Prompt), nest.Conceived, EggCount, StoredEggs, atNest, Choice.Number);
            if (_displayed == key && _nestMessage != null)
                return _nestMessage;
            _displayed = key;
            var family = _origin.Value;
            string label = $"Плюх {Short(family.Id)}  ·  Мои яйца {EggCount}  ·  В гнезде {StoredEggs}  ·  Всего {nest.Conceived}";
            _nestMessage = NetworkNest.Describe(Prompt, label, _displayed.seconds,
                atNest ? StoredEggs : 0, EggCount, family.Id, Choice.Number);
            return _nestMessage;
        }

        internal static string Short(System.Guid id) => id.ToString("N").Substring(0, 4).ToUpperInvariant();

        public override void OnNetworkSpawn()
        {
            _route = NetworkManager.GetComponent<ForageRoute>();
            if (IsLocalPlayer) Placement = new NestPlacement(this, _route);
            _grab = GetComponent<PlayerGrab>();
            _vitals = GetComponent<CreatureVitals>();
            _movement = GetComponent<PlayerMovement>();
            _actions = GetComponent<MutationActions>();
            _interaction = GetComponent<PlayerInteraction>();
            _appearance = GetComponentInChildren<PlyukhAppearance>();
            var session = NetworkManager.GetComponent<PickupSession>();
            _rules = new DiploidGenome(loci, session.ActiveMutations, ModelIds());
            _actions.enabled = _rules.ActiveMutations;
            if (IsServer)
            {
                _draws = new System.Random(System.Guid.NewGuid().GetHashCode());
                _offer.Value = Offer.None;
                _tail.Value = false;
                _actions.TailChanged += SetTail;
                _actions.Fired += OnMutationFired;
                var profiles = session.Profiles;
                _individual ??= CreatureRecord.Founder(_rules, Longevity.Draw(_draws),
                    profiles?.FounderFor(OwnerClientId) ?? _appearance.SelectableForms()[0].id);
                var family = _individual.Family;
                _origin.Value = new Origin
                {
                    Id = family.Id, First = family.First?.Id ?? default, Second = family.Second?.Id ?? default,
                    Generation = family.Generation
                };
                _prompt.Value = default;
                Apply(_individual.Genes);
            }
            _look.OnValueChanged += Grow;
            if (IsClient && NetworkObject.IsPlayerObject)
            {
                _view = NetworkManager.GetComponent<NetworkPlayerView>();
                _view.Clutches[Clutch] = this;
            }
            if (IsOwner)
                _copies.OnValueChanged += Notify;
            _appearance.BindForm(ModelId, _rules);
            Gait = _appearance.GetComponent<PlyukhGait>();
            Voice = _appearance.GetComponent<PlyukhSound>();
            _appearance.Show(_rules, _look.Value.Traits, 0f);
            ReadTraits(_look.Value.Traits);
            _plants = NetworkManager.GetComponent<ShorePlants>();
            if (_plants) _plants.Track(this);
            if (!IsServer)
            {
                _tail.OnValueChanged += ObserveTail;
                _actions.ShowTail(_tail.Value);
            }
        }

        public override void OnNetworkDespawn()
        {
            if (_view && _view.Clutches[Clutch] == this) _view.Clutches[Clutch] = null;
            _view = null;
            Placement?.Cancel();
            Placement = null;
            if (_plants) _plants.Forget(transform);
            _plants = null;
            _look.OnValueChanged -= Grow;
            _tail.OnValueChanged -= ObserveTail;
            _actions.TailChanged -= SetTail;
            _actions.Fired -= OnMutationFired;
            _actions.ResetActions();
            KnownActions = MutationAction.None;
            _copies.OnValueChanged -= Notify;
            _draws = null;
            _individual = null;
            _nestMessage = null;
            _route = null;
            _rules = null;
            _growing = false;
            _messageUntil = 0f;
            if (_appearance != null)
                _appearance.ResetTraits();
            if (_grab != null)
                _grab.ThrowFactor = 1f;
            if (_movement != null)
                _movement.SprintFactor = _movement.JumpFactor = _movement.DrainFactor = _movement.StaggerFactor = 1f;
        }

        internal bool CanAbsorb(LocusDefinition fixedTrait, LocusDefinition[] pool) =>
            IsSpawned && IsServer && Alive && (pool.Length > 0
                ? _rules.CanDraw(_individual.Genes, pool)
                : _rules.CanMutate(_individual.Genes, fixedTrait));

        internal bool TryAbsorb(LocusDefinition fixedTrait, LocusDefinition[] pool)
        {
            if (!IsSpawned || !IsServer || !Alive)
                return false;
            Genotype changed;
            bool success = pool.Length > 0
                ? _rules.TryDraw(_individual.Genes, pool, _draws, out changed)
                : _rules.TryMutate(_individual.Genes, fixedTrait, out changed);
            if (!success)
                return false;

            _individual = _individual.WithMutation(changed);
            Apply(changed);
            return true;
        }

        void Apply(Genotype genotype)
        {
            var expression = _rules.Appearance(genotype);
            ApplyTraits(_rules.Resolve(expression), _movement, _grab);
            _look.Value = new Appearance
            {
                Form = new FixedString32Bytes(_individual.ModelId), Traits = expression,
                Clutch = NetworkObject.IsPlayerObject
                    ? NetworkManager.GetComponent<PickupSession>().ClutchFor(OwnerClientId) : (byte)0
            };
            _copies.Value = _rules.PackCopies(genotype);
            if (NetworkObject.IsPlayerObject)
                NetworkManager.GetComponent<PickupSession>().Profiles?.Confirm(OwnerClientId, _individual);
        }

        internal static void ApplyTraits(Phenotype traits, PlayerMovement movement, PlayerGrab grab)
        {
            movement.GetComponent<MutationActions>().SetActions(traits.Actions);
            grab.ThrowFactor = traits.ThrowFactor;
            movement.SprintFactor = traits.SprintFactor;
            movement.JumpFactor = traits.JumpFactor;
            movement.DrainFactor = traits.DrainFactor;
            movement.StaggerFactor = traits.StaggerFactor;
        }

        void Grow(Appearance previous, Appearance current)
        {
            if (previous.Traits.Visible == current.Traits.Visible &&
                previous.Traits.Strong == current.Traits.Strong &&
                previous.Traits.Opposite == current.Traits.Opposite) return;
            _start = Time.time;
            _growing = true;
            ReadTraits(current.Traits);
            _appearance.Show(_rules, current.Traits, growthSeconds);
        }

        void ReadTraits(BodyExpression expression)
        {
            var traits = _rules.Resolve(expression);
            KnownActions = traits.Actions;
            HasReefPlates = traits.Plates > 0;
        }

        void Notify(ulong previous, ulong current)
        {
            var trait = _rules.NewTrait(previous, current);
            var look = _rules.Appearance(_rules.FromCopies(current));
            bool opposite = trait != null && (look.Opposite & _rules.VisibleBit(trait)) != 0;
            _message = trait == null ? "Изменилась вторая копия" :
                opposite ? $"{trait.OppositeName}\n<size=16>{trait.OppositeDescription}</size>" :
                $"{trait.DisplayName}\n<size=16>{trait.Description}</size>";
            _messageUntil = Time.time + 3.5f;
        }

        (Offer action, int number, string direction, NetworkGenes owner) _eggHintKey;
        string _eggHint;
        string EggHint()
        {
            string direction = _offer.Value == Offer.CarryEgg ? Placement?.Destination() : null;
            var owner = _view ? _view.Clutches[_nearClutch.Value] : null;
            var key = (_offer.Value, _nearEgg.Value, direction, owner);
            if (key == _eggHintKey) return _eggHint;
            _eggHintKey = key;
            string egg = $"{(_nearEgg.Value > 0 ? "Ваше яйцо" : "Яйцо друга")} №{Mathf.Abs(_nearEgg.Value)}";
            if (owner && owner != this)
                egg += $"  ·  <color=#{NestShells.Ink(owner.Clutch)}>Игрок {owner.OwnerClientId}</color>";
            return _eggHint = _offer.Value switch
            {
                Offer.PickEgg => $"{egg}   ·   E  Поднять",
                Offer.DepositEgg => $"{egg}\n<size=18>Q  ·  Положить в гнездо</size>",
                _ => $"{egg}\n<size=17>{direction}</size>"
            };
        }

        public string Hint()
        {
            if (!IsSpawned || !IsOwner)
                return null;
            if (_movement.Ride && _movement.Ride.Hint is string rideHint)
                return rideHint;
            if (Placement?.Message is string warning) return warning;
            if (_offer.Value == Offer.Absorb)
                return "E  ·  Поглотить спору";
            if (_offer.Value == Offer.Exhausted)
                return "Все признаки уже есть";
            if (Prompt.Action != NestAction.Choosing)
            {
                if (_offer.Value is Offer.PickEgg or Offer.CarryEgg or Offer.DepositEgg) return EggHint();
                if (_offer.Value == Offer.PickFork) return "E  ·  Взять развилку для гнезда";
                if (_offer.Value == Offer.PickGrass) return "E  ·  Взять пучок для гнезда";
                if (_offer.Value == Offer.LiftFirst) return "E  ·  Забрать основу гнезда";
                if (_offer.Value == Offer.CarryFork) return Placement?.Hint(NestStage.Fork);
                if (_offer.Value == Offer.CarryGrass) return Placement?.Hint(NestStage.Grass);
                if (_offer.Value == Offer.PickNut) return "E  ·  Взять солёный орех";
                if (_offer.Value == Offer.PickShell) return "E  ·  Поднять скорлупку";
                if (_offer.Value == Offer.Shake) return "E  ·  Тряхнуть орешник";
                if (_offer.Value == Offer.TakeLog) return "E  ·  Взяться за конец бревна";
                if (_offer.Value == Offer.PivotLog) return "Поворот  ·  E отпустить";
                if (_offer.Value == Offer.CarryLog) return "Несём  ·  E отпустить";
                if (_offer.Value == Offer.PickCone) return "E  ·  Поднять шишку";
                if (_offer.Value == Offer.Cone) return "Шишка     E  ·  Отпустить     ЛКМ  ·  Бросить";
                if (_offer.Value == Offer.CatchCrab) return "E  ·  Поймать краба";
                if (_offer.Value == Offer.CarryCrab) return "Краб     E  ·  Отпустить     ЛКМ  ·  Бросить";
                if (_offer.Value == Offer.FeedCrab) return "E  ·  Угостить краба     Q  ·  Съесть самому";
                if (_offer.Value == Offer.Eat) return "Q  ·  Съесть орех     ЛКМ  ·  Бросить";
                if (_offer.Value == Offer.Shell) return "Скорлупка     E  ·  Отпустить     ЛКМ  ·  Бросить";
            }
            if (_messageUntil > Time.time) return _message;
            if (Prompt.Action == NestAction.Choosing) return null;
            return _offer.Value switch
            {
                Offer.Drink => $"Q   Выпить сок · +{Longevity.Extension / 60} мин\n<size=16>Одна порция на всю стаю</size>",
                Offer.AlreadyExtended => "Жизнь уже продлена\n<size=16>Передайте плод напарнику</size>",
                Offer.Empty => "В семени больше нет сока",
                _ when _tail.Value => "Пружина раскрыта   ·   Ждёт прыжка или предмета",
                _ when KnownActions == (MutationAction.Sneeze | MutationAction.SpringTail) => "C   Чих     ·     V   Хвост-пружина",
                _ when KnownActions == MutationAction.Sneeze => "C   Чих",
                _ when KnownActions == MutationAction.SpringTail => "V   Хвост-пружина",
                _ => null
            };
        }

        void LateUpdate()
        {
            if (!IsSpawned)
                return;
            Placement?.Tick();
            if (IsServer)
            {
                var target = _interaction.CurrentTarget;
                var offer = Offer.None;
                int nearEgg = 0;
                byte nearClutch = 0;
                ulong supply = 0;
                if (_grab.Log)
                    offer = _grab.Log.Together ? Offer.CarryLog : Offer.PivotLog;
                else if (_grab.isActiveAndEnabled && _grab.Held == null && target != null &&
                    target.TryGetComponent<Evolugen>(out var source) && source.Available)
                    offer = source.CanAffect(this) ? Offer.Absorb : Offer.Exhausted;
                else if (_route != null && _route.Run != null && _route.Run.HoldingFruit(_grab))
                    offer = _route.Run.JuiceTaken ? Offer.Empty :
                        _individual.CanExtend ? Offer.Drink : Offer.AlreadyExtended;
                else if (_grab.isActiveAndEnabled)
                {
                    var item = _grab.Held != null ? _grab.Held.transform : target;
                    if (item && item.TryGetComponent<NestSupply>(out var part) && part.IsSpawned)
                    {
                        bool fork = part.Kind == NestStage.Fork;
                        if (_grab.Held)
                        {
                            offer = fork ? Offer.CarryFork : Offer.CarryGrass;
                            supply = part.NetworkObjectId;
                        }
                        else offer = _route.Build && _route.Build.IsFirst(part) ? Offer.LiftFirst :
                            fork ? Offer.PickFork : Offer.PickGrass;
                    }
                    else if (item && item.TryGetComponent<PhysicalEgg>(out var egg) && egg.IsSpawned)
                    {
                        nearEgg = (egg.Parent == this ? 1 : -1) * (egg.Slot + 1);
                        nearClutch = egg.Clutch;
                        offer = !_grab.Held ? Offer.PickEgg :
                            _route.AtNest(transform.position) ? Offer.DepositEgg : Offer.CarryEgg;
                    }
                    else if (item != null && item.TryGetComponent<SaltNut>(out var nut) && !nut.InClaws)
                        offer = _grab.Held == null ? (nut.IsShell ? Offer.PickShell : Offer.PickNut) :
                            nut.IsShell ? Offer.Shell : _interaction.FindAnimal(true) ? Offer.FeedCrab : Offer.Eat;
                    else if (item && item.TryGetComponent<AnimalCarry>(out _))
                        offer = _grab.Held ? Offer.CarryCrab : Offer.CatchCrab;
                    else if (item && item.TryGetComponent<HazelBranch>(out _) && _movement.CanAssist && !_movement.HandContact)
                        offer = Offer.Shake;
                    else if (item != null && item.TryGetComponent<SharedLog>(out _) && _movement.CanAssist && !_movement.HandContact)
                        offer = Offer.TakeLog;
                    else if (item != null && item.TryGetComponent<SaltCone>(out _))
                        offer = _grab.Held != null ? Offer.Cone : Offer.PickCone;
                }
                _nearEgg.Value = nearEgg;
                _nearClutch.Value = nearClutch;
                _supply.Value = supply;
                _offer.Value = offer;
            }

            if (!_growing || _appearance == null)
                return;
            float t = Mathf.Clamp01((Time.time - _start) / growthSeconds);
            float blend = Mathf.SmoothStep(0f, 1f, t);
            _appearance.Blend(blend);
            _growing = t < 1f;
        }
    }
}
