using SporeSlop.Player;
using SporeSlop.PlayerCamera;
using SporeSlop.UI;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SporeSlop.NetworkPlay
{
    public sealed class NetworkPlayerView : MonoBehaviour
    {
        [SerializeField] CinemachineCamera followCamera;
        [SerializeField] PlayerCameraInput look;
        [SerializeField] Camera output;
        [SerializeField] PlayerVitalsHUD hud;
        CheatPanel _cheats;
        NetworkGenes _local;
        // The nest and players can spawn in either order, including on a late join.
        internal readonly NetworkGenes[] Clutches = new NetworkGenes[5]; // marks 1..4
        internal Camera Output => output;
        internal PlayerVitalsHUD Hud => hud;
        internal NetworkGenes Local => _local;
        internal bool ShowClutches => _local && !_readingFamily && !CheatsOpen && !_cursorFree;
        bool _panelWasOpen;
        bool _cursorFree;

        bool _readingFamily;
        internal bool CheatsOpen => _cheats != null && _cheats.IsOpen;
        internal System.Func<bool> HasFocus = static () => Application.isFocused;
        public bool AcceptsInput => HasFocus() && !_cursorFree && !_readingFamily && !CheatsOpen;

        internal void SetFamilyOpen(bool open)
        {
            if (_readingFamily == open) return;
            _readingFamily = open;
            if (look.enabled)
                look.SetMenuOpen(open || _cursorFree || _panelWasOpen);
        }

        public void Bind(LocalPlayerInput input, Transform target, float heading)
        {
            var reserves = input.GetComponent<NetworkPlayerVitals>();
            _local = input.GetComponent<NetworkGenes>();
            hud.Bind(input.GetComponent<PlayerMovement>(), reserves.ReadReserves, reserves.AdjustSatiety,
                input.GetComponent<NetworkPlayerController>().ToggleHeavyRpc, _local.Hint, _local.NestMessage, reserves.AgeLabel);
            _cheats = hud.GetComponent<CheatPanel>();
            _panelWasOpen = false;
            hud.gameObject.SetActive(true);
            followCamera.Follow = target;
            look.BindPlayer(input);
            look.SetMenuOpen(_readingFamily);
            look.enabled = true;
            // Descendants start a new run at the assigned beach. A steep view into
            // the old nest can otherwise put the camera behind the boulder or arch.
            look.PanTilt.PanAxis.Value = heading;
            if (_local.IsDescendant)
            {
                look.PanTilt.TiltAxis.Value = 20;
                followCamera.PreviousStateIsValid = false;
            }
            _cursorFree = false;
        }

        public void Unbind(LocalPlayerInput previous)
        {
            // A late despawn of the old body must not detach the new one's camera or HUD.
            if (_local != previous.GetComponent<NetworkGenes>())
                return;
            _local = null;
            hud.gameObject.SetActive(false);
            hud.Bind(null, null, null);
            look.enabled = false;
            look.BindPlayer(null);
            followCamera.Follow = null;
        }

        public Vector2 WorldDirection(Vector2 move)
        {
            var direction = Quaternion.Euler(0, output.transform.eulerAngles.y, 0) * new Vector3(move.x, 0, move.y);
            return new Vector2(direction.x, direction.z);
        }

        void Update()
        {
            if (!look.enabled || !HasFocus() || _readingFamily)
                return;
            if (_panelWasOpen != _cheats.IsOpen)
            {
                _panelWasOpen = _cheats.IsOpen;
                look.SetMenuOpen(_cursorFree || _panelWasOpen);
                return;
            }
            if (_panelWasOpen)
                return;
            if (AcceptsInput && _local != null && Keyboard.current != null)
            {
                var keys = Keyboard.current;
                if (_local.Placement is { Active: true } && keys.gKey.wasPressedThisFrame)
                    _local.Placement.Cancel();
                else if (_local.Prompt.Action == NestAction.Choosing)
                {
                    if (keys.gKey.wasPressedThisFrame) _local.UseEgg(EggAction.Cancel);
                    else if (keys.zKey.wasPressedThisFrame) _local.UseEgg(EggAction.Previous);
                    else if (keys.xKey.wasPressedThisFrame) _local.UseEgg(EggAction.Next);
                    else if (keys.yKey.wasPressedThisFrame) _local.UseEgg(EggAction.Confirm);
                }
                else if (keys.tKey.wasPressedThisFrame)
                    _local.GetComponent<ShoulderRide>().Press();
                else if (_local.ActionsEnabled && keys.cKey.wasPressedThisFrame)
                    _local.UseMutationRpc(SporeSlop.Genetics.MutationAction.Sneeze);
                else if (_local.ActionsEnabled && keys.vKey.wasPressedThisFrame)
                    _local.UseMutationRpc(SporeSlop.Genetics.MutationAction.SpringTail);
                else if (keys.qKey.wasPressedThisFrame)
                    _local.UseHeld();
                else if (keys.bKey.wasPressedThisFrame)
                    _local.UseEgg(EggAction.Browse);
                else if (keys.gKey.wasPressedThisFrame)
                {
                    if (_local.Prompt.Action is NestAction.Answer or NestAction.Waiting) _local.AnswerNest(true);
                    else if (_local.Choice.Number != 0) _local.UseEgg(EggAction.Withdraw);
                }
                else if (keys.fKey.wasPressedThisFrame)
                    _local.AnswerNest(false);
            }
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                _cursorFree = true;
            else if (_cursorFree && Mouse.current?.leftButton.wasPressedThisFrame == true)
                _cursorFree = false;
            else
                return;

            look.SetMenuOpen(_cursorFree);
        }
    }
}
