#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace SporeSlop.Tests.PlayMode
{
    public class NetworkPlayerSceneTests : KeyboardPlayModeTest
    {
        const string ScenePath = "Assets/_Project/Scenes/NetworkPlayer.unity";
        Scene _scene;
        NetworkManager _network;
        GameObject _player;
        Transform _hud;
        Keyboard _keyboard;
        bool _runInBackground;

        [UnitySetUp]
        public IEnumerator StartRun()
        {
            _runInBackground = Application.runInBackground;
            Assert.That(SceneManager.GetSceneByPath(ScenePath).isLoaded, Is.False);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            _scene = SceneManager.GetSceneByPath(ScenePath);
            SceneManager.SetActiveScene(_scene);
            _network = NetworkManager.Singleton;
            Assert.That(_network, Is.Not.Null);
            yield return null;

            // Let the OS choose a port so a standalone playtest can use the authored port.
            _network.GetComponent<UnityTransport>().SetConnectionData("127.0.0.1", 0);
            _scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Button>(true))
                .Single(button => button.name == "Create run").onClick.Invoke();

            yield return Until(() => _network.IsHost && _network.LocalClient?.PlayerObject != null, "Host player spawned");
            _player = _network.LocalClient.PlayerObject.gameObject;
            _hud = _scene.GetRootGameObjects().Single(root => root.name == "PlayerHUD").transform;
            Assert.That(_hud.gameObject.activeInHierarchy, Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SprintExhaustsAndRestoresTheHostReserve()
        {
            var movement = _player.GetComponent("PlayerMovement");
            var controller = _player.GetComponent("NetworkPlayerController");
            var sendMove = controller.GetType().GetMethod("MoveRpc", BindingFlags.Instance | BindingFlags.NonPublic);
            var fill = Bar("Stamina");
            float maximum = Value(movement, "MaxStamina");
            Assert.That(Value(movement, "CurrentStamina"), Is.EqualTo(maximum));
            Assert.That(fill.anchorMax.x, Is.EqualTo(1f));
            SetRate(movement, "sprintDrainPerSecond", maximum);
            SetRate(movement, "restRecoveryPerSecond", maximum);

            // Exercise the movement request on the host. Window focus and device input have a two-window test.
            sendMove.Invoke(controller, new object[] { Vector2.up, true, false });
            yield return Until(() => fill.anchorMax.x is > 0f and < 1f, "Sprint drains the host's HUD bar");
            Assert.That(Value(movement, "TargetMoveSpeed"), Is.EqualTo(Value(movement, "SprintSpeed")));
            yield return Until(() => fill.anchorMax.x == 0f, "Stamina reaches zero");
            Assert.That(Value(movement, "CurrentStamina"), Is.Zero);
            Assert.That(Value(movement, "TargetMoveSpeed"), Is.EqualTo(Value(movement, "WalkSpeed")));

            sendMove.Invoke(controller, new object[] { Vector2.zero, true, false });
            yield return Until(() => fill.anchorMax.x == 1f, "Rest fills the host's HUD bar");
            Assert.That(Value(movement, "CurrentStamina"), Is.EqualTo(maximum));
        }

        [UnityTest]
        public IEnumerator HungerAndCheatButtonsUpdateTheHostHud()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            var input = (Behaviour)_player.GetComponent("LocalPlayerInput");
            var vitals = _player.GetComponent("CreatureVitals");
            var health = Bar("Health");
            var satiety = Bar("Satiety");
            var panel = _hud.Find("CheatPanel");
            var fillFood = panel.Find("AddSatiety").GetComponent<Button>();
            var removeFood = panel.Find("SubtractSatiety").GetComponent<Button>();
            float fullHp = Value(vitals, "MaxHealth");
            float fullSatiety = Value(vitals, "MaxSatiety");

            Assert.That(panel.gameObject.activeSelf, Is.False);
            yield return Until(() => satiety.anchorMax.x < 1f, "Hunger drains satiety");
            Assert.That(Value(vitals, "Health"), Is.EqualTo(fullHp));
            SetRate(vitals, "hungerPerSecond", 0f);
            yield return TogglePanel();
            Assert.That(panel.gameObject.activeInHierarchy, Is.True);
            Assert.That(input.enabled, Is.False);

            fillFood.onClick.Invoke();
            yield return Until(() => satiety.anchorMax.x == 1f, "F2 add button fills satiety");
            removeFood.onClick.Invoke();
            Assert.That(Value(vitals, "Satiety"), Is.EqualTo(fullSatiety - 25f));

            SetRate(vitals, "hungerPerSecond", 150f);
            SetRate(vitals, "starvationDamagePerSecond", 20f);
            yield return Until(() => satiety.anchorMax.x == 0f && health.anchorMax.x < 0.99f, "Starvation drains health");
            Assert.That(Value(vitals, "Health"), Is.InRange(1f, fullHp - 1f));
            SetRate(vitals, "hungerPerSecond", 0f);
            fillFood.onClick.Invoke();
            float fedHp = Value(vitals, "Health");
            yield return Until(() => satiety.anchorMax.x > 0f, "Food is reflected in the HUD");
            yield return new WaitForSeconds(0.2f);
            Assert.That(Value(vitals, "Health"), Is.EqualTo(fedHp));
            Assert.That(health.anchorMax.x, Is.EqualTo(fedHp / fullHp).Within(0.001f));

            SetRate(vitals, "starvationDamagePerSecond", 1000f);
            removeFood.onClick.Invoke();
            yield return Until(() => health.anchorMax.x == 0f, "Starvation stops at zero HP");
            Assert.That(Value(vitals, "Health"), Is.Zero);
            yield return TogglePanel();
            Assert.That(panel.gameObject.activeSelf, Is.False);
            Assert.That(input.enabled, Is.True);
        }

        RectTransform Bar(string name) => (RectTransform)_hud.Find(name + "/Track/Fill");

        IEnumerator TogglePanel()
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.F2));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
        }

        static IEnumerator Until(Func<bool> condition, string description)
        {
            float deadline = Time.realtimeSinceStartup + 6f;
            while (!condition() && Time.realtimeSinceStartup < deadline)
                yield return null;

            Assert.That(condition(), Is.True, description);
        }

        static float Value(Component component, string name) =>
            (float)component.GetType().GetProperty(name).GetValue(component);

        static void SetRate(Component component, string name, float rate)
        {
            using var settings = new SerializedObject(component);
            settings.FindProperty(name).floatValue = rate;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        [UnityTearDown]
        public IEnumerator StopRun()
        {
            if (_keyboard != null)
                InputSystem.RemoveDevice(_keyboard);
            if (_network != null)
            {
                _network.Shutdown();
                yield return Until(() => !_network.IsListening, "Host shuts down");
                UnityEngine.Object.Destroy(_network.gameObject);
                yield return null;
            }

            Application.runInBackground = _runInBackground;
            if (_scene.IsValid() && _scene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(_scene);
        }
    }
}
#endif
