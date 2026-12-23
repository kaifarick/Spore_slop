using System;
using System.Collections.Generic;
using System.IO;
using SporeSlop.Player;
using System.Text;
using SporeSlop.Genetics;
using SporeSlop.NetworkPickup;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    // One instance per NetworkPlayer menu. Never transfer local history or trust a client
    // to choose a body again once its connection already has a player.
    internal sealed class ProfileSession : IDisposable
    {
        const string JoinMessage = "Plyukh.Join.1";
        const string SaveMessage = "Plyukh.Confirmed.1";
        const int MaxBytes = 1024 * 1024;
        readonly NetworkManager _network;
        readonly PickupSession _session;
        readonly DiploidGenome _rules;
        readonly CreatureProfileFile _file;
        readonly Dictionary<ulong, string> _founders = new();
        internal CreatureForm[] Forms { get; }
        internal string NextFounder { get; private set; }

        internal void SelectFounder(int index)
        {
            if (_network.IsListening || !Available || (uint)index >= Forms.Length) return;
            NextFounder = Forms[index].id;
            _network.NetworkConfig.ConnectionData = Encoding.ASCII.GetBytes(NextFounder);
        }

        internal bool AcceptFounder(ulong owner, byte[] payload)
        {
            string model = owner == NetworkManager.ServerClientId ? NextFounder :
                payload == null ? null : Encoding.UTF8.GetString(payload);
            if (!Array.Exists(Forms, form => form.id == model)) return false;
            _founders[owner] = model;
            return true;
        }

        internal string FounderFor(ulong owner) => _founders[owner];
        internal void Forget(ulong owner) => _founders.Remove(owner);
        internal void ClearFounders() => _founders.Clear();
        bool _firstConfirmation;
        double _lastWrittenAge;
        bool _disposed;

        public CreatureProfile Local { get; private set; }
        public string Notice { get; private set; }
        public int Number { get; }
        public bool Available => Local != null;
        public bool SaveFailed { get; private set; }
        public bool Persistent { get; }

        public ProfileSession(NetworkManager network, PickupSession session, NetworkGenes prefab, bool persist)
        {
            Persistent = persist;
            _network = network;
            _session = session;
            Forms = prefab.AppearanceRig.SelectableForms();
            if (Forms.Length == 0) throw new InvalidOperationException("At least one founder form must be selectable.");
            _rules = prefab.CreateRules();
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-plyukhSlot") + 1;
            Number = index > 0 && index < args.Length && int.TryParse(args[index], out int number) &&
                number is >= 1 and <= 4 ? number : 1;
            if (Array.IndexOf(args, "-pickupServer") < 0)
            {
                try
                {
                    if (persist) _file = new CreatureProfileFile(DirectoryFor(Number));
                    Local = _file?.Load(data => CreatureProfile.Decode(data, _rules)) ?? new CreatureProfile();
                    SelectFounder(Math.Max(0, Array.FindIndex(Forms, f => f.id == Local.Active?.ModelId)));
                    if (_file?.Recovered == true) Notice = "Профиль восстановлен из резервной копии";
                }
                catch (Exception e) when (ProfileError(e))
                {
                    _file?.Dispose();
                    Notice = e is IOException && !(e is InvalidDataException)
                        ? "Профиль занят или файл недоступен. Закройте другое окно этого игрока."
                        : "Не удалось прочитать профиль. Исходные данные сохранены.";
                    Debug.LogWarning($"Profile unavailable ({e.GetType().Name}).");
                }
            }

            _network.OnServerStarted += StartServer;
            _network.OnClientStarted += StartClient;
            _network.OnClientStopped += ClientStopped;
            _network.OnClientConnectedCallback += Connected;
        }

        static string DirectoryFor(int number)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // The multi-process harness already assigns separate temporary roots to all peers.
            string root = Environment.GetEnvironmentVariable("SPORESLOP_CREATURE_PROFILE_DIR") ??
                Environment.GetEnvironmentVariable("SPORESLOP_PICKUP_PROFILE_DIR");
            if (!string.IsNullOrWhiteSpace(root))
                return Path.Combine(root, "Plyukh", $"Local-{number}");
#endif
            return Path.Combine(Application.persistentDataPath, "Plyukh", $"Local-{number}");
        }

        static bool ProfileError(Exception e) => e is IOException or UnauthorizedAccessException or
            InvalidDataException or ArgumentException or NotSupportedException;

        void StartServer() =>
            _network.CustomMessagingManager.RegisterNamedMessageHandler(JoinMessage, ReceiveJoin);

        void StartClient()
        {
            _firstConfirmation = true;
            if (!_network.IsServer)
                _network.CustomMessagingManager.RegisterNamedMessageHandler(SaveMessage, ReceiveConfirmation);
        }

        void ClientStopped(bool wasHost) => ResetTrial();

        internal void ResetTrial()
        {
            if (Persistent || Local == null) return;
            Local = new CreatureProfile();
            _firstConfirmation = true;
            _lastWrittenAge = 0;
        }

        void Connected(ulong client)
        {
            if (!_network.IsClient || client != _network.LocalClientId)
                return;
            if (!Available)
            {
                _network.Shutdown();
                return;
            }
            if (_network.IsServer)
                Spawn(client, Local.Active);
            else
                Send(JoinMessage, NetworkManager.ServerClientId, Local.Active);
        }

        void ReceiveJoin(ulong sender, FastBufferReader reader)
        {
            if (!_network.IsServer || sender == NetworkManager.ServerClientId ||
                !_network.ConnectedClients.TryGetValue(sender, out var peer) || peer.PlayerObject != null ||
                _network.GetComponent<ForageRoute>().Nest?.WaitingFor(sender) == true)
                return;
            CreatureRecord record;
            try
            {
                record = Read(reader, true);
                if (!Persistent && record != null) throw new InvalidDataException("A fresh run requires a founder.");
            }
            catch (Exception e) when (ProfileError(e))
            {
                _network.DisconnectClient(sender, "Не удалось проверить персонажа.");
                return;
            }
            Spawn(sender, record);
        }

        internal void SpawnFounder(ulong owner, int index)
        {
            _founders[owner] = Forms[index].id;
            Spawn(owner, null);
        }

        void Spawn(ulong owner, CreatureRecord record)
        {
            foreach (var other in _network.ConnectedClientsList)
            {
                if (record != null && other.PlayerObject != null &&
                    other.PlayerObject.GetComponent<NetworkGenes>().CreatureId == record.Family.Id)
                {
                    _network.DisconnectClient(owner, "Этот Плюх уже играет в забеге.");
                    return;
                }
            }
            var start = _session.PlayerStart(owner);
            var body = UnityEngine.Object.Instantiate(_network.NetworkConfig.PlayerPrefab, start.position, start.rotation);
            if (record != null)
                body.GetComponent<NetworkGenes>().PrepareBirth(record);
            body.GetComponent<NetworkObject>().SpawnAsPlayerObject(owner, true);
        }

        // Full private genome on spawn and body changes. Clock ticks do not retransmit the tree.
        public void Confirm(ulong owner, CreatureRecord body)
        {
            if (!_network.IsServer || _network.ShutdownInProgress)
                return;
            if (owner == NetworkManager.ServerClientId)
                Save(body);
            else
                Send(SaveMessage, owner, body);
        }

        void ReceiveConfirmation(ulong sender, FastBufferReader reader)
        {
            if (sender != NetworkManager.ServerClientId || _network.IsServer || !Available)
                return;
            try
            {
                Save(Read(reader, false));
            }
            catch (Exception e) when (ProfileError(e))
            {
                Notice = "Ошибка данных персонажа. Профиль не изменён.";
                _network.Shutdown();
            }
        }

        void Save(CreatureRecord body)
        {
            if (_firstConfirmation && Local.Active != null && Local.Active.Family.Id != body.Family.Id)
                throw new InvalidDataException("Profile confirmation does not match the joining creature.");
            _firstConfirmation = false;
            if (Local.Active?.Family.Id == body.Family.Id)
                body.ConfirmAge(Local.Active.AgeSeconds);
            Local.Confirm(body);
            Write();
        }

        // Only the owner receives these updates. The previous body can despawn
        // after the new one has already saved its first confirmation.
        internal void ConfirmAge(Guid id, double elapsed)
        {
            if (_disposed || Local?.Active?.Family.Id != id || _firstConfirmation)
                return;
            Local.Active.ConfirmAge(elapsed);
            if (Persistent && Local.Active.AgeSeconds - _lastWrittenAge >= 5)
                Write();
        }

        internal void FlushAge()
        {
            if (!_disposed && Local?.Active != null && Local.Active.AgeSeconds > _lastWrittenAge)
                Write();
        }

        void Write()
        {
            if (_file == null) return;
            try
            {
                _file.Save(Local.Encode(_rules));
                _lastWrittenAge = Local.Active.AgeSeconds;
                if (SaveFailed) Notice = null;
                SaveFailed = false;
            }
            catch (Exception e) when (ProfileError(e))
            {
                SaveFailed = true;
                Notice = "Не удалось записать профиль. Проверьте доступ к диску.";
                Debug.LogWarning($"Profile write failed ({e.GetType().Name}).");
            }
        }

        void Send(string message, ulong recipient, CreatureRecord body)
        {
            var json = body == null ? "-" : JsonUtility.ToJson(CreatureSnapshot.Capture(body, _rules));
            byte[] data = Encoding.UTF8.GetBytes(json);
            using var writer = new FastBufferWriter(data.Length, Allocator.Temp);
            writer.WriteBytesSafe(data);
            _network.CustomMessagingManager.SendNamedMessage(message, recipient, writer,
                NetworkDelivery.ReliableFragmentedSequenced);
        }

        CreatureRecord Read(FastBufferReader reader, bool allowFounder)
        {
            int length = reader.Length - reader.Position;
            if (length <= 0 || length > MaxBytes)
                throw new InvalidDataException("Unexpected profile size.");
            var bytes = new byte[length];
            reader.ReadBytesSafe(ref bytes, length);
            if (allowFounder && length == 1 && bytes[0] == (byte)'-')
                return null;
            var snapshot = JsonUtility.FromJson<CreatureSnapshot>(Encoding.UTF8.GetString(bytes));
            if (snapshot == null) throw new InvalidDataException("Empty creature.");
            return snapshot.Restore(_rules);
        }

        public void Dispose()
        {
            FlushAge();
            _disposed = true;
            _network.OnServerStarted -= StartServer;
            _network.OnClientStarted -= StartClient;
            _network.OnClientStopped -= ClientStopped;
            _network.OnClientConnectedCallback -= Connected;
            _file?.Dispose();
        }
    }
}
