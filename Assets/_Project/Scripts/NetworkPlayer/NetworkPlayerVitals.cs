using SporeSlop.Genetics;
using SporeSlop.NetworkPickup;
using SporeSlop.Player;
using Unity.Netcode;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    [RequireComponent(typeof(CreatureVitals), typeof(PlayerMovement))]
    public sealed class NetworkPlayerVitals : NetworkBehaviour
    {
        readonly NetworkVariable<Vector3> _reserves = new(default, NetworkVariableReadPermission.Owner);
        struct ClockReading : INetworkSerializeByMemcpy
        {
            public int Elapsed, Limit;
            public bool Paused, Extended;
        }

        [SerializeField, Min(0)] float idleAfterSeconds = 90f;
        readonly NetworkVariable<ClockReading> _time = new(default, NetworkVariableReadPermission.Owner);
        readonly NetworkVariable<byte> _stage = new();
        readonly LifeClock _clock = new();
        ProfileSession _profiles;
        NetworkGenes _genes;
        PlyukhAppearance _appearance;
        CreatureVitals _vitals;
        internal bool Moving { get; set; }
        internal void Activity() => _clock.Activity();
        PlayerMovement _movement;

        public override void OnNetworkSpawn()
        {
            _genes = GetComponent<NetworkGenes>();
            _appearance = GetComponentInChildren<PlyukhAppearance>();
            _stage.OnValueChanged += DisplayStage;
            DisplayStage(0, _stage.Value);
            if (IsLocalPlayer)
            {
                _profiles = NetworkManager.GetComponent<PickupSession>().Profiles;
                _time.OnValueChanged += SaveAge;
            }
            _vitals = GetComponent<CreatureVitals>();
            _movement = GetComponent<PlayerMovement>();
            _vitals.enabled = IsServer;
            if (IsServer)
            {
                PublishReserves();
                NetworkManager.NetworkTickSystem.Tick += PublishReserves;
            }
        }

        public override void OnNetworkDespawn()
        {
            _stage.OnValueChanged -= DisplayStage;
            _time.OnValueChanged -= SaveAge;
            _profiles?.FlushAge();
            _profiles = null;
            if (IsServer)
                NetworkManager.NetworkTickSystem.Tick -= PublishReserves;
        }

        void Update()
        {
            if (!IsServer || !IsSpawned || !NetworkObject.IsPlayerObject ||
                NetworkManager.ShutdownInProgress || _genes.Individual == null)
                return;
            var body = _genes.Individual;
            _clock.Tick(body, Time.deltaTime, idleAfterSeconds, Moving);
            // The nest settles death once, including simultaneous starvation.
            if (!_genes.Alive) return;
            _stage.Value = body.AgeSeconds >= body.Longevity.NaturalSeconds * .75 ? (byte)2 :
                body.AgeSeconds >= body.Longevity.NaturalSeconds * .25 ? (byte)1 : (byte)0;
            _time.Value = new ClockReading
            {
                Elapsed = (int)body.AgeSeconds, Limit = (int)System.Math.Ceiling(body.LifespanSeconds),
                Extended = body.ExtensionSeconds > 0, Paused = _clock.Paused
            };
        }

        void SaveAge(ClockReading previous, ClockReading current) =>
            _profiles?.ConfirmAge(_genes.CreatureId, current.Elapsed);

        void DisplayStage(byte previous, byte current) => _appearance?.SetAge(current);

        (int elapsed, int limit, byte stage, bool paused, bool extended, bool hasEgg, bool stored) _shown;
        string _ageLabel;

        internal string AgeLabel()
        {
            var reading = _time.Value;
            if (!IsSpawned || !IsLocalPlayer || reading.Limit == 0) return null;
            var key = (reading.Elapsed, reading.Limit, _stage.Value, reading.Paused, reading.Extended,
                _genes.EggCount > 0, _genes.StoredEggs > 0);
            if (key == _shown) return _ageLabel;
            _shown = key;
            int left = reading.Limit - reading.Elapsed;
            string stage = _stage.Value == 2 ? "Старший" : _stage.Value == 1 ? "Взрослый" : "Молодой";
            string suffix = reading.Paused ? "\nВозраст на паузе" : reading.Extended ? "\nЖизнь продлена" : "";
            if (left <= 600)
            {
                string next = _shown.stored ? "B в гнезде · выбор яйца" :
                    _shown.hasEgg ? "Донесите яйцо до гнезда" : "F рядом с напарником";
                _ageLabel = $"<color=#FFBA82>Осталось {left / 60}:{left % 60:00}{suffix}</color>\n{next}";
            }
            else _ageLabel = $"{stage} · {reading.Elapsed / 60}/{reading.Limit / 60} мин{suffix}";
            return _ageLabel;
        }

        void PublishReserves() => _reserves.Value = new Vector3(_movement.CurrentStamina, _vitals.Satiety, _vitals.Health);
        public Vector3 ReadReserves() => _reserves.Value;

        public void AdjustSatiety(float amount)
        {
            if (amount != 0f)
                AdjustSatietyRpc(amount > 0f);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void AdjustSatietyRpc(bool increase) => _vitals.AdjustSatiety(increase ? 25f : -25f);
    }
}
