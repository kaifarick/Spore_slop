#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace SporeSlop.Tests.PlayMode
{
    public partial class NetworkPlayerSceneTests
    {
        const float RampLane = 2.1f;

        // Test the playable ramp itself. X=6..12 rises two metres from the sand.
        static void SetRolling(Rigidbody body, float x, float speed = 0f)
        {
            var surface = GameObject.Find("BrineRun").GetComponentInChildren<MeshCollider>();
            Assert.That(surface.Raycast(new Ray(new Vector3(x, 9f, RampLane), Vector3.down), out var ground, 16f));
            float radius = body.GetComponent<SphereCollider>().radius;
            body.position = ground.point + Vector3.up * ((radius + .004f) / ground.normal.y);
            body.linearVelocity = Vector3.right * speed;
            body.angularVelocity = Vector3.back * (speed / radius);
            body.WakeUp();
            Physics.SyncTransforms();
        }

        static bool Braced(Component m) => Field<Component>(m, "Bracing") != null;
        Component ImpactPose => _player.GetComponentInChildren<Animator>().GetComponent("LocomotionBalance");
        string LastStoneHit => ImpactPose.GetType().GetField("_kind", NonPublic).GetValue(ImpactPose).ToString();
        float HitAt => (float)ImpactPose.GetType().GetField("_hitTime", NonPublic).GetValue(ImpactPose);

        [UnityTest]
        public IEnumerator BoulderHillGravityAndSandRunout()
        {
            var body = Boulder;
            PlacePlayer(new Vector3(-2,1.08f,0), Vector3.right);
            SetRolling(body, 11.45f);
            yield return PushTicks(45);
            var early = body.linearVelocity.magnitude;
            Assert.That(early, Is.InRange(1.0f, 2.3f));
            yield return PushTicks(65);
            Assert.That(body.linearVelocity.magnitude, Is.GreaterThan(early + 1.15f));
            Assert.That(body.linearVelocity.x, Is.LessThan(-3f));
            yield return PushTicks(145);
            Assert.That(body.position.x, Is.InRange(2f, 5f));
            Assert.That(body.linearVelocity.magnitude, Is.LessThan(.35f));
            Assert.That(body.linearDamping, Is.EqualTo(1.24f).Within(.01f));
        }

        [UnityTest]
        public IEnumerator BoulderHillBracePlantsBothPalmsAndSidestepLetsGo()
        {
            var body = Boulder;
            var movement = _player.GetComponent("PlayerMovement");
            PlacePlayer(new Vector3(7.5f,1.59f,RampLane), Vector3.right);
            SetRolling(body, 11.45f);
            yield return Until(() => Braced(movement), "Receive a rolling stone");
            var contact = body.position;
            yield return PushTicks(30);
            Assert.That(LastStoneHit, Is.EqualTo("Brace"));
            Assert.That(body.linearVelocity.magnitude, Is.LessThan(.08f));
            Assert.That(Vector3.Distance(contact, body.position), Is.LessThan(.22f));
            Assert.That(Mathf.Abs(movement.transform.position.x - 7.5f), Is.LessThan(.05f));
            Assert.That(Pushing(movement), Is.False);
            var hold = body.position;
            var animator = _player.GetComponentInChildren<Animator>();
            foreach (var hand in new[] { HumanBodyBones.LeftHand, HumanBodyBones.RightHand })
                Assert.That(Vector3.Distance(animator.GetBoneTransform(hand).position, body.transform.position),
                    Is.InRange(.82f,1.12f), hand.ToString());
            yield return PushTicks(64);
            Assert.That(Braced(movement));
            Assert.That(Vector3.Distance(hold, body.position), Is.LessThan(.04f));
            Drive(movement, Vector2.down);
            yield return Until(() => !Braced(movement), "Step aside");
            yield return PushTicks(40);
            Assert.That(body.position.x, Is.LessThan(hold.x - .3f));
            Assert.That(body.linearVelocity.x, Is.LessThan(-1f));
        }

        [UnityTest]
        public IEnumerator BoulderHillBackHitStumblesOnceUnderSustainedPressure()
        {
            var body = Boulder;
            var movement = _player.GetComponent("PlayerMovement");
            PlacePlayer(new Vector3(6.3f,1.2f,RampLane), Vector3.left);
            SetRolling(body, 11.45f);
            yield return Until(() => LastStoneHit == "Stumble", "Unprepared downhill hit");
            float stamp = HitAt;
            yield return PushTicks(85);
            Assert.That(Braced(movement), Is.False);
            Assert.That(HitAt, Is.EqualTo(stamp), "A resting stone must not keep stunning the same player");
            Assert.That(6.3f - movement.transform.position.x, Is.InRange(.12f,.4f));
            Assert.That(Field<bool>(movement, "IsGrounded"));
            Drive(movement, Vector2.down);
            yield return PushTicks(25);
            Assert.That(movement.transform.position.z, Is.LessThan(RampLane - .6f));
        }

        [UnityTest]
        public IEnumerator BoulderHillPushBackThenRollDownAfterJump()
        {
            var body = Boulder;
            var movement = _player.GetComponent("PlayerMovement");
            PlacePlayer(new Vector3(7.5f,1.59f,RampLane), Vector3.right);
            SetRolling(body, 10.1f);
            yield return Until(() => Braced(movement), "Catch on a grade");
            yield return PushTicks(22);
            float stopped = body.position.x;
            Drive(movement, Vector2.right);
            yield return Until(() => Pushing(movement), "Turn a stop into an uphill push");
            yield return PushTicks(70);
            Assert.That(Braced(movement), Is.False);
            Assert.That(body.position.x, Is.GreaterThan(stopped + .25f));
            movement.GetType().GetMethod("TryJump").Invoke(movement, null);
            Drive(movement, Vector2.down);
            yield return Until(() => !Pushing(movement) && !Field<bool>(movement,"IsGrounded"), "Takeoff");
            yield return PushTicks(39);
            Assert.That(body.linearVelocity.x, Is.LessThan(-.45f));
        }

        [UnityTest]
        public IEnumerator BoulderHillLatePartnerKeepsParallelUphillCourse()
        {
            var body = Boulder;
            var other = Object.Instantiate(_network.NetworkConfig.PlayerPrefab).GetComponent<Unity.Netcode.NetworkObject>();
            other.Spawn();
            yield return null;
            var one = _player.GetComponent("PlayerMovement");
            var two = other.GetComponent("PlayerMovement");
            PlacePlayer(new Vector3(7.45f,1.58f,RampLane), Vector3.right);
            two.GetType().GetMethod("ResetState").Invoke(two,
                new object[] { new Vector3(5.85f,1.08f,RampLane - .8f), Quaternion.LookRotation(Vector3.right), true, null });
            SetRolling(body, 10.55f);
            yield return Until(() => Braced(one), "First player catches");
            yield return PushTicks(25);
            Drive(two, Vector2.right);
            yield return PushTicks(17);
            Drive(one, Vector2.right);
            yield return Until(() => Pushing(one) && Pushing(two), "Late partner joins");
            var from = body.position;
            yield return PushTicks(74);
            Assert.That(Pushing(one) && Pushing(two), Is.True);
            Assert.That(body.position.x - from.x, Is.GreaterThan(1.15f));
            Assert.That(Mathf.Abs(body.position.z - from.z), Is.LessThan(.15f));
            other.Despawn();
        }

        [UnityTest]
        public IEnumerator BoulderHillLoadedArmsKeepItemOnSoftHit()
        {
            var body = Boulder;
            var grab = _player.GetComponent("PlayerGrab");
            var fruit = Field<Component>(Nest().GetComponent("NetworkForage"), "Target");
            var held = fruit.GetComponent("Grabbable");
            grab.GetType().GetMethod("Grab", NonPublic).Invoke(grab, new object[] { held });
            PlacePlayer(new Vector3(1f,1.08f,RampLane), Vector3.left);
            SetRolling(body, -.6f, 2.05f);
            yield return Until(() => LastStoneHit == "Prop", "A moderate bump with occupied hands");
            yield return PushTicks(20);
            Assert.That(Braced(_player.GetComponent("PlayerMovement")), Is.False);
            Assert.That(Field<Component>(grab, "Held"), Is.SameAs(held));
            Assert.That(_player.transform.position.x, Is.InRange(1.03f,1.21f));
        }

        [UnityTest]
        public IEnumerator BoulderHillResetClearsBrakeAndDoesNotTriggerAtRest()
        {
            var movement = _player.GetComponent("PlayerMovement");
            var body = Boulder;
            var site = body.position;
            PlacePlayer(new Vector3(1f,1.08f,RampLane), Vector3.left);
            SetRolling(body, -.97f, 4.7f);
            yield return Until(() => Braced(movement), "Stop a fast stone");
            var run = Nest().GetComponent("NetworkForage");
            run.GetType().GetMethod("Restart", NonPublic).Invoke(run, null);
            Assert.That(Braced(movement), Is.False);
            PlacePlayer(new Vector3(site.x + 1.36f,1.08f,site.z), Vector3.left);
            yield return PushTicks(25);
            Assert.That(Braced(movement), Is.False);
            Assert.That(Pushing(movement), Is.False);
        }
    }
}
#endif
