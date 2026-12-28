#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;

namespace SporeSlop.Tests.PlayMode
{
    public partial class NetworkPlayerSceneTests
    {
        Rigidbody SpringPad() =>
            Nest().transform.Find("Crown spring/Crown leaf").GetComponent<Rigidbody>();

        // Two landing spots on the same continuous surface.
        static readonly Vector3 ShelfSide = new(.68f, 0, 1.21f);

        static void LeafJump(Component motion) => motion.GetType().GetMethod("TryJump").Invoke(motion, null);

        [UnityTest]
        public IEnumerator SpringLeafWalkAcrossAndJumpToCrown()
        {
            var pad = SpringPad();
            var rest = pad.position + ShelfSide;
            PlacePlayer(new Vector3(28.95f, 1.58f, rest.z), Vector3.right);
            yield return Walk(new Vector2(rest.x, rest.z));
            var motion = _player.GetComponent("PlayerMovement");
            Assert.That(Field<bool>(motion, "IsGrounded"));
            Assert.That(rest.y - pad.position.y, Is.InRange(.046f, .066f));
            var start = _player.transform.position.y;
            Drive(motion, Vector2.right);
            LeafJump(motion);
            yield return Until(() => Value(motion, "VerticalVelocity") > 5, "Jump off the leaf");
            yield return Until(() => Value(motion, "VerticalVelocity") <= 0, "Apex");
            Assert.That(_player.transform.position.y - start, Is.InRange(2.3f, 2.6f));
            yield return Until(() => Field<bool>(motion, "IsGrounded"), "On the crown shelf");
            Drive(motion, Vector2.zero);
            Assert.That(_player.transform.position.x, Is.GreaterThan(34f));
            Assert.That(_player.transform.position.y, Is.InRange(3f, 3.2f));
            Assert.That(pad.position.y, Is.EqualTo(rest.y).Within(.01f));
        }

        [UnityTest]
        public IEnumerator SpringLeafSeedSettlesWhenJumperSteersOff()
        {
            var pad = SpringPad();
            var seed = Seed().GetComponent<Rigidbody>();
            float rest = pad.position.y;
            seed.position = pad.position - ShelfSide + Vector3.up * .32f;
            PlacePlayer(pad.position + ShelfSide + Vector3.up * 1.08f, Vector3.left);
            yield return PushTicks(38);
            Assert.That(rest - pad.position.y, Is.InRange(.056f, .083f));
            LeafJump(_player.GetComponent("PlayerMovement"));
            yield return PushTicks(34);
            Assert.That(seed.position.y, Is.LessThan(1.1f), "Takeoff alone cannot fire the seed");
            yield return Until(() => seed.linearVelocity.y > 4f, "Loose seed catches the recoil");
            Assert.That(pad.position.y, Is.LessThan(rest));
            Drive(_player.GetComponent("PlayerMovement"), Vector2.left);
            yield return PushTicks(43);
            Drive(_player.GetComponent("PlayerMovement"), Vector2.zero);
            Assert.That(seed.position.y, Is.InRange(4.4f, 4.7f));
            yield return PushTicks(92);
            Assert.That(seed.position.y, Is.InRange(.83f, 1.04f));
            Assert.That(seed.linearVelocity.magnitude, Is.LessThan(.1f));
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator SpringLeafPartnerAndJumperRepeatUntilTheyLeave() => PartnerLanding();

        [UnityTest]
        public IEnumerator SpringLeafPartnerJumpsClearBeforeRebound() => PartnerLanding(jumpEarly: true);

        [UnityTest]
        public IEnumerator SpringLeafStepOffDuringCompression() => PartnerLanding(walkOff: true);

        IEnumerator PartnerLanding(bool jumpEarly = false, bool walkOff = false)
        {
            var pad = SpringPad();
            var a = pad.position + ShelfSide;
            var b = pad.position - (walkOff ? Vector3.right * 1.77f : ShelfSide);
            var friend = Object.Instantiate(_network.NetworkConfig.PlayerPrefab).GetComponent<NetworkObject>();
            friend.Spawn();
            try
            {
                yield return null;
                var motion = friend.GetComponent("PlayerMovement");
                motion.GetType().GetMethod("ResetState").Invoke(motion, new object[] {
                    b + Vector3.up * 1.08f, Quaternion.identity, true, null });
                PlacePlayer(a + Vector3.up * 1.08f, Vector3.left);
                yield return PushTicks(25);
                var own = _player.GetComponent("PlayerMovement");
                LeafJump(own);
                yield return Until(() => !Field<bool>(own, "IsGrounded"), "Jumper takes off");
                yield return Until(() => Field<bool>(own, "IsGrounded"), "Lands on the shared leaf");
                if (walkOff)
                {
                    // The passenger walks west across the rim during the same
                    // compression. The original jumper stays for the recoil.
                    Drive(motion, Vector2.left);
                    yield return Until(() => Value(own, "VerticalVelocity") > 8, "Jumper launched");
                    yield return PushTicks(12);
                    Drive(motion, Vector2.zero);
                    Assert.That(friend.transform.position.x, Is.LessThan(pad.position.x - 2f));
                    // The sand now rises to the rim. Verify support and recoil
                    // directly instead of assuming a fixed world-space height.
                    Assert.That(Field<bool>(motion, "IsGrounded"), "Standing on the bank");
                    Assert.That(Value(motion, "VerticalVelocity"), Is.LessThan(1f), "No impulse on the sand");
                    yield break;
                }
                if (jumpEarly)
                {
                    float takeoff = friend.transform.position.y;
                    LeafJump(motion);
                    yield return PushTicks(26);
                    Assert.That(friend.transform.position.y - takeoff, Is.InRange(2.28f, 2.58f));
                    yield break;
                }
                yield return PushTicks(3);
                Assert.That(Field<bool>(motion, "IsGrounded"), "First the leaf compresses");
                float start = friend.transform.position.y;
                yield return Until(() => Value(motion, "VerticalVelocity") > 8, "Launch without pressing jump");
                Assert.That(Value(own, "VerticalVelocity"), Is.GreaterThan(8f), "Jumper also rebounds");
                yield return PushTicks(26);
                Assert.That(friend.transform.position.y - start, Is.InRange(2.88f, 3.28f));
                yield return Until(() => Field<bool>(own, "IsGrounded"), "Shared touchdown");
                yield return PushTicks(3);
                Assert.That(Field<bool>(motion, "IsGrounded"));
                yield return PushTicks(10);
                Assert.That(Value(own, "VerticalVelocity"), Is.GreaterThan(7f));
                Assert.That(Value(motion, "VerticalVelocity"), Is.GreaterThan(7f));
            }
            finally { if (friend.IsSpawned) friend.Despawn(); }
        }

        [UnityTest]
        public IEnumerator SpringLeafWalkingAndRunningJumpsBothActivate()
        {
            var pad = SpringPad();
            var a = pad.position + ShelfSide;
            var b = pad.position - ShelfSide;
            var friend = Object.Instantiate(_network.NetworkConfig.PlayerPrefab).GetComponent<NetworkObject>();
            friend.Spawn();
            try
            {
                yield return null;
                var motion = friend.GetComponent("PlayerMovement");
                var own = _player.GetComponent("PlayerMovement");
                foreach (bool sprint in new[] { false, true })
                {
                    motion.GetType().GetMethod("ResetState").Invoke(motion, new object[] {
                        b + Vector3.up * 1.08f, Quaternion.identity, true, null });
                    PlacePlayer(new Vector3(a.x, 1.58f, 5.4f), Vector3.back);
                    own.GetType().GetMethod("SetWorldMoveInput").Invoke(own, new object[] { Vector2.down, sprint });
                    yield return Until(() => _player.transform.position.z <= (sprint ? 3.19f : 1.24f), "Run up");
                    LeafJump(own);
                    yield return Until(() => !Field<bool>(own, "IsGrounded"), "Take off from sand");
                    yield return Until(() => Field<bool>(own, "IsGrounded"), "Land on leaf");
                    Drive(own, Vector2.zero);
                    Assert.That(_player.transform.position.z, Is.EqualTo(a.z).Within(.65f));
                    yield return PushTicks(16);
                    Assert.That(Field<bool>(motion, "IsGrounded"), Is.False);
                }
            }
            finally { if (friend.IsSpawned) friend.Despawn(); }
        }

        [UnityTest]
        public IEnumerator SpringLeafFourPlayersTwoLandingsAndThreeLooseBodies()
        {
            var pad = SpringPad();
            Vector3 rest = pad.position;
            Assert.That(pad.transform.parent.GetComponentsInChildren<MeshCollider>().Length, Is.EqualTo(1));
            var team = new Component[4];
            var guests = new NetworkObject[3];
            var cargos = new[] { Seed().GetComponent<Rigidbody>(), Cones()[0].GetComponent<Rigidbody>(),
                Cones()[1].GetComponent<Rigidbody>() };
            try
            {
                for (int i = 0; i < guests.Length; i++)
                {
                    guests[i] = Object.Instantiate(_network.NetworkConfig.PlayerPrefab).GetComponent<NetworkObject>();
                    guests[i].Spawn();
                }
                yield return null;
                team[0] = _player.GetComponent("PlayerMovement");
                for (int i = 0; i < team.Length; i++)
                {
                    if (i > 0) team[i] = guests[i - 1].GetComponent("PlayerMovement");
                    Vector3 feet = rest + new Vector3(i % 2 == 0 ? -.8f : .8f, 1.08f, i < 2 ? -1f : 1f);
                    team[i].GetType().GetMethod("ResetState").Invoke(team[i],
                        new object[] { feet, Quaternion.identity, true, null });
                }
                for (int i = 0; i < cargos.Length; i++)
                {
                    var item = cargos[i];
                    item.position = rest + new Vector3(i == 0 ? 0f : i == 1 ? -1.2f : 1.2f, .4f, 0f);
                    item.linearVelocity = item.angularVelocity = Vector3.zero;
                }
                Physics.SyncTransforms();
                yield return PushTicks(48);
                float loaded = pad.position.y;
                Assert.That(rest.y - loaded, Is.InRange(.10f, .135f));
                LeafJump(team[0]);
                LeafJump(team[1]);
                yield return Until(() => team.Take(2).All(p => !Field<bool>(p, "IsGrounded")), "Both jump");
                yield return Until(() => team.All(p => Field<bool>(p, "IsGrounded")), "Two simultaneous landings");
                yield return PushTicks(5);
                Assert.That(loaded - pad.position.y, Is.GreaterThan(.02f), "Reserve travel under load");
                yield return Until(() => Value(team[2], "VerticalVelocity") > 8, "Common release");
                foreach (var p in team)
                    Assert.That(Value(p, "VerticalVelocity"), Is.InRange(9f, 11.3f), "One impulse per player");
                foreach (var item in cargos)
                    Assert.That(item.linearVelocity.y, Is.InRange(7.8f, 9.2f), item.name);
                float seedStart = cargos[0].position.y, coneStart = cargos[1].position.y;

                yield return PushTicks(26);
                foreach (var p in team) Assert.That(p.transform.position.y, Is.InRange(4.4f, 4.94f));
                yield return PushTicks(14);
                Assert.That(cargos[0].position.y - seedStart, Is.InRange(3.35f, 3.78f));
                Assert.That(cargos[1].position.y - coneStart, Is.InRange(3.1f, 3.57f));
                for (int cycle = 0; cycle < 3; ++cycle)
                {
                    yield return Until(() => team.All(p => Field<bool>(p, "IsGrounded")), "Touch down together");
                    yield return PushTicks(12);
                    foreach (var p in team)
                        Assert.That(Value(p, "VerticalVelocity"), Is.InRange(7f, 11.3f), "One new impulse each");
                    yield return PushTicks(21);
                    foreach (var p in team)
                        Assert.That(p.transform.position.y, Is.InRange(4.4f, 4.94f), "No decay or stacking");
                }
            }
            finally
            {
                foreach (var guest in guests) if (guest && guest.IsSpawned) guest.Despawn();
            }
        }

        [UnityTest]
        public IEnumerator SpringLeafRestartCancelsPendingRecoil()
        {
            var pad = SpringPad();
            PlacePlayer(pad.position + Vector3.up * 1.08f, Vector3.right);
            yield return PushTicks(32);
            var own = _player.GetComponent("PlayerMovement");
            LeafJump(own);
            yield return Until(() => !Field<bool>(own, "IsGrounded"), "Take off");
            yield return Until(() => Field<bool>(own, "IsGrounded"), "Start compression");
            yield return PushTicks(3);
            var run = Nest().GetComponent("NetworkForage");
            run.GetType().GetMethod("Restart", NonPublic).Invoke(run, null);
            yield return PushTicks(22);
            Assert.That(Field<bool>(own, "IsGrounded"));
            Assert.That(_player.transform.position.y, Is.LessThan(1.86f));
        }

        [UnityTest]
        public IEnumerator SpringLeafReplicaBracesOncePerDeepCompression()
        {
            var pad = SpringPad();
            var copy = Object.Instantiate(pad, pad.position + Vector3.right * 80f, pad.rotation);
            try
            {
                var leaf = copy.GetComponent("SpringLeaf");
                var type = leaf.GetType();
                type.GetMethod("Bind", NonPublic).Invoke(leaf, new object[] { false });
                var observe = type.GetMethod("ObserveDepth", NonPublic);
                var pose = type.GetMethod("Pose", NonPublic);
                bool Closed() => (bool)type.GetProperty("BracingGrip", NonPublic).GetValue(leaf);
                void Bend(float depth) => observe.Invoke(leaf, new object[] { depth });
                Bend(.082f);
                Assert.That(Closed(), Is.False, "Normal standing load");
                Bend(.107f);
                Assert.That(Closed(), Is.False, "Four standing players");
                Bend(.125f);
                Assert.That(Closed(), "A replica may miss the last few centimetres before takeoff");
                Bend(.158f);
                Assert.That(Closed());
                Bend(0f); // Both packets before the next physics step.
                Assert.That(Closed(), "Leaf motion can arrive ahead of the passenger");
                float rest = copy.position.y;
                pose.Invoke(leaf, new object[] { 0f });
                yield return new WaitForFixedUpdate();
                Assert.That(copy.position.y, Is.LessThan(rest - .14f));
                yield return new WaitForSeconds(.22f);
                pose.Invoke(leaf, new object[] { 0f });
                yield return new WaitForFixedUpdate();
                Assert.That(copy.position.y, Is.EqualTo(rest).Within(.002f));
                Assert.That(Closed(), Is.False);
                Bend(.158f);
                Assert.That(Closed());
                yield return new WaitForSeconds(.22f);
                Bend(.158f);
                Assert.That(Closed(), Is.False, "Stationary load cannot renew the brace");
                Bend(0f);
                Bend(.158f);
                type.GetMethod("ResetLeaf", NonPublic).Invoke(leaf, null);
                Assert.That(Closed(), Is.False);
            }
            finally { Object.Destroy(copy.gameObject); }
        }

        [UnityTest]
        public IEnumerator SpringLeafGripFollowsLateNetworkCorrection()
        {
            var pad = SpringPad();
            var seed = Seed();
            seed.GetComponent<Rigidbody>().position = pad.position + new Vector3(.16f, .32f, 0);
            PlacePlayer(pad.position + new Vector3(-.54f, 1.08f, 0), Vector3.right);
            yield return PushTicks(38);
            Grab();
            yield return PushTicks(30);
            LeafJump(_player.GetComponent("PlayerMovement"));
            yield return PushTicks(6);

            var grab = _player.GetComponent("PlayerGrab");
            var pose = grab.GetType().GetProperty("Pose", NonPublic).GetValue(grab);
            var center = pose.GetType().GetProperty("Center");
            var rotation = pose.GetType().GetProperty("Rotation");
            var pivot = _player.transform;
            // Reproduce interpolation between IK and the prop's LateUpdate.
            var local = pivot.InverseTransformPoint((Vector3)center.GetValue(pose));
            var relative = Quaternion.Inverse(pivot.rotation) * (Quaternion)rotation.GetValue(pose);
            pivot.SetPositionAndRotation(pivot.position + new Vector3(.07f, .27f, -.04f),
                Quaternion.Euler(0, 27, 0) * pivot.rotation);
            Assert.That(Vector3.Distance((Vector3)center.GetValue(pose), pivot.TransformPoint(local)),
                Is.LessThan(.001f));
            Assert.That(Quaternion.Angle((Quaternion)rotation.GetValue(pose), pivot.rotation * relative),
                Is.LessThan(.1f));
            Assert.That(seed.GetComponent<Rigidbody>().isKinematic);
        }

        [UnityTest]
        public IEnumerator SpringLeafLateGrantDoesNotReachBackToFloor()
        {
            var pad = SpringPad();
            var seed = Seed();
            seed.GetComponent<Rigidbody>().position = pad.position + new Vector3(.16f, .32f, 0);
            PlacePlayer(pad.position + new Vector3(-.54f, 1.08f, 0), Vector3.right);
            yield return PushTicks(38);
            Grab();
            Assert.That(seed.GetComponent<Rigidbody>().isKinematic);
            var net = seed.GetComponent("NetworkGrabbable");
            var channel = net.GetType().GetField("_grip", NonPublic).GetValue(net);
            var grant = channel.GetType().GetProperty("Value").GetValue(channel);
            var grab = _player.GetComponent("PlayerGrab");
            var pose = grab.GetType().GetProperty("Pose", NonPublic).GetValue(grab);
            var controller = _player.GetComponent<CharacterController>();
            var motion = (Behaviour)_player.GetComponent("PlayerMovement");
            // Stand in for a replica with a late grounded flag and a delayed
            // reliable grant. Its interpolated root has already risen a metre.
            motion.enabled = controller.enabled = false;
            try
            {
                _player.transform.position += Vector3.up;
                net.GetType().GetMethod("Apply", NonPublic).Invoke(net, new[] { grant, (object)false });
                yield return null;
                yield return new WaitForFixedUpdate();
                var rig = _player.GetComponentInChildren<Animator>();
                Assert.That(rig.GetBool("IsGrounded"), "Takeoff animation still in transit");
                Assert.That((bool)pose.GetType().GetProperty("AirGrip").GetValue(pose));
                Assert.That((float)pose.GetType().GetProperty("Reach").GetValue(pose), Is.Zero);
                var center = (Vector3)pose.GetType().GetProperty("Center").GetValue(pose);
                Assert.That(center.y, Is.GreaterThan(_player.transform.position.y - .35f));
            }
            finally
            {
                controller.enabled = motion.enabled = true;
            }
        }

        [UnityTest]
        public IEnumerator SpringLeafTakeSeedAsPartnerLands() => CheckLiftGrip(false);

        [UnityTest]
        public IEnumerator SpringLeafLastMomentGripAndAirRelease() => CheckLiftGrip(true);

        IEnumerator CheckLiftGrip(bool late)
        {
            var pad = SpringPad();
            var cliff = pad.position + ShelfSide;
            var shore = pad.position - ShelfSide;
            var seed = Seed().GetComponent<Rigidbody>();
            var friend = Object.Instantiate(_network.NetworkConfig.PlayerPrefab).GetComponent<NetworkObject>();
            friend.Spawn();
            try
            {
                yield return null;
                var motion = friend.GetComponent("PlayerMovement");
                motion.GetType().GetMethod("ResetState").Invoke(motion, new object[] {
                    shore + Vector3.up * 1.08f, Quaternion.identity, true, null });
                seed.position = cliff + new Vector3(.16f, .32f, 0);
                PlacePlayer(cliff + new Vector3(-.54f, 1.08f, 0), Vector3.right);
                yield return PushTicks(38);
                LeafJump(motion);
                yield return Until(() => !Field<bool>(motion, "IsGrounded"), "Take off from the far rim");
                yield return Until(() => Field<bool>(motion, "IsGrounded"), "Partner lands");
                if (late) yield return PushTicks(6);
                Grab();
                Assert.That(seed.isKinematic, "Pickup during compression");

                var grab = _player.GetComponent("PlayerGrab");
                var pose = grab.GetType().GetProperty("Pose", NonPublic).GetValue(grab);
                var wrist = pose.GetType().GetMethod("Wrist");
                var center = pose.GetType().GetProperty("Center");
                var prop = seed.GetComponent("Grabbable");
                var visual = (Transform)prop.GetType().GetField("visual", NonPublic).GetValue(prop);
                var rig = _player.GetComponentInChildren<Animator>();
                var left = rig.GetBoneTransform(HumanBodyBones.LeftHand);
                var right = rig.GetBoneTransform(HumanBodyBones.RightHand);
                int rising = 0;
                var passenger = _player.GetComponent("PlayerMovement");
                for (int i = 0; i < 22; ++i)
                {
                    // After the previous frame's IK and visual updates, before the next move.
                    yield return new WaitForFixedUpdate();
                    if (rig.GetBool("IsGrounded")) continue;
                    ++rising;
                    if (!late && rising == 11) Drive(passenger, Vector2.right); // 200 ms after liftoff
                    Assert.That(Vector3.Distance(visual.position, (Vector3)center.GetValue(pose)),
                        Is.LessThan(.005f), "Visual tracks the same grip");
                    Assert.That(Vector3.Distance(left.position, (Vector3)wrist.Invoke(pose, new object[] { -1f })),
                        Is.LessThan(.03f), "Left paw at flight sample " + rising);
                    Assert.That(Vector3.Distance(right.position, (Vector3)wrist.Invoke(pose, new object[] { 1f })),
                        Is.LessThan(.03f), "Right paw at flight sample " + rising);
                }
                Assert.That(rising, Is.GreaterThan(9));
                if (late)
                {
                    Grab();
                    Assert.That(seed.isKinematic, Is.False);
                    Assert.That(seed.GetComponent<Collider>().enabled);
                }
                yield return PushTicks(55);
                Drive(passenger, Vector2.zero);
                if (!late)
                {
                    Assert.That(_player.transform.position.x, Is.GreaterThan(34f));
                    Assert.That(_player.transform.position.y, Is.InRange(3f, 3.2f));
                }
                Assert.That(seed.isKinematic, Is.EqualTo(!late));
                Assert.That(Field<bool>(_player.GetComponent("PlayerMovement"), "IsGrounded"), Is.EqualTo(!late),
                    "A passenger who stayed is already rebounding again");
            }
            finally { if (friend.IsSpawned) friend.Despawn(); }
        }

        [UnityTest]
        public IEnumerator SpringLeafHeldSeedStaysInHandsAndWalkOffLosesBoost()
        {
            var pad = SpringPad().position + ShelfSide;
            var seed = Seed().GetComponent<Rigidbody>();
            seed.position = pad + Vector3.up * .32f;
            PlacePlayer(pad + new Vector3(-.69f, 1.08f, 0), Vector3.right);
            yield return PushTicks(25);
            Grab();
            Assert.That(seed.isKinematic);
            var motion = _player.GetComponent("PlayerMovement");
            LeafJump(motion);
            yield return Until(() => Value(motion, "VerticalVelocity") > 10.5f, "Rebound still carrying the seed");
            yield return Until(() => Field<bool>(motion, "IsGrounded"), "Return still holding the seed");
            yield return Until(() => Value(motion, "VerticalVelocity") > 10f, "Second lift with cargo");
            Assert.That(seed.isKinematic);
            Drive(motion, Vector2.left);
            yield return Until(() => Field<bool>(motion, "IsGrounded"), "Steer clear with the seed");
            Drive(motion, Vector2.zero);
            yield return PushTicks(20);
            Assert.That(_player.transform.position.x, Is.LessThan(29.1f));
            float start = _player.transform.position.y;
            LeafJump(motion);
            yield return PushTicks(18);
            Assert.That(_player.transform.position.y - start, Is.InRange(1.04f, 1.34f));
            Assert.That(seed.isKinematic);
        }

        [UnityTest]
        public IEnumerator SpringLeafDropRipeNutFromPaws() => DropOnLeaf(false);

        [UnityTest]
        public IEnumerator SpringLeafDropEmptyShellFromPaws() => DropOnLeaf(true);

        IEnumerator DropOnLeaf(bool eat)
        {
            yield return PickSnack();
            var nut = Orchard().Single(o => o.GetComponent<Rigidbody>().isKinematic);
            if (eat) yield return PressEggKey(Key.Q);
            Assert.That(Field<bool>(nut.GetComponent("SaltNut"), "IsShell"), Is.EqualTo(eat));
            var pad = SpringPad().position - ShelfSide;
            PlacePlayer(pad + new Vector3(-.84f, 1.08f, 0), Vector3.right);
            yield return PushTicks(25);
            Grab();
            var body = nut.GetComponent<Rigidbody>();
            Assert.That(body.isKinematic, Is.False);
            yield return Rebound(body, eat ? 4f : 3.8f);
        }

        [UnityTest]
        public IEnumerator SpringLeafConeLiftsLessThanNut()
        {
            var cone = Cones()[0].GetComponent<Rigidbody>();
            cone.position = SpringPad().position - ShelfSide + Vector3.up * .39f;
            cone.linearVelocity = cone.angularVelocity = Vector3.zero;
            yield return Rebound(cone, 3.5f);
        }

        IEnumerator Rebound(Rigidbody body, float height)
        {
            var pad = SpringPad();
            PlacePlayer(pad.position + ShelfSide + Vector3.up * 1.08f, Vector3.left);
            yield return PushTicks(54);
            LeafJump(_player.GetComponent("PlayerMovement"));
            float start = body.position.y, peak = start;
            for (int i = 0; i < 125; i++)
            {
                yield return new WaitForFixedUpdate();
                if (body.linearVelocity.y < 1f && i < 64) start = body.position.y;
                peak = Mathf.Max(peak, body.position.y);
            }
            Assert.That(peak - start, Is.EqualTo(height).Within(.12f), body.name + " " + body.position);
        }

        [UnityTest]
        public IEnumerator SpringLeafSmallDropAndLooseCargoAreQuiet()
        {
            var pad = SpringPad();
            var motion = _player.GetComponent("PlayerMovement");
            PlacePlayer(pad.position + ShelfSide + Vector3.up * 1.53f, Vector3.left);
            var bodies = new[] { Seed().GetComponent<Rigidbody>(), Cones()[0].GetComponent<Rigidbody>() };
            for (int i = 0; i < bodies.Length; i++)
            {
                bodies[i].position = pad.position + new Vector3(i - .7f, 4f, -.7f);
                bodies[i].linearVelocity = bodies[i].angularVelocity = Vector3.zero;
            }
            float rest = pad.position.y;
            for (int i = 0; i < 95; i++)
            {
                yield return new WaitForFixedUpdate();
                Assert.That(rest - pad.position.y, Is.LessThan(.14f), "Cargo cannot prime the leaf");
                Assert.That(Value(motion, "VerticalVelocity"), Is.LessThan(1f));
            }
            PlacePlayer(pad.position + ShelfSide + Vector3.up * 1.98f, Vector3.left);
            yield return PushTicks(29);
            Assert.That(Value(motion, "VerticalVelocity"), Is.GreaterThan(6f), "Vertical drop without a run-up");
        }

        [UnityTest]
        public IEnumerator SpringLeafStoneCanKeepTheCycleGoingAlone()
        {
            var pad = SpringPad();
            var stone = Boulder;
            var top = pad.position;
            void Drop(float height)
            {
                stone.position = top + Vector3.up * (.9f + height);
                stone.linearVelocity = stone.angularVelocity = Vector3.zero;
                stone.WakeUp();
            }
            Drop(.12f);
            yield return PushTicks(40);
            Assert.That(stone.position.y, Is.LessThan(top.y + .94f), "A short roll only adds weight");
            Drop(.55f);
            int launches = 0;
            float peak = 0, last = 0;
            for (int i = 0; i < 183; i++)
            {
                yield return new WaitForFixedUpdate();
                float speed = stone.linearVelocity.y;
                if (speed > 2.4f && last < 1f) ++launches;
                if (launches > 0) peak = Mathf.Max(peak, stone.position.y - top.y - .9f);
                last = speed;
            }
            Assert.That(launches, Is.InRange(4, 6), $"Repeats from the stone alone, peak {peak}, end {stone.position}");
            Assert.That(peak, Is.EqualTo(.4f).Within(.06f));
            var motion = _player.GetComponent("PlayerMovement");
            PlacePlayer(pad.position + ShelfSide + Vector3.up * 1.08f, Vector3.left);
            yield return Until(() => Value(motion, "VerticalVelocity") > 8, "Stone lifts a bystander");
        }

        [UnityTest]
        public IEnumerator SpringLeafStoneAndPlayerKeepDifferentRhythms()
        {
            var pad = SpringPad();
            Vector3 rest = pad.position;
            PlacePlayer(rest + ShelfSide + Vector3.up * 1.08f, Vector3.left);
            yield return PushTicks(38);
            var stone = Boulder;
            stone.position = rest + 1.45f * Vector3.up;
            stone.linearVelocity = stone.angularVelocity = Vector3.zero;
            int hops = 0, flights = 0;
            float previous = 0f;
            bool high = false;
            for (int tick = 0; tick < 240; tick++)
            {
                yield return new WaitForFixedUpdate();
                float clearance = stone.position.y - rest.y - .9f;
                if (previous < .29f && clearance >= .29f && stone.linearVelocity.y > 0f) ++hops;
                previous = clearance;
                Assert.That(clearance, Is.LessThan(.58f), "One impulse per stone contact");
                bool airborne = _player.transform.position.y > rest.y + 3.8f;
                if (airborne && !high) ++flights;
                high = airborne;
            }
            Assert.That(flights, Is.GreaterThanOrEqualTo(3), "Passengers return more slowly");
            Assert.That(hops, Is.GreaterThanOrEqualTo(6), "Do not miss the rock when the blade dives away");
        }

        [UnityTest]
        public IEnumerator SpringLeafCrabLandsAndBouncesAgain() => AnimalOnLeaf(true);

        [UnityTest]
        public IEnumerator SpringLeafBodunLandsAndBouncesAgain() => AnimalOnLeaf(false);

        IEnumerator AnimalOnLeaf(bool crab)
        {
            // Animal paths use network time. Don't accelerate the leaf's
            // physics clock independently in a fast Editor test.
            Time.captureDeltaTime = 0f;
            // Neither animal's normal route currently visits the crown.
            // Start a real timed leg on the blade without altering the map.
            var pad = SpringPad();
            Vector3 at = pad.position;
            Component animal = crab ? Crab : Ram;
            object Phase(string name) => System.Enum.Parse(animal.GetType().GetNestedType("Activity"), name);
            if (crab)
                animal.GetType().GetMethod("Go", NonPublic).Invoke(animal, new object[] {
                    Phase("Home"), at, at, 4f });
            else
                animal.GetType().GetMethod("Move", NonPublic).Invoke(animal, new object[] {
                    Phase("Snort"), at, at, Vector3.right, 4f });
            yield return PushTicks(5);
            PlacePlayer(at + ShelfSide + Vector3.up * 2.3f, Vector3.left);
            var motion = _player.GetComponent("PlayerMovement");
            yield return Until(() => Value(motion, "VerticalVelocity") > 8, "Launch the animal");
            Drive(motion, Vector2.left);
            float peak = 0;
            int launches = 0;
            bool rising = false;
            for (int i = 0; i < 156; ++i)
            {
                yield return new WaitForFixedUpdate();
                if (i == 42) Drive(motion, Vector2.zero);
                bool flying = (crab ? CrabState : RamPhase) == "Rebound";
                if (flying && !rising) ++launches;
                rising = flying;
                peak = Mathf.Max(peak, (crab ? CrabAt : RamAt).y - at.y);
            }
            Assert.That(peak, Is.EqualTo(crab ? 2.5f : 1.5f).Within(.08f));
            Assert.That(launches, Is.EqualTo(2), "Return re-arms, then the animal clears the rim");
            Assert.That(Field<bool>(motion, "IsGrounded"), "Jumper steered away");
        }

        [UnityTest]
        public IEnumerator SpringLeafHeavyStoneBendsAndRestartClearsPressure()
        {
            var pad = SpringPad();
            var a = pad.position + ShelfSide;
            var b = pad.position - ShelfSide;
            float rest = pad.position.y;
            var stone = Boulder;
            stone.position = b + Vector3.up * .93f;
            stone.linearVelocity = stone.angularVelocity = Vector3.zero;
            PlacePlayer(a + Vector3.up * 1.08f, Vector3.left);
            yield return PushTicks(38);
            Assert.That(rest - pad.position.y, Is.InRange(.089f, .12f));
            var run = Nest().GetComponent("NetworkForage");
            var motion = _player.GetComponent("PlayerMovement");
            LeafJump(motion);
            yield return PushTicks(79);
            Assert.That(stone.position.y, Is.InRange(1.88f, 2.13f), "Short bounce from a Plyukh landing");
            PlacePlayer(new Vector3(29.67f, 1.58f, .25f), Vector3.right);
            run.GetType().GetMethod("Restart", NonPublic).Invoke(run, null);
            yield return PushTicks(18);
            Assert.That(pad.position.y, Is.EqualTo(rest).Within(.005f));
        }
    }
}
#endif
