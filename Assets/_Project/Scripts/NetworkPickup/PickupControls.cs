using System.Net;
using System.Net.Sockets;
using SporeSlop.NetworkPlay;
using SporeSlop.UI;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SporeSlop.NetworkPickup
{
    public sealed class PickupControls : MonoBehaviour
    {
        [SerializeField] NetworkManager network;
        [SerializeField] Text status;
        [SerializeField] GameObject sessionMenu;
        [SerializeField] Button hostButton;
        [SerializeField] Button joinButton;
        [SerializeField] InputField addressField;
        NetworkPickupItem _item;
        PickupMovement _movement;
        Vector2 _lastDirection;
        PickupSession _session;
        ForageRoute _route;
        FounderPanel _founders;
        ControlsPanel _help;
        SporeSlop.UI.LineagePanel _lineage;
        SporeSlop.NetworkPlay.NetworkPlayerView _view;
        bool _wasRemoteClient;

        string _notice;
        string _joinAddress;
        string _hostAddresses;
        int _startFrame = -1;

        void Awake()
        {
            _session = network.GetComponent<PickupSession>();
            _route = network.GetComponent<ForageRoute>();
            _view = network.GetComponent<SporeSlop.NetworkPlay.NetworkPlayerView>();
            hostButton.onClick.AddListener(Host);
            joinButton.onClick.AddListener(Join);
            network.OnClientStopped += ClientStopped;
        }

        void OnDestroy()
        {
            if (network != null)
                network.OnClientStopped -= ClientStopped;
        }

        void Host()
        {
            if (network.IsListening || network.ShutdownInProgress || _session.Profiles?.Available == false)
                return;
            _startFrame = Time.frameCount;
            _joinAddress = null;
            _wasRemoteClient = false;
            _notice = null;
            if (_session.StartLanHost())
                _hostAddresses = PickupSession.LocalAddresses();
            else
                _notice = "Не удалось создать забег. Проверьте, свободен ли сетевой порт.";
        }

        void Join() => JoinAddress(addressField.text.Trim());

        void JoinAddress(string text)
        {
            if (network.IsListening || network.ShutdownInProgress || _session.Profiles?.Available == false)
                return;
            if (!IPAddress.TryParse(text, out var address) || address.AddressFamily != AddressFamily.InterNetwork ||
                address.ToString() != text || address.Equals(IPAddress.Any) || address.GetAddressBytes()[0] >= 224)
            {
                _notice = "Введите IPv4 хоста, например 192.168.1.10.";
                return;
            }
            _startFrame = Time.frameCount;
            _joinAddress = text;
            _wasRemoteClient = false;
            _notice = null;
            if (!_session.StartLanClient(text))
                _notice = "Не удалось начать подключение. Попробуйте ещё раз.";
        }

        void ClientStopped(bool wasHost)
        {
            if (wasHost)
                return;
            if (!string.IsNullOrEmpty(network.DisconnectReason))
                _notice = network.DisconnectReason;
            else if (_wasRemoteClient)
                _notice = "Связь с хостом потеряна. Забег завершён.";
            else if (_joinAddress != null)
                _notice = $"Не удалось подключиться к {_joinAddress}. Проверьте IP и доступ к локальной сети.";
        }

        string UnlockStatus()
        {
            var profile = _session.LocalProfile;
            if (profile.SaveFailed)
                return "First pickup: save failed";
            return profile.FirstPickupUnlocked ? "First pickup: unlocked" : "First pickup: locked";
        }

        void Update()
        {
            var keys = Keyboard.current;
            bool showMenu = !network.IsListening && !network.ShutdownInProgress;
            var profiles = _session.Profiles;
            var nest = _route != null ? _route.Nest : null;
            bool choosing = network.IsConnectedClient && nest != null && nest.Choice != 0;
            if (profiles?.Available == true)
            {
                _lineage ??= new SporeSlop.UI.LineagePanel(status, profiles.Local);
                _lineage.Bind(profiles.Local, choosing);
                _help ??= new ControlsPanel(status.transform.parent, _session.ActiveMutations, profiles.Persistent);
                _help.Tick(keys, !network.IsConnectedClient || choosing || _view.CheatsOpen || _lineage.Open);
                if (!choosing && !_help.Open && !_view.CheatsOpen)
                    _lineage.Tick(addressField.isFocused ? null : keys, _view.Local);
                _view.SetFamilyOpen(_lineage.Open || _help.Open);
            }
            bool menuVisible = (showMenu || choosing) && _lineage?.Open != true;
            if (sessionMenu.activeSelf != menuVisible)
                sessionMenu.SetActive(menuVisible);
            if (menuVisible && profiles?.Persistent == false)
            {
                _founders ??= new FounderPanel(profiles, sessionMenu, hostButton, joinButton, addressField);
                _founders.Tick(addressField.isFocused ? null : keys, choosing ? nest : null);
                if (choosing)
                {
                    status.text = "";
                    return;
                }
            }
            if (showMenu)
            {
                string unlock = _session.HasPickupItem ? UnlockStatus() : "";
                if (profiles?.Persistent == true)
                {
                    hostButton.interactable = joinButton.interactable = profiles.Available;
                    if (menuVisible && keys != null && !addressField.isFocused)
                        for (int i = 0; i < Mathf.Min(9, profiles.Forms.Length); i++)
                            if (keys[Key.Digit1 + i].wasPressedThisFrame) profiles.SelectFounder(i);

                    var person = profiles.Local?.Active?.Family;
                    unlock = person == null ? $"Профиль {profiles.Number}   ·   Новый Плюх" :
                        $"Профиль {profiles.Number}   ·   Плюх {SporeSlop.NetworkPlay.NetworkGenes.Short(person.Id)}   ·   Поколение {person.Generation}   ·   L   Родословная";
                    if (person != null)
                    {
                        var body = profiles.Local.Active;
                        int left = Mathf.Max(0, Mathf.CeilToInt((float)(body.LifespanSeconds - body.AgeSeconds)));
                        unlock += left <= 600
                            ? $"\n<color=#FFBA82>Осталось жизни {left / 60}:{left % 60:00}   ·   Возьмите напарника</color>"
                            : $"\nОсталось жизни   ·   {(left + 59) / 60} мин";
                    }
                    if (profiles.Notice != null) unlock += "\n" + profiles.Notice;
                    else if (profiles.Available)
                    {
                        unlock += person == null ? "\nОснова Плюха" : "\nСледующий основатель";
                        for (int i = 0; i < profiles.Forms.Length; i++)
                        {
                            var form = profiles.Forms[i];
                            string label = $"{i + 1}  {form.displayName}";
                            unlock += "   " + (profiles.NextFounder == form.id ? $"<color=#F6CF83>[{label}]</color>" : label);
                        }
                    }
                }
                status.text = string.IsNullOrEmpty(_notice) ? unlock : $"{_notice}\n{unlock}";
                if (menuVisible && keys != null && !addressField.isFocused)
                {
                    if (keys.hKey.wasPressedThisFrame) Host();
                    else if (keys.jKey.wasPressedThisFrame)
                        JoinAddress(string.IsNullOrWhiteSpace(addressField.text) ? "127.0.0.1" : addressField.text.Trim());
                }
                return;
            }
            if (network.ShutdownInProgress)
            {
                status.text = "Соединение закрывается…";
                return;
            }
            if (!network.IsClient)
            {
                status.text = "Server running";
                return;
            }
            if (!network.IsConnectedClient)
            {
                status.text = $"Подключение к {_joinAddress}…";
                return;
            }
            _wasRemoteClient = !network.IsHost;
            if (!_session.HasPickupItem)
            {
                string address = network.IsHost ? $"IP хоста: {_hostAddresses}\n" : "";
                status.text = _help?.Open == true ? "" :
                    $"{address}Игрок {network.LocalClientId}    WASD · Shift · Пробел    N — гнездо    F1 — управление\nE — действие     ЛКМ / Enter — бросить     L — родословная";
                if (profiles?.SaveFailed == true)
                    status.text = profiles.Notice + "\n" + status.text;
                return;
            }
            if (_movement == null && network.LocalClient.PlayerObject != null)
            {
                _movement = network.LocalClient.PlayerObject.GetComponent<PickupMovement>();
                _lastDirection = Vector2.zero;
            }
            Vector2 direction = keys == null ? Vector2.zero : new Vector2(
                keys.dKey.ReadValue() - keys.aKey.ReadValue(),
                keys.wKey.ReadValue() - keys.sKey.ReadValue());
            SendDirection(direction);
            if (_item == null || !_item.IsSpawned)
            {
                foreach (var obj in network.SpawnManager.SpawnedObjectsList)
                    if (obj.TryGetComponent(out _item)) break;
                if (_item == null)
                {
                    status.text = "Waiting for item…";
                    return;
                }
            }
            if (keys != null && keys.eKey.wasPressedThisFrame)
                Interact();
            else if (Time.frameCount != _startFrame && (keys?.enterKey.wasPressedThisFrame == true || Mouse.current?.leftButton.wasPressedThisFrame == true))
                _item.RequestThrowRpc();
            string holder = _item.InFlight ? "Thrown" :
                _item.Holder == NetworkPickupItem.NoHolder ? "Free" : $"Held by player {_item.Holder}";
            string feedback = _item.LastResult switch
            {
                NetworkPickupItem.RequestResult.AlreadyHeld => "Last pickup: already held",
                NetworkPickupItem.RequestResult.OutOfReach => "Last pickup: out of reach",
                NetworkPickupItem.RequestResult.NotHolder => "Only the holder can release or throw.",
                NetworkPickupItem.RequestResult.StillMoving => "Wait for the item to land.",
                _ => ""
            };
            string hostInfo = network.IsHost ? $"IP хоста: {_hostAddresses}\n" : "";
            status.text = $"{hostInfo}Player {network.LocalClientId}     Item {_item.NetworkObjectId}     {holder}     {UnlockStatus()}\nWASD  Move     E  Pick up / release     Click / Enter  Throw\n{feedback}";
        }

        void SendDirection(Vector2 direction)
        {
            if (_movement == null || !_movement.IsSpawned || direction == _lastDirection)
                return;
            _movement.SetDirectionRpc(direction);
            _lastDirection = direction;
        }

        void OnDisable()
        {
            if (network != null && network.IsConnectedClient && !network.ShutdownInProgress)
                SendDirection(Vector2.zero);
        }

        public void Interact()
        {
            if (!network.IsConnectedClient || network.ShutdownInProgress || _item == null || !_item.IsSpawned)
                return;
            if (_item.Holder == network.LocalClientId)
                _item.RequestReleaseRpc();
            else
                _item.RequestPickupRpc();
        }
    }
}
