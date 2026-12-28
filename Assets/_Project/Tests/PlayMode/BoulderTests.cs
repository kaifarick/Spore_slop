#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace SporeSlop.Tests.PlayMode
{
    public partial class NetworkPlayerSceneTests
    {
        Rigidbody Boulder => _network.SpawnManager.SpawnedObjects.Values
            .Single(o => o.GetComponent("RollingStone")).GetComponent<Rigidbody>();

        static void Drive(Component movement, Vector2 direction) =>
            movement.GetType().GetMethod("SetWorldMoveInput").Invoke(movement, new object[] { direction, false });

        static bool Pushing(Component movement) => Field<Component>(movement, "Pushing") != null;

        static void Approach(Component movement, Rigidbody body, float lateral = 0f, int sign = 1)
        {
            float distance = Mathf.Sqrt(1.38f * 1.38f - lateral * lateral);
            var position = new Vector3(body.position.x - sign * distance, 1.04f, body.position.z + lateral);
            movement.GetType().GetMethod("ResetState").Invoke(movement,
                new object[] { position, Quaternion.LookRotation(Vector3.right * sign), true, null });
            Physics.SyncTransforms();
            Drive(movement, sign * Vector2.right);
        }

        static IEnumerator PushTicks(int steps)
        {
            for (int i = 0; i < steps; i++) yield return new WaitForFixedUpdate();
        }

        [UnityTest]
        public IEnumerator BoulderWalkRollReleaseJumpAndRestart()
        {
            var body = Boulder;
            Assert.That(body.isKinematic, Is.False);
            Assert.That(body.GetComponent("Grabbable"), Is.Null);
            var origin = body.position;
            var movement = _player.GetComponent("PlayerMovement");
            Approach(movement, body);
            yield return Until(() => Pushing(movement), "Hands make contact");
            yield return PushTicks(38);
            Assert.That(Pushing(movement), Is.True);
            Assert.That(body.position.x - origin.x, Is.InRange(.35f, 1.7f));
            Assert.That(body.angularVelocity.magnitude, Is.GreaterThan(.6f));
            var animator = _player.GetComponentInChildren<Animator>();
            foreach (var hand in new[] { HumanBodyBones.LeftHand, HumanBodyBones.RightHand })
            {
                float radius = Vector3.Distance(animator.GetBoneTransform(hand).position, body.transform.position);
                Assert.That(radius, Is.InRange(.84f, 1.15f), hand.ToString());
            }
            float speed = body.linearVelocity.x;
            Drive(movement, Vector2.zero);
            yield return null;
            yield return PushTicks(12);
            Assert.That(Pushing(movement), Is.False);
            Assert.That(body.linearVelocity.x, Is.InRange(.1f, speed * .91f), "Coast then slow down");
            Approach(movement, body);
            yield return Until(() => Pushing(movement), "Resume after chasing the moving stone");
            movement.GetType().GetMethod("TryJump").Invoke(movement, null);
            yield return Until(() => !Field<bool>(movement, "IsGrounded"), "Takeoff");
            Assert.That(Pushing(movement), Is.False);
            Drive(movement, Vector2.zero);
            PlacePlayer(new Vector3(0,1.04f,0), Vector3.right);
            var run = Nest().GetComponent("NetworkForage");
            run.GetType().GetMethod("Restart", NonPublic).Invoke(run, null);
            yield return PushTicks(6);
            Assert.That(Boulder, Is.SameAs(body));
            Assert.That(Vector3.Distance(body.position, origin), Is.LessThan(.06f));
            Assert.That(body.linearVelocity.magnitude, Is.LessThan(.1f));
        }

        [UnityTest]
        public IEnumerator BoulderKeyboardWalkFromSpawnSideAndBackAway()
        {
            var body = Boulder;
            var movement = _player.GetComponent("PlayerMovement");
            _keyboard = InputSystem.AddDevice<Keyboard>();
            var view = _network.GetComponent("NetworkPlayerView");
            var direction = (Vector2)view.GetType().GetMethod("WorldDirection",
                NonPublic | System.Reflection.BindingFlags.Public).Invoke(view, new object[] { Vector2.up });
            var forward = new Vector3(direction.x, 0, direction.y).normalized;
            var origin = body.position;
            PlacePlayer(new Vector3(origin.x, 1.08f, origin.z) - forward * 2.35f, forward);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.W));
            yield return Until(() => Pushing(movement), "Walk into contact without E");
            yield return PushTicks(26);
            Assert.That(Vector3.Dot(body.position - origin, forward), Is.GreaterThan(.16f));
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.S));
            yield return Until(() => !Pushing(movement), "Back away");
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
        }

        [UnityTest]
        public IEnumerator BoulderRightAnglePushSteersThenSinglePartnerContinues()
        {
            var body = Boulder;
            var other = Object.Instantiate(_network.NetworkConfig.PlayerPrefab).GetComponent<NetworkObject>();
            other.Spawn();
            yield return null;
            var one = _player.GetComponent("PlayerMovement");
            var two = other.GetComponent("PlayerMovement");
            Approach(two, body);
            var origin = body.position;
            PlacePlayer(new Vector3(origin.x,1.08f,origin.z - 1.38f), Vector3.forward);
            Drive(one, Vector2.up);
            yield return Until(() => Pushing(one) && Pushing(two), "Two directions");
            yield return PushTicks(18);
            Assert.That(body.linearVelocity.x, Is.GreaterThan(.6f));
            Assert.That(body.linearVelocity.z, Is.GreaterThan(.6f));
            Drive(two, Vector2.zero);
            yield return PushTicks(11);
            Assert.That(Pushing(two), Is.False);
            Assert.That(body.linearVelocity.z, Is.GreaterThan(body.linearVelocity.x));
            other.Despawn();
        }

        [UnityTest]
        public IEnumerator BoulderFourCanStayOnTheSameSide()
        {
            var body = Boulder;
            var partners = Enumerable.Range(0, 3).Select(_ =>
                Object.Instantiate(_network.NetworkConfig.PlayerPrefab).GetComponent<NetworkObject>()).ToArray();
            foreach (var partner in partners) partner.Spawn();
            yield return null;
            var all = partners.Select(o => o.GetComponent("PlayerMovement"))
                .Append(_player.GetComponent("PlayerMovement")).ToArray();
            var origin = body.position;
            for (int i = 0; i < all.Length; ++i) Approach(all[i], body, (i - 1.5f) * .68f);
            yield return Until(() => all.All(Pushing), "Four distinct contacts on one arc");
            for (int i = 0; i < 50; i++)
            {
                yield return new WaitForFixedUpdate();
                Assert.That(all.Count(Pushing), Is.EqualTo(4), $"Lost a contact at tick {i}");
            }
            Assert.That(body.position.x - origin.x, Is.GreaterThan(1.45f));
            Assert.That(body.linearVelocity.magnitude, Is.InRange(2.5f, 3.7f));
            Assert.That(Mathf.Abs(body.position.z - origin.z), Is.LessThan(.15f));
            // One outer pusher starts on clay. A small sideways bias could peel
            // the opposite player off the arc only after the first second.
            for (int i = 50; i < 80; i++)
            {
                yield return new WaitForFixedUpdate();
                Assert.That(all.Count(Pushing), Is.EqualTo(4), $"Lost a contact at tick {i}");
            }
            Assert.That(Mathf.Abs(body.position.z - origin.z), Is.LessThan(.06f));
            foreach (var partner in partners) partner.Despawn();
        }

        [UnityTest]
        public IEnumerator BoulderOccupiedHandsAndWallBlockContact()
        {
            var body = Boulder;
            var movement = _player.GetComponent("PlayerMovement");
            var grab = _player.GetComponent("PlayerGrab");
            var fruit = Field<Component>(Nest().GetComponent("NetworkForage"), "Target");
            grab.GetType().GetMethod("Grab", NonPublic).Invoke(grab, new object[] { fruit.GetComponent("Grabbable") });
            Assert.That(Field<Component>(grab, "Held"), Is.Not.Null);
            var origin = body.position;
            Approach(movement, body);
            yield return PushTicks(16);
            Assert.That(Pushing(movement), Is.False);
            Assert.That(Vector3.Distance(body.position, origin), Is.LessThan(.08f));
            Drive(movement, Vector2.zero);
            PlacePlayer(new Vector3(0,1.04f,0), Vector3.right);
            grab.GetType().GetMethod("ForceRelease").Invoke(grab, null);
            var wall = new GameObject("Boulder contact barrier");
            wall.transform.position = origin - Vector3.right * .98f;
            wall.AddComponent<BoxCollider>().size = new Vector3(.045f, 2f, 2f);
            try
            {
                Approach(movement, body);
                yield return PushTicks(12);
                Assert.That(Pushing(movement), Is.False);
                Assert.That(Vector3.Distance(body.position, origin), Is.LessThan(.08f));
            }
            finally { Object.Destroy(wall); }
            yield return Until(() => Pushing(movement), "No wall between palms and stone");
        }

        [UnityTest]
        public IEnumerator BoulderSimilarTravelAtThirtyAndOneTwentyFrames()
        {
            var body = Boulder;
            var movement = _player.GetComponent("PlayerMovement");
            float old = Time.captureDeltaTime;
            float reference = 0;
            try
            {
                foreach (int rate in new[] { 30, 120 })
                {
                    Time.captureDeltaTime = 1f / rate;
                    var origin = body.position;
                    Approach(movement, body);
                    yield return Until(() => Pushing(movement), "Push at " + rate);
                    yield return PushTicks(55);
                    float travel = body.position.x - origin.x;
                    Assert.That(travel, Is.GreaterThan(.85f));
                    if (reference > 0) Assert.That(travel, Is.EqualTo(reference).Within(.14f));
                    reference = travel;
                    Drive(movement, Vector2.zero);
                    PlacePlayer(new Vector3(0,1.04f,0), Vector3.right);
                    var run = Nest().GetComponent("NetworkForage");
                    run.GetType().GetMethod("Restart", NonPublic).Invoke(run, null);
                    yield return PushTicks(5);
                }
            }
            finally { Time.captureDeltaTime = old; }
        }

        [UnityTest]
        public IEnumerator BoulderOpposedForcesCancelThenOneLeaves()
        {
            var body = Boulder;
            var other = Object.Instantiate(_network.NetworkConfig.PlayerPrefab).GetComponent<NetworkObject>();
            other.Spawn();
            yield return null;
            var one = _player.GetComponent("PlayerMovement");
            var two = other.GetComponent("PlayerMovement");
            var origin = body.position;
            Approach(one, body);
            Approach(two, body, 0, -1);
            yield return PushTicks(36);
            Assert.That(Pushing(one) && Pushing(two), Is.True);
            Assert.That(Vector3.Distance(body.position, origin), Is.LessThan(.12f));
            other.Despawn();
            yield return PushTicks(24);
            Assert.That(body.position.x - origin.x, Is.GreaterThan(.15f));
            Assert.That(Pushing(one), Is.True);
            ((Behaviour)one).enabled = false;
            yield return PushTicks(2);
            Assert.That(Pushing(one), Is.False);
        }

        [UnityTest]
        public IEnumerator BoulderPairAcceleratesFasterAndWaterReturnWaitsForVacancy()
        {
            var body = Boulder;
            var other = Object.Instantiate(_network.NetworkConfig.PlayerPrefab).GetComponent<NetworkObject>();
            other.Spawn();
            yield return null;
            var one = _player.GetComponent("PlayerMovement");
            var two = other.GetComponent("PlayerMovement");
            var origin = body.position;
            Approach(one, body);
            yield return Until(() => Pushing(one), "Solo ready");
            yield return PushTicks(21);
            float solo = body.linearVelocity.x;
            var run = Nest().GetComponent("NetworkForage");
            run.GetType().GetMethod("Restart", NonPublic).Invoke(run, null);
            Assert.That(Pushing(one), Is.False);
            Approach(one, body, -.39f);
            Approach(two, body, .39f);
            yield return Until(() => Pushing(one) && Pushing(two), "Pair ready");
            yield return PushTicks(21);
            Assert.That(Pushing(one) && Pushing(two), Is.True);
            Assert.That(body.linearVelocity.x, Is.GreaterThan(solo * 1.45f));
            Assert.That(Mathf.Abs(body.position.z - origin.z), Is.LessThan(.12f));
            Drive(one, Vector2.zero);
            other.Despawn();
            body.position = new Vector3(12,-10,0);
            PlacePlayer(new Vector3(origin.x,1.04f,origin.z), Vector3.right);
            yield return PushTicks(5);
            Assert.That(body.position.y, Is.LessThan(-5));
            PlacePlayer(new Vector3(0,1.04f,0), Vector3.right);
            yield return PushTicks(8);
            Assert.That(Vector3.Distance(body.position, origin), Is.LessThan(.09f));
        }
    }
}
#endif
