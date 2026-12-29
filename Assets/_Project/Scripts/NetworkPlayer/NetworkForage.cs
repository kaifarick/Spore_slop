using SporeSlop.Interaction;
using SporeSlop.Player;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.Serialization;

namespace SporeSlop.NetworkPlay
{
    // One instance per outing, spawned by PickupSession at the fruiting plant.
    public sealed class NetworkForage : NetworkBehaviour
    {
        [SerializeField] NetworkGrabbable fruitPrefab;
        [SerializeField] RollingStone stonePrefab;
        [SerializeField] Transform stoneStart;
        [SerializeField] SharedLog logPrefab;
        [SerializeField] Transform logStart;
        internal SharedLog Timber { get; private set; }
        [SerializeField] SaltCone conePrefab;
        [SerializeField] Transform[] coneStarts;
        SaltCone[] _cones;
        RollingStone _stone;
        [SerializeField] float waterLevel = -5f;
        internal float WaterLevel => waterLevel;

        readonly NetworkVariable<int> _delivered = new();
        readonly NetworkVariable<bool> _juiceTaken = new();
        public bool JuiceTaken => _juiceTaken.Value;
        readonly NetworkVariable<NetworkObjectReference> _target = new();
        [SerializeField] WetClay clay;
        [FormerlySerializedAs("cliffLeaf")]
        [SerializeField] SpringLeaf crownLeaf;
        [SerializeField] ReedPocket reedPocket;
        readonly NetworkVariable<float> _leafDepth = new();
        internal WetClay Clay => clay;
        internal ShoreReactions Wildlife { get; private set; }
        ForageRoute _route;
        Grabbable _fruit;

        public int Delivered => _delivered.Value;
        public NetworkGrabbable Target => _target.Value.TryGet(out var item, NetworkManager)
            ? item.GetComponent<NetworkGrabbable>() : null;

        public override void OnNetworkSpawn()
        {
            _route = NetworkManager.GetComponent<ForageRoute>();
            Wildlife = GetComponent<ShoreReactions>();
            _route.Run = this;
            crownLeaf.Bind(IsServer);
            if (!IsServer)
            {
                _leafDepth.OnValueChanged += ObserveDepth;
                ObserveDepth(default, _leafDepth.Value);
                crownLeaf.Pose(_leafDepth.Value);
            }
            if (IsServer)
            {
                Wildlife.Populate(_route.Habitats);
                Grow();
                _stone = Instantiate(stonePrefab, stoneStart.position, stoneStart.rotation);
                _stone.NetworkObject.Spawn();
                Timber = Instantiate(logPrefab, logStart.position, logStart.rotation);
                Timber.NetworkObject.Spawn();
                _cones = new SaltCone[coneStarts.Length];
                for (int i = 0; i < _cones.Length; ++i)
                {
                    var site = coneStarts[i];
                    _cones[i] = Instantiate(conePrefab, site.position, site.rotation);
                    _cones[i].NetworkObject.Spawn();
                }
            }
        }

        // Reliable state can deliver compression and release in the same frame.
        // Observe both before FixedUpdate samples the latest position.
        void ObserveDepth(float previous, float current) => crownLeaf.ObserveDepth(current);

        public override void OnNetworkDespawn()
        {
            if (IsServer && !NetworkManager.ShutdownInProgress) Wildlife.Clear();
            _leafDepth.OnValueChanged -= ObserveDepth;
            if (_route != null && _route.Run == this)
            {
                _route.GetComponent<SandSurface>()?.Clear();
                _route.Run = null;
            }
        }

        internal void Restart()
        {
            reedPocket.ResetPocket();
            crownLeaf.ResetLeaf();
            _leafDepth.Value = default;
            ResetShoreRpc();
            GetComponent<ReedLanterns>().ResetBed();
            Wildlife.Restart();
            GetComponent<SaltOrchard>().Restart();
            _stone.ReturnTo(stoneStart);
            Timber.ReturnTo(logStart);
            for (int i = 0; i < _cones.Length; ++i)
                _cones[i].Recover(coneStarts[i], true);
            if (Target != null) Target.NetworkObject.Despawn();
            _delivered.Value = 0;
            _juiceTaken.Value = false;
            Grow();
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        void ResetShoreRpc()
        {
            if (!IsServer)
            {
                crownLeaf.ResetLeaf();
            }
            NetworkManager.GetComponent<ShorePlants>()?.ResetPlants();
            NetworkManager.GetComponent<SandSurface>()?.Clear();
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
            if (!IsSpawned) return;
            if (!IsServer)
            {
                crownLeaf.Pose(_leafDepth.Value);
                return;
            }
            float depth = crownLeaf.Advance(Time.fixedDeltaTime);
            if (depth != _leafDepth.Value) _leafDepth.Value = depth;
            if (Timber && Timber.transform.position.y < waterLevel && !Timber.Returning)
                Timber.ReturnTo(logStart);
            if (_stone && _stone.transform.position.y < waterLevel && !_stone.Returning)
                _stone.ReturnTo(stoneStart);
            for (int i = 0; i < _cones.Length; ++i)
                if (_cones[i] && _cones[i].transform.position.y < waterLevel)
                    _cones[i].Recover(coneStarts[i], false);
            if (_fruit == null || _fruit.transform.position.y >= waterLevel)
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
