using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SporeSlop.Tests.PlayMode
{
    public class PlayerGrabSmokeTests
    {
        Scene _scene;
        Gamepad _gamepad;

        [UnityTest]
        public IEnumerator InteractHoldsReleasesAndPicksUpTheSameObject()
        {
            _scene = SceneManager.CreateScene("PlayerGrabSmoke");
            _gamepad = InputSystem.AddDevice<Gamepad>();

            var player = new GameObject("Player");
            player.SetActive(false);
            SceneManager.MoveGameObjectToScene(player, _scene);

            var holdPoint = new GameObject("HoldPoint").transform;
            holdPoint.SetParent(player.transform, false);
            holdPoint.localPosition = new Vector3(0f, 1f, 0.6f);

            // Test assemblies cannot reference the predefined gameplay assembly directly.
            const string binding = "Assembly-CSharp";
            Type grabType = Type.GetType($"SporeSlop.Player.PlayerGrab, {binding}", throwOnError: true);
            Type grabbableType = Type.GetType($"SporeSlop.Interaction.Grabbable, {binding}", throwOnError: true);
            Component grab = player.AddComponent(grabType);
            player.AddComponent(Type.GetType($"SporeSlop.Player.LocalPlayerInput, {binding}", throwOnError: true));
            grabType.GetField("holdPoint", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(grab, holdPoint);
            PropertyInfo held = grabType.GetProperty("Held");
            PropertyInfo isHeld = grabbableType.GetProperty("IsHeld");

            var prop = new GameObject("Grabbable prop");
            SceneManager.MoveGameObjectToScene(prop, _scene);
            prop.transform.position = holdPoint.position;
            Rigidbody body = prop.AddComponent<Rigidbody>();
            body.useGravity = false;
            BoxCollider collider = prop.AddComponent<BoxCollider>();
            collider.size = Vector3.one * 0.25f;
            Component grabbable = prop.AddComponent(grabbableType);

            player.SetActive(true);
            yield return new WaitForFixedUpdate();
            yield return null;

            yield return PressInteract();
            Assert.That(held.GetValue(grab), Is.SameAs(grabbable), "Interact should pick up the prop in reach.");
            Assert.That(isHeld.GetValue(grabbable), Is.EqualTo(true));
            Assert.That(prop.transform.parent, Is.SameAs(holdPoint));
            Assert.That(prop.transform.localPosition, Is.EqualTo(Vector3.zero));
            Assert.That(body.isKinematic, Is.True);
            Assert.That(collider.enabled, Is.False);

            yield return PressInteract();
            Assert.That(held.GetValue(grab), Is.Null, "A second Interact should release the held prop.");
            Assert.That(isHeld.GetValue(grabbable), Is.EqualTo(false));
            Assert.That(prop.transform.parent, Is.Null);
            Assert.That(body.isKinematic, Is.False, "A released prop should be dynamic again.");
            Assert.That(body.linearVelocity, Is.EqualTo(Vector3.zero));
            Assert.That(body.angularVelocity, Is.EqualTo(Vector3.zero));
            Assert.That(collider.enabled, Is.True);

            yield return PressInteract();
            Assert.That(held.GetValue(grab), Is.SameAs(grabbable), "The released prop should be targetable again.");
            Assert.That(body.isKinematic, Is.True);

            InputSystem.QueueStateEvent(_gamepad, new GamepadState().WithButton(GamepadButton.West));
            yield return null;
            yield return new WaitForFixedUpdate();
            Assert.That(held.GetValue(grab), Is.Null, "Attack should throw the prop after a second pickup.");
            Assert.That(body.isKinematic, Is.False);
            Assert.That(collider.enabled, Is.True);
            Assert.That(Vector3.Dot(body.linearVelocity, player.transform.forward), Is.GreaterThan(1f));
        }

        [UnityTearDown]
        public IEnumerator UnloadSmokeScene()
        {
            if (_gamepad != null)
                InputSystem.RemoveDevice(_gamepad);

            if (_scene.IsValid() && _scene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(_scene);
        }

        IEnumerator PressInteract()
        {
            InputSystem.QueueStateEvent(_gamepad, new GamepadState().WithButton(GamepadButton.North));
            yield return null;
            InputSystem.QueueStateEvent(_gamepad, new GamepadState());
            yield return null;
            yield return new WaitForFixedUpdate();
        }
    }
}
