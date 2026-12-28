#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using SporeSlop.Genetics;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace SporeSlop.Tests.PlayMode
{
    public partial class NetworkPlayerSceneTests
    {
        NetworkObject[] Cones() => _network.SpawnManager.SpawnedObjects.Values
            .Where(item => item.GetComponent("SaltCone")).OrderBy(item => item.NetworkObjectId).ToArray();

        [UnityTest]
        public IEnumerator ConeDriveThroughOnFootAndResetSameProps()
        {
            var cones = Cones();
            Assert.That(cones, Has.Length.EqualTo(3));
            var sites = cones.Select(o => o.transform.position).ToArray();
            var body = Boulder;
            var movement = _player.GetComponent("PlayerMovement");
            var dir = new Vector3(1, 0, 1).normalized;
            var start = body.position - dir * 1.41f;
            PlacePlayer(new Vector3(start.x, 1.08f, start.z), dir);
            Drive(movement, Vector2.one.normalized);
            yield return Until(() => Pushing(movement), "Reach boulder from the nest side");
            yield return PushTicks(145);
            Drive(movement, Vector2.zero);
            yield return PushTicks(85);
            Assert.That(Vector3.Dot(body.position - sites[0], dir), Is.GreaterThan(.3f),
                "A fallen cone must not wedge the rolling stone against the ground");
            Assert.That(cones.Count(o => o.transform.up.y < .65f), Is.GreaterThanOrEqualTo(2));
            CheckQuiet();
            var run = Nest().GetComponent("NetworkForage");
            run.GetType().GetMethod("Restart", NonPublic).Invoke(run, null);
            yield return PushTicks(7);
            CollectionAssert.AreEqual(cones, Cones());
            for (int i = 0; i < cones.Length; i++)
            {
                Assert.That(Vector3.Distance(cones[i].transform.position, sites[i]), Is.LessThan(.05f));
                Assert.That(cones[i].transform.up.y, Is.GreaterThan(.99f));
            }
        }

        [UnityTest]
        public IEnumerator ConeLiftFromSideStandOnSandPickUpAgainAndThrow()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            var cone = Cones()[0];
            var body = cone.GetComponent<Rigidbody>();
            var hint = _hud.Find("LedgeHint/Label").GetComponent<Text>();
            body.position = new Vector3(3, .235f, 2);
            body.rotation = Quaternion.Euler(90, 0, 0);
            PlacePlayer(new Vector3(2.32f, 1.08f, 2), Vector3.right);
            yield return PushTicks(20);
            yield return Until(() => hint.text.Contains("Поднять шишку"), "Show pickup");
            Grab();
            yield return Until(() => hint.text.Contains("Шишка"), "Show throw and drop");
            Assert.That(body.isKinematic && !body.GetComponent<Collider>().enabled);
            yield return PushTicks(30);
            Grab();
            yield return PushTicks(65);
            Assert.That(body.transform.up.y, Is.GreaterThan(.98f));
            Assert.That(body.position.y, Is.EqualTo(.4f).Within(.025f));
            Assert.That(body.GetComponent<Collider>().enabled && !body.isKinematic);
            Grab();
            yield return PushTicks(18);
            Assert.That(body.isKinematic);
            Grab(true);
            yield return PushTicks(4);
            Assert.That(body.linearVelocity.x, Is.GreaterThan(2f));
            Assert.That(body.GetComponent<Collider>().enabled && !body.isKinematic);
        }

        [UnityTest]
        public IEnumerator ConeWaterRecoveryWaitsForVacantSite()
        {
            var cone = Cones()[0];
            var site = cone.transform.position;
            var body = cone.GetComponent<Rigidbody>();
            body.position = new Vector3(14, -9, 3);
            PlacePlayer(new Vector3(site.x, 1.08f, site.z), Vector3.right);
            yield return PushTicks(12);
            Assert.That(body.position.y, Is.LessThan(-5));
            PlacePlayer(new Vector3(0, 1.08f, -2), Vector3.forward);
            yield return PushTicks(12);
            Assert.That(Cones()[0], Is.SameAs(cone));
            Assert.That(Vector3.Distance(body.position, site), Is.LessThan(.05f));
            Assert.That(body.linearVelocity.magnitude, Is.LessThan(.15f));
        }

        [UnityTest, Category("ActiveMutations")]
        public IEnumerator ConeSneezeMovesLoosePropRestartReleasesHeldOne()
        {
            var cone = Cones()[0];
            var body = cone.GetComponent<Rigidbody>();
            var site = body.position;
            GiveAction(MutationAction.Sneeze);
            PlacePlayer(new Vector3(site.x, 1.08f, site.z - 1.62f), Vector3.forward);
            yield return PushTicks(10);
            FireAction(MutationAction.Sneeze);
            yield return PushTicks(10);
            Assert.That(body.position.z - site.z, Is.GreaterThan(.35f));
            var run = Nest().GetComponent("NetworkForage");
            var restart = run.GetType().GetMethod("Restart", NonPublic);
            restart.Invoke(run, null);
            PlacePlayer(new Vector3(site.x, 1.08f, site.z - .63f), Vector3.forward);
            yield return Until(() => Field<Transform>(_player.GetComponent("PlayerInteraction"), "CurrentTarget")
                == cone.transform, "At arm's reach after the outing reset");
            Grab();
            yield return PushTicks(12);
            Assert.That(body.isKinematic);
            restart.Invoke(run, null);
            yield return PushTicks(10);
            Assert.That(body.GetComponent<Collider>().enabled && !body.isKinematic);
            Assert.That(Field<ulong>(cone.GetComponent("NetworkGrabbable"), "HolderClientId"), Is.EqualTo(ulong.MaxValue));
            Assert.That(Vector3.Distance(body.position, site), Is.LessThan(.05f));
        }
    }
}
#endif
