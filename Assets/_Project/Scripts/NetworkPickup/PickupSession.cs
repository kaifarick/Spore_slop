using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using SporeSlop.NetworkPlay;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace SporeSlop.NetworkPickup
{
    [RequireComponent(typeof(NetworkManager))]
    public sealed class PickupSession : MonoBehaviour
    {
        [SerializeField] NetworkBehaviour itemPrefab;
        [SerializeField] Transform itemStart;
        [SerializeField] NetworkObject evolugenPrefab;
        [SerializeField] Transform evolugenStart;
        [SerializeField] Transform[] additionalEvolugenStarts = Array.Empty<Transform>();
        [SerializeField] Transform[] playerStarts;
        [Tooltip("NetworkPlayer only. Off starts clean playtests without opening any saved family.")]
        [SerializeField] bool persistCharacters;
        [Tooltip("NetworkPlayer experiment. Enable on all peers before starting the scene.")]
        [SerializeField] bool enableActiveMutations;
        internal bool ActiveMutations { get; private set; }

        readonly Dictionary<ulong, int> _seats = new();
        readonly List<NetworkObject> _spores = new();
        NetworkManager _network;
        PickupProfile _profile;
        internal ProfileSession Profiles { get; private set; }
        public PickupProfile LocalProfile => _profile ??= new PickupProfile();

        public bool HasPickupItem => itemPrefab is NetworkPickupItem;

        public Transform PlayerStart(ulong clientId) => playerStarts[_seats[clientId]];
        internal byte ClutchFor(ulong clientId) => (byte)(_seats[clientId] + 1);

        void Start()
        {
            var args = Environment.GetCommandLineArgs();
            _network = GetComponent<NetworkManager>();
            var prefab = _network.NetworkConfig.PlayerPrefab;
            if (prefab != null && prefab.TryGetComponent<NetworkGenes>(out var genes))
            {
                bool persist = persistCharacters || Array.IndexOf(args, "-plyukhSave") >= 0;
                ActiveMutations = enableActiveMutations;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                ActiveMutations |= Array.IndexOf(args, "-plyukhActions") >= 0;
#endif
                // Match both profile policy and action availability before accepting a visitor.
                // Individual-hatch clients must never join a shared-generation session.
                _network.NetworkConfig.ProtocolVersion = (ushort)((persist ? 34 : 35) + (ActiveMutations ? 0 : 2));
                Profiles = new ProfileSession(_network, this, genes, persist);
            }
            _network.ConnectionApprovalCallback = Approve;
            _network.OnServerStarted += SpawnItems;
            _network.OnClientDisconnectCallback += FreeSeat;
            _network.OnServerStopped += ClearSeats;

            if (Array.IndexOf(args, "-pickupServer") >= 0)
                _network.StartServer();
            else if (Array.IndexOf(args, "-pickupClient") >= 0)
                _network.StartClient();
        }

        public bool StartLanHost()
        {
            var transport = (UnityTransport)_network.NetworkConfig.NetworkTransport;
            transport.SetConnectionData("127.0.0.1", transport.ConnectionData.Port, "0.0.0.0");
            return _network.StartHost();
        }

        public bool StartLanClient(string address)
        {
            var transport = (UnityTransport)_network.NetworkConfig.NetworkTransport;
            transport.SetConnectionData(address, transport.ConnectionData.Port);
            return _network.StartClient();
        }

        public static string LocalAddresses()
        {
            var addresses = new List<string>();
            try
            {
                foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (adapter.OperationalStatus != OperationalStatus.Up ||
                        adapter.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                        adapter.NetworkInterfaceType == NetworkInterfaceType.Tunnel)
                        continue;

                    foreach (var entry in adapter.GetIPProperties().UnicastAddresses)
                    {
                        var ip = entry.Address;
                        if (ip.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip))
                            addresses.Add(ip.ToString());
                    }
                }
            }
            catch (NetworkInformationException) { }
            catch (SocketException) { }
            return addresses.Count > 0 ? string.Join(" / ", addresses) : "см. IPv4 в настройках сети";
        }

        void OnDestroy()
        {
            Profiles?.Dispose();
            if (_network == null)
                return;
            _network.ConnectionApprovalCallback = null;
            _network.OnServerStarted -= SpawnItems;
            _network.OnClientDisconnectCallback -= FreeSeat;
            _network.OnServerStopped -= ClearSeats;
        }

        void Approve(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            for (int i = 0; i < playerStarts.Length; i++)
            {
                if (_seats.ContainsValue(i))
                    continue;
                if (Profiles != null && !Profiles.AcceptFounder(request.ClientNetworkId, request.Payload))
                {
                    response.Approved = false;
                    response.Reason = "Неизвестная основа персонажа";
                    return;
                }
                _seats.Add(request.ClientNetworkId, i);
                response.Approved = true;
                // NetworkPlayer waits for the private profile before spawning its one body.
                response.CreatePlayerObject = Profiles == null;
                response.Position = playerStarts[i].position;
                response.Rotation = playerStarts[i].rotation;
                return;
            }
            response.Approved = false;
            response.Reason = "All pickup stations are occupied.";
        }

        void SpawnItems()
        {
            if (itemPrefab != null)
                Instantiate(itemPrefab, itemStart.position, itemStart.rotation).NetworkObject.Spawn();
            ResetSpores();
        }

        internal void ResetSpores()
        {
            foreach (var spore in _spores)
                if (spore != null && spore.IsSpawned) spore.Despawn();
            _spores.Clear();
            if (evolugenPrefab == null) return;
            SpawnSpore(evolugenStart);
            foreach (var point in additionalEvolugenStarts)
                if (point != null) SpawnSpore(point);

            void SpawnSpore(Transform point)
            {
                var spore = Instantiate(evolugenPrefab, point.position, point.rotation);
                spore.Spawn();
                _spores.Add(spore);
            }
        }

        void FreeSeat(ulong clientId)
        {
            _seats.Remove(clientId);
            Profiles?.Forget(clientId);
        }

        void ClearSeats(bool wasHost)
        {
            _spores.Clear();
            _seats.Clear();
            Profiles?.ClearFounders();
        }
    }
}
