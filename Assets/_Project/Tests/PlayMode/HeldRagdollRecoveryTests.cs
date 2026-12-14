#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SporeSlop.Tests.PlayMode
{
    public class HeldRagdollRecoveryTests : KeyboardPlayModeTest
    {
        Scene _scene;
        Keyboard _keyboard;
        Gamepad _gamepad;
        Component _ragdoll;
        Component _holderGrab;
        Behaviour _targetGrab;
        Rigidbody _hips;
        CharacterController _controller;

        [UnityTest]
        public IEnumerator ManualGetUpRequiresRelease()
        {
            yield return GrabFallenPlayer(recoveryDelay: 60f);
            yield return PressR();
            AssertStillHeld();

            yield return PressInteract();
            Assert.That(Held, Is.Null);
            Assert.That(_hips.GetComponent<ConfigurableJoint>(), Is.Null);
            Assert.That(_hips.isKinematic, Is.False);
            Assert.That(IsRagdolled, Is.True, "Dropping before the deadline leaves the character ragdolled.");
            yield return PressR();
            yield return VerifyGetUpAndControl();
        }

        [UnityTest]
        public IEnumerator ExpiredTimerRecoversAfterRelease()
        {
            const float delay = 1.5f;
            yield return GrabFallenPlayer(delay);
            yield return new WaitForSeconds(delay + 0.1f);
            AssertStillHeld();

            yield return PressInteract();
            Assert.That(Held, Is.Null);
            yield return VerifyGetUpAndControl();
        }

        [UnityTest]
        public IEnumerator ExpiredTimerAndManualRequestWaitForLanding()
        {
            yield return GrabFallenPlayer(recoveryDelay: 1.5f);
            for (float rise = 0f; rise < 3f; rise += 2f * Time.fixedDeltaTime)
            {
                _holderGrab.transform.position += Vector3.up * (2f * Time.fixedDeltaTime);
                yield return new WaitForFixedUpdate();
            }
            yield return new WaitForSeconds(0.4f);
            AssertStillHeld();
            Assert.That(_hips.position.y, Is.GreaterThan(2f));
            yield return PressInteract();
            yield return PressR();
            Assert.That(IsRagdolled, Is.True, "An airborne body must still be simulated after release and an R request.");
            float landingDeadline = Time.time + 3f;
            float lastDynamicHeight = _hips.position.y;
            while (IsRagdolled && Time.time < landingDeadline)
            {
                lastDynamicHeight = _hips.position.y;
                yield return null;
            }
            Debug.Log($"[CarryLanding] last dynamic pelvis height={lastDynamicHeight:F3}m");
            Assert.That(lastDynamicHeight, Is.LessThan(0.5f));
            yield return VerifyGetUpAndControl();
        }

        [UnityTest]
        public IEnumerator LosingPhysicalReachReleasesBothSupports()
        {
            yield return GrabFallenPlayer(recoveryDelay: 60f);
            yield return new WaitForSeconds(1f);
            _holderGrab.transform.position += Vector3.right * 2f;
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.That(Held, Is.Null);
            Assert.That(_hips.GetComponentsInChildren<ConfigurableJoint>(), Is.Empty);
            Assert.That(IsRagdolled, Is.True);
        }

        IEnumerator GrabFallenPlayer(float recoveryDelay)
        {
            _scene = SceneManager.CreateScene("HeldRagdollRecovery");
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();

            Vector3 origin = new Vector3(100f, 0f, 0f);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            SceneManager.MoveGameObjectToScene(floor, _scene);
            floor.transform.position = origin + Vector3.down * 0.5f;
            floor.transform.localScale = new Vector3(12f, 1f, 12f);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab");
            Assert.That(prefab, Is.Not.Null);
            var player = Object.Instantiate(prefab, origin + Vector3.up * 0.1f, Quaternion.identity);
            SceneManager.MoveGameObjectToScene(player, _scene);
            _controller = player.GetComponent<CharacterController>();
            _targetGrab = (Behaviour)player.GetComponent("PlayerGrab");
            _ragdoll = player.GetComponent("PlayerRagdoll");
            var settings = new SerializedObject(_ragdoll);
            settings.FindProperty("autoRecoverDelay").floatValue = recoveryDelay;
            settings.FindProperty("enterTipImpulse").floatValue = 0f;
            settings.FindProperty("enterTipTorque").floatValue = 0f;
            settings.ApplyModifiedPropertiesWithoutUndo();
            yield return null;
            yield return PressR();
            Assert.That(IsRagdolled, Is.True, "The real Player prefab should enter ragdoll on R.");

            Transform pelvis = player.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Hips);
            _hips = pelvis.GetComponent<Rigidbody>();
            Vector3 reach = new Vector3(0f, 1f, 0.6f);
            var holder = new GameObject("Rescuer");
            holder.SetActive(false);
            SceneManager.MoveGameObjectToScene(holder, _scene);
            // Keep the rescuer's hands at a standing height even when the target is prone.
            holder.transform.position = new Vector3(_hips.position.x, origin.y, _hips.position.z - reach.z);
            var point = new GameObject("HoldPoint").transform;
            point.SetParent(holder.transform, false);
            point.localPosition = reach;
            _holderGrab = holder.AddComponent(_targetGrab.GetType());
            holder.AddComponent(player.GetComponent("LocalPlayerInput").GetType());
            var grabSettings = new SerializedObject(_holderGrab);
            grabSettings.FindProperty("holdPoint").objectReferenceValue = point;
            grabSettings.ApplyModifiedPropertiesWithoutUndo();
            holder.SetActive(true);
            Physics.SyncTransforms();
            yield return null;
            yield return PressInteract();
            AssertStillHeld();
        }

        // Gameplay components live in Assembly-CSharp, outside the test assembly's references.
        Component Held => (Component)_holderGrab.GetType().GetProperty("Held").GetValue(_holderGrab);
        bool IsRagdolled => (bool)_ragdoll.GetType().GetProperty("IsRagdolled").GetValue(_ragdoll);
        bool IsGettingUp => (bool)_ragdoll.GetType().GetProperty("IsGettingUp").GetValue(_ragdoll);

        void AssertStillHeld()
        {
            Assert.That(Held, Is.Not.Null, "Interact must hold the fallen player.");
            Assert.That(Held.transform, Is.SameAs(_hips.transform));
            Assert.That(_hips.GetComponent<ConfigurableJoint>(), Is.Not.Null);
            Assert.That(_hips.isKinematic, Is.False);
            Assert.That(_hips.GetComponent<Collider>().enabled, Is.True);
            Assert.That(IsRagdolled, Is.True);
            Assert.That(IsGettingUp, Is.False);
            Assert.That(_controller.enabled, Is.False);
            Assert.That(_targetGrab.enabled, Is.False);
        }

        IEnumerator VerifyGetUpAndControl()
        {
            float landingDeadline = Time.time + 3f;
            while (IsRagdolled && Time.time < landingDeadline)
                yield return null;
            Assert.That(IsGettingUp, Is.True, $"Recovery should start after release when grounded. Hips={_hips.position:F2}, bottom={_hips.GetComponent<Collider>().bounds.min.y:F3}.");
            Assert.That(IsRagdolled, Is.False);
            float timeout = Time.realtimeSinceStartup + 12f;
            while (IsGettingUp && Time.realtimeSinceStartup < timeout)
                yield return null;
            Assert.That(IsGettingUp, Is.False);
            Assert.That(_controller.enabled, Is.True, "Locomotion should resume after the get-up.");
            Assert.That(_targetGrab.enabled, Is.True);
        }

        IEnumerator PressR()
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.R));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
        }

        IEnumerator PressInteract()
        {
            InputSystem.QueueStateEvent(_gamepad, new GamepadState().WithButton(GamepadButton.North));
            yield return null;
            InputSystem.QueueStateEvent(_gamepad, new GamepadState());
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            if (_gamepad != null)
                InputSystem.RemoveDevice(_gamepad);
            if (_keyboard != null)
                InputSystem.RemoveDevice(_keyboard);
            if (_scene.IsValid() && _scene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(_scene);
        }
    }
}
#endif
