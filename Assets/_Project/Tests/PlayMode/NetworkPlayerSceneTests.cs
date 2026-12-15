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
        public IEnumerator HostCatchesAnIncomingPropOnlyDuringTheReadyPose()
        {
            var controller = _player.GetComponent("NetworkPlayerController");
            var request = controller.GetType().GetMethod("GrabRpc", BindingFlags.Instance | BindingFlags.NonPublic);
            var grab = _player.GetComponent("PlayerGrab");
            var ready = grab.GetType().GetProperty("ReadyToCatch");
            var animator = _player.GetComponentInChildren<Animator>();
            var prop = _network.SpawnManager.SpawnedObjects.Values.Single(obj => obj.GetComponent("NetworkGrabbable") != null);
            var shared = prop.GetComponent("NetworkGrabbable");
            var holder = shared.GetType().GetProperty("HolderClientId");
            var body = prop.GetComponent<Rigidbody>();
            var facing = _player.transform.Find("Visual").forward;
            Vector3 start = _player.transform.position + facing * 2.5f + Vector3.up * 0.3f;
            body.useGravity = false;
            body.linearVelocity = Vector3.zero;
            body.position = start;
            yield return new WaitForFixedUpdate();

            request.Invoke(controller, new object[] { false });
            yield return Until(() => animator.GetBool("IsHolding"), "Empty hands rise for the pass");
            Assert.That(holder.GetValue(shared), Is.EqualTo(ulong.MaxValue));
            body.position = _player.transform.position + facing * 0.7f;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.That(holder.GetValue(shared), Is.EqualTo(ulong.MaxValue), "Standing near a prop cannot auto-grab it");
            yield return Until(() => !animator.GetBool("IsHolding"), "The catch window expires");
            Assert.That((bool)ready.GetValue(grab), Is.False);

            body.position = start;
            yield return new WaitForFixedUpdate();
            request.Invoke(controller, new object[] { false });
            Assert.That((bool)ready.GetValue(grab), Is.True);
            body.useGravity = true;
            body.linearVelocity = -facing * 5f + Vector3.up;
            yield return Until(() => body.isKinematic, "The host receives the moving item");
            Assert.That(holder.GetValue(shared), Is.EqualTo(_network.LocalClientId));
            Assert.That((bool)ready.GetValue(grab), Is.False);
            Assert.That(prop.transform.parent, Is.Null);
            request.Invoke(controller, new object[] { true });
            Assert.That(holder.GetValue(shared), Is.EqualTo(ulong.MaxValue));
            yield return new WaitForFixedUpdate();
            Assert.That(Vector3.Dot(body.linearVelocity, facing), Is.GreaterThan(1f));
        }

        [UnityTest]
        public IEnumerator HostWalksThroughTheArchApproachAndReturnsToTheRamp()
        {
            var controller = _player.GetComponent("NetworkPlayerController");
            var move = controller.GetType().GetMethod("MoveRpc", BindingFlags.Instance | BindingFlags.NonPublic);
            var coast = _scene.GetRootGameObjects().Single(root => root.name == "TideArch");
            var nest = coast.transform.Find("Nest").GetComponent<Renderer>().bounds.center;
            Vector2 Position() => new Vector2(_player.transform.position.x, _player.transform.position.z);
            var approach = new Vector2(nest.x + 1.6f, nest.z + 1.9f);
            var entrance = new Vector2(-4.1f, -18.9f);
            var bend = new Vector2(-5.3f, -21.8f);
            var ramp = new Vector2(-4.1f, -13.6f);
            foreach (var target in new[] { ramp, entrance, bend, approach, bend, entrance, ramp })
            {
                var deadline = Time.time + 8f;
                while (Vector2.Distance(Position(), target) > 0.4f && Time.time < deadline)
                {
                    var direction = Vector2.ClampMagnitude(target - Position(), 1f);
                    move.Invoke(controller, new object[] {direction, false, false});
                    yield return null;
                }
                Assert.That(Vector2.Distance(Position(), target), Is.LessThanOrEqualTo(0.4f),
                    $"Stopped at {_player.transform.position} approaching {target}");
                Assert.That(_player.transform.position.y, Is.EqualTo(3.08f).Within(0.15f));
                if (target == approach)
                {
                    Assert.That(Physics.Raycast(_player.transform.position, Vector3.down, out var hit, 2f), Is.True);
                    Assert.That(hit.collider.name, Is.EqualTo("Headland"));
                }
            }
            move.Invoke(controller, new object[] {Vector2.zero, false, false});
        }

        [UnityTest]
        public IEnumerator HostJumpBlendsBackToASupportedLanding()
        {
            var controller = _player.GetComponent("NetworkPlayerController");
            var move = controller.GetType().GetMethod("MoveRpc", BindingFlags.Instance | BindingFlags.NonPublic);
            var animator = _player.GetComponentInChildren<Animator>();
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            Assert.That(_player.GetComponent<Unity.Netcode.Components.NetworkAnimator>().Animator, Is.EqualTo(animator));
            Assert.That(animator.cullingMode, Is.EqualTo(AnimatorCullingMode.AlwaysAnimate));
            var skin = animator.GetComponentsInChildren<SkinnedMeshRenderer>().Single(s => s.enabled);
            Assert.That(skin.rootBone, Is.EqualTo(hips));
            Assert.That(animator.GetComponent("LocomotionBalance"), Is.Not.Null);
            yield return new WaitForSeconds(0.35f);
            float start = _player.transform.position.y;
            float rest = hips.position.y;
            move.Invoke(controller, new object[] { Vector2.zero, false, true });
            yield return Until(() => animator.GetCurrentAnimatorStateInfo(0).IsName("Air"), "Jump reaches Air");
            yield return Until(() => _player.transform.position.y > start + 1f, "Host clears one metre");
            yield return Until(() => animator.GetBool("IsGrounded"), "Ground contact");
            float lowest = hips.position.y;
            float end = Time.time + 0.25f;
            while (Time.time < end)
            {
                lowest = Mathf.Min(lowest, hips.position.y);
                yield return null;
            }
            yield return new WaitForSeconds(0.25f);
            Debug.Log($"[Locomotion] host landing dip={rest - lowest:F3} recovery={hips.position.y - rest:F3}");
            Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Locomotion"), Is.True);
            Assert.That(_player.transform.position.y, Is.EqualTo(start).Within(0.03f));
            Assert.That(rest - lowest, Is.InRange(0.04f, 0.3f));
            Assert.That(hips.position.y, Is.EqualTo(rest).Within(0.04f));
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
        public IEnumerator HostCanSwitchRescueWeightFromTheOpenPanel()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            var rescue = _player.GetComponent("LedgeRescue");
            var weight = rescue.GetType().GetProperty("IsHeavy");
            var button = _hud.Find("CheatPanel/ToggleWeight").GetComponent<Button>();
            var label = button.GetComponentInChildren<UnityEngine.UI.Text>(true);
            button.onClick.Invoke();
            Assert.That(weight.GetValue(rescue), Is.False);
            yield return TogglePanel();
            button.onClick.Invoke();
            yield return Until(() => label.text.Contains("Тяжёлый"), "Heavy weight shown in F2");
            Assert.That(weight.GetValue(rescue), Is.True);
            button.onClick.Invoke();
            yield return Until(() => label.text.Contains("Обычный"), "Regular weight restored");
            Assert.That(weight.GetValue(rescue), Is.False);
            yield return TogglePanel();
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
