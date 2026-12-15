#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SporeSlop.Tests.PlayMode
{
    public class CharacterMovementTests
    {
        Scene _scene;
        GameObject _player;
        Component _movement;
        Animator _animator;
        BoxCollider _floor;
        float _originalStep;
        Vector3 _start;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _originalStep = Time.captureDeltaTime;
            Time.captureDeltaTime = 0.02f;
            _scene = SceneManager.CreateScene("Locomotion checks");
            _start = new Vector3(100f, 1.08f, 0f);
            _floor = Block("Floor", new Vector3(100f, -0.5f, 0f), new Vector3(20f, 1f, 30f));
            _player = SpawnPlayer(_start, Quaternion.identity);
            _movement = _player.GetComponent("PlayerMovement");
            _animator = _player.GetComponentInChildren<Animator>();
            yield return new WaitForSeconds(0.2f);
            _start = _player.transform.position;
        }

        GameObject SpawnPlayer(Vector3 position, Quaternion rotation)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab");
            var player = Object.Instantiate(prefab, position, rotation);
            SceneManager.MoveGameObjectToScene(player, _scene);
            ((Behaviour)player.GetComponent("LocalPlayerInput")).enabled = false;
            // Fixture lives outside the camera frustum. NetworkPlayer also uses AlwaysAnimate.
            player.GetComponentInChildren<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return player;
        }

        BoxCollider Block(string name, Vector3 position, Vector3 size)
        {
            var block = new GameObject(name);
            SceneManager.MoveGameObjectToScene(block, _scene);
            block.transform.position = position;
            var collider = block.AddComponent<BoxCollider>();
            collider.size = size;
            return collider;
        }

        void Move(Vector2 input, bool sprint = false) =>
            _movement.GetType().GetMethod("SetWorldMoveInput").Invoke(_movement, new object[] { input, sprint });

        void Jump() => _movement.GetType().GetMethod("TryJump").Invoke(_movement, null);
        bool Grounded => (bool)_movement.GetType().GetProperty("IsGrounded").GetValue(_movement);
        float Height => _player.transform.position.y - _start.y;
        float HandSpan => Vector3.Distance(_animator.GetBoneTransform(HumanBodyBones.LeftHand).position,
            _animator.GetBoneTransform(HumanBodyBones.RightHand).position);

        [UnityTest]
        public IEnumerator SprintBrakesAndReverses()
        {
            Move(Vector2.up, true);
            yield return new WaitForSeconds(0.7f);
            float start = _player.transform.position.z;
            Move(Vector2.down, true);
            float furthest = start;
            for (int i = 0; i < 35; i++)
            {
                yield return null;
                furthest = Mathf.Max(furthest, _player.transform.position.z);
            }
            float reversal = furthest - start;
            float coastStart = _player.transform.position.z;
            Move(Vector2.zero);
            yield return new WaitForSeconds(0.6f);
            float coast = coastStart - _player.transform.position.z;
            Debug.Log($"[Locomotion] reverse={reversal:F3} coast={coast:F3}");
            Assert.That(reversal, Is.InRange(0.2f, 0.9f));
            Assert.That(coast, Is.InRange(0.3f, 1.1f));
            Assert.That(_animator.GetFloat("Speed"), Is.LessThan(0.1f));
        }

        [UnityTest]
        public IEnumerator SprintIntoTeammateStaggersBothOnce()
        {
            var other = SpawnPlayer(_start + Vector3.forward * 3f, Quaternion.Euler(0, 180, 0));
            var rig = other.GetComponentInChildren<Animator>();
            Move(Vector2.up, true);
            float front = 0f, recoil = 0f, span = 0f, otherSpan = 0f;
            for (int i = 0; i < 95; i++)
            {
                yield return null;
                float z = _player.transform.position.z;
                front = Mathf.Max(front, z);
                recoil = Mathf.Max(recoil, front - z);
                if (other.transform.position.z <= 3.01f)
                    continue;
                span = Mathf.Max(span, HandSpan);
                otherSpan = Mathf.Max(otherSpan, Vector3.Distance(rig.GetBoneTransform(HumanBodyBones.LeftHand).position,
                    rig.GetBoneTransform(HumanBodyBones.RightHand).position));
            }
            float push = other.transform.position.z - 3f;
            Debug.Log($"[Locomotion] bump recoil={recoil:F3} push={push:F3} spans={span:F3}/{otherSpan:F3}");
            Assert.That(push, Is.InRange(0.17f, 0.28f), "One step even with sprint held.");
            Assert.That(recoil, Is.InRange(0.04f, 0.28f));
            Assert.That(Mathf.Min(span, otherSpan), Is.GreaterThan(1f));
            Assert.That(HandSpan, Is.LessThan(0.8f));
        }

        IEnumerator MeetRunner(GameObject other)
        {
            Move(Vector2.up, true);
            var runner = other.GetComponent("PlayerMovement");
            var input = runner.GetType().GetMethod("SetWorldMoveInput");
            input.Invoke(runner, new object[] { Vector2.down, true });
            for (int i = 0; i < 50; i++)
            {
                yield return null;
                if (_player.GetComponent<CharacterController>().velocity.z >= -0.5f)
                    continue;
                Move(Vector2.zero);
                input.Invoke(runner, new object[] { Vector2.zero, false });
                yield break;
            }
            Assert.Fail("No recoil from the oncoming runner");
        }

        [UnityTest]
        public IEnumerator HeadOnSprintStepsTwiceAndRecovers()
        {
            var other = SpawnPlayer(_start + Vector3.forward * 4f, Quaternion.Euler(0, 180, 0));
            Transform left = _animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            Transform right = _animator.GetBoneTransform(HumanBodyBones.RightFoot);
            Transform leftHand = _animator.GetBoneTransform(HumanBodyBones.LeftHand);
            Transform rightHand = _animator.GetBoneTransform(HumanBodyBones.RightHand);
            Transform hips = _animator.GetBoneTransform(HumanBodyBones.Hips);
            float rest = hips.position.y;
            float ankle = Mathf.Min(left.position.y, right.position.y);
            yield return MeetRunner(other);
            float first = 0f, second = 0f, low = rest, reach = 0f, support = 0f;
            for (int i = 0; i < 55; i++)
            {
                yield return null;
                float lift = left.position.y - right.position.y;
                if (i >= 4 && i < 14)
                    first = Mathf.Max(first, lift);
                if (i >= 15 && i < 26)
                {
                    second = Mathf.Max(second, -lift);
                    reach = Mathf.Max(reach, Mathf.Abs(leftHand.position.y - rightHand.position.y));
                }
                if (i >= 5 && i < 28)
                {
                    low = Mathf.Min(low, hips.position.y);
                    support = Mathf.Max(support, Mathf.Min(left.position.y, right.position.y) - ankle);
                }
                Assert.That(Grounded, Is.True);
            }
            Debug.Log($"[Locomotion] steps={first:F3}/{second:F3} dip={rest-low:F3} hands={reach:F3} support={support:F3} rest={hips.position.y-rest:F3}");
            Assert.That(first, Is.GreaterThan(0.09f));
            Assert.That(second, Is.GreaterThan(0.07f));
            Assert.That(reach, Is.GreaterThan(0.25f));
            Assert.That(rest - low, Is.GreaterThan(0.13f));
            Assert.That(support, Is.LessThan(0.04f), "One foot should stay at its standing height.");
            Assert.That(hips.position.y, Is.EqualTo(rest).Within(0.035f));
            Assert.That(HandSpan, Is.LessThan(0.7f));
        }

        [UnityTest]
        public IEnumerator JumpOutOfStumbleImmediately()
        {
            var other = SpawnPlayer(_start + Vector3.forward * 4f, Quaternion.Euler(0, 180, 0));
            yield return MeetRunner(other);
            float takeoff = _player.transform.position.z;
            Jump();
            yield return null;
            Assert.That(Grounded, Is.False);
            yield return new WaitForSeconds(0.30f);
            Assert.That(Height, Is.InRange(1.1f, 1.25f));
            Assert.That(_player.transform.position.z, Is.EqualTo(takeoff).Within(0.02f));
            yield return new WaitForSeconds(0.95f);
            Assert.That(Grounded, Is.True);
            Assert.That(HandSpan, Is.LessThan(0.7f));
        }

        [UnityTest]
        public IEnumerator WalkingBumpDoesNotTriggerRecoverySteps()
        {
            var other = SpawnPlayer(_start + Vector3.forward * 2f, Quaternion.Euler(0, 180, 0));
            var rig = other.GetComponentInChildren<Animator>();
            Transform left = rig.GetBoneTransform(HumanBodyBones.LeftFoot);
            Transform right = rig.GetBoneTransform(HumanBodyBones.RightFoot);
            Move(Vector2.up);
            float lift = 0f;
            for (int i = 0; i < 75; i++)
            {
                yield return null;
                if (other.transform.position.z > 2.08f)
                    lift = Mathf.Max(lift, Mathf.Abs(left.position.y - right.position.y));
            }
            Assert.That(other.transform.position.z, Is.InRange(2.09f, 2.15f));
            Assert.That(lift, Is.LessThan(0.06f));
        }

        [UnityTest]
        public IEnumerator HeadOnSprintKeepsGripAndAllowsAnImmediateTurn()
        {
            var other = SpawnPlayer(_start + Vector3.forward * 4f, Quaternion.Euler(0, 180, 0));
            var grab = _player.GetComponent("PlayerGrab");
            var prop = PickUp(grab);
            Move(Vector2.up, true);
            _movement.GetType().GetMethod("SetWorldMoveInput").Invoke(other.GetComponent("PlayerMovement"),
                new object[] { Vector2.down, true });
            float front = 0f, back = 4f, recoil = 0f, otherRecoil = 0f;
            for (int i = 0; i < 25; i++)
            {
                yield return null;
                float a = _player.transform.position.z;
                float b = other.transform.position.z;
                front = Mathf.Max(front, a);
                back = Mathf.Min(back, b);
                recoil = Mathf.Max(recoil, front - a);
                otherRecoil = Mathf.Max(otherRecoil, b - back);
            }
            Assert.That(Mathf.Min(recoil, otherRecoil), Is.GreaterThan(0.06f));
            Move(Vector2.left);
            yield return new WaitForSeconds(0.25f);
            Assert.That(_player.transform.position.x, Is.LessThan(_start.x - 0.4f));
            Assert.That(grab.GetType().GetProperty("Held").GetValue(grab), Is.SameAs(prop.GetComponent("Grabbable")));
            Assert.That(prop.GetComponent<Collider>().enabled, Is.False);
            grab.GetType().GetMethod("Interact").Invoke(grab, null);
            Assert.That(prop.GetComponent<Collider>().enabled, Is.True);
        }

        [UnityTest]
        public IEnumerator SlowContactDoesNotPushTeammate()
        {
            var other = SpawnPlayer(_start + Vector3.forward * 1.5f, Quaternion.identity);
            Move(Vector2.up * 0.5f);
            yield return new WaitForSeconds(1.2f);
            Assert.That(_player.transform.position.z, Is.InRange(0.8f, 1.1f));
            Assert.That(other.transform.position.z, Is.EqualTo(1.5f).Within(0.01f));
        }

        [UnityTest]
        public IEnumerator MissedCatchRaisesHandsAndStepsBack() => Pass(false);

        [UnityTest]
        public IEnumerator PreparedCatchAvoidsStagger() => Pass(true);

        GameObject PickUp(Component grab)
        {
            var prop = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/TestProp.prefab"),
                grab.transform.position + grab.transform.forward * 0.7f, Quaternion.identity);
            SceneManager.MoveGameObjectToScene(prop, _scene);
            Physics.SyncTransforms();
            grab.GetType().GetMethod("Interact").Invoke(grab, null);
            Assert.That(grab.GetType().GetProperty("Held").GetValue(grab), Is.Not.Null);
            return prop;
        }

        IEnumerator Pass(bool ready)
        {
            var sender = SpawnPlayer(_start + Vector3.forward * 3f, Quaternion.Euler(0, 180, 0));
            var grab = sender.GetComponent("PlayerGrab");
            var receive = _player.GetComponent("PlayerGrab");
            var prop = PickUp(grab);
            var held = grab.GetType().GetProperty("Held");
            if (ready)
                grab.GetType().GetMethod("Interact").Invoke(receive, null);
            grab.GetType().GetMethod("Throw").Invoke(grab, null);
            Transform hand = _animator.GetBoneTransform(HumanBodyBones.LeftHand);
            Transform hips = _animator.GetBoneTransform(HumanBodyBones.Hips);
            float peak = hand.position.y, low = hips.position.y;
            for (int i = 0; i < 65; i++)
            {
                yield return null;
                peak = Mathf.Max(peak, hand.position.y);
                low = Mathf.Min(low, hips.position.y);
            }
            float shift = _start.z - _player.transform.position.z;
            Debug.Log($"[Locomotion] catch={ready} shift={shift:F3} hand={peak - hand.position.y:F3} bend={hips.position.y - low:F3}");
            Assert.That(sender.transform.position.z, Is.EqualTo(3f).Within(0.01f));
            if (ready)
            {
                Assert.That(held.GetValue(receive), Is.SameAs(prop.GetComponent("Grabbable")));
                Assert.That(shift, Is.EqualTo(0f).Within(0.01f));
                yield break;
            }
            Assert.That(shift, Is.InRange(0.2f, 0.29f));
            Assert.That(peak - hand.position.y, Is.GreaterThan(0.28f));
            Assert.That(hips.position.y - low, Is.GreaterThan(0.07f));
        }

        [UnityTest]
        public IEnumerator FastWallHitReboundsOnceAndSpreadsBothHands()
        {
            Block("Wall", _start + Vector3.forward * 3f, new Vector3(5f, 4f, 0.4f));
            Move(Vector2.up, true);
            float front = _start.z;
            float rebound = 0f;
            float span = 0f;
            bool backingUp = false;
            int bounces = 0;
            var controller = _player.GetComponent<CharacterController>();
            for (int i = 0; i < 85; i++)
            {
                yield return null;
                float z = _player.transform.position.z;
                front = Mathf.Max(front, z);
                rebound = Mathf.Max(rebound, front - z);
                bool movingBack = controller.velocity.z < -0.5f;
                if (movingBack && !backingUp)
                    bounces++;
                backingUp = movingBack;
                if (bounces > 0)
                    span = Mathf.Max(span, HandSpan);
            }
            Debug.Log($"[Locomotion] wall rebounds={bounces} distance={rebound:F3} span={span:F3} settled={HandSpan:F3}");
            Assert.That(bounces, Is.EqualTo(1));
            Assert.That(rebound, Is.InRange(0.1f, 0.35f));
            Assert.That(span, Is.GreaterThan(HandSpan + 0.35f));
            Assert.That(_player.transform.position.z, Is.EqualTo(front).Within(0.03f));
        }

        [UnityTest]
        public IEnumerator GlancingSprintSlidesAlongTheWall()
        {
            Block("Wall", _start + Vector3.right * 2f, new Vector3(0.4f, 4f, 15f));
            Move(new Vector2(0.5f, 1f).normalized, true);
            yield return new WaitForSeconds(0.85f);
            float contact = _player.transform.position.x;
            Assert.That(contact - _start.x, Is.InRange(1.3f, 1.6f));
            float startZ = _player.transform.position.z;
            for (int i = 0; i < 15; i++)
            {
                yield return null;
                Assert.That(_player.transform.position.x, Is.EqualTo(contact).Within(0.02f));
            }
            Assert.That(_player.transform.position.z - startZ, Is.GreaterThan(1.5f));
        }

        [UnityTest]
        public IEnumerator WalkingIntoTheWallKeepsFeetPlanted()
        {
            Block("Wall", _start + Vector3.forward * 2f, new Vector3(5f, 4f, 0.4f));
            Move(Vector2.up);
            float furthest = _start.z;
            for (int i = 0; i < 55; i++)
            {
                yield return null;
                float z = _player.transform.position.z;
                Assert.That(z, Is.GreaterThanOrEqualTo(furthest - 0.01f));
                furthest = Mathf.Max(furthest, z);
            }
            Assert.That(furthest, Is.GreaterThan(_start.z + 1f));
        }

        [UnityTest]
        public IEnumerator WallStopsTheStrideAndReleasesWithoutStoredSpeed()
        {
            Block("Wall", _start + Vector3.forward * 2f, new Vector3(5f, 4f, 0.4f));
            Move(Vector2.up, true);
            yield return new WaitForSeconds(1f);
            float stride = _animator.GetFloat("Speed");
            float atWall = _player.transform.position.z;
            Move(Vector2.down);
            yield return new WaitForSeconds(0.15f);
            float retreat = atWall - _player.transform.position.z;
            Debug.Log($"[Locomotion] blocked={stride:F3} retreat={retreat:F3}");
            Assert.That(stride, Is.LessThan(0.1f));
            Assert.That(retreat, Is.GreaterThan(0.1f));
        }

        GameObject StartLedgeBump()
        {
            SetEdge(3f);
            Block("Lower floor", new Vector3(_start.x, -2.5f, 4f), new Vector3(10f, 1f, 12f));
            var other = SpawnPlayer(_start + Vector3.forward * 2.74f, Quaternion.Euler(0, 180, 0));
            Move(Vector2.up, true);
            return other;
        }

        IEnumerator StopAfterContact(GameObject other)
        {
            for (int i = 0; i < 50 && other.transform.position.z < 2.76f; i++)
                yield return null;
            Move(Vector2.zero);
            Assert.That(other.transform.position.z, Is.GreaterThanOrEqualTo(2.76f));
            yield return new WaitForSeconds(0.85f);
        }

        [UnityTest]
        public IEnumerator LedgeBumpCanBeRescuedWithInteract()
        {
            var other = StartLedgeBump();
            yield return StopAfterContact(other);
            Debug.Log($"[Locomotion] ledge contact runner={_player.transform.position.z:F3} target={other.transform.position:F3}");
            Assert.That(other.transform.position.z, Is.GreaterThan(3.25f));
            Assert.That(other.transform.position.y, Is.InRange(_start.y - 1.8f, _start.y - 1f));
            Assert.That(RescuePhase(other), Is.EqualTo("Hanging"));
            var rig = other.GetComponentInChildren<Animator>();
            var palm = rig.GetBoneTransform(HumanBodyBones.RightHand);
            Assert.That(palm.position.y, Is.EqualTo(0f).Within(0.13f));
            var grab = _player.GetComponent("PlayerGrab");
            grab.GetType().GetMethod("Interact").Invoke(grab, null);
            Assert.That(RescuePhase(other), Is.EqualTo("Climbing"));
            Assert.That(RescuePhase(_player), Is.EqualTo("Helping"));
            float gap = float.PositiveInfinity;
            for (int i = 0; i < 60; i++)
            {
                yield return null;
                gap = Mathf.Min(gap, Vector3.Distance(_animator.GetBoneTransform(HumanBodyBones.LeftHand).position,
                    palm.position));
            }
            Debug.Log($"[Locomotion] rescue grip distance={gap:F3} returned={other.transform.position:F3}");
            Assert.That(gap, Is.LessThan(0.21f));
            Assert.That(RescuePhase(other), Is.EqualTo("Free"));
            Assert.That(RescuePhase(_player), Is.EqualTo("Free"));
            Assert.That(other.transform.position.y, Is.EqualTo(_start.y).Within(0.1f));
            Assert.That(other.transform.position.z, Is.LessThan(2.78f));
            Assert.That(Grounded, Is.True);
            Assert.That(grab.GetType().GetProperty("Held").GetValue(grab), Is.Null);
            Move(Vector2.down);
            Jump();
            yield return new WaitForSeconds(0.25f);
            Assert.That(Height, Is.GreaterThan(0.8f));
        }

        static string RescuePhase(GameObject player)
        {
            Component rescue = player.GetComponent("LedgeRescue");
            return rescue.GetType().GetProperty("Phase").GetValue(rescue).ToString();
        }

        static void Help(GameObject player)
        {
            var grab = player.GetComponent("PlayerGrab");
            grab.GetType().GetMethod("Interact").Invoke(grab, null);
        }

        [UnityTest]
        public IEnumerator LedgeBumpWithoutHelpFallsToLowerFloor()
        {
            var other = StartLedgeBump();
            yield return StopAfterContact(other);
            Assert.That(RescuePhase(other), Is.EqualTo("Hanging"));
            yield return new WaitForSeconds(3.1f);
            Assert.That(RescuePhase(other), Is.EqualTo("Free"));
            Assert.That(other.transform.position.y, Is.EqualTo(_start.y - 2f).Within(0.12f));
            Help(_player);
            Assert.That(RescuePhase(_player), Is.EqualTo("Free"));
        }

        [UnityTest]
        public IEnumerator LedgeBumpCanBeCounteredBySteppingBack()
        {
            var other = StartLedgeBump();
            for (int i = 0; i < 50 && RescuePhase(other) == "Free"; i++)
                yield return null;
            Assert.That(RescuePhase(other), Is.EqualTo("Teetering"));
            Move(Vector2.down);
            _movement.GetType().GetMethod("SetWorldMoveInput").Invoke(other.GetComponent("PlayerMovement"),
                new object[] { Vector2.down, false });
            yield return new WaitForSeconds(0.65f);
            Assert.That(RescuePhase(other), Is.EqualTo("Free"));
            Assert.That(other.transform.position.z, Is.LessThan(2.4f));
            Assert.That(other.transform.position.y, Is.EqualTo(_start.y).Within(0.1f));
        }

        [UnityTest]
        public IEnumerator LedgeBumpReleasesCargoOnlyOnSlip()
        {
            var other = StartLedgeBump();
            var holder = other.GetComponent("PlayerGrab");
            var cargo = PickUp(holder);
            for (int i = 0; i < 50 && RescuePhase(other) == "Free"; i++)
                yield return null;
            Move(Vector2.zero);
            Assert.That(RescuePhase(other), Is.EqualTo("Teetering"));
            Assert.That(cargo.GetComponent<Rigidbody>().isKinematic, Is.True);
            yield return new WaitForSeconds(0.9f);
            Assert.That(RescuePhase(other), Is.EqualTo("Hanging"));
            Assert.That(cargo.GetComponent<Rigidbody>().isKinematic, Is.False);
            Assert.That(cargo.GetComponent<Collider>().enabled, Is.True);
            Assert.That(holder.GetType().GetProperty("Held").GetValue(holder), Is.Null);
        }

        [UnityTest]
        public IEnumerator LedgeBumpOnlyFirstHelperCanPull()
        {
            var other = StartLedgeBump();
            yield return StopAfterContact(other);
            var third = SpawnPlayer(_start + new Vector3(1f, 0f, 2.25f), Quaternion.Euler(0, -50, 0));
            yield return new WaitForSeconds(0.15f);
            Help(_player);
            Help(third);
            Assert.That(RescuePhase(_player), Is.EqualTo("Helping"));
            Assert.That(RescuePhase(third), Is.EqualTo("Free"));
            yield return new WaitForSeconds(1f);
            Assert.That(other.transform.position.z, Is.LessThan(2.78f));
            Assert.That(RescuePhase(other), Is.EqualTo("Free"));
        }

        [UnityTest]
        public IEnumerator LedgeBumpEarlyReachCatchesDuringSlip()
        {
            var other = StartLedgeBump();
            for (int i = 0; i < 50 && RescuePhase(other) == "Free"; i++)
                yield return null;
            Move(Vector2.zero);
            yield return new WaitForSeconds(0.45f);
            Assert.That(RescuePhase(other), Is.EqualTo("Slipping"));
            Help(_player);
            yield return new WaitForSeconds(0.5f);
            Assert.That(RescuePhase(other), Is.EqualTo("Climbing"));
            yield return new WaitForSeconds(1f);
            Assert.That(other.transform.position.y, Is.EqualTo(_start.y).Within(0.1f));
        }

        [UnityTest]
        public IEnumerator LedgeBumpRejectsWallAndReleasesWhenHelperLeaves()
        {
            var other = StartLedgeBump();
            yield return StopAfterContact(other);
            var wall = Block("Partition", _start + Vector3.forward * 2.45f, new Vector3(3f, 3f, 0.1f));
            Physics.SyncTransforms();
            Help(_player);
            Assert.That(RescuePhase(other), Is.EqualTo("Hanging"));
            yield return new WaitForSeconds(0.72f);
            Assert.That(RescuePhase(other), Is.EqualTo("Hanging"));
            wall.enabled = false;
            Help(_player);
            Assert.That(RescuePhase(other), Is.EqualTo("Climbing"));
            yield return new WaitForSeconds(0.16f);
            _player.SetActive(false);
            Assert.That(RescuePhase(other), Is.EqualTo("Free"));
            yield return new WaitForSeconds(0.6f);
            Assert.That(other.transform.position.y, Is.EqualTo(_start.y - 2f).Within(0.12f));
        }

        static void MakeHeavy(GameObject player)
        {
            Component rescue = player.GetComponent("LedgeRescue");
            rescue.GetType().GetProperty("IsHeavy").SetValue(rescue, true);
        }

        [UnityTest]
        public IEnumerator LedgeBumpBraceReplantsBothFeetAndFlowsIntoFall()
        {
            var other = StartLedgeBump();
            MakeHeavy(other);
            yield return StopAfterContact(other);
            var left = _animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var right = _animator.GetBoneTransform(HumanBodyBones.RightFoot);
            var head = _animator.GetBoneTransform(HumanBodyBones.Head);
            float ankle = Mathf.Min(left.position.y, right.position.y);
            float leftLift = 0f, rightLift = 0f, support = 0f, headJump = 0f, travel = 0f;
            float supportDrift = 0f;
            var toe = _animator.GetBoneTransform(HumanBodyBones.RightToes);
            float clearance = float.PositiveInfinity, ankleJump = 0f;
            float released = 0f;
            Help(_player);
            for (int i = 0; i < 100; ++i)
            {
                var previous = _player.transform.position;
                var offset = head.position - previous;
                var ankleOffset = right.position - previous;
                float l = left.position.z, r = right.position.z;
                yield return null;
                if (RescuePhase(_player) == "Free")
                {
                    released += Time.deltaTime;
                    if (toe.position.y < 0f)
                        clearance = Mathf.Min(clearance, toe.position.z - 3f);
                    if (released <= 0.46f)
                        ankleJump = Mathf.Max(ankleJump, (right.position - _player.transform.position - ankleOffset).magnitude);
                }
                if (i >= 14 && i < 63)
                {
                    leftLift = Mathf.Max(leftLift, left.position.y - right.position.y);
                    rightLift = Mathf.Max(rightLift, right.position.y - left.position.y);
                    support = Mathf.Max(support, Mathf.Min(left.position.y, right.position.y) - ankle);
                    supportDrift += Mathf.Min(Mathf.Abs(left.position.z - l), Mathf.Abs(right.position.z - r));
                }
                if (i >= 62 && i < 82)
                {
                    headJump = Mathf.Max(headJump, (head.position - _player.transform.position - offset).magnitude);
                    travel = Mathf.Max(travel, _player.transform.position.z - previous.z);
                }
            }
            Debug.Log($"[Locomotion] brace lift={leftLift:F3}/{rightLift:F3} support={support:F3} drift={supportDrift:F3} head={headJump:F3} travel={travel:F3} clearance={clearance:F3} ankle={ankleJump:F3}");
            Assert.That(float.IsInfinity(clearance), Is.False);
            Assert.That(clearance, Is.GreaterThan(0f));
            Assert.That(ankleJump, Is.LessThan(0.22f));
            Assert.That(leftLift, Is.GreaterThan(0.055f));
            Assert.That(rightLift, Is.GreaterThan(0.055f));
            Assert.That(support, Is.LessThan(0.05f));
            Assert.That(supportDrift, Is.LessThan(0.09f));
            Assert.That(headJump, Is.LessThan(0.22f));
            Assert.That(travel, Is.LessThan(0.115f));
            Assert.That(Height, Is.EqualTo(-2f).Within(0.12f));
        }

        [UnityTest]
        public IEnumerator LedgeBumpHeavyPullsIdleHelperOverAndBothRegainControl()
        {
            var other = StartLedgeBump();
            MakeHeavy(other);
            yield return StopAfterContact(other);
            Help(_player);
            Assert.That(RescuePhase(_player), Is.EqualTo("Bracing"));
            Assert.That(RescuePhase(other), Is.EqualTo("Straining"));
            yield return new WaitForSeconds(0.3f);
            float start = _player.transform.position.z;
            yield return new WaitForSeconds(0.8f);
            Assert.That(_player.transform.position.z, Is.GreaterThan(start + 0.1f));
            Assert.That(Height, Is.EqualTo(0f).Within(0.12f));
            yield return new WaitForSeconds(1.3f);
            foreach (var actor in new[] { _player, other })
            {
                Assert.That(RescuePhase(actor), Is.EqualTo("Free"));
                Assert.That(actor.transform.position.z, Is.GreaterThan(3.28f));
                Assert.That(actor.transform.position.y, Is.EqualTo(_start.y - 2f).Within(0.12f));
            }
            Assert.That(Vector3.Distance(_player.transform.position, other.transform.position), Is.GreaterThan(0.5f));
            Jump();
            _movement.GetType().GetMethod("TryJump").Invoke(other.GetComponent("PlayerMovement"), null);
            yield return new WaitForSeconds(0.25f);
            Assert.That(Height, Is.GreaterThan(-1.25f));
            Assert.That(other.transform.position.y, Is.GreaterThan(_start.y - 1.25f));
        }

        [UnityTest]
        public IEnumerator LedgeBumpHeavyCanBePulledBySteppingInland()
        {
            var other = StartLedgeBump();
            MakeHeavy(other);
            yield return StopAfterContact(other);
            Help(_player);
            yield return new WaitForSeconds(0.64f);
            Move(Vector2.down);
            yield return new WaitForSeconds(0.39f);
            Assert.That(RescuePhase(_player), Is.EqualTo("Helping"));
            Assert.That(RescuePhase(other), Is.EqualTo("Climbing"));
            Move(Vector2.zero);
            yield return new WaitForSeconds(0.9f);
            foreach (var actor in new[] { _player, other })
            {
                Assert.That(RescuePhase(actor), Is.EqualTo("Free"));
                Assert.That(actor.transform.position.y, Is.EqualTo(_start.y).Within(0.12f));
                Assert.That(actor.transform.position.z, Is.LessThan(2.78f));
            }
        }

        [UnityTest]
        public IEnumerator LedgeBumpHeavyRejectsTapAndSidewaysMovement()
        {
            var other = StartLedgeBump();
            MakeHeavy(other);
            yield return StopAfterContact(other);
            Help(_player);
            yield return new WaitForSeconds(0.32f);
            Move(Vector2.down);
            yield return new WaitForSeconds(0.14f);
            Move(Vector2.right);
            yield return new WaitForSeconds(0.6f);
            Assert.That(RescuePhase(_player), Is.EqualTo("Bracing"));
            Move(Vector2.zero);
            yield return new WaitForSeconds(1.4f);
            Assert.That(Height, Is.EqualTo(-2f).Within(0.12f));
        }

        [UnityTest]
        public IEnumerator LedgeBumpHeavyHelperSupportsEqualWeight()
        {
            var other = StartLedgeBump();
            MakeHeavy(_player);
            MakeHeavy(other);
            yield return StopAfterContact(other);
            Help(_player);
            Assert.That(RescuePhase(_player), Is.EqualTo("Helping"));
            yield return new WaitForSeconds(1f);
            Assert.That(other.transform.position.y, Is.EqualTo(_start.y).Within(0.12f));
            Assert.That(RescuePhase(other), Is.EqualTo("Free"));
        }

        [UnityTest]
        public IEnumerator LedgeBumpHeavyDisconnectReleasesHelperWithoutDelayedFall()
        {
            var other = StartLedgeBump();
            MakeHeavy(other);
            yield return StopAfterContact(other);
            Help(_player);
            yield return new WaitForSeconds(0.8f);
            other.SetActive(false);
            Assert.That(RescuePhase(_player), Is.EqualTo("Free"));
            Move(Vector2.down);
            yield return new WaitForSeconds(1.1f);
            Assert.That(_player.transform.position.z, Is.LessThan(1f));
            Assert.That(Grounded, Is.True);
            Assert.That(Height, Is.EqualTo(0f).Within(0.1f));
        }

        void SetEdge(float end)
        {
            _floor.transform.position = new Vector3(_start.x, -0.5f, end - 15f);
            Physics.SyncTransforms();
        }

        void SetSlope(float degrees)
        {
            var rotation = Quaternion.Euler(degrees, 0f, 0f);
            _floor.transform.SetPositionAndRotation(new Vector3(_start.x, 0f, 0f) -
                rotation * Vector3.up * 0.5f, rotation);
            Physics.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator LedgeBrakeBalancesThenReleasesOnRetreat()
        {
            SetEdge(2f);
            Move(Vector2.up);
            for (int i = 0; i < 40 && _player.transform.position.z < 1.73f; i++)
                yield return null;
            float brake = _player.transform.position.z;
            Move(Vector2.zero);
            float span = 0f;
            for (int i = 0; i < 40; i++)
            {
                yield return null;
                span = Mathf.Max(span, HandSpan);
            }
            float stop = _player.transform.position.z;
            Debug.Log($"[Locomotion] ledge brake={brake:F3} stop={stop:F3} span={span:F3} held={HandSpan:F3}");
            Assert.That(stop, Is.InRange(brake, 1.98f));
            Assert.That(Grounded, Is.True);
            Assert.That(span, Is.GreaterThan(1.15f));
            Assert.That(HandSpan, Is.GreaterThan(0.95f));
            Move(Vector2.down);
            yield return new WaitForSeconds(0.35f);
            Move(Vector2.zero);
            yield return new WaitForSeconds(0.6f);
            Assert.That(_player.transform.position.z, Is.LessThan(stop - 0.8f));
            Assert.That(HandSpan, Is.LessThan(0.65f));
        }

        [UnityTest]
        public IEnumerator DownhillSprintMaintainsSupportAndStops()
        {
            SetSlope(30f);
            yield return new WaitForSeconds(0.3f);
            Move(Vector2.up, true);
            int airborne = 0;
            float span = 0f;
            for (int i = 0; i < 45; i++)
            {
                yield return null;
                if (!Grounded)
                    airborne++;
                if (i > 20)
                    span = Mathf.Max(span, HandSpan);
            }
            float brake = _player.transform.position.z;
            Move(Vector2.zero);
            yield return new WaitForSeconds(0.6f);
            float stop = _player.transform.position.z;
            yield return new WaitForSeconds(0.5f);
            Debug.Log($"[Locomotion] slope air={airborne} travel={brake:F3} coast={stop-brake:F3} span={span:F3} drift={_player.transform.position.z-stop:F3}");
            Assert.That(airborne, Is.Zero);
            Assert.That(brake, Is.GreaterThan(4f));
            Assert.That(span, Is.GreaterThan(1f));
            Assert.That(stop - brake, Is.InRange(0.9f, 1.45f));
            Assert.That(_player.transform.position.z, Is.EqualTo(stop).Within(0.02f));
        }

        [UnityTest]
        public IEnumerator FastFramesPreserveUphillSpeed()
        {
            SetSlope(-14f);
            yield return new WaitForSeconds(0.25f);
            Move(Vector2.up, true);
            yield return new WaitForSeconds(0.5f);
            float start = _player.transform.position.z;
            Time.captureDeltaTime = 0.002f;
            int airborne = 0;
            int sides = 0;
            for (int i = 0; i < 100; i++)
            {
                yield return null;
                if ((_player.GetComponent<CharacterController>().collisionFlags & CollisionFlags.Sides) != 0)
                    sides++;
                if (!Grounded)
                    airborne++;
            }
            float travel = _player.transform.position.z - start;
            Debug.Log($"[Locomotion] uphill initial={start:F3} fast frames travel={travel:F3} air={airborne} side flags={sides}");
            Assert.That(travel, Is.InRange(1.15f, 1.5f));
            Assert.That(airborne, Is.Zero);
        }

        [UnityTest]
        public IEnumerator CrossSlopePlantsFeetAtDifferentHeights()
        {
            var rotation = Quaternion.Euler(0f, 0f, 22f);
            _floor.transform.SetPositionAndRotation(new Vector3(_start.x, 0f, 0f) -
                rotation * Vector3.up * 0.5f, rotation);
            Physics.SyncTransforms();
            yield return new WaitForSeconds(0.65f);
            Vector3 left = _animator.GetBoneTransform(HumanBodyBones.LeftFoot).position;
            Vector3 right = _animator.GetBoneTransform(HumanBodyBones.RightFoot).position;
            float rise = (right.x - left.x) * Mathf.Tan(22f * Mathf.Deg2Rad);
            Debug.Log($"[Locomotion] cross slope rise={rise:F3} ankle delta={right.y-left.y:F3}");
            Assert.That(rise, Is.GreaterThan(0.04f));
            Assert.That(right.y - left.y, Is.EqualTo(rise).Within(0.04f));
            Assert.That(Grounded, Is.True);
            Assert.That(_player.transform.position.x, Is.EqualTo(_start.x).Within(0.02f));
        }

        [UnityTest]
        public IEnumerator SprintOverRampCrestKeepsFooting()
        {
            SetSlope(30f);
            Block("Approach", new Vector3(_start.x, -0.5f, -5f), new Vector3(8f, 1f, 10f));
            // Only the downhill half of the incline extends past the flat approach.
            _floor.transform.position += _floor.transform.forward * 15f;
            _movement.GetType().GetMethod("ResetState").Invoke(_movement, new object[]
                { _start + Vector3.back * 3f, Quaternion.identity, true, null });
            Physics.SyncTransforms();
            Move(Vector2.up, true);
            int airborne = 0;
            for (int i = 0; i < 50; i++)
            {
                yield return null;
                if (!Grounded)
                    airborne++;
            }
            Debug.Log($"[Locomotion] crest air={airborne} exit={_player.transform.position.z:F3}");
            Assert.That(_player.transform.position.z, Is.GreaterThan(2f));
            Assert.That(airborne, Is.Zero);
        }

        [UnityTest]
        public IEnumerator SprintPastLedgeCanStillJump()
        {
            SetEdge(2f);
            Move(Vector2.up, true);
            for (int i = 0; i < 40 && Grounded; i++)
                yield return null;
            Assert.That(Grounded, Is.False);
            Assert.That(_player.transform.position.z, Is.GreaterThan(2f));
            Assert.That(_player.GetComponent<CharacterController>().velocity.z, Is.GreaterThan(6.5f));
            yield return null;
            Jump();
            yield return new WaitForSeconds(0.3f);
            Assert.That(Height, Is.GreaterThan(0.9f));
        }

        [UnityTest]
        public IEnumerator LedgeWithPropKeepsGripAndAllowsWalkingOff()
        {
            SetEdge(2f);
            var grab = _player.GetComponent("PlayerGrab");
            var prop = PickUp(grab);
            Move(Vector2.up);
            for (int i = 0; i < 40 && _player.transform.position.z < 1.73f; i++)
                yield return null;
            Move(Vector2.zero);
            yield return new WaitForSeconds(0.5f);
            Assert.That(Grounded, Is.True);
            Assert.That(HandSpan, Is.LessThan(0.95f));
            Assert.That(grab.GetType().GetProperty("Held").GetValue(grab), Is.SameAs(prop.GetComponent("Grabbable")));
            Move(Vector2.up);
            yield return new WaitForSeconds(0.45f);
            Assert.That(Grounded, Is.False);
            Assert.That(Height, Is.LessThan(-0.4f));
            Assert.That(prop.GetComponent<Rigidbody>().isKinematic, Is.True);
        }

        [UnityTest]
        public IEnumerator WallAtPlatformBoundaryIsNotAnOpenLedge()
        {
            SetEdge(0.4f);
            Block("Barrier", new Vector3(_start.x, 1f, 0.45f), new Vector3(6f, 2f, 0.1f));
            yield return new WaitForSeconds(0.4f);
            Assert.That(HandSpan, Is.LessThan(0.65f));
        }

        [UnityTest]
        public IEnumerator ShallowStepDoesNotTriggerEdgePose()
        {
            SetEdge(0.25f);
            Block("Step", new Vector3(_start.x, -0.7f, 2.25f), new Vector3(6f, 1f, 4f));
            yield return new WaitForSeconds(0.4f);
            Assert.That(HandSpan, Is.LessThan(0.65f));
        }

        [UnityTest]
        public IEnumerator EdgeJumpPreservesMomentumAndConsumesGraceOnce()
        {
            Move(Vector2.up * 0.5f);
            yield return new WaitForSeconds(0.35f);
            Assert.That(_player.GetComponent<CharacterController>().velocity.z, Is.EqualTo(2f).Within(0.05f));
            _floor.enabled = false;
            yield return null;
            yield return null;
            Assert.That(Grounded, Is.False);
            Move(Vector2.zero);
            Jump();
            yield return null;
            float launch = Height;
            Jump();
            yield return new WaitForSeconds(0.25f);
            Assert.That(Height - launch, Is.InRange(0.8f, 1.15f));
            Assert.That(_player.GetComponent<CharacterController>().velocity.z, Is.GreaterThan(1.3f));
            yield return new WaitForSeconds(0.5f);
            Jump();
            yield return null;
            Assert.That(_player.GetComponent<CharacterController>().velocity.y, Is.LessThan(0f));
        }

        [UnityTest]
        public IEnumerator PartialRagdollFollowsTheSameFallAsTheUnmodifiedRig() => CompareFall(0.02f);

        [UnityTest]
        public IEnumerator PartialRagdollStaysBoundedOnSlowFrames() => CompareFall(0.04f);

        IEnumerator CompareFall(float frame)
        {
            Time.captureDeltaTime = frame;
            Vector3 start = _start + new Vector3(-3.14f, 2.7f, 0f);
            Vector3 separation = Vector3.right * 6.28f;
            var live = SpawnPlayer(start, Quaternion.identity);
            var reference = SpawnPlayer(start + separation, Quaternion.identity);
            var a = live.GetComponentInChildren<Animator>();
            var b = reference.GetComponentInChildren<Animator>();
            var settings = new SerializedObject(b.GetComponent("LocomotionBalance"));
            settings.FindProperty("inertiaWeight").floatValue = 0f;
            settings.ApplyModifiedPropertiesWithoutUndo();
            float Angle(HumanBodyBones id) => Quaternion.Angle(
                a.GetBoneTransform(id).localRotation, b.GetBoneTransform(id).localRotation);
            var hand = a.GetBoneTransform(HumanBodyBones.LeftHand);
            var elbow = a.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            var referenceHand = b.GetBoneTransform(HumanBodyBones.LeftHand);
            var referenceElbow = b.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            float arm = 0f, shin = 0f, spine = 0f, neck = 0f, landing = 0f;
            for (float time = 0f; time < 1.4f; time += frame)
            {
                yield return null;
                Assert.That(Vector3.Distance(live.transform.position + separation, reference.transform.position),
                    Is.LessThan(0.002f));
                // Humanoid retargeting stretches both arms during the IK pass.
                float length = Vector3.Distance(referenceElbow.position, referenceHand.position);
                Assert.That(Vector3.Distance(elbow.position, hand.position), Is.EqualTo(length).Within(0.002f));
                Assert.That(live.GetComponent<CharacterController>().enabled && a.enabled, Is.True);
                Assert.That(elbow.GetComponent<Rigidbody>().isKinematic, Is.True);
                Assert.That(elbow.GetComponent<Collider>().enabled, Is.False);
                arm = Mathf.Max(arm, Angle(HumanBodyBones.LeftLowerArm));
                shin = Mathf.Max(shin, Angle(HumanBodyBones.LeftLowerLeg));
                spine = Mathf.Max(spine, Angle(HumanBodyBones.Spine));
                neck = Mathf.Max(neck, Angle(HumanBodyBones.Neck));
                if (a.GetBool("IsGrounded") && time > 0.1f)
                    landing = Mathf.Max(landing, Angle(HumanBodyBones.LeftLowerArm));
            }
            Debug.Log($"[Locomotion] partial dt={frame:F3} elbow={arm:F1} shin={shin:F1} spine={spine:F1} neck={neck:F1} landing={landing:F1}");
            Assert.That(arm, Is.InRange(5f, 43.1f));
            Assert.That(shin, Is.InRange(2f, 32.1f));
            Assert.That(spine, Is.InRange(2f, 31.1f));
            Assert.That(neck, Is.InRange(1f, 17.1f));
            Assert.That(landing, Is.GreaterThan(2f));
            Assert.That(Angle(HumanBodyBones.LeftLowerArm), Is.LessThan(1f));
            Assert.That(Angle(HumanBodyBones.Spine), Is.LessThan(1f));
            Assert.That(live.transform.position.y, Is.EqualTo(_start.y).Within(0.1f));
        }

        [UnityTest]
        public IEnumerator PartialRagdollDeflectsForearmAtStaticWall()
        {
            Vector3 start = _start + new Vector3(-3.14f, 2.7f, 0f);
            var live = SpawnPlayer(start, Quaternion.identity);
            var free = SpawnPlayer(start + Vector3.right * 6.28f, Quaternion.identity);
            const float edge = 0.53f;
            Block("Arm contact", start + Vector3.left * (edge + 0.1f), new Vector3(0.2f, 8f, 4f));
            Physics.SyncTransforms();
            var near = live.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.LeftHand);
            var far = free.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.LeftHand);
            float blocked = 0f, open = 0f;
            for (int i = 0; i < 27; i++)
            {
                yield return null;
                if (i < 15)
                    continue;
                open = Mathf.Max(open, free.transform.position.x - far.position.x);
                blocked = Mathf.Max(blocked, live.transform.position.x - near.position.x);
            }
            Debug.Log($"[Locomotion] partial wall hand={blocked:F3} free={open:F3}");
            Assert.That(open, Is.GreaterThan(edge + 0.03f));
            Assert.That(blocked, Is.LessThan(edge));
            Assert.That(live.transform.position.x, Is.EqualTo(start.x).Within(0.001f));
        }

        [UnityTest]
        public IEnumerator PartialRagdollYieldsToFullRagdollAndRecovery()
        {
            Jump();
            yield return new WaitForSeconds(0.56f);
            Assert.That(Grounded, Is.False);
            var ragdoll = _player.GetComponent("PlayerRagdoll");
            var elbow = _animator.GetBoneTransform(HumanBodyBones.RightLowerArm).GetComponent<Rigidbody>();
            ragdoll.GetType().GetMethod("EnterRagdoll").Invoke(ragdoll, new object[] { null });
            yield return new WaitForSeconds(0.25f);
            Assert.That(_animator.enabled, Is.False);
            Assert.That(elbow.isKinematic, Is.False);
            Assert.That(elbow.GetComponent<Collider>().enabled, Is.True);
            Assert.That(_player.GetComponent<CharacterController>().enabled, Is.False);
            float deadline = Time.time + 12f;
            while (!_player.GetComponent<CharacterController>().enabled && Time.time < deadline)
                yield return null;
            yield return new WaitForSeconds(0.35f);
            Assert.That(_animator.enabled && Grounded, Is.True);
            Assert.That(_player.GetComponent<CharacterController>().enabled, Is.True);
            Assert.That(elbow.isKinematic, Is.True);
            Assert.That(elbow.GetComponent<Collider>().enabled, Is.False);
            Assert.That(HandSpan, Is.LessThan(0.8f));
            Jump();
            yield return new WaitForSeconds(0.2f);
            Assert.That(Grounded, Is.False);
        }

        [UnityTest]
        public IEnumerator PlyukhUsesSharedBonesBlinksAndFollowsJump()
        {
            var skins = _animator.GetComponentsInChildren<SkinnedMeshRenderer>();
            var skin = System.Array.Find(skins, s => s.enabled);
            Assert.That(System.Array.FindAll(skins, s => s.enabled).Length, Is.EqualTo(1));
            Assert.That(skin.sharedMesh.name, Is.EqualTo("Plyukh"));
            Assert.That(skin.sharedMaterial.mainTexture, Is.Not.Null);
            Assert.That(skin.bones.Length, Is.EqualTo(skin.sharedMesh.bindposes.Length));
            foreach (var bone in skin.bones)
                Assert.That(bone != null && bone.IsChildOf(_animator.transform), Is.True);
            Assert.That(skin.rootBone, Is.EqualTo(_animator.GetBoneTransform(HumanBodyBones.Hips)));
            int blink = skin.sharedMesh.GetBlendShapeIndex("Blink");
            Assert.That(blink, Is.GreaterThanOrEqualTo(0));
            var baked = new Mesh();
            try
            {
                Bounds Pose()
                {
                    // Account for the imported renderer scale when converting back to world space.
                    skin.BakeMesh(baked, true);
                    var vertices = baked.vertices;
                    var bounds = new Bounds(skin.transform.TransformPoint(vertices[0]), Vector3.zero);
                    foreach (var point in vertices)
                        bounds.Encapsulate(skin.transform.TransformPoint(point));
                    return bounds;
                }
                var rest = Pose();
                // The new head has no sprout above the crown.
                Assert.That(rest.size.y, Is.InRange(1.83f, 2.06f));
                Assert.That(rest.min.y, Is.InRange(-0.08f, 0.18f));
                Jump();
                yield return new WaitForSeconds(0.3f);
                Assert.That(Pose().center.y, Is.GreaterThan(rest.center.y + 0.6f));
                float peak = 0f;
                for (int i = 0; i < 180 && peak < 80f; i++)
                {
                    peak = Mathf.Max(peak, skin.GetBlendShapeWeight(blink));
                    yield return null;
                }
                Assert.That(peak, Is.GreaterThanOrEqualTo(80f));
                yield return new WaitForSeconds(0.3f);
                Assert.That(skin.GetBlendShapeWeight(blink), Is.LessThan(1f));
                Assert.That(Pose().min.y, Is.EqualTo(rest.min.y).Within(0.06f));
            }
            finally
            {
                Object.Destroy(baked);
            }
        }

        [UnityTest]
        public IEnumerator PlyukhCombinesStatureAndLocalShapesWithoutMovingTheCapsule()
        {
            var skin = System.Array.Find(_animator.GetComponentsInChildren<SkinnedMeshRenderer>(), s => s.enabled);
            var look = _animator.GetComponent("PlyukhAppearance");
            Assert.That(look, Is.Not.Null);
            var apply = look.GetType().GetMethod("Apply");
            var capsule = _player.GetComponent<CharacterController>();
            var startBounds = capsule.bounds;
            var foot = _animator.transform.position;
            var mesh = new Mesh();
            try
            {
                Vector3[] Pose(float height, float left, float right, float girth, float fan)
                {
                    apply.Invoke(look, new object[] {height, left, right, girth, fan});
                    skin.BakeMesh(mesh, true);
                    return System.Array.ConvertAll(mesh.vertices, v => skin.transform.TransformPoint(v) - foot);
                }
                var baseline = Pose(1, 0, 0, 0, 0);
                var leftOnly = Pose(1, 1, 0, 0, 0);
                var rightOnly = Pose(1, 0, 1, 0, 0);
                var belly = Pose(1, 0, 0, 1, 0);
                var gills = Pose(1, 0, 0, 0, 1);
                var changed = Pose(1, 1, 1, 1, 1);
                var small = Pose(0.8f, 1, 1, 1, 1);
                Assert.That(capsule.bounds, Is.EqualTo(startBounds));
                var large = Pose(1.25f, 1, 1, 1, 1);
                Assert.That(capsule.bounds, Is.EqualTo(startBounds));
                var restored = Pose(1, 0, 0, 0, 0);
                float l = 0f, r = 0f, width = 0f, fan = 0f, error = 0f;
                for (int i = 0; i < baseline.Length; i++)
                {
                    var dl = leftOnly[i] - baseline[i];
                    var dr = rightOnly[i] - baseline[i];
                    l = Mathf.Max(l, dl.magnitude);
                    r = Mathf.Max(r, dr.magnitude);
                    var db = belly[i] - baseline[i];
                    var dg = gills[i] - baseline[i];
                    width = Mathf.Max(width, db.magnitude);
                    fan = Mathf.Max(fan, dg.magnitude);
                    error = Mathf.Max(error, (changed[i] - baseline[i] - dl - dr - db - dg).magnitude);
                    error = Mathf.Max(error, Mathf.Min(dl.magnitude, dr.magnitude));
                    error = Mathf.Max(error, (large[i] - 1.25f * changed[i]).magnitude);
                    error = Mathf.Max(error, (small[i] - 0.8f * changed[i]).magnitude);
                    error = Mathf.Max(error, (restored[i] - baseline[i]).magnitude);
                }
                Assert.That(Mathf.Min(l, r, width, fan), Is.GreaterThan(0.035f));
                Assert.That(error, Is.LessThan(0.002f));
                Assert.That(capsule.bounds, Is.EqualTo(startBounds));
            }
            finally
            {
                Object.Destroy(mesh);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator JumpExtendsFeetBeforeLandingAndSettlesOnBothFeet()
        {
            Transform left = _animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            Transform right = _animator.GetBoneTransform(HumanBodyBones.RightFoot);
            Transform hips = _animator.GetBoneTransform(HumanBodyBones.Hips);
            float rest = hips.position.y;
            float ankle = Mathf.Min(left.position.y, right.position.y);
            Jump();
            yield return new WaitForSeconds(0.5f);
            Assert.That(Grounded, Is.False);
            float extension = 0f;
            for (int i = 0; i < 20 && !Grounded; i++)
            {
                extension = Mathf.Max(extension, hips.position.y - Mathf.Max(left.position.y, right.position.y));
                yield return null;
            }
            Assert.That(Grounded, Is.True);
            float dip = 0f;
            for (int i = 0; i < 12; i++)
            {
                yield return null;
                dip = Mathf.Max(dip, rest - hips.position.y);
            }
            yield return new WaitForSeconds(0.45f);
            Debug.Log($"[Locomotion] jump extension={extension:F3} landing dip={dip:F3}");
            Assert.That(extension, Is.GreaterThan(0.62f));
            Assert.That(dip, Is.GreaterThan(0.065f));
            Assert.That(hips.position.y, Is.EqualTo(rest).Within(0.035f));
            Assert.That(left.position.y, Is.EqualTo(ankle).Within(0.04f));
            Assert.That(right.position.y, Is.EqualTo(ankle).Within(0.04f));
        }

        [UnityTest]
        public IEnumerator JumpLeavesGroundImmediatelyAndBuffersOnlyTheLandingPress()
        {
            Jump();
            yield return null;
            bool groundedAfterLaunch = Grounded;
            Jump();
            float peak = Height;
            for (int i = 0; i < 50 && (i < 5 || !Grounded); i++)
            {
                yield return null;
                peak = Mathf.Max(Height, peak);
                if (peak > 1f && Height < 0.4f)
                    break;
            }
            bool earlyLanding = Grounded;
            Jump();
            float low = Height;
            for (int i = 0; i < 15; i++)
            {
                yield return null;
                low = Mathf.Min(low, Height);
            }
            Debug.Log($"[Locomotion] launchGrounded={groundedAfterLaunch} peak={peak:F3} low={low:F3} second={Height:F3}");
            Assert.That(groundedAfterLaunch, Is.False);
            Assert.That(peak, Is.EqualTo(1.2f).Within(0.04f));
            Assert.That(earlyLanding, Is.False);
            Assert.That(low, Is.LessThan(0.04f));
            Assert.That(Height, Is.GreaterThan(0.8f));
            yield return new WaitForSeconds(0.7f);
            Assert.That(Grounded, Is.True);
            Assert.That(Height, Is.EqualTo(0f).Within(0.02f));
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = _originalStep;
            if (_scene.IsValid() && _scene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(_scene);
        }
    }
}
#endif
