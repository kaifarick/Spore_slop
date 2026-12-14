using SporeSlop.Player;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SporeSlop.PlayerCamera
{
    /// <summary>
    /// Look → Cinemachine Pan/Tilt. Armed only after scene load + cursor lock + settled Look delta.
    /// </summary>
    [RequireComponent(typeof(CinemachinePanTilt))]
    public class PlayerCameraInput : MonoBehaviour
    {
        [SerializeField] float lookSensitivity = 0.15f;
        [Tooltip("Lock and hide cursor while this component is enabled in Play.")]
        [SerializeField] bool lockCursorOnPlay = true;
        [Tooltip("No Look while cursor is unlocked (Editor Play + menus).")]
        [SerializeField] bool requireCursorLockForLook = true;
        [Tooltip("Keep the player's camera heading when switching between game windows.")]
        [SerializeField] bool preserveHeadingOnFocus;
        [Tooltip("Look magnitude below this counts as settled after load.")]
        [SerializeField] float settleLookSqrMagnitude = 0.25f;
        [Tooltip("Consecutive settled frames required before Look arms.")]
        [SerializeField] int settleQuietFrames = 5;

        CinemachinePanTilt _panTilt;
        LocalPlayerInput _input;
        bool _lookArmed;
        int _quietFrames;
        bool _menuOpen;

        public CinemachinePanTilt PanTilt => _panTilt;

        void Awake()
        {
            _panTilt = GetComponent<CinemachinePanTilt>();
        }

        public void BindPlayer(LocalPlayerInput player) => _input = player;

        void Start()
        {
            var camera = GetComponent<CinemachineCamera>();
            if (_input == null && camera != null && camera.Follow != null)
                _input = camera.Follow.GetComponentInParent<LocalPlayerInput>();
        }

        void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            ApplyCursorLock(true);
            DisarmLook();
        }

        void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            ApplyCursorLock(false);
        }

        void OnApplicationFocus(bool hasFocus)
        {
            if (!isActiveAndEnabled || !Application.isPlaying || !hasFocus)
                return;

            ApplyCursorLock(true);
            DisarmLook(recenter: !preserveHeadingOnFocus);
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ApplyCursorLock(true);
            DisarmLook();
        }

        void Update()
        {
            if (_menuOpen || _input == null || !_input.isActiveAndEnabled)
                return;

            Vector2 look = _input.Look;

            if (!_lookArmed)
            {
                TryArmLook(look);
                return;
            }

            if (!CanReceiveLook() || look.sqrMagnitude < 0.0001f)
                return;

            float scale = lookSensitivity;
            if (_input.IsGamepadLook)
                scale *= Time.deltaTime;

            _panTilt.PanAxis.Value += look.x * scale;
            _panTilt.TiltAxis.Value -= look.y * scale;
        }

        void TryArmLook(Vector2 look)
        {
            if (!CanReceiveLook() || look.sqrMagnitude > settleLookSqrMagnitude)
            {
                _quietFrames = 0;
                return;
            }

            _quietFrames++;
            if (_quietFrames < settleQuietFrames)
                return;

            _lookArmed = true;
        }

        bool CanReceiveLook()
        {
            if (!Application.isFocused)
                return false;

            if (requireCursorLockForLook && Cursor.lockState != CursorLockMode.Locked)
                return false;

            return true;
        }

        void DisarmLook(bool recenter = true)
        {
            _lookArmed = false;
            _quietFrames = 0;
            if (recenter)
                SnapAxesToCenter();
        }

        void SnapAxesToCenter()
        {
            if (_panTilt == null)
                return;

            _panTilt.PanAxis.Value = _panTilt.PanAxis.Center;
            _panTilt.TiltAxis.Value = _panTilt.TiltAxis.Center;
        }

        public void SetMenuOpen(bool open)
        {
            _menuOpen = open;
            if (isActiveAndEnabled)
                ApplyCursorLock(!open);
        }

        void ApplyCursorLock(bool lockCursor)
        {
            if (!lockCursorOnPlay || !Application.isPlaying)
                return;

            lockCursor &= !_menuOpen;
            Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockCursor;
        }
    }
}
