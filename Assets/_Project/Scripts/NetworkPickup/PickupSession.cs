using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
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
        [SerializeField] Transform[] playerStarts;

        readonly Dictionary<ulong, int> _seats = new();
        NetworkManager _network;
        PickupProfile _profile;
        public PickupProfile LocalProfile => _profile ??= new PickupProfile();

        public bool HasPickupItem => itemPrefab is NetworkPickupItem;

        public Transform PlayerStart(ulong clientId) => playerStarts[_seats[clientId]];

        void Start()
        {
            _network = GetComponent<NetworkManager>();
            _network.ConnectionApprovalCallback = Approve;
            if (itemPrefab != null)
                _network.OnServerStarted += SpawnItem;
            _network.OnClientDisconnectCallback += FreeSeat;
            _network.OnServerStopped += ClearSeats;

            var args = Environment.GetCommandLineArgs();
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
            if (_network == null)
                return;
            _network.ConnectionApprovalCallback = null;
            _network.OnServerStarted -= SpawnItem;
            _network.OnClientDisconnectCallback -= FreeSeat;
            _network.OnServerStopped -= ClearSeats;
        }

        void Approve(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            for (int i = 0; i < playerStarts.Length; i++)
            {
                if (_seats.ContainsValue(i))
                    continue;
                _seats.Add(request.ClientNetworkId, i);
                response.Approved = true;
                response.CreatePlayerObject = true;
                response.Position = playerStarts[i].position;
                response.Rotation = playerStarts[i].rotation;
                return;
            }
            response.Approved = false;
            response.Reason = "All pickup stations are occupied.";
        }

        void SpawnItem() => Instantiate(itemPrefab, itemStart.position, itemStart.rotation).NetworkObject.Spawn();

        void FreeSeat(ulong clientId) => _seats.Remove(clientId);
        void ClearSeats(bool wasHost) => _seats.Clear();
    }
}
