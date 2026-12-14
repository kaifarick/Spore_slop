using SporeSlop.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace SporeSlop.EditorTools
{
    [InitializeOnLoad]
    static class RagdollWallPlaytest
    {
        const string Menu = "SporeSlop/Playtest Ragdoll Near Wall";
        const string StartRequested = "SporeSlop.RagdollWallPlaytest.StartRequested";
        const string PrefabPath = "Assets/_Project/Prefabs/Player.prefab";

        static Scene _scene;
        static GameObject _prefab;
        static Transform _floor;
        static Transform _hips;
        static Camera _camera;
        static Vector3 _wideView;
        static Vector3 _wideTarget;
        static float _spawnRescuerAt;
        static int _lastFrame;
        static bool _closeUp;
        static bool _closeUpKeyDown;
        static bool _slowKeyDown;

        static RagdollWallPlaytest()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        [MenuItem(Menu, true)]
        static bool CanStart() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(Menu)]
        static void Start()
        {
            SessionState.SetBool(StartRequested, true);
            EditorApplication.EnterPlaymode();
        }

        static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(StartRequested, false))
            {
                SessionState.EraseBool(StartRequested);
                CreatePlaytest();
            }
            else if (state == PlayModeStateChange.ExitingPlayMode && _scene.IsValid())
            {
                EditorApplication.update -= UpdatePlaytest;
                InputSystem.onAfterUpdate -= ReadControls;
                Time.timeScale = 1f;
                _scene = default;
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.EraseBool(StartRequested);
            }
        }

        static void CreatePlaytest()
        {
            _prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (_prefab == null)
            {
                Debug.LogError($"Playtest requires the Player prefab at {PrefabPath}.");
                EditorApplication.ExitPlaymode();
                return;
            }

            int previousSceneCount = SceneManager.sceneCount;
            _scene = SceneManager.CreateScene("Ragdoll Wall Playtest");
            SceneManager.SetActiveScene(_scene);
            // Unity restores the Edit Mode scene setup on exit.
            for (int i = previousSceneCount - 1; i >= 0; i--)
                SceneManager.UnloadSceneAsync(SceneManager.GetSceneAt(i));

            Vector3 origin = Vector3.right * 100f;
            _floor = Block("Floor", origin - Vector3.up * 0.5f, new Vector3(20f, 1f, 20f),
                new Color(0.52f, 0.56f, 0.61f), solid: true).transform;
            var light = new GameObject("Sun").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.45f;
            light.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            light.shadows = LightShadows.Soft;

            _camera = new GameObject("Playtest Camera").AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.18f, 0.22f, 0.27f);
            _camera.fieldOfView = 45f;
            _wideTarget = origin + Vector3.forward;
            _wideView = _wideTarget + new Vector3(7.5f, 7f, -4f);
            _camera.transform.position = _wideView;
            _camera.transform.LookAt(_wideTarget);

            GameObject victim = Object.Instantiate(_prefab, origin + Vector3.up, Quaternion.identity);
            victim.name = "Ragdoll";
            victim.GetComponent<LocalPlayerInput>().enabled = false;
            var ragdoll = victim.GetComponent<PlayerRagdoll>();
            var settings = new SerializedObject(ragdoll);
            settings.FindProperty("autoRecoverDelay").floatValue = 300f;
            settings.ApplyModifiedPropertiesWithoutUndo();
            ragdoll.EnterRagdoll();
            _hips = victim.GetComponent<PlayerRagdollBody>().Hips.transform;
            _spawnRescuerAt = Time.time + 1.25f;
            _lastFrame = -1;
            _closeUp = false;
            _closeUpKeyDown = false;
            _slowKeyDown = false;
            EditorApplication.update += UpdatePlaytest;
            InputSystem.onAfterUpdate += ReadControls;
            EditorApplication.ExecuteMenuItem("Window/General/Game");
        }

        static void SpawnRescuer()
        {
            const float clearance = 0.36f;
            const float thickness = 0.65f;
            const float length = 5f;
            float cornerZ = _hips.position.z + 2.6f;
            float wallFace = _hips.position.x - clearance;
            Block("Wall", new Vector3(wallFace - thickness * 0.5f, 1.5f, cornerZ - length * 0.5f),
                new Vector3(thickness, 3f, length), new Color(0.74f, 0.25f, 0.15f), solid: true);

            Vector3 start = new Vector3(_hips.position.x, 1f, _hips.position.z - 1.8f);
            float turnZ = cornerZ + 0.35f;
            Color marker = new Color(0.12f, 0.7f, 0.28f);
            Block("Approach marker", new Vector3(start.x, 0.005f, (start.z + turnZ) * 0.5f),
                new Vector3(0.06f, 0.01f, turnZ - start.z), marker, solid: false);
            Block("Turn marker", new Vector3(start.x - 0.9f, 0.005f, turnZ),
                new Vector3(1.86f, 0.01f, 0.06f), marker, solid: false);

            GameObject rescuer = Object.Instantiate(_prefab, start, Quaternion.identity);
            rescuer.name = "Rescuer";
            rescuer.GetComponent<PlayerMovement>().SetCameraTransform(_floor);
            _wideTarget = new Vector3(wallFace, 0.8f, cornerZ - 1.1f);
            _wideView = _wideTarget + new Vector3(7.5f, 7f, -4f);
        }

        static GameObject Block(string name, Vector3 position, Vector3 size, Color color, bool solid)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.position = position;
            block.transform.localScale = size;
            block.GetComponent<BoxCollider>().enabled = solid;
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_BaseColor", color);
            block.GetComponent<Renderer>().SetPropertyBlock(properties);
            return block;
        }

        static void UpdatePlaytest()
        {
            if (!EditorApplication.isPlaying || EditorApplication.isPaused || _lastFrame == Time.frameCount)
                return;
            _lastFrame = Time.frameCount;

            if (_spawnRescuerAt > 0f && Time.time >= _spawnRescuerAt)
            {
                _spawnRescuerAt = 0f;
                SpawnRescuer();
            }

            Vector3 target = _closeUp ? _hips.position : _wideTarget;
            _camera.transform.position = _closeUp ? target + new Vector3(2.7f, 2.6f, -1.65f) : _wideView;
            _camera.transform.LookAt(target);
        }

        static void ReadControls()
        {
            if (InputState.currentUpdateType != InputUpdateType.Dynamic)
                return;

            Keyboard keyboard = Keyboard.current;
            bool closeUpKeyDown = keyboard != null && keyboard.fKey.isPressed;
            bool slowKeyDown = keyboard != null && keyboard.tKey.isPressed;
            if (closeUpKeyDown && !_closeUpKeyDown)
                _closeUp = !_closeUp;
            if (slowKeyDown && !_slowKeyDown)
                Time.timeScale = Time.timeScale == 1f ? 0.25f : 1f;
            _closeUpKeyDown = closeUpKeyDown;
            _slowKeyDown = slowKeyDown;

        }
    }
}
