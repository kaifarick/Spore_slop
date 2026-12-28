#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace SporeSlop.Tests.PlayMode
{
    public partial class NetworkPlayerSceneTests
    {
        Rigidbody LayCone()
        {
            var body = Cones()[0].GetComponent<Rigidbody>();
            body.position = new Vector3(3, .23f, 2);
            body.rotation = Quaternion.Euler(90, 0, 0);
            Physics.SyncTransforms();
            return body;
        }

        [UnityTest]
        public IEnumerator ReachAndPushStepOnFallenConeThenPickUpAndThrow()
        {
            var body = LayCone();
            var movement = _player.GetComponent("PlayerMovement");
            var hint = _hud.Find("LedgeHint/Label").GetComponent<Text>();
            PlacePlayer(new Vector3(1, 1.08f, 2), Vector3.right);
            yield return PushTicks(12);
            Drive(movement, Vector2.right * .6f);
            yield return Until(() => _player.transform.position.x >= 2.66f, "Step up onto the cone");
            Drive(movement, Vector2.zero);
            yield return PushTicks(18);
            Assert.That(_player.transform.position.y, Is.GreaterThan(1.34f));
            Assert.That(body.isKinematic, Is.False);
            yield return Until(() => hint.text.Contains("Поднять шишку"), "Keep the pickup prompt");
            Grab();
            yield return PushTicks(20);
            Assert.That(body.isKinematic && !body.GetComponent<Collider>().enabled);
            Assert.That(_player.transform.position.y, Is.EqualTo(1.08f).Within(.05f));
            Grab(true);
            yield return PushTicks(4);
            Assert.That(body.linearVelocity.x, Is.GreaterThan(2f));
            Assert.That(!body.isKinematic && body.GetComponent<Collider>().enabled);
        }

        [UnityTest]
        public IEnumerator ReachAndPushNoPickupBehindOrThroughCoverOrOnBufferedCatch()
        {
            var body = LayCone();
            var grab = _player.GetComponent("PlayerGrab");
            PlacePlayer(new Vector3(3.12f, 1.58f, 2), Vector3.right);
            yield return PushTicks(12);
            Grab();
            Assert.That(Field<bool>(grab, "ReadyToCatch"), Is.True, "The cone is behind us");
            PlacePlayer(new Vector3(2.88f, 1.58f, 2), Vector3.right);
            yield return PushTicks(10);
            Assert.That(Field<bool>(grab, "ReadyToCatch"), Is.True);
            Assert.That(body.isKinematic, Is.False, "An early catch must never pick up a stationary prop");
            var interaction = _player.GetComponent("PlayerInteraction");
            Assert.That(Field<Transform>(interaction, "CurrentTarget"), Is.EqualTo(body.transform));
            // Insert a thin obstruction for the interaction query only.
            var cover = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cover.transform.position = body.position + Vector3.up * .5f;
            cover.transform.localScale = new Vector3(.6f, .04f, .6f);
            Physics.SyncTransforms();
            Grab();
            Object.Destroy(cover);
            Assert.That(body.isKinematic, Is.False);
        }

        [UnityTest]
        public IEnumerator ReachAndPushIncomingPassTakesPriorityOverConeUnderfoot()
        {
            var floor = LayCone();
            PlacePlayer(new Vector3(2.88f, 1.58f, 2), Vector3.right);
            yield return PushTicks(12);
            Assert.That(Field<Transform>(_player.GetComponent("PlayerInteraction"), "CurrentTarget"),
                Is.EqualTo(floor.transform));
            var pass = Cones()[1].GetComponent<Rigidbody>();
            pass.position = _player.transform.position + Vector3.right * 2f;
            pass.linearVelocity = Vector3.left * 5f + Vector3.up * 1.5f;
            Physics.SyncTransforms();
            Grab();
            Assert.That(Field<bool>(_player.GetComponent("PlayerGrab"), "ReadyToCatch"), Is.True);
            yield return Until(() => pass.isKinematic, "Catch the incoming cone");
            Assert.That(floor.isKinematic, Is.False);
        }

        [UnityTest]
        public IEnumerator ReachAndPushSeeCrownOverStoneAndReturnWithoutSteering()
        {
            using var axes = new SerializedObject(ScriptedCamera());
            SetPan(axes, 45f);
            axes.FindProperty("TiltAxis.Value").floatValue = 14f;
            axes.ApplyModifiedPropertiesWithoutUndo();
            var camera = Camera.main;
            var movement = _player.GetComponent("PlayerMovement");
            var stone = Boulder;
            var cone = Cones()[0].transform;
            var dir = new Vector3(1, 0, 1).normalized;
            var start = stone.position - dir * 1.41f;
            PlacePlayer(new Vector3(start.x, 1.08f, start.z), dir);
            yield return new WaitForSeconds(.65f);
            Drive(movement, Vector2.one.normalized);
            yield return Until(() => Vector3.Dot(cone.position - stone.position, dir) < 1.68f, "Approach first cone");
            Assert.That(Pushing(movement), Is.True);
            var eye = camera.transform.position;
            var crown = cone.position + Vector3.up * .39f;
            Assert.That(Physics.Linecast(eye, crown, out var hit, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) && hit.rigidbody == stone, Is.False, "Stone hides the crown");
            foreach (var point in new[] { crown, _player.transform.position, stone.position })
            {
                var screen = camera.WorldToViewportPoint(point);
                Assert.That(screen.z, Is.Positive);
                Assert.That(screen.x, Is.InRange(.08f, .92f));
                Assert.That(screen.y, Is.InRange(.08f, .92f));
            }
            Assert.That(camera.transform.eulerAngles.y, Is.EqualTo(45f).Within(.15f));
            Drive(movement, Vector2.zero);
            yield return new WaitForSeconds(1.15f);
            Assert.That(camera.transform.eulerAngles.x, Is.EqualTo(14f).Within(.4f));
            Assert.That(camera.transform.eulerAngles.y, Is.EqualTo(45f).Within(.15f));
        }

        [UnityTest]
        public IEnumerator ReachAndPushCatchingDownhillDoesNotLiftTheCamera()
        {
            using var axes = new SerializedObject(ScriptedCamera());
            SetPan(axes, 90f);
            var movement = _player.GetComponent("PlayerMovement");
            PlacePlayer(new Vector3(7.5f, 1.59f, RampLane), Vector3.right);
            SetRolling(Boulder, 11.45f);
            yield return Until(() => Braced(movement), "Receive a rolling stone");
            yield return PushTicks(38);
            Assert.That(Braced(movement));
            Assert.That(Camera.main.transform.eulerAngles.x, Is.EqualTo(21f).Within(.4f));
        }

        [UnityTest]
        public IEnumerator ReachAndPushRespectWallAndManualPanWhileStillPushing()
        {
            using var axes = new SerializedObject(ScriptedCamera());
            SetPan(axes, 90f);
            var movement = _player.GetComponent("PlayerMovement");
            var stone = Boulder;
            var camera = Camera.main.transform;
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = stone.position + Vector3.up * 4.2f + Vector3.back * .65f;
            wall.transform.localScale = new Vector3(18, 4, .12f);
            Approach(movement, stone);
            yield return Until(() => Pushing(movement), "Hands make contact");
            yield return new WaitForSeconds(.8f);
            Assert.That(camera.position.y, Is.GreaterThan(4.5f));
            Assert.That(camera.position.z, Is.GreaterThan(wall.transform.position.z + .26f));
            Object.Destroy(wall);
            SetPan(axes, 0f);
            yield return new WaitForSeconds(1.15f);
            Assert.That(Pushing(movement), Is.True);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(camera.eulerAngles.y, 0f)), Is.LessThan(.15f));
            Assert.That(camera.position.y, Is.LessThan(4f), "Free orbit when looking sideways");
            Drive(movement, Vector2.zero);
        }
    }
}
#endif
