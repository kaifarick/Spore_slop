#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SporeSlop.Tests.PlayMode
{
    public class ContestedPropPickupTests
    {
        Scene _scene;

        [UnityTest]
        public IEnumerator PlayerAThenPlayerB() => ContestPickup(playerAFirst: true);

        [UnityTest]
        public IEnumerator PlayerBThenPlayerA() => ContestPickup(playerAFirst: false);

        IEnumerator ContestPickup(bool playerAFirst)
        {
            _scene = SceneManager.CreateScene("Contested prop pickup");
            var origin = new Vector3(100f, 10f, 0f);
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab");
            var propPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/TestProp.prefab");
            var playerA = SpawnPlayer(playerPrefab, origin + Vector3.back * 0.7f, Quaternion.identity);
            var playerB = SpawnPlayer(playerPrefab, origin + Vector3.forward * 0.7f, Quaternion.Euler(0f, 180f, 0f));
            var prop = Object.Instantiate(propPrefab, origin, Quaternion.identity);
            SceneManager.MoveGameObjectToScene(prop, _scene);
            prop.GetComponent<Rigidbody>().useGravity = false;
            var grabbable = prop.GetComponent("Grabbable");
            Assert.That(grabbable, Is.Not.Null);
            Physics.SyncTransforms();
            yield return null;

            var first = playerAFirst ? playerA : playerB;
            var second = playerAFirst ? playerB : playerA;
            Assert.That(Target(first), Is.SameAs(prop.transform));
            Assert.That(Target(second), Is.SameAs(prop.transform));

            // Both commands see the target selected by the same detection update.
            var interact = first.GetType().GetMethod("Interact");
            var held = first.GetType().GetProperty("Held");
            interact.Invoke(first, null);
            interact.Invoke(second, null);
            Assert.That(held.GetValue(first), Is.SameAs(grabbable));
            Assert.That(held.GetValue(second), Is.Null);
            Assert.That(prop.transform.IsChildOf(first.transform), Is.True);

            yield return null;
            Assert.That(Target(second), Is.Null, "The held prop should leave the second player's detection.");
            interact.Invoke(first, null);
            Assert.That(held.GetValue(first), Is.Null);
            Assert.That(prop.transform.parent, Is.Null);
            Physics.SyncTransforms();
            yield return null;

            Assert.That(Target(second), Is.SameAs(prop.transform), "The released instance should be in reach again.");
            interact.Invoke(second, null);
            Assert.That(held.GetValue(second), Is.SameAs(grabbable));
            Assert.That(held.GetValue(first), Is.Null);
            Assert.That(prop.transform.IsChildOf(second.transform), Is.True);
        }

        Component SpawnPlayer(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            var player = Object.Instantiate(prefab, position, rotation);
            SceneManager.MoveGameObjectToScene(player, _scene);
            ((Behaviour)player.GetComponent("LocalPlayerInput")).enabled = false;
            ((Behaviour)player.GetComponent("PlayerMovement")).enabled = false;
            return player.GetComponent("PlayerGrab");
        }

        static Transform Target(Component grab)
        {
            var interaction = grab.GetComponent("PlayerInteraction");
            return (Transform)interaction.GetType().GetProperty("CurrentTarget").GetValue(interaction);
        }

        [UnityTearDown]
        public IEnumerator UnloadScene()
        {
            if (_scene.IsValid() && _scene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(_scene);
        }
    }
}
#endif
