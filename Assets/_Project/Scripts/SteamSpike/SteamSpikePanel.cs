using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace SporeSlop.SteamSpike
{
    public sealed class SteamSpikePanel : MonoBehaviour
    {
        [SerializeField] NetworkManager network;
        [SerializeField] SteamSpikeCounter counterPrefab;
        [SerializeField] Text statusLabel;
        [SerializeField] Text counterLabel;
        [SerializeField] Button hostButton;
        [SerializeField] Button joinButton;
        [SerializeField] Button incrementButton;
        [SerializeField] Button leaveButton;

        SteamSpikeCounter _counter;
        string _idleMessage = "Start a host or join it on this machine.";
        bool _requestedLeave;
        bool _connected;
        void Start()
        {
            network.ConnectionApprovalCallback = ApproveConnection;
            network.OnClientDisconnectCallback += OnClientDisconnected;
            hostButton.onClick.AddListener(StartHost);
            joinButton.onClick.AddListener(Join);
            incrementButton.onClick.AddListener(Increment);
            leaveButton.onClick.AddListener(Leave);
        }

        void OnDestroy()
        {
            if (network != null)
            {
                network.ConnectionApprovalCallback = null;
                network.OnClientDisconnectCallback -= OnClientDisconnected;
            }
        }

        void Update()
        {
            bool listening = network.IsListening;
            bool connected = network.IsConnectedClient && !network.ShutdownInProgress;
            _connected |= connected;

            if (connected && (_counter == null || !_counter.IsSpawned))
            {
                foreach (NetworkObject spawned in network.SpawnManager.SpawnedObjectsList)
                {
                    if (spawned.TryGetComponent(out _counter))
                        break;
                }
            }

            bool hasCounter = connected && _counter != null && _counter.IsSpawned;
            hostButton.interactable = joinButton.interactable = !listening && !network.ShutdownInProgress;
            leaveButton.interactable = listening && !network.ShutdownInProgress;
            incrementButton.interactable = hasCounter;
            counterLabel.text = hasCounter ? $"Object ID {_counter.NetworkObjectId}  |  Count {_counter.Value}" : "No active counter";
            statusLabel.text = GetStatus(connected);
        }

        string GetStatus(bool connected)
        {
            if (network.ShutdownInProgress)
                return "Ending session…";
            if (network.IsHost)
                return $"Hosting  |  {network.ConnectedClients.Count}/4 participants";
            if (connected)
                return $"Connected  |  Client {network.LocalClientId}";
            return network.IsListening ? "Connecting…" : _idleMessage;
        }

        void ApproveConnection(NetworkManager.ConnectionApprovalRequest request,
            NetworkManager.ConnectionApprovalResponse response)
        {
            response.Approved = network.ConnectedClients.Count < 4;
            response.CreatePlayerObject = false;
            if (!response.Approved)
                response.Reason = "The session is full.";
        }

        void StartHost()
        {
            _requestedLeave = _connected = false;
            if (!network.StartHost())
            {
                _idleMessage = "Could not host. Check whether port 7777 is in use.";
                return;
            }

            _counter = Instantiate(counterPrefab);
            _counter.NetworkObject.Spawn();
        }

        void Join()
        {
            _requestedLeave = _connected = false;
            if (!network.StartClient())
                _idleMessage = "Could not start the client.";
        }

        void Increment()
        {
            if (network.IsConnectedClient && !network.ShutdownInProgress && _counter != null && _counter.IsSpawned)
                _counter.IncrementRpc();
        }

        void Leave()
        {
            _requestedLeave = true;
            _idleMessage = "Session left.";
            network.Shutdown();
        }

        void OnClientDisconnected(ulong clientId)
        {
            if (network.IsServer || clientId != network.LocalClientId || _requestedLeave)
                return;

            _idleMessage = _connected ? "Connection to host lost." : network.DisconnectReason;
            if (string.IsNullOrEmpty(_idleMessage))
                _idleMessage = "Could not connect to the host.";
        }
    }
}
