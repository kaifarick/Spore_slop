#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SporeSlop.Tests.PlayMode
{
    public partial class NetworkPlayerSceneTests
    {
        Rigidbody Timber => _network.SpawnManager.SpawnedObjects.Values
            .Single(o => o.GetComponent("SharedLog")).GetComponent<Rigidbody>();

        static Vector3 Cut(Rigidbody body, int sign) =>
            body.position + body.rotation * Vector3.right * (sign * 1.9f);

        static void TakePlace(Component actor, Rigidbody log, int sign)
        {
            var motor = actor.GetComponent("PlayerMovement");
            var axis = Vector3.ProjectOnPlane(log.rotation * Vector3.right, Vector3.up).normalized;
            var point = Cut(log, sign) + axis * (sign * .57f);
            point.y = 1.045f;
            motor.GetType().GetMethod("ResetState").Invoke(motor,
                new object[] { point, Quaternion.LookRotation(-sign * axis), true, null });
            Physics.SyncTransforms();
        }

        static Component CarryingLog(Component actor) => Field<Component>(actor.GetComponent("PlayerGrab"), "Log");

        static void VerifyGrip(Component actor, Rigidbody log, int sign)
        {
            Assert.That(CarryingLog(actor), Is.SameAs(log.GetComponent("SharedLog")));
            var rig = actor.GetComponentInChildren<Animator>();
            foreach (var hand in new[] { HumanBodyBones.LeftHand, HumanBodyBones.RightHand })
            {
                var wrist = rig.GetBoneTransform(hand).position;
                var local = log.transform.InverseTransformPoint(wrist);
                Assert.That(local.x * sign, Is.InRange(1.59f, 2.08f), hand + " " + local);
                Assert.That(Vector3.Distance(wrist, log.GetComponent<BoxCollider>().ClosestPoint(wrist)),
                    Is.LessThan(.15f), hand + " " + local);
            }
        }

        static readonly string[] PivotForms = { "soft-plyukh", "longsnout", "stout" };

        [UnityTest]
        public IEnumerator LogCarrySoloPlantsPawsInBothDirections([ValueSource(nameof(PivotForms))] string model)
        {
            var log = Timber;
            var motor = _player.GetComponent("PlayerMovement");
            var rig = motor.GetComponentInChildren<Animator>();
            var genes = _player.GetComponent("NetworkGenes");
            var rules = genes.GetType().GetMethod("CreateRules", NonPublic).Invoke(genes, null);
            var look = rig.GetComponent("PlyukhAppearance");
            look.GetType().GetMethod("BindForm", NonPublic).Invoke(look, new[] { model, rules });
            look.GetType().GetMethod("Show", NonPublic).Invoke(look,
                new object[] { rules, new SporeSlop.Genetics.BodyExpression(0, 0, 0), 0f });
            var left = rig.GetBoneTransform(HumanBodyBones.LeftFoot);
            var right = rig.GetBoneTransform(HumanBodyBones.RightFoot);
            float oldDelta = Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime = 1f / 30;
                TakePlace(motor, log, -1);
                yield return PushTicks(8);
                Grab();
                yield return PushTicks(43);
                foreach (var direction in new[] { Vector2.up, Vector2.down })
                {
                    var swings = new List<int>();
                    int previousVertices = Imprints.vertexCount;
                    bool lifted = false;
                    Drive(motor, direction);
                    int planted = 0;
                    var start = motor.transform.position;
                    // Include deceleration and the final plant on the sand.
                    for (int i = 0; i < 78; ++i)
                    {
                        if (i == 60) Drive(motor, Vector2.zero);
                        Vector3 l = left.position, r = right.position;
                        yield return null;
                        float height = left.position.y - right.position.y;
                        if (Mathf.Abs(height) < .012f) lifted = false;
                        if (!lifted && Mathf.Abs(height) > .04f)
                        {
                            swings.Add(height > 0f ? -1 : 1);
                            lifted = true;
                        }
                        if (i < 9 || i >= 60) continue;
                        float drift = Mathf.Min(Vector3.ProjectOnPlane(left.position - l, Vector3.up).magnitude,
                            Vector3.ProjectOnPlane(right.position - r, Vector3.up).magnitude);
                        if (drift < .01f) ++planted;
                        float separation = Vector3.Dot(right.position - left.position, rig.transform.right);
                        Assert.That(separation, Is.InRange(.14f, .98f), "Paws cross or spread too far");
                    }
                    Assert.That(Vector3.Distance(motor.transform.position, start), Is.GreaterThan(1.5f));
                    Assert.That(planted, Is.GreaterThanOrEqualTo(41), "One paw should support the turn");
                    VerifyGrip(motor, log, -1);
                    var prints = MarkData(Imprints).Skip(previousVertices).Where(v => Mathf.Abs(v.z) == 1f)
                        .GroupBy(v => v.w).Select(g => (int)g.First().z).ToArray();
                    CollectionAssert.AreEqual(swings, prints, "Each lifted paw must leave one matching print");
                    Assert.That(swings.Count, Is.GreaterThanOrEqualTo(8), "At least four lifts per paw");
                    for (int i = 1; i < swings.Count; i++)
                        Assert.That(swings[i], Is.EqualTo(-swings[i - 1]), $"Repeat at step {i + 1} moving {direction}");
                    Assert.That(Mathf.Abs(left.position.y - right.position.y), Is.LessThan(.035f));
                }
                Grab();
                yield return PushTicks(12);
                Assert.That(CarryingLog(motor), Is.Null);
                CheckQuiet();
            }
            finally
            {
                Drive(motor, Vector2.zero);
                Time.captureDeltaTime = oldDelta;
            }
        }

        [UnityTest]
        public IEnumerator LogCarrySoloPivotReleaseRegrabJumpAndRestart()
        {
            var log = Timber;
            var home = log.position;
            Assert.That(log.isKinematic, Is.False);
            Assert.That(log.GetComponent("Grabbable"), Is.Null);
            var own = _player.GetComponent("PlayerMovement");
            TakePlace(own, log, -1);
            yield return PushTicks(4);
            Grab();
            Assert.That(CarryingLog(own), Is.Not.Null);
            yield return PushTicks(37);
            VerifyGrip(own, log, -1);
            Assert.That(Cut(log,-1).y, Is.InRange(.81f,1.12f));
            Assert.That(Cut(log,1).y, Is.LessThan(.36f));
            Grab(true);
            var fixedCut = Cut(log,1);
            var carrier = own.transform.position;
            Drive(own, Vector2.left);
            yield return PushTicks(46);
            Assert.That(Vector3.Distance(Cut(log,1),fixedCut), Is.LessThan(.075f));
            Assert.That(Vector3.Distance(own.transform.position,carrier), Is.LessThan(.09f));
            Drive(own, Vector2.right);
            yield return PushTicks(32);
            Assert.That(Vector3.Distance(Cut(log,1),fixedCut), Is.LessThan(.075f));
            Drive(own, Vector2.up);
            yield return PushTicks(52);
            Drive(own, Vector2.zero);
            yield return PushTicks(18);
            Assert.That(Vector3.Distance(Cut(log,1),fixedCut), Is.LessThan(.09f));
            Assert.That(Cut(log,-1).z - home.z, Is.GreaterThan(.85f));
            VerifyGrip(own,log,-1);
            Assert.That(CarryingLog(own), Is.Not.Null);
            Grab();
            yield return PushTicks(25);
            Assert.That(log.position.y, Is.LessThan(.36f));
            Assert.That(CarryingLog(own), Is.Null);
            TakePlace(own, log, -1);
            yield return PushTicks(4);
            Grab();
            Assert.That(CarryingLog(own), Is.Not.Null);
            own.GetType().GetMethod("TryJump").Invoke(own,null);
            yield return PushTicks(6);
            Assert.That(CarryingLog(own), Is.Null);
            PlacePlayer(new Vector3(0,1.04f,0), Vector3.right);
            var run = Nest().GetComponent("NetworkForage");
            run.GetType().GetMethod("Restart",NonPublic).Invoke(run,null);
            yield return PushTicks(10);
            Assert.That(Timber,Is.SameAs(log));
            Assert.That(Vector3.Distance(log.position,home), Is.LessThan(.1f));
        }

        [UnityTest]
        public IEnumerator LogCarryTeamWalkTurnPullApartAndDisconnect()
        {
            var log = Timber;
            var own = _player.GetComponent("PlayerMovement");
            var friend = Object.Instantiate(_network.NetworkConfig.PlayerPrefab).GetComponent<NetworkObject>();
            friend.Spawn();
            try
            {
                yield return null;
                var other = friend.GetComponent("PlayerMovement");
                TakePlace(own,log,-1);
                TakePlace(other,log,1);
                yield return PushTicks(4);
                Grab();
                var grab = friend.GetComponent("PlayerGrab");
                grab.GetType().GetMethod("Interact").Invoke(grab,null);
                yield return PushTicks(40);
                VerifyGrip(own,log,-1);
                VerifyGrip(other,log,1);
                Assert.That(log.position.y, Is.InRange(.83f,1.1f));
                var initial = log.position;
                Drive(own,Vector2.left);
                Drive(other,Vector2.right);
                yield return PushTicks(21);
                Assert.That(Vector3.Distance(initial,log.position),Is.LessThan(.13f));
                Drive(own,Vector2.up);
                Drive(other,Vector2.up);
                yield return PushTicks(34);
                Assert.That(log.position.z, Is.GreaterThan(initial.z+.95f));
                VerifyGrip(own,log,-1);
                VerifyGrip(other,log,1);
                Drive(other,Vector2.down);
                yield return PushTicks(24);
                Drive(own,Vector2.zero);
                Drive(other,Vector2.zero);
                yield return PushTicks(16);
                Assert.That(Mathf.Abs(log.transform.right.z),Is.GreaterThan(.3f));
                VerifyGrip(own,log,-1);
                VerifyGrip(other,log,1);
                Drive(own,Vector2.right);
                Drive(other,Vector2.right);
                yield return PushTicks(15);
                var pivot = Cut(log,1);
                friend.Despawn();
                yield return PushTicks(37);
                Drive(own,Vector2.zero);
                Assert.That(Vector3.ProjectOnPlane(Cut(log,1)-pivot,Vector3.up).magnitude,Is.LessThan(.18f));
                Assert.That(Cut(log,1).y, Is.LessThan(.37f));
                VerifyGrip(own,log,-1);
                own.GetType().GetMethod("SetLocomotionEnabled").Invoke(own,new object[]{false});
                Assert.That(CarryingLog(own),Is.Null);
                yield return PushTicks(27);
                Assert.That(log.position.y,Is.LessThan(.37f));
            }
            finally { if (friend.IsSpawned) friend.Despawn(); }
        }

        [UnityTest]
        public IEnumerator LogCarryKeyboardAndChangeCarrier()
        {
            var log = Timber;
            var own = _player.GetComponent("PlayerMovement");
            _keyboard = InputSystem.AddDevice<Keyboard>();
            var friend = Object.Instantiate(_network.NetworkConfig.PlayerPrefab).GetComponent<NetworkObject>();
            friend.Spawn();
            try
            {
                yield return null;
                TakePlace(own,log,-1);
                var other = friend.GetComponent("PlayerMovement");
                var grab = friend.GetComponent("PlayerGrab");
                var second = Cut(log, -1) + new Vector3(-.57f,0,.68f);
                second.y = 1.05f;
                other.GetType().GetMethod("ResetState").Invoke(other, new object[]{second,
                    Quaternion.LookRotation(new Vector3(.57f,0,-.68f)),true,null});
                yield return PushTicks(5);
                InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.E));
                yield return Until(() => CarryingLog(own), "E takes one end");
                InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
                yield return PushTicks(34);
                grab.GetType().GetMethod("Interact").Invoke(grab,null);
                Assert.That(CarryingLog(other), Is.Null, "Occupied end stays with the first player");
                InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.E));
                yield return Until(() => !CarryingLog(own), "E releases one end");
                InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
                PlacePlayer(new Vector3(-2,1.05f,0), Vector3.right);
                TakePlace(other,log,-1);
                yield return PushTicks(18);
                grab.GetType().GetMethod("Interact").Invoke(grab,null);
                yield return PushTicks(30);
                Assert.That(CarryingLog(other), Is.Not.Null);
                Assert.That(Cut(log,-1).y, Is.GreaterThan(.76f));
            }
            finally { if (friend.IsSpawned) friend.Despawn(); }
        }

        [UnityTest]
        public IEnumerator LogCarryBlockedMiddleAndAxialWalk()
        {
            var log = Timber;
            var own = _player.GetComponent("PlayerMovement");
            var friend = Object.Instantiate(_network.NetworkConfig.PlayerPrefab).GetComponent<NetworkObject>();
            friend.Spawn();
            var post = new GameObject("Log test post").AddComponent<BoxCollider>();
            try
            {
                yield return null;
                TakePlace(own,log,-1);
                var other = friend.GetComponent("PlayerMovement");
                TakePlace(other,log,1);
                post.transform.position = log.position + new Vector3(0,.62f,.98f);
                post.size = new Vector3(.38f, 2.3f, .22f);
                yield return PushTicks(5);
                Grab();
                var grab = friend.GetComponent("PlayerGrab");
                grab.GetType().GetMethod("Interact").Invoke(grab,null);
                yield return PushTicks(33);
                Drive(own,Vector2.up);
                Drive(other,Vector2.up);
                yield return PushTicks(46);
                Assert.That(log.position.z, Is.InRange(post.transform.position.z-.53f,post.transform.position.z-.29f));
                Assert.That(log.linearVelocity.magnitude, Is.LessThan(.4f));
                VerifyGrip(own,log,-1);
                VerifyGrip(other,log,1);
                post.enabled = false;
                Drive(own,Vector2.right);
                Drive(other,Vector2.right);
                float start = log.position.x;
                yield return PushTicks(36);
                Assert.That(log.position.x-start, Is.GreaterThan(.92f));
                VerifyGrip(own,log,-1);
                VerifyGrip(other,log,1);
            }
            finally
            {
                if (friend.IsSpawned) friend.Despawn();
                Object.Destroy(post.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator LogCarryMiddleWallAndOccupiedReturn()
        {
            var log = Timber;
            var home = log.position;
            var own = _player.GetComponent("PlayerMovement");
            PlacePlayer(new Vector3(home.x,1.04f,home.z+.57f), Vector3.back);
            yield return PushTicks(4);
            Grab();
            Assert.That(CarryingLog(own),Is.Null);
            TakePlace(own,log,-1);
            var wall = new GameObject("Log test divider").AddComponent<BoxCollider>();
            try
            {
                wall.transform.position = Cut(log,-1) - Vector3.right * .12f;
                wall.size = new Vector3(.06f,2.4f,1.3f);
                yield return PushTicks(4);
                Grab();
                Assert.That(CarryingLog(own),Is.Null);
                wall.enabled = false;
                Grab();
                Assert.That(CarryingLog(own),Is.Not.Null);
                PlacePlayer(new Vector3(home.x,1.04f,home.z+1f), Vector3.back);
                Assert.That(CarryingLog(own),Is.Null);
                log.position = home + Vector3.down * 8f;
                PlacePlayer(new Vector3(home.x,1.04f,home.z), Vector3.back);
                yield return PushTicks(6);
                Assert.That(log.position.y,Is.LessThan(-5f));
                PlacePlayer(new Vector3(home.x,1.04f,home.z+1f), Vector3.back);
                yield return PushTicks(15);
                Assert.That(Vector3.Distance(home,log.position),Is.LessThan(.12f));
            }
            finally { Object.Destroy(wall.gameObject); }
        }
    }
}
#endif
