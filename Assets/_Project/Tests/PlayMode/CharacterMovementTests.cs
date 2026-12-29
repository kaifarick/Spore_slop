#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using SporeSlop.Genetics;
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
        AudioSource Speaker(string part) => _animator.transform.Find("Plyukh " + part).GetComponent<AudioSource>();
        float Height => _player.transform.position.y - _start.y;
        float HandSpan => Vector3.Distance(_animator.GetBoneTransform(HumanBodyBones.LeftHand).position,
            _animator.GetBoneTransform(HumanBodyBones.RightHand).position);

        [UnityTest]
        public IEnumerator PlyukhWeightSprintStopPlantsOnePawThenGathersTheOther()
        {
            UseForm("soft-plyukh", 0);
            Move(Vector2.up, true);
            yield return new WaitForSeconds(.7f);
            Move(Vector2.zero);
            yield return new WaitForSeconds(.28f);
            var left = Displayed(HumanBodyBones.LeftFoot);
            var right = Displayed(HumanBodyBones.RightFoot);
            var lead = left.position.z > right.position.z ? left : right;
            var free = lead == left ? right : left;
            Vector3 contact = lead.position;
            Assert.That(contact.z - free.position.z, Is.GreaterThan(.26f));
            yield return new WaitForSeconds(.04f);
            Assert.That(Vector3.Distance(contact, lead.position), Is.LessThan(.06f));
            Assert.That(free.position.y - lead.position.y, Is.GreaterThan(.025f));
            yield return new WaitForSeconds(.35f);
            Assert.That(Mathf.Abs(left.position.z - right.position.z), Is.LessThan(.13f));
        }

        [UnityTest]
        public IEnumerator PlyukhWeightSprintPivotClearsTheFreePawAndCanJumpMidStep()
        {
            Move(Vector2.up, true);
            yield return new WaitForSeconds(.7f);
            Move(Vector2.down, true);
            var left = _animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var right = _animator.GetBoneTransform(HumanBodyBones.RightFoot);
            float lift = 0f;
            for (int i = 0; i < 16; i++)
            {
                yield return null;
                if (_animator.transform.forward.z < -.55f)
                {
                    Assert.That(Mathf.Min(left.position.y, right.position.y), Is.LessThan(.15f));
                    lift = Mathf.Max(lift, Mathf.Abs(left.position.y - right.position.y));
                }
            }
            Assert.That(lift, Is.GreaterThan(.12f));
            Jump();
            yield return null;
            Assert.That(Grounded, Is.False);
            Assert.That(Height, Is.GreaterThan(.06f));
        }

        [UnityTest]
        public IEnumerator PlyukhWeightRunningTouchdownKeepsTheTrailingPawInTheAir([ValueSource(nameof(ClayForms))] string model)
        {
            UseForm(model, 0);
            Move(Vector2.up, true);
            yield return new WaitForSeconds(.6f);
            Jump();
            yield return new WaitForSeconds(.55f);
            for (int i = 0; i < 12 && !Grounded; i++)
                yield return null;
            Assert.That(Grounded, Is.True);
            yield return null;
            var left = Displayed(HumanBodyBones.LeftFoot);
            var right = Displayed(HumanBodyBones.RightFoot);
            Vector3 plant = left.position;
            Assert.That(left.position.z - right.position.z, Is.GreaterThan(.4f));
            for (int i = 0; i < 3; i++)
            {
                yield return null;
                Assert.That(right.position.y - left.position.y, Is.GreaterThan(.08f));
                Assert.That(Mathf.Abs(left.position.z - plant.z), Is.LessThan(.1f));
            }
            yield return new WaitForSeconds(.09f);
            Assert.That(right.position.z, Is.GreaterThan(left.position.z));
        }

        [UnityTest]
        public IEnumerator PlyukhWeightHeavyThrowLeansFartherAndTheHandsReleaseInSequence()
        {
            var other = SpawnPlayer(_start + Vector3.right * 4f, Quaternion.identity);
            yield return new WaitForSeconds(.2f);
            var light = _player.GetComponent("PlayerGrab");
            var heavy = other.GetComponent("PlayerGrab");
            var a = PickUp(light, -.78f, .25f).GetComponent<Rigidbody>();
            var b = PickUp(heavy, -.78f, 4f).GetComponent<Rigidbody>();
            yield return new WaitForSeconds(.7f);
            light.GetType().GetMethod("Throw").Invoke(light, null);
            heavy.GetType().GetMethod("Throw").Invoke(heavy, null);
            Assert.That(a.isKinematic || b.isKinematic, Is.False);
            yield return new WaitForSeconds(.16f);
            Assert.That(a.linearVelocity.z, Is.EqualTo(b.linearVelocity.z).Within(.05f));
            var rig = other.GetComponentInChildren<Animator>();
            float chest = rig.GetBoneTransform(HumanBodyBones.UpperChest).position.z;
            Assert.That(chest - _animator.GetBoneTransform(HumanBodyBones.UpperChest).position.z, Is.GreaterThan(.04f));
            yield return new WaitForSeconds(.06f);
            float separation = rig.GetBoneTransform(HumanBodyBones.LeftHand).position.y
                             - rig.GetBoneTransform(HumanBodyBones.RightHand).position.y;
            Assert.That(Mathf.Abs(separation), Is.GreaterThan(.09f));
            yield return new WaitForSeconds(.26f);
            Assert.That(rig.GetLayerWeight(rig.GetLayerIndex("UpperBody")), Is.Zero);
        }

        [UnityTest]
        public IEnumerator PlyukhWeightDeepDropReachesTheFloorAndReleasesTheHand([ValueSource(nameof(ClayForms))] string model)
        {
            UseForm(model, 0);
            yield return null;
            var hand = Displayed(HumanBodyBones.RightHand);
            _player.transform.position += Vector3.up * 2.5f;
            Physics.SyncTransforms();
            float lowest = float.PositiveInfinity;
            for (int i = 0; i < 38; i++)
            {
                yield return null;
                if (Grounded)
                    lowest = Mathf.Min(lowest, hand.position.y);
            }
            Assert.That(lowest, Is.InRange(.135f, .265f), "Wrist height leaves room for the fingers");
            yield return new WaitForSeconds(.45f);
            Assert.That(hand.position.y, Is.GreaterThan(.65f));
            Assert.That(_animator.enabled && Grounded, Is.True);
        }

        [UnityTest]
        public IEnumerator PlyukhWeightDropWithCargoKeepsTheGripAndHardFallStillRagdolls()
        {
            var grab = _player.GetComponent("PlayerGrab");
            var prop = PickUp(grab);
            yield return new WaitForSeconds(.55f);
            _player.transform.position += Vector3.up * 2.5f;
            Physics.SyncTransforms();
            var hand = _animator.GetBoneTransform(HumanBodyBones.RightHand);
            for (int i = 0; i < 38; i++)
            {
                yield return null;
                Assert.That(hand.position.y, Is.GreaterThan(.65f));
            }
            Assert.That(Grounded && prop.GetComponent<Rigidbody>().isKinematic, Is.True);
            grab.GetType().GetMethod("ForceRelease").Invoke(grab, null);
            _player.transform.position += Vector3.up * 5f + Vector3.right * 3f;
            Physics.SyncTransforms();
            yield return new WaitForSeconds(.85f);
            var ragdoll = _player.GetComponent("PlayerRagdoll");
            Assert.That((bool)ragdoll.GetType().GetProperty("IsRagdolled").GetValue(ragdoll), Is.True);
        }

        [UnityTest]
        public IEnumerator PlyukhWeightSprintThrowClearsItsOwnerBeforeTheNextPhysicsTick()
        {
            // Several controller moves can run before the first simulation of the released body.
            Time.captureDeltaTime = 1f / 120f;
            var grab = _player.GetComponent("PlayerGrab");
            var prop = PickUp(grab);
            Move(Vector2.up, true);
            yield return new WaitForSeconds(.65f);
            var controller = _player.GetComponent<CharacterController>();
            var box = prop.GetComponent<Collider>();
            float start = _player.transform.position.z;
            grab.GetType().GetMethod("Throw").Invoke(grab, null);
            Assert.That(box.enabled && !prop.GetComponent<Rigidbody>().isKinematic, Is.True);
            float overlap = controller.bounds.max.z - box.bounds.min.z;
            float speed = (float)_movement.GetType().GetProperty("SprintSpeed").GetValue(_movement);
            for (int i = 1; i <= 30; i++)
            {
                yield return null;
                float distance = _player.transform.position.z - start;
                Assert.That(distance, Is.EqualTo(speed * i * Time.captureDeltaTime).Within(.02f),
                    $"Release overlap {overlap:F3} m, frame {i}, prop lead {prop.transform.position.z - _player.transform.position.z:F3} m");
            }
            Assert.That(Physics.GetIgnoreCollision(controller, box), Is.False);
        }

        [UnityTest]
        public IEnumerator PlyukhWeightInterruptedThrowRestoresTheLaunchPair()
        {
            var grab = _player.GetComponent("PlayerGrab");
            var prop = PickUp(grab);
            var controller = _player.GetComponent<CharacterController>();
            var box = prop.GetComponent<Collider>();
            grab.GetType().GetMethod("Throw").Invoke(grab, null);
            Assert.That(Physics.GetIgnoreCollision(controller, box), Is.True);
            ((Behaviour)prop.GetComponent("Grabbable")).enabled = false;
            Assert.That(Physics.GetIgnoreCollision(controller, box), Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator FlatSprintStopsAtTheSameDistanceAcrossFrameRates()
        {
            foreach (float step in new[] { 0.01f, 0.02f, 0.04f })
            {
                Time.captureDeltaTime = step;
                var runner = SpawnPlayer(_start + Vector3.right * (step * 150f), Quaternion.identity);
                var motor = runner.GetComponent("PlayerMovement");
                var input = motor.GetType().GetMethod("SetWorldMoveInput");
                input.Invoke(motor, new object[] { Vector2.up, true });
                yield return new WaitForSeconds(0.65f);
                float start = runner.transform.position.z;
                input.Invoke(motor, new object[] { Vector2.zero, false });
                yield return new WaitForSeconds(0.45f);
                float distance = runner.transform.position.z - start;
                Debug.Log($"[Locomotion] dt={step:F3} sprint stop={distance:F3}");
                Assert.That(distance, Is.EqualTo(7f * 7f / (2f * 27f)).Within(0.015f));
            }
        }

        [UnityTest]
        public IEnumerator StrideMatchesTravelAndStature()
        {
            var look = _animator.GetComponent("PlyukhAppearance");
            var apply = look.GetType().GetMethod("Apply");
            float previous = 0f;
            foreach (var sample in new[] { (0.175f, 1f), (1f, 1.25f), (1f, 1f), (1f, 0.8f) })
            {
                var (input, size) = sample;
                apply.Invoke(look, new object[] { size, 0f, 0f, 0f, 0f });
                Move(Vector2.up * input);
                yield return new WaitForSeconds(0.25f);
                float start = _animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
                float z = _player.transform.position.z;
                for (int i = 0; i < 30; i++)
                    yield return null;
                float rate = 2f * (_animator.GetCurrentAnimatorStateInfo(0).normalizedTime - start) / 0.6f;
                Debug.Log($"[Locomotion] input={input:F3} stature={size:F2} steps/s={rate:F2}");
                Assert.That(_player.transform.position.z - z, Is.EqualTo(4f * input * 0.6f).Within(0.02f));
                Assert.That(rate, Is.GreaterThan(previous + 0.2f));
                if (input < 1f)
                    Assert.That(rate, Is.InRange(1.4f, 2.2f));
                else if (size == 1f)
                    Assert.That(rate, Is.InRange(3f, 3.8f));
                previous = rate;
            }
        }

        [UnityTest]
        public IEnumerator EmptyInteractLeavesTheWalkingPoseAlone()
        {
            var grab = _player.GetComponent("PlayerGrab");
            var interact = grab.GetType().GetMethod("Interact");
            int layer = _animator.GetLayerIndex("UpperBody");
            for (int i = 0; i < 95; i++)
            {
                if (i == 15)
                    Move(Vector2.up);
                if (i == 0 || i == 35 || i == 47)
                    interact.Invoke(grab, null);
                yield return null;
                Assert.That(_animator.GetBool("IsHolding"), Is.False);
                Assert.That(_animator.GetLayerWeight(layer), Is.Zero);
            }
            Assert.That(_player.transform.position.z - _start.z, Is.GreaterThan(5f));
        }

        [UnityTest]
        public IEnumerator OnlyAVisiblePasserGetsTheReadyGesture()
        {
            var grab = _player.GetComponent("PlayerGrab");
            var interact = grab.GetType().GetMethod("Interact");
            var sender = SpawnPasser();
            var wall = Block("Partition", _start + Vector3.forward * 1.5f, new Vector3(3f, 3f, 0.1f));
            Physics.SyncTransforms();
            interact.Invoke(grab, null);
            yield return new WaitForSeconds(0.16f);
            Assert.That(_animator.GetBool("IsHolding"), Is.False);
            wall.enabled = false;
            interact.Invoke(grab, null);
            yield return new WaitForSeconds(0.16f);
            Assert.That(_animator.GetBool("IsHolding"), Is.True);
            Assert.That(grab.GetType().GetProperty("Held").GetValue(grab), Is.Null);
            yield return new WaitForSeconds(0.7f);
            Assert.That(_animator.GetLayerWeight(_animator.GetLayerIndex("UpperBody")), Is.Zero);
            sender.GetType().GetMethod("Interact").Invoke(sender, null);
            interact.Invoke(grab, null);
            yield return new WaitForSeconds(0.16f);
            Assert.That(_animator.GetBool("IsHolding"), Is.False);
        }

        void UseGrebnik(ushort appearance, ushort inverse = 0, ushort strong = 0) =>
            UseForm("grebnik", appearance, inverse, strong);

        void UseForm(string model, ushort appearance, ushort inverse = 0, ushort strong = 0)
        {
            const System.Reflection.BindingFlags flags =
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/NetworkPlayer.prefab");
            var genes = prefab.GetComponent("NetworkGenes");
            var rules = genes.GetType().GetMethod("CreateRules", flags).Invoke(genes, null);
            var look = _animator.GetComponent("PlyukhAppearance");
            look.GetType().GetMethod("BindForm", flags).Invoke(look, new[] { model, rules });
            look.GetType().GetMethod("Show", flags).Invoke(look, new object[] { rules, new BodyExpression(appearance, inverse, strong), 0f });
        }

        Transform Displayed(HumanBodyBones id)
        {
            var name = _animator.GetBoneTransform(id).name;
            var skin = System.Array.Find(_animator.GetComponentsInChildren<SkinnedMeshRenderer>(),
                s => s.name == "Plyukh Skin");
            return System.Array.Find(skin.bones, bone => bone.name == "Skin " + name || bone.name == name);
        }

        [UnityTest]
        public IEnumerator ProportionsPreserveFootSupportAndHandContactWhileRunningAndThrowing() =>
            CarryWithProportions(0, 0, 1.29f);

        [UnityTest]
        public IEnumerator VariationShortLimbsKeepHeavyPropAndFootContacts() =>
            CarryWithProportions(480, 480, .69f);

        [UnityTest]
        public IEnumerator VariationLongLimbsKeepHeavyPropAndFootContacts() =>
            CarryWithProportions(0, 480, 1.41f);

        IEnumerator CarryWithProportions(ushort inverse, ushort strong, float headScale)
        {
            UseGrebnik(511, inverse, strong);
            yield return null;
            var skin = Displayed(HumanBodyBones.Head);
            Assert.That(skin.localScale.x, Is.EqualTo(headScale).Within(.001f));
            var walk = _player.GetComponent<CharacterController>();
            var dims = (walk.radius, walk.height, walk.center);
            var grab = _player.GetComponent("PlayerGrab");
            var prop = PickUp(grab);
            var mesh = prop.GetComponentInChildren<MeshRenderer>().transform;
            yield return new WaitForSeconds(.52f);
            Move(Vector2.up);
            var wrist = Displayed(HumanBodyBones.RightHand);
            var left = Displayed(HumanBodyBones.LeftHand);
            var ankle = Displayed(HumanBodyBones.LeftFoot);
            var other = Displayed(HumanBodyBones.RightFoot);
            float worst = 0, elbowStep = 0;
            var elbow = Displayed(HumanBodyBones.RightLowerArm);
            var prev = elbow.position - _player.transform.position;
            for (int i = 0; i < 80; i++)
            {
                yield return null;
                Vector3 location = elbow.position - _player.transform.position;
                elbowStep = Mathf.Max(elbowStep, Vector3.Distance(location, prev));
                prev = location;
                foreach (var hand in new[] { left, wrist })
                {
                    var v = Quaternion.Inverse(mesh.rotation) * (hand.position - mesh.position);
                    worst = Mathf.Max(worst, Mathf.Abs((hand == left ? -v.x : v.x) - .3f));
                }
                Assert.That(Vector3.Distance(ankle.position, _animator.GetBoneTransform(HumanBodyBones.LeftFoot).position),
                    Is.LessThan(.002f));
                Assert.That(Vector3.Distance(other.position, _animator.GetBoneTransform(HumanBodyBones.RightFoot).position),
                    Is.LessThan(.002f));
            }
            Debug.Log($"[Proportions] worst grip error={worst:F3} elbow step={elbowStep:F3}");
            Assert.That(worst, Is.LessThan(.08f));
            Assert.That(elbowStep, Is.LessThan(.13f));
            grab.GetType().GetMethod("Throw").Invoke(grab, null);
            yield return new WaitForSeconds(.65f);
            Assert.That(prop.GetComponent<Rigidbody>().isKinematic, Is.False);
            Assert.That((walk.radius, walk.height, walk.center), Is.EqualTo(dims));
            Assert.That(Vector3.Distance(wrist.position, _animator.GetBoneTransform(HumanBodyBones.RightHand).position),
                Is.GreaterThan(.06f));
        }

        [UnityTest]
        public IEnumerator ProportionsSurviveRagdollAndRecoveryWithoutScalingRigidbodies()
        {
            UseGrebnik(480);
            yield return PartialRagdollYieldsToFullRagdollAndRecovery();
            Assert.That(_animator.GetBoneTransform(HumanBodyBones.Head).localScale, Is.EqualTo(Vector3.one));
            Assert.That(Displayed(HumanBodyBones.Head).localScale.y, Is.EqualTo(1.29f).Within(.001f));
            Assert.That(Displayed(HumanBodyBones.LeftLowerArm).GetComponent<Rigidbody>(), Is.Null);
        }

        [UnityTest]
        public IEnumerator ProportionsKeepRescueContactAndDoNotCreateHeavyState()
        {
            UseGrebnik(480);
            yield return RescueAtHeight(1f, 1f);
            var rescue = _player.GetComponent("LedgeRescue");
            Assert.That(rescue.GetType().GetProperty("IsHeavy").GetValue(rescue), Is.False);
        }

        [UnityTest]
        public IEnumerator ProportionsKeepPassContacts()
        {
            UseGrebnik(480);
            yield return Pass(true);
            Assert.That(Vector3.Distance(Displayed(HumanBodyBones.RightHand).position,
                _animator.GetBoneTransform(HumanBodyBones.RightHand).position), Is.LessThan(.002f));
        }

        [UnityTest]
        public IEnumerator ProportionsKeepPickupInterruption()
        {
            UseGrebnik(480);
            yield return InterruptedPickupRestoresTheFreePropAndReleasesTheHands();
            Assert.That(Displayed(HumanBodyBones.LeftUpperArm).localScale.y, Is.EqualTo(1.3f).Within(.003f));
        }

        [UnityTest]
        public IEnumerator ModularGrebnikCatchesPassFromOchre()
        {
            UseGrebnik(0);
            yield return Pass(true);
        }

        [UnityTest]
        public IEnumerator ModularGrebnikKeepsBothHandsOnPropWithTailAndCrest()
        {
            UseGrebnik(17);
            yield return ScaledHandsStayOnThePassPropUntilRelease();
        }

        [UnityTest]
        public IEnumerator ModularGrebnikAndOchreShareTurnJumpAndFootContacts() => CompareTraversal(0);

        static readonly string[] ClayForms = { "soft-plyukh", "longsnout", "stout" };

        [UnityTest]
        public IEnumerator ModularClaySolesMeetTheFloorAfterRebind([ValueSource(nameof(ClayForms))] string model)
        {
            var skin = System.Array.Find(_animator.GetComponentsInChildren<SkinnedMeshRenderer>(),
                s => s.name == "Plyukh Skin");
            var baked = new Mesh();
            try
            {
                // Check the rendered sole. The common ankle bone alone misses differences in foot thickness.
                foreach (ushort mask in new ushort[] { 0, 511 })
                {
                    UseForm(model, mask);
                    yield return new WaitForSeconds(.4f);
                    for (int i = 0; i < 10; ++i)
                    {
                        yield return null;
                        skin.BakeMesh(baked, true);
                        float sole = float.PositiveInfinity;
                        foreach (var vertex in baked.vertices)
                            sole = Mathf.Min(sole, skin.transform.TransformPoint(vertex).y);
                        Assert.That(sole - _floor.bounds.max.y, Is.InRange(-.025f, .025f), $"{model}, mask {mask}");
                    }
                    Assert.That(_player.transform.position.y, Is.EqualTo(_start.y).Within(.002f));
                }
            }
            finally
            {
                Object.Destroy(baked);
            }
        }

        [UnityTest]
        public IEnumerator StoutClearsItsBellyAndStillGripsWithBothHands()
        {
            UseForm("stout", 8); // Round belly by itself, without the wider power-arm stance.
            var skin = System.Array.Find(_animator.GetComponentsInChildren<SkinnedMeshRenderer>(),
                s => s.name == "Plyukh Skin");
            Assert.That(skin.GetBlendShapeWeight(skin.sharedMesh.GetBlendShapeIndex("Girth")), Is.GreaterThan(0f));
            var hands = new[] { HumanBodyBones.LeftHand, HumanBodyBones.RightHand };
            void CheckClearance()
            {
                foreach (var hand in hands)
                {
                    var palm = _animator.transform.InverseTransformPoint(Displayed(hand).position);
                    // This mesh extends about .43 m to each side at the waist.
                    Assert.That(Mathf.Abs(palm.x), Is.GreaterThan(.445f));
                }
            }

            yield return new WaitForSeconds(.45f);
            CheckClearance();
            var grab = _player.GetComponent("PlayerGrab");
            PickUp(grab);
            yield return new WaitForSeconds(.6f);
            foreach (var hand in hands)
                Assert.That(Vector3.Distance(Displayed(hand).position, _animator.GetBoneTransform(hand).position),
                    Is.LessThan(.005f));
            grab.GetType().GetMethod("Interact").Invoke(grab, null);
            yield return new WaitForSeconds(.75f);
            CheckClearance();
        }

        [UnityTest]
        public IEnumerator ModularClayFormsShareTurnJumpAndFootContacts([ValueSource(nameof(ClayForms))] string model) =>
            CompareTraversal(0, model: model);

        [UnityTest]
        public IEnumerator ModularClayFormsKeepGripWithFiveMutations([ValueSource(nameof(ClayForms))] string model)
        {
            UseForm(model, 31);
            yield return ScaledHandsStayOnThePassPropUntilRelease();
        }

        [UnityTest]
        public IEnumerator ProportionsKeepTurnJumpAndFootContacts() => CompareTraversal(480);

        [UnityTest]
        public IEnumerator VariationShortLegsKeepTurnJumpAndFootContacts() => CompareTraversal(480, 480, 480);

        [UnityTest]
        public IEnumerator VariationShortArmsRemainAttachedOnRescue()
        {
            UseGrebnik(480, 32, 480);
            yield return RescueAtHeight(1f, 1f);
            Assert.That(_player.GetComponent("LedgeRescue").GetType().GetProperty("IsHeavy")
                .GetValue(_player.GetComponent("LedgeRescue")), Is.False);
        }

        [UnityTest]
        public IEnumerator VariationMixedExtremesRecoverAfterRagdoll()
        {
            UseGrebnik(480, 96, 480);
            yield return PartialRagdollYieldsToFullRagdollAndRecovery();
            Assert.That(Displayed(HumanBodyBones.LeftUpperArm).localScale.y, Is.EqualTo(.69f).Within(.003f));
            Assert.That(Displayed(HumanBodyBones.Head).localScale.y, Is.EqualTo(1.41f).Within(.001f));
        }

        IEnumerator CompareTraversal(ushort mask, ushort inverse = 0, ushort strong = 0, string model = "grebnik")
        {
            UseForm(model, mask, inverse, strong);
            var other = SpawnPlayer(_start + Vector3.right * 3f, Quaternion.identity);
            var ochre = other.GetComponentInChildren<Animator>();
            var motor = other.GetComponent("PlayerMovement");
            yield return new WaitForSeconds(.3f);
            float peak = 0;
            for (int i = 0; i < 95; i++)
            {
                var move = i < 18 ? Vector2.up : i < 68 ? Vector2.left : Vector2.zero;
                Move(move);
                motor.GetType().GetMethod("SetWorldMoveInput").Invoke(motor, new object[] { move, false });
                if (i == 25)
                {
                    Jump();
                    motor.GetType().GetMethod("TryJump").Invoke(motor, null);
                }
                yield return null;
                peak = Mathf.Max(peak, _player.transform.position.y - _start.y);
                Assert.That(Vector3.Distance(_player.transform.position + Vector3.right * 3f,
                    other.transform.position), Is.LessThan(.02f));
            }
            Assert.That(peak, Is.GreaterThan(.85f));
            Assert.That(Grounded, Is.True);
            foreach (var foot in new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
                Assert.That(Displayed(foot).position.y,
                    Is.EqualTo(ochre.GetBoneTransform(foot).position.y).Within(.045f));
        }

        [UnityTest]
        public IEnumerator ScaledHandsStayOnThePassPropUntilRelease()
        {
            var look = _animator.GetComponent("PlyukhAppearance");
            var apply = look.GetType().GetMethod("Apply");
            var grab = _player.GetComponent("PlayerGrab");
            var prop = PickUp(grab);
            Transform mesh = prop.GetComponentInChildren<MeshRenderer>().transform;
            int layer = _animator.GetLayerIndex("UpperBody");
            yield return null;
            yield return null;
            Assert.That(_animator.GetLayerWeight(layer), Is.InRange(0.01f, 0.99f));
            var left = _animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var right = _animator.GetBoneTransform(HumanBodyBones.RightFoot);
            Move(Vector2.up);
            foreach (float height in new[] { 1f, 0.8f, 1.25f })
            {
                apply.Invoke(look, new object[] { height, 1f, 0f, 0f, 0f });
                yield return new WaitForSeconds(0.2f);
                float error = 0f, leftLead = 0f, rightLead = 0f;
                for (int i = 0; i < 40; i++)
                {
                    yield return null;
                    float stride = Vector3.Dot(left.position - right.position, _animator.transform.forward);
                    leftLead = Mathf.Max(leftLead, stride);
                    rightLead = Mathf.Max(rightLead, -stride);
                    foreach (var hand in new[] { HumanBodyBones.LeftHand, HumanBodyBones.RightHand })
                    {
                        Vector3 wrist = _animator.GetBoneTransform(hand).position;
                        Vector3 local = Quaternion.Inverse(mesh.rotation) * (wrist - mesh.position);
                        float side = hand == HumanBodyBones.LeftHand ? -1f : 1f;
                        error = Mathf.Max(error, Mathf.Abs(side * local.x - 0.3f),
                            Mathf.Abs(local.y) - 0.3f, Mathf.Abs(local.z) - 0.3f);
                    }
                }
                Debug.Log($"[Locomotion] stature={height:F2} worst wrist offset={error:F3} stride={leftLead:F3}/{rightLead:F3}");
                Assert.That(error, Is.LessThan(0.08f));
                Assert.That(Mathf.Min(leftLead, rightLead), Is.GreaterThan(0.3f), "Both feet must pass each other while carrying.");
            }
            grab.GetType().GetMethod("Interact").Invoke(grab, null);
            yield return new WaitForSeconds(0.2f);
            Assert.That(_animator.GetLayerWeight(layer), Is.Zero);
            Assert.That(prop.GetComponent<Rigidbody>().isKinematic, Is.False);
            yield return new WaitForSeconds(0.2f);
            Assert.That(mesh.localPosition, Is.EqualTo(Vector3.zero));
        }

        [UnityTest]
        public IEnumerator FloorPickupReachesBeforeLiftingAndFollowsTheThrow()
        {
            var grab = _player.GetComponent("PlayerGrab");
            var hips = _animator.GetBoneTransform(HumanBodyBones.Hips);
            var left = _animator.GetBoneTransform(HumanBodyBones.LeftHand);
            var right = _animator.GetBoneTransform(HumanBodyBones.RightHand);
            float rest = hips.position.y;
            var prop = PickUp(grab, -0.78f);
            var mesh = prop.GetComponentInChildren<MeshRenderer>().transform;
            var body = prop.GetComponent<Rigidbody>();
            Assert.That(body.isKinematic, Is.True);
            yield return new WaitForSeconds(0.15f);
            Assert.That(mesh.position.y, Is.InRange(0.28f, 0.36f));
            Assert.That(rest - hips.position.y, Is.GreaterThan(0.22f));
            Assert.That(left.position.x, Is.LessThan(mesh.position.x - 0.24f));
            Assert.That(right.position.x, Is.GreaterThan(mesh.position.x + 0.24f));
            Assert.That(Mathf.Max(left.position.y, right.position.y), Is.LessThan(0.65f));
            yield return new WaitForSeconds(0.15f);
            Assert.That(mesh.position.y, Is.InRange(0.5f, 1.07f));
            yield return new WaitForSeconds(0.42f);
            Assert.That(mesh.position.y, Is.InRange(1.05f, 1.26f));
            float before = left.position.z;
            grab.GetType().GetMethod("Throw").Invoke(grab, null);
            Assert.That(body.isKinematic, Is.False);
            Assert.That(prop.GetComponent<Collider>().enabled, Is.True);
            yield return new WaitForSeconds(0.12f);
            Assert.That(body.linearVelocity.z, Is.GreaterThan(8f));
            Assert.That(left.position.z - before, Is.GreaterThan(0.19f));
            Assert.That(mesh.localPosition, Is.EqualTo(Vector3.zero));
            yield return new WaitForSeconds(0.35f);
            Assert.That(_animator.GetLayerWeight(_animator.GetLayerIndex("UpperBody")), Is.Zero);
            Assert.That(Vector3.Distance(_player.transform.position, _start), Is.LessThan(0.01f));
        }

        [UnityTest]
        public IEnumerator HeavyPropLiftsLaterAndRestsLowerThanALightOne()
        {
            var other = SpawnPlayer(_start + Vector3.right * 4f, Quaternion.identity);
            yield return new WaitForSeconds(0.2f);
            var light = PickUp(_player.GetComponent("PlayerGrab"), -0.78f, 0.25f);
            var heavy = PickUp(other.GetComponent("PlayerGrab"), -0.78f, 4f);
            var a = light.GetComponentInChildren<MeshRenderer>().transform;
            var b = heavy.GetComponentInChildren<MeshRenderer>().transform;
            yield return new WaitForSeconds(0.32f);
            Assert.That(a.position.y - b.position.y, Is.GreaterThan(0.12f));
            yield return new WaitForSeconds(0.5f);
            Assert.That(a.position.y - b.position.y, Is.GreaterThan(0.055f));
            Assert.That(light.transform.position.y, Is.EqualTo(heavy.transform.position.y).Within(0.01f));
        }

        [UnityTest]
        public IEnumerator InterruptedPickupRestoresTheFreePropAndReleasesTheHands()
        {
            var grab = _player.GetComponent("PlayerGrab");
            var prop = PickUp(grab, -0.78f);
            var mesh = prop.GetComponentInChildren<MeshRenderer>().transform;
            yield return new WaitForSeconds(0.1f);
            ((Behaviour)grab).enabled = false;
            Assert.That(prop.transform.parent, Is.Null);
            Assert.That(prop.GetComponent<Rigidbody>().isKinematic, Is.False);
            Assert.That(prop.GetComponent<Collider>().enabled, Is.True);
            yield return new WaitForSeconds(0.2f);
            Assert.That(mesh.position.y, Is.LessThan(0.37f), "Interrupting the reach must not lift the prop.");
            yield return new WaitForSeconds(0.4f);
            Assert.That(mesh.localPosition, Is.EqualTo(Vector3.zero));
            Assert.That(_animator.GetLayerWeight(_animator.GetLayerIndex("UpperBody")), Is.Zero);
        }

        [UnityTest]
        public IEnumerator RunningTouchdownKeepsAFootUnderTheBody()
        {
            Move(Vector2.up, true);
            yield return new WaitForSeconds(0.6f);
            var left = _animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var right = _animator.GetBoneTransform(HumanBodyBones.RightFoot);
            Jump();
            yield return new WaitForSeconds(0.4f);
            Assert.That(Grounded, Is.False);
            for (int i = 0; i < 30 && !Grounded; i++)
                yield return null;
            Assert.That(Grounded, Is.True);
            float clearance = 0f;
            for (int i = 0; i < 5; i++)
            {
                yield return null;
                clearance = Mathf.Max(clearance, Mathf.Min(left.position.y, right.position.y));
            }
            Assert.That(clearance, Is.LessThan(0.23f), "Both ankles rose during the Air to Locomotion blend");
        }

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
                if (i == 2)
                    Assert.That(Vector3.Angle(Vector3.forward, _animator.transform.forward), Is.LessThan(35f));
            }
            Assert.That(Vector3.Angle(Vector3.back, _animator.transform.forward), Is.LessThan(5f));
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

        GameObject PickUp(Component grab, float verticalOffset = 0f, float mass = 1f)
        {
            var prop = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/TestProp.prefab"),
                grab.transform.position + grab.transform.forward * 0.7f + Vector3.up * verticalOffset, Quaternion.identity);
            prop.GetComponent<Rigidbody>().mass = mass;
            SceneManager.MoveGameObjectToScene(prop, _scene);
            Physics.SyncTransforms();
            grab.GetType().GetMethod("Interact").Invoke(grab, null);
            Assert.That(grab.GetType().GetProperty("Held").GetValue(grab), Is.Not.Null);
            return prop;
        }

        Component SpawnPasser()
        {
            var sender = SpawnPlayer(_player.transform.position + Vector3.forward * 3f, Quaternion.Euler(0, 180, 0));
            var grab = sender.GetComponent("PlayerGrab");
            PickUp(grab);
            return grab;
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
            Assert.That(Physics.GetIgnoreCollision(sender.GetComponent<CharacterController>(), prop.GetComponent<Collider>()), Is.False);
            Assert.That(sender.transform.position.z, Is.EqualTo(3f).Within(0.01f));
            if (ready)
            {
                Assert.That(Speaker("Body").clip, Is.Null, "A clean catch is not a hit.");
                Assert.That(held.GetValue(receive), Is.SameAs(prop.GetComponent("Grabbable")));
                Assert.That(shift, Is.EqualTo(0f).Within(0.01f));
                yield break;
            }
            Assert.That(Speaker("Body").clip.name, Is.EqualTo("Prop"));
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

        [UnityTest]
        public IEnumerator NestLedgeSwingKeepsWristsOnLipAndBodyOutside([ValueSource(nameof(ClayForms))] string model)
        {
            UseForm(model, 0);
            SetEdge(3f);
            _player.transform.SetPositionAndRotation(_start + Vector3.forward * 2.74f, Quaternion.Euler(0, 180f, 0));
            Physics.SyncTransforms();
            yield return new WaitForSeconds(.4f);
            var ledge = (Behaviour)_player.GetComponent("LedgeRescue");
            ledge.enabled = true;
            ledge.GetType().GetMethod("OnBump", System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic).Invoke(ledge,
                new object[] { Vector3.forward, Vector3.forward, (LayerMask)Physics.DefaultRaycastLayers });
            for (int i = 0; i < 50 && RescuePhase(_player) != "Hanging"; ++i) yield return null;
            Assert.That(RescuePhase(_player), Is.EqualTo("Hanging"));
            var skin = System.Array.Find(_animator.GetComponentsInChildren<SkinnedMeshRenderer>(),
                s => s.name == "Plyukh Skin");
            var left = Displayed(HumanBodyBones.LeftHand);
            var right = Displayed(HumanBodyBones.RightHand);
            float Gap(Transform wrist) => new Vector2(wrist.position.z - 3f, wrist.position.y).magnitude;
            float worst = 0f, top = 1f, lower = 1f;
            var baked = new Mesh();
            try
            {
                for (int i = 0; i < 65; i++)
                {
                    yield return null;
                    worst = Mathf.Max(worst, Mathf.Max(Gap(left), Gap(right)));
                    skin.BakeMesh(baked, true);
                    var world = skin.transform.localToWorldMatrix;
                    foreach (var vertex in baked.vertices)
                    {
                        Vector3 point = world.MultiplyPoint3x4(vertex);
                        if (point.y < -.6f) lower = Mathf.Min(lower, point.z - 3f);
                        else if (point.y < -.075f) top = Mathf.Min(top, point.z - 3f);
                    }
                }
            }
            finally
            {
                Object.Destroy(baked);
            }
            Assert.That(RescuePhase(_player), Is.EqualTo("Hanging"));
            string detail = $"{model} wrist {worst:F3} upper {top:F3} lower {lower:F3}";
            Assert.That(worst, Is.LessThan(.085f), detail);
            Assert.That(Mathf.Min(top, lower), Is.GreaterThan(.03f), detail);
        }

        [UnityTest]
        public IEnumerator LedgeRescueOffBumpKeepsCargoAndLeavesMovementFree()
        {
            var other = StartLedgeBump(experiment: false);
            var grab = other.GetComponent("PlayerGrab");
            var cargo = PickUp(grab);
            Assert.That(((Behaviour)other.GetComponent("LedgeRescue")).enabled, Is.False);
            yield return StopAfterContact(other);
            Assert.That(RescuePhase(other), Is.EqualTo("Free"));
            Assert.That(cargo.GetComponent<Rigidbody>().isKinematic, Is.True);

            // The same impact starts a hang in the opt-in fixture. Walk over the
            // lip here and make sure neither the fall nor Interact starts a pull.
            var movement = other.GetComponent("PlayerMovement");
            movement.GetType().GetMethod("SetWorldMoveInput").Invoke(movement, new object[] { Vector2.up, false });
            for (int i = 0; i < 50; i++)
            {
                yield return null;
                if (i == 9) Help(_player);
                Assert.That(RescuePhase(_player), Is.EqualTo("Free"));
                Assert.That(RescuePhase(other), Is.EqualTo("Free"));
            }
            Assert.That(other.transform.position.y, Is.EqualTo(_start.y - 2f).Within(.12f));
            Assert.That(cargo.GetComponent<Rigidbody>().isKinematic, Is.True);
        }

        // Keep the parked experiment testable without enabling it on the prefab.
        GameObject StartLedgeBump(bool experiment = true)
        {
            SetEdge(3f);
            Block("Lower floor", new Vector3(_start.x, -2.5f, 4f), new Vector3(10f, 1f, 12f));
            var other = SpawnPlayer(_start + Vector3.forward * 2.74f, Quaternion.Euler(0, 180, 0));
            if (experiment)
            {
                ((Behaviour)_player.GetComponent("LedgeRescue")).enabled = true;
                ((Behaviour)other.GetComponent("LedgeRescue")).enabled = true;
            }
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
        public IEnumerator LedgeBumpCanBeRescuedWithInteract() => RescueAtHeight(1f, 1f);

        [UnityTest]
        public IEnumerator SmallHelperCanReachLargePartner() => RescueAtHeight(0.8f, 1.25f);

        [UnityTest]
        public IEnumerator LargeHelperCanReachSmallPartner() => RescueAtHeight(1.25f, 0.8f);

        IEnumerator RescueAtHeight(float helper, float hanging)
        {
            var other = StartLedgeBump();
            void SetHeight(GameObject player, float value)
            {
                var look = player.GetComponentInChildren<Animator>().GetComponent("PlyukhAppearance");
                look.GetType().GetMethod("Apply").Invoke(look, new object[] { value, 0f, 0f, 0f, 0f });
            }
            SetHeight(_player, helper);
            SetHeight(other, hanging);
            yield return StopAfterContact(other);
            Debug.Log($"[Locomotion] ledge contact runner={_player.transform.position.z:F3} target={other.transform.position:F3}");
            Assert.That(other.transform.position.z, Is.GreaterThan(3.25f));
            Assert.That(other.transform.position.y, Is.InRange(_start.y - 1.8f, _start.y - 1f));
            Assert.That(RescuePhase(other), Is.EqualTo("Hanging"));
            var rig = other.GetComponentInChildren<Animator>();
            var palm = rig.GetBoneTransform(HumanBodyBones.RightHand);
            Debug.Log($"[Locomotion] hanging={hanging:F2} wrist above lip={palm.position.y:F3}");
            Assert.That(palm.position.y, Is.EqualTo(0f).Within(0.13f));
            var grab = _player.GetComponent("PlayerGrab");
            grab.GetType().GetMethod("Interact").Invoke(grab, null);
            Assert.That(RescuePhase(other), Is.EqualTo("Climbing"));
            Assert.That(RescuePhase(_player), Is.EqualTo("Helping"));
            float gap = float.PositiveInfinity;
            var visibleHand = Displayed(HumanBodyBones.LeftHand);
            for (int i = 0; i < 60; i++)
            {
                yield return null;
                gap = Mathf.Min(gap, Vector3.Distance(visibleHand.position, palm.position));
            }
            Debug.Log($"[Locomotion] helper={helper:F2} rescue grip distance={gap:F3} returned={other.transform.position:F3}");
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
            ((Behaviour)third.GetComponent("LedgeRescue")).enabled = true;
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
        public IEnumerator LedgeBrakeKeepsTheWalkingPoseAndAllowsRetreat()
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
            Assert.That(span, Is.LessThan(.95f), "Free arms should finish the stride at the rim");
            Assert.That(HandSpan, Is.LessThan(.65f));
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
            Assert.That(span, Is.LessThan(.95f), "Downhill running keeps the free arm swing");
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
            Assert.That(HandSpan, Is.LessThan(.65f), "Standing across the incline");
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
        public IEnumerator LateEdgeJumpUsesOneBoundedAllowance()
        {
            SetEdge(2f);
            Move(Vector2.up, true);
            for (int i = 0; i < 40 && Grounded; i++)
                yield return null;
            Assert.That(Grounded, Is.False);
            for (int i = 0; i < 6; i++)
                yield return null;

            // At 50 Hz the last support was 140 ms ago. Normal local grace is over.
            Jump();
            yield return null;
            var capsule = _player.GetComponent<CharacterController>();
            Assert.That(capsule.velocity.y, Is.LessThan(0));
            var request = _movement.GetType().GetMethod("QueueJump",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            request.Invoke(_movement, new object[] { .16f });
            yield return null;
            Assert.That(capsule.velocity.y, Is.GreaterThan(5f));
            float rising = capsule.velocity.y;
            request.Invoke(_movement, new object[] { .16f });
            yield return null;
            Assert.That(capsule.velocity.y, Is.LessThan(rising));
        }

        [UnityTest]
        public IEnumerator LateEdgeJumpCannotSaveADeepFall()
        {
            SetEdge(2f);
            Move(Vector2.up, true);
            for (int i = 0; i < 40 && Grounded; i++)
                yield return null;
            Assert.That(Grounded, Is.False);
            yield return new WaitForSeconds(.25f);
            _movement.GetType().GetMethod("QueueJump",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(_movement, new object[] { 10f });
            yield return null;
            Assert.That(_player.GetComponent<CharacterController>().velocity.y, Is.LessThan(0));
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
        public IEnumerator PlyukhSoundFollowsFootTransfersAndStopsInAir()
        {
            var feet = Speaker("Feet");
            yield return new WaitForSeconds(0.8f);
            Assert.That(feet.clip, Is.Null);
            Move(Vector2.up * 0.42f);
            int steps = 0;
            AudioClip last = null;
            for (int i = 0; i < 110; i++)
            {
                yield return null;
                if (feet.clip == last) continue;
                last = feet.clip;
                Assert.That(last.name, Does.StartWith("Step"));
                steps++;
            }
            Assert.That(steps, Is.InRange(3, 5));
            Jump();
            yield return new WaitForSeconds(0.12f);
            Assert.That(Grounded, Is.False);
            last = feet.clip;
            for (int i = 0; i < 18; i++)
            {
                yield return null;
                Assert.That(feet.clip, Is.SameAs(last));
            }
            Move(Vector2.zero);
            yield return new WaitForSeconds(0.68f);
            Assert.That(Grounded, Is.True);
            Assert.That(feet.clip.name, Is.EqualTo("Landing"));
        }

        [UnityTest]
        public IEnumerator PlyukhSoundAlternatesPantingThenReturnsToQuietBreaths()
        {
            var voice = Speaker("Voice");
            var settings = new SerializedObject(_movement);
            settings.FindProperty("sprintDrainPerSecond").floatValue = 100f;
            settings.ApplyModifiedPropertiesWithoutUndo();
            Move(Vector2.up, true);
            yield return new WaitForSeconds(1.1f);
            Move(Vector2.zero);
            yield return new WaitForSeconds(0.62f);
            bool inhale = false, exhale = false;
            for (int i = 0; i < 65; i++)
            {
                yield return null;
                if (voice.clip == null) continue;
                inhale |= voice.clip.name.StartsWith("PantIn") && voice.volume > 0.12f;
                exhale |= voice.clip.name.StartsWith("PantOut") && voice.volume > 0.15f;
            }
            Assert.That(inhale && exhale, Is.True);
            yield return new WaitForSeconds(6f);
            Assert.That(voice.volume, Is.LessThan(0.15f));
            Assert.That(voice.clip.name, Does.Not.StartWith("Pant"));
            ((Behaviour)_animator.GetComponent("PlyukhSound")).enabled = false;
            yield return new WaitForSeconds(2f);
            Assert.That(voice.clip, Is.Null);
            Assert.That(Speaker("Feet").clip, Is.Null);
        }

        [UnityTest]
        public IEnumerator PlyukhSoundStartlesOncePerLedgeApproach()
        {
            var voice = Speaker("Voice");
            SetEdge(0.25f);
            yield return new WaitForSeconds(0.3f);
            Assert.That(voice.clip.name, Does.StartWith("Startle"));
            voice.clip = null;
            yield return new WaitForSeconds(1.6f);
            Assert.That(voice.clip, Is.Null, "No repeated cry while balancing.");
            SetEdge(15f);
            yield return new WaitForSeconds(0.55f);
            SetEdge(0.25f);
            yield return new WaitForSeconds(0.3f);
            Assert.That(voice.clip.name, Does.StartWith("Startle"));
        }

        [UnityTest]
        public IEnumerator PlyukhCatchesHisBreathAfterExhaustionAndStandsUpGradually()
        {
            _floor.size = new Vector3(20f, 1f, 120f);
            var skin = System.Array.Find(_animator.GetComponentsInChildren<SkinnedMeshRenderer>(), s => s.enabled);
            int chest = skin.sharedMesh.GetBlendShapeIndex("Inhale");
            int gills = skin.sharedMesh.GetBlendShapeIndex("GillHigh");
            var head = _animator.GetBoneTransform(HumanBodyBones.Head);
            var hips = _animator.GetBoneTransform(HumanBodyBones.Hips);
            float rest = head.position.y;
            Move(Vector2.up, true);
            yield return new WaitForSeconds(6.9f);
            Assert.That(_animator.GetFloat("Exertion"), Is.EqualTo(1f));
            Move(Vector2.zero);
            yield return new WaitForSeconds(0.62f);
            Vector3 stop = _player.transform.position;
            float low = rest, peakGills = 0f, recovery = 0f, peakPitch = 0f, sway = 0f;
            int breaths = 0;
            bool rising = false;
            for (int i = 0; i < 300; i++)
            {
                yield return null;
                float inhale = skin.GetBlendShapeWeight(chest);
                if (i < 136 && inhale > 75f && !rising)
                {
                    breaths++;
                    rising = true;
                }
                if (inhale < 25f)
                    rising = false;
                if (i < 65)
                {
                    low = Mathf.Min(low, head.position.y);
                    peakPitch = Mathf.Max(peakPitch, -head.forward.y);
                    peakGills = Mathf.Max(peakGills, skin.GetBlendShapeWeight(gills));
                    sway = Mathf.Max(sway, Mathf.Abs(hips.position.x - stop.x));
                }
                if (i == 80)
                    recovery = _animator.GetFloat("Exertion");
                if (i > 240)
                {
                    Assert.That(head.position.y, Is.EqualTo(rest).Within(0.055f));
                    Assert.That(skin.GetBlendShapeWeight(gills), Is.LessThan(46f));
                }
            }
            Debug.Log($"[Recovery] breaths={breaths} gills={peakGills:F1} dip={rest-low:F3} sway={sway:F3} intermediate={recovery:F2}");
            Assert.That(breaths, Is.InRange(2, 4));
            Assert.That(peakGills, Is.GreaterThan(80f));
            Assert.That(rest - low, Is.InRange(0.12f, 0.26f));
            Assert.That(peakPitch, Is.GreaterThan(0.22f));
            Assert.That(sway, Is.LessThan(0.035f));
            Assert.That(recovery, Is.InRange(0.25f, 0.75f));
            Assert.That(_animator.GetFloat("Exertion"), Is.Zero);
            Assert.That(Vector3.Distance(_player.transform.position, stop), Is.LessThan(0.002f));
        }

        [UnityTest]
        public IEnumerator PlyukhCanCatchMoveAndJumpWhileOutOfBreath()
        {
            var settings = new SerializedObject(_movement);
            settings.FindProperty("sprintDrainPerSecond").floatValue = 100f;
            settings.FindProperty("restRecoveryPerSecond").floatValue = 5f;
            settings.ApplyModifiedPropertiesWithoutUndo();
            Move(Vector2.up);
            yield return new WaitForSeconds(0.4f);
            Assert.That(_animator.GetFloat("Exertion"), Is.Zero);
            Move(Vector2.up, true);
            yield return new WaitForSeconds(1.1f);
            Move(Vector2.zero);
            yield return new WaitForSeconds(0.8f);
            var head = _animator.GetBoneTransform(HumanBodyBones.Head);
            float tired = head.position.y;
            SpawnPasser();
            var grab = _player.GetComponent("PlayerGrab");
            grab.GetType().GetMethod("Interact").Invoke(grab, null);
            yield return new WaitForSeconds(0.2f);
            Assert.That(_animator.GetBool("IsHolding"), Is.True);
            Assert.That(head.position.y, Is.GreaterThan(tired + 0.035f));
            yield return new WaitForSeconds(0.95f);
            Assert.That(_animator.GetBool("IsHolding"), Is.False);
            Assert.That(_animator.GetFloat("Exertion"), Is.GreaterThan(0.8f));
            Move(Vector2.left);
            yield return new WaitForSeconds(0.3f);
            Assert.That(_player.GetComponent<CharacterController>().velocity.x, Is.LessThan(-3f));
            Jump();
            yield return new WaitForSeconds(0.16f);
            Assert.That(Grounded, Is.False);
            var skin = System.Array.Find(_animator.GetComponentsInChildren<SkinnedMeshRenderer>(), s => s.enabled);
            Assert.That(skin.GetBlendShapeWeight(skin.sharedMesh.GetBlendShapeIndex("Inhale")), Is.Zero);
            Move(Vector2.zero);
            yield return new WaitForSeconds(1.5f);
            Assert.That(Grounded, Is.True);
            Assert.That(_animator.GetFloat("Exertion"), Is.GreaterThan(0.75f));
        }

        [UnityTest]
        public IEnumerator PlyukhBreathesAndUnloadsEachHeelWithoutChangingMutations()
        {
            var skin = System.Array.Find(_animator.GetComponentsInChildren<SkinnedMeshRenderer>(), s => s.enabled);
            var look = _animator.GetComponent("PlyukhAppearance");
            look.GetType().GetMethod("Apply").Invoke(look, new object[] { 1f, 0f, 0f, 0.6f, 1f });
            float Shape(string key) => skin.GetBlendShapeWeight(skin.sharedMesh.GetBlendShapeIndex(key));
            Transform hips = _animator.GetBoneTransform(HumanBodyBones.Hips);
            Transform left = _animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            Transform right = _animator.GetBoneTransform(HumanBodyBones.RightFoot);
            Vector3 l = left.position, r = right.position;
            float inhale = 0f, exhale = 100f, leftUp = 0f, rightUp = 0f, drift = 0f, gills = 0f;
            for (int i = 0; i < 261; i++)
            {
                yield return null;
                inhale = Mathf.Max(inhale, Shape("Inhale"));
                exhale = Mathf.Min(exhale, Shape("Inhale"));
                gills = Mathf.Max(gills, Shape("GillHigh"));
                float shift = hips.position.x - _start.x;
                if (shift > 0.045f)
                    leftUp = Mathf.Max(leftUp, left.position.y - l.y);
                if (shift < -0.045f)
                    rightUp = Mathf.Max(rightUp, right.position.y - r.y);
                drift = Mathf.Max(drift, Mathf.Min(Vector3.Distance(left.position, l), Vector3.Distance(right.position, r)));
            }
            Debug.Log($"[Idle] inhale={exhale:F1}..{inhale:F1} gills={gills:F1} heel={leftUp:F3}/{rightUp:F3} support={drift:F3}");
            Assert.That(inhale - exhale, Is.GreaterThan(90f));
            Assert.That(gills, Is.InRange(35f, 45f));
            Assert.That(Mathf.Min(leftUp, rightUp), Is.GreaterThan(0.022f));
            Assert.That(drift, Is.LessThan(0.025f));
            Assert.That(Vector3.Distance(_player.transform.position, _start), Is.LessThan(0.002f));
            SpawnPasser();
            var grab = _player.GetComponent("PlayerGrab");
            grab.GetType().GetMethod("Interact").Invoke(grab, null);
            yield return new WaitForSeconds(0.18f);
            Assert.That(_animator.GetBool("IsHolding"), Is.True);
            Assert.That(Shape("Inhale") + Shape("GillHigh") + Shape("GillMid") + Shape("GillLow"), Is.Zero);
            yield return new WaitForSeconds(0.98f);
            Assert.That(_animator.GetBool("IsHolding"), Is.False);
            Move(Vector2.up);
            yield return new WaitForSeconds(0.28f);
            Assert.That(Shape("Inhale") + Shape("GillHigh") + Shape("GillMid") + Shape("GillLow"), Is.Zero);
            Assert.That(Shape("GillFan"), Is.EqualTo(100f));
            Assert.That(Shape("Girth"), Is.EqualTo(60f).Within(0.01f));
        }

        [Test]
        public void PlyukhGillNormalsStayLocalToEachPair()
        {
            var skin = System.Array.Find(_animator.GetComponentsInChildren<SkinnedMeshRenderer>(), s => s.enabled);
            Mesh mesh = skin.sharedMesh;
            var positions = new Vector3[mesh.vertexCount];
            var normals = new Vector3[mesh.vertexCount];
            foreach (string key in new[] { "GillHigh", "GillMid", "GillLow" })
            {
                int index = mesh.GetBlendShapeIndex(key);
                Assert.That(index, Is.GreaterThanOrEqualTo(0));
                mesh.GetBlendShapeFrameVertices(index, 0, positions, normals, null);
                int changed = System.Array.FindAll(normals, n => n.sqrMagnitude > 0.0001f).Length;
                Assert.That(changed, Is.InRange(1, mesh.vertexCount / 20), key + " should not relight the torso.");
            }
        }

        [UnityTest]
        public IEnumerator PlyukhNoticesAVisiblePartnerOnceAndKeepsFocusWhenFacesCross()
        {
            var skin = System.Array.Find(_animator.GetComponentsInChildren<SkinnedMeshRenderer>(), s => s.enabled);
            float Shape(string key) => skin.GetBlendShapeWeight(skin.sharedMesh.GetBlendShapeIndex(key));
            var head = _animator.GetBoneTransform(HumanBodyBones.Head);
            var wall = Block("Screen", _start + new Vector3(0.64f, 0f, 1.1f), new Vector3(1.1f, 3f, 0.15f));
            var first = SpawnPlayer(_start + new Vector3(1.3f, 0f, 2.2f), Quaternion.identity);
            yield return new WaitForSeconds(0.3f);
            Assert.That(Shape("GillHigh"), Is.LessThan(45f));
            wall.enabled = false;
            yield return new WaitForSeconds(0.16f);
            Assert.That(Speaker("Voice").clip.name, Does.StartWith("Snuffle"));
            Assert.That(Shape("GillHigh"), Is.GreaterThan(85f));
            Assert.That(Shape("GillLow"), Is.LessThan(75f));
            yield return new WaitForSeconds(0.14f);
            Assert.That(Shape("GillLow"), Is.GreaterThan(85f));
            yield return new WaitForSeconds(1.7f);
            SpawnPlayer(_start + new Vector3(-1.28f, 0f, 2.14f), Quaternion.identity);
            yield return new WaitForSeconds(0.45f);
            Assert.That(head.forward.x, Is.GreaterThan(0.24f));
            Assert.That(Shape("GillHigh"), Is.LessThan(45f), "No repeated flare while watching the same partner.");
            first.SetActive(false);
            yield return new WaitForSeconds(0.18f);
            Assert.That(Shape("GillHigh"), Is.GreaterThan(85f));
            yield return new WaitForSeconds(0.25f);
            Assert.That(head.forward.x, Is.LessThan(-0.2f));
            Jump();
            yield return new WaitForSeconds(0.1f);
            Assert.That(Shape("Inhale") + Shape("GillHigh") + Shape("GillMid") + Shape("GillLow"), Is.Zero);
        }

        static void SetLook(Animator rig, Vector3 shapes, Vector2 ornaments, bool react)
        {
            var look = rig.GetComponent("PlyukhAppearance");
            const System.Reflection.BindingFlags flags =
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            if (react)
                look.GetType().GetMethod("BeginGrowth", flags).Invoke(look, new object[] { shapes, ornaments, 0.65f });
            look.GetType().GetMethod("SetTraits", flags).Invoke(look, new object[] { shapes, ornaments });
        }

        [UnityTest]
        public IEnumerator MutationPoseChangesStrideOnEachRigWithoutMovingTheRoot()
        {
            var traits = new[] { (Vector3.zero, Vector2.zero), (Vector3.right, Vector2.zero),
                (Vector3.up, Vector2.zero), (Vector3.forward, Vector2.zero),
                (Vector3.zero, Vector2.right), (Vector3.zero, Vector2.up), (Vector3.one, Vector2.one) };
            var rigs = new Animator[traits.Length];
            var actors = new GameObject[rigs.Length];
            var offsets = new Vector3[rigs.Length];
            for (int i = 0; i < rigs.Length; ++i)
            {
                offsets[i] = Vector3.right * (2f * i - 6f);
                actors[i] = SpawnPlayer(_start + offsets[i] + Vector3.forward * 3f, Quaternion.identity);
                rigs[i] = actors[i].GetComponentInChildren<Animator>();
                SetLook(rigs[i], traits[i].Item1, traits[i].Item2, false);
                Assert.That(rigs[i].transform.Find("Plyukh Body").GetComponent<AudioSource>().clip, Is.Null,
                    "A settled appearance must not replay the swallow");
                var motor = actors[i].GetComponent("PlayerMovement");
                motor.GetType().GetMethod("SetWorldMoveInput").Invoke(motor, new object[] { Vector2.up * 0.45f, false });
            }
            yield return new WaitForSeconds(0.5f);
            Vector3 Bone(int i, HumanBodyBones id) => rigs[i].GetBoneTransform(id).position - offsets[i];
            float arm = 0f, chin = 0f, belly = 0f, toe = 0f, shell = 0f, plant = 0f;
            for (int n = 0; n < 72; ++n)
            {
                yield return null;
                var foot = Bone(0, HumanBodyBones.LeftFoot);
                for (int i = 1; i < rigs.Length; ++i)
                {
                    Assert.That(Vector3.Distance(actors[i].transform.position - offsets[i],
                            actors[0].transform.position - offsets[0]),
                        Is.LessThan(0.003f));
                    if (foot.y < 0.16f)
                        plant = Mathf.Max(plant, (foot - Bone(i, HumanBodyBones.LeftFoot)).magnitude);
                }
                arm = Mathf.Max(arm, Bone(1, HumanBodyBones.RightHand).x - Bone(0, HumanBodyBones.RightHand).x);
                chin = Mathf.Max(chin, Quaternion.Angle(rigs[0].GetBoneTransform(HumanBodyBones.Head).rotation,
                    rigs[2].GetBoneTransform(HumanBodyBones.Head).rotation));
                belly = Mathf.Max(belly, Bone(0, HumanBodyBones.Hips).y - Bone(3, HumanBodyBones.Hips).y);
                toe = Mathf.Max(toe, Bone(4, HumanBodyBones.LeftFoot).y - foot.y);
                shell = Mathf.Max(shell, Bone(5, HumanBodyBones.Neck).z - Bone(0, HumanBodyBones.Neck).z);
            }
            Debug.Log($"[MutationPose] arm={arm:F3} chin={chin:F1} belly={belly:F3} toe={toe:F3} shell={shell:F3} plant={plant:F3}");
            Assert.That(arm, Is.GreaterThan(0.045f));
            Assert.That(chin, Is.GreaterThan(3f));
            Assert.That(belly, Is.InRange(0.032f, 0.09f));
            Assert.That(toe, Is.InRange(0.018f, 0.095f));
            Assert.That(shell, Is.GreaterThan(0.025f));
            Assert.That(plant, Is.LessThan(0.04f));
        }

        [UnityTest]
        public IEnumerator MutationPoseLetsBothHandsGrabDuringTheRecoil()
        {
            SetLook(_animator, Vector3.right, Vector2.zero, true);
            yield return new WaitForSeconds(0.31f);
            var grab = _player.GetComponent("PlayerGrab");
            var prop = PickUp(grab);
            var mesh = prop.GetComponentInChildren<MeshRenderer>().transform;
            Move(Vector2.up * 0.45f);
            yield return new WaitForSeconds(0.3f);
            // This overlaps the interval in which the unoccupied arms would lift to eye level.
            for (int i = 0; i < 29; ++i)
            {
                yield return null;
                foreach (var hand in new[] { HumanBodyBones.LeftHand, HumanBodyBones.RightHand })
                {
                    Vector3 local = Quaternion.Inverse(mesh.rotation) * (_animator.GetBoneTransform(hand).position - mesh.position);
                    Assert.That(local.x, Is.EqualTo(hand == HumanBodyBones.LeftHand ? -0.3f : 0.3f).Within(0.08f));
                    Assert.That(Mathf.Max(Mathf.Abs(local.y), Mathf.Abs(local.z)), Is.LessThan(0.38f));
                }
            }
            grab.GetType().GetMethod("Interact").Invoke(grab, null);
            yield return new WaitForSeconds(0.45f);
            Assert.That(prop.GetComponent<Rigidbody>().isKinematic, Is.False);
            Assert.That(_animator.GetBool("IsHolding"), Is.False);
        }

        [UnityTest]
        public IEnumerator MutationPoseRaisesOnlyTheFreeHeelForFinsAndAnImpactOverridesTheSound()
        {
            var left = _animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var right = _animator.GetBoneTransform(HumanBodyBones.RightFoot);
            var planted = left.position;
            float start = right.position.y;
            SetLook(_animator, Vector3.zero, Vector2.right, true);
            yield return new WaitForSeconds(0.82f);
            Assert.That(Speaker("Body").clip.name, Is.EqualTo("GrowFins"));
            Assert.That(right.position.y - start, Is.InRange(0.032f, 0.1f));
            Assert.That(Vector3.Distance(planted, left.position), Is.LessThan(0.035f));
            _movement.GetType().GetMethod("HitByProp", System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Instance).Invoke(_movement, new object[] { Vector3.forward, 5f });
            Assert.That(Speaker("Body").clip.name, Is.EqualTo("Prop"));
            yield return new WaitForSeconds(0.32f);
            Assert.That(right.position.y - start, Is.LessThan(0.03f));
        }

        [UnityTest]
        public IEnumerator MutationPoseYieldsToJumpAndResumesWithoutASecondGulp()
        {
            SetLook(_animator, Vector3.forward, Vector2.zero, true);
            yield return new WaitForSeconds(0.16f);
            var speaker = Speaker("Body");
            Assert.That(speaker.clip.name, Is.EqualTo("GrowBelly"));
            speaker.Stop();
            speaker.clip = null;
            Jump();
            Move(Vector2.up);
            yield return new WaitForSeconds(0.22f);
            Assert.That(Grounded, Is.False);
            Assert.That(Height, Is.GreaterThan(0.4f));
            var gait = _animator.GetComponent("PlyukhGait");
            var drive = gait.GetType().GetProperty("GrowthInertia",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.That(drive.GetValue(gait), Is.EqualTo(0f));
            yield return new WaitForSeconds(1.35f);
            Assert.That(Grounded, Is.True);
            Assert.That(_player.transform.position.z - _start.z, Is.GreaterThan(3f));
            Assert.That(speaker.clip, Is.Null);
            SetLook(_animator, Vector3.zero, Vector2.up, true);
            Assert.That(speaker.clip.name, Is.EqualTo("GrowPlates"));
            ((Behaviour)_animator.GetComponent("PlyukhSound")).enabled = false;
            Assert.That(speaker.clip, Is.Null);
        }

        [UnityTest]
        public IEnumerator PlyukhRollsOverBothFeetWithoutMovingTheController()
        {
            Vector3 spacing = Vector3.right * 6.28f;
            Vector3 origin = _start + new Vector3(-3.14f, 0f, -3f);
            // Both rigs must start the same clip on the same frame.
            var live = SpawnPlayer(origin, Quaternion.identity);
            var rig = live.GetComponentInChildren<Animator>();
            var other = SpawnPlayer(origin + spacing, Quaternion.identity);
            Animator reference = other.GetComponentInChildren<Animator>();
            ((Behaviour)reference.GetComponent("PlyukhGait")).enabled = false;
            yield return new WaitForSeconds(0.2f);
            Vector2 walk = Vector2.up * 0.42f;
            foreach (var actor in new[] { live, other })
            {
                var motor = actor.GetComponent("PlayerMovement");
                motor.GetType().GetMethod("SetWorldMoveInput").Invoke(motor, new object[] {walk, false});
            }
            float left = 0f, right = 0f, twist = 0f, drift = 0f, arc = 0f;
            for (int i = 0; i < 80; i++)
            {
                yield return null;
                Assert.That(Vector3.Distance(live.transform.position + spacing, other.transform.position),
                    Is.LessThan(0.002f));
                if (i < 12)
                    continue;
                float sway = rig.GetBoneTransform(HumanBodyBones.Hips).position.x - origin.x;
                left = Mathf.Min(left, sway);
                right = Mathf.Max(right, sway);
                var chest = rig.GetBoneTransform(HumanBodyBones.UpperChest);
                twist = Mathf.Max(twist, Quaternion.Angle(chest.localRotation,
                    reference.GetBoneTransform(HumanBodyBones.UpperChest).localRotation));
                var foot = rig.GetBoneTransform(HumanBodyBones.LeftFoot);
                var source = reference.GetBoneTransform(HumanBodyBones.LeftFoot);
                Vector3 delta = foot.position + spacing - source.position;
                if (source.position.y < 0.18f)
                    drift = Mathf.Max(drift, delta.magnitude);
                if (source.position.y > 0.26f)
                    arc = Mathf.Max(arc, -delta.x);
            }
            Debug.Log($"[Gait] pelvis={left:F3}..{right:F3} chest={twist:F1} planted foot delta={drift:F3} swing={arc:F3}");
            Assert.That(left, Is.LessThan(-0.045f));
            Assert.That(right, Is.GreaterThan(0.045f));
            Assert.That(twist, Is.InRange(4f, 16f));
            Assert.That(drift, Is.LessThan(0.04f));
            Assert.That(arc, Is.InRange(0.04f, 0.12f));
        }

        [UnityTest]
        public IEnumerator PlyukhLooksTowardAPartnerThenReleasesTheGazeOnJump()
        {
            var skin = System.Array.Find(_animator.GetComponentsInChildren<SkinnedMeshRenderer>(), s => s.enabled);
            float Eye(string key) => skin.GetBlendShapeWeight(skin.sharedMesh.GetBlendShapeIndex(key));
            Transform head = _animator.GetBoneTransform(HumanBodyBones.Head);
            yield return new WaitForSeconds(0.15f);
            var partner = SpawnPlayer(_start + new Vector3(1.7f, 0f, 2f), Quaternion.identity);
            yield return new WaitForSeconds(0.08f);
            float first = head.forward.x;
            Assert.That(Eye("LookRight"), Is.GreaterThan(50f));
            Assert.That(Eye("LookLeft"), Is.Zero);
            yield return new WaitForSeconds(0.5f);
            Assert.That(head.forward.x, Is.GreaterThan(first + 0.08f));
            Assert.That(head.forward.x, Is.GreaterThan(0.3f));
            Assert.That(_animator.transform.forward, Is.EqualTo(Vector3.forward));
            partner.SetActive(false);
            Jump();
            yield return new WaitForSeconds(0.14f);
            Assert.That(Grounded, Is.False);
            Assert.That(Eye("LookRight") + Eye("LookLeft") + Eye("LookUp") + Eye("LookDown"), Is.Zero);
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

        static readonly string[] GroundForms = { "soft-plyukh", "longsnout", "stout", "plyukh-ochre", "grebnik" };

        [UnityTest]
        public IEnumerator PlyukhGroundCyclesKeepSupportAndAllowFlight([ValueSource(nameof(GroundForms))] string model)
        {
            Time.captureDeltaTime = 1f / 60f;
            _floor.size = new Vector3(20f, 1f, 64f);
            UseForm(model, 0);
            var skin = System.Array.Find(_animator.GetComponentsInChildren<SkinnedMeshRenderer>(),
                s => s.name == "Plyukh Skin");
            var baked = new Mesh();
            var vertices = new System.Collections.Generic.List<Vector3>();
            try
            {
                foreach (float speed in new[] { 1.7f, 4f, 7f })
                {
                    Move(Vector2.up * Mathf.Min(1f, speed / 4f), speed > 4f);
                    yield return new WaitForSeconds(.5f);
                    var ankle = Displayed(HumanBodyBones.LeftFoot);
                    var other = Displayed(HumanBodyBones.RightFoot);
                    float lowest = float.PositiveInfinity, highest = float.NegativeInfinity;
                    float slip = 0f;
                    int contacts = 0, pairs = 0;
                    var previous = ankle.position;
                    for (int i = 0; i < 68; i++)
                    {
                        yield return null;
                        skin.BakeMesh(baked, true);
                        baked.GetVertices(vertices);
                        float sole = float.PositiveInfinity;
                        foreach (var vertex in vertices)
                            sole = Mathf.Min(sole, skin.transform.TransformPoint(vertex).y);
                        sole -= _floor.bounds.max.y;
                        lowest = Mathf.Min(lowest, sole);
                        highest = Mathf.Max(highest, sole);
                        if (sole < .025f) contacts++;
                        // Compare the loaded ankle after contact and before heel lift.
                        var current = ankle.position;
                        if (current.y < .13f && previous.y < .13f && other.position.y > .22f)
                        {
                            slip = Mathf.Max(slip, Mathf.Abs(current.z - previous.z));
                            pairs++;
                        }
                        previous = current;
                    }
                    Debug.Log($"[Paw] {model} {speed} m/s sole={lowest:F3}..{highest:F3}, contacts={contacts}, pairs={pairs}, drift={slip:F3}");
                    Assert.That(Grounded, Is.True, "Flight is a visual part of a stride, not a jump.");
                    Assert.That(lowest, Is.InRange(-.025f, .025f), $"{model}, {speed} m/s");
                    Assert.That(pairs, Is.GreaterThan(5), "Measure a sustained support phase.");
                    Assert.That(slip, Is.LessThan(.025f), "Loaded paw slid along the path in one frame.");
                    if (speed < 2f)
                        Assert.That(highest, Is.LessThan(.025f), "Walk must stay in contact.");
                    else
                    {
                        Assert.That(contacts, Is.GreaterThan(20));
                        Assert.That(highest, Is.GreaterThan(.05f), "Run must include flight.");
                    }
                }
            }
            finally
            {
                Object.Destroy(baked);
            }
        }

        [UnityTest]
        public IEnumerator FlatTurnsKeepTheStrideArmSwing([ValueSource(nameof(ClayForms))] string model)
        {
            UseForm(model, 0);
            Move(Vector2.up);
            yield return new WaitForSeconds(.7f);
            var left = Displayed(HumanBodyBones.LeftHand);
            var right = Displayed(HumanBodyBones.RightHand);
            var hips = Displayed(HumanBodyBones.Hips);
            foreach (var direction in new[] { Vector2.right, Vector2.left })
            {
                Move(direction);
                for (int i = 0; i < 30; i++)
                {
                    yield return null;
                    float high = Mathf.Max(left.position.y, right.position.y);
                    Assert.That(high - hips.position.y, Is.LessThan(.14f), $"{model}, turn frame {i}");
                }
                Assert.That(Vector3.Dot(_animator.transform.forward, Vector3.right * direction.x), Is.GreaterThan(.98f));
            }
        }

        [UnityTest]
        public IEnumerator GroundedRecoveryKeepsTheFallenPoseAndReturnsControlAfterThePush()
        {
            UseForm("soft-plyukh", 0);
            yield return null;
            var ragdoll = _player.GetComponent("PlayerRagdoll");
            var controller = _player.GetComponent<CharacterController>();
            var hips = Displayed(HumanBodyBones.Hips);
            var head = Displayed(HumanBodyBones.Head);
            ragdoll.GetType().GetMethod("EnterRagdoll").Invoke(ragdoll, new object[] { null });
            yield return new WaitForSeconds(1.7f);
            Assert.That(_animator.enabled, Is.False);
            Vector3 start = hips.position;
            ragdoll.GetType().GetMethod("BeginGettingUp").Invoke(ragdoll, null);
            yield return null;
            Assert.That(_animator.enabled, Is.True);
            Assert.That(controller.enabled, Is.False);
            Assert.That(Vector3.Distance(hips.position, start), Is.LessThan(.09f));

            float began = Time.time;
            bool pushed = false;
            while (!controller.enabled && Time.time - began < 3f)
            {
                Assert.That(Height, Is.InRange(-.16f, .22f), "Root should stay near the standing capsule height");
                if (head.position.y > .45f && hips.position.y < .65f) pushed = true;
                yield return null;
            }
            Assert.That(pushed, Is.True);
            Assert.That(controller.enabled, Is.True);
            Assert.That(Time.time - began, Is.InRange(1.8f, 2.7f));
            yield return new WaitForSeconds(.15f);
            Assert.That(Height, Is.EqualTo(0f).Within(.02f));
            Move(Vector2.up);
            yield return new WaitForSeconds(.35f);
            Assert.That(_animator.GetFloat("Speed"), Is.GreaterThan(1f));
        }

        void DropAt(Vector3 position, Quaternion tilt)
        {
            var ragdoll = _player.GetComponent("PlayerRagdoll");
            ragdoll.GetType().GetMethod("EnterRagdoll").Invoke(ragdoll, new object[] { null });
            var pelvis = _animator.GetBoneTransform(HumanBodyBones.Hips);
            pelvis.SetPositionAndRotation(position, tilt * pelvis.rotation);
            foreach (var part in pelvis.GetComponentsInChildren<Rigidbody>())
            {
                part.linearVelocity = Vector3.zero;
                part.angularVelocity = Vector3.zero;
            }
            Physics.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator PlyukhPolishBackRiseKeepsHeadAboveTheSurface([ValueSource(nameof(ClayForms))] string model) =>
            CheckRise(model, true);

        [UnityTest]
        public IEnumerator PlyukhPolishProneRiseKeepsHeadAboveTheSurface([ValueSource(nameof(ClayForms))] string model) =>
            CheckRise(model, false);

        [UnityTest]
        public IEnumerator PlyukhPolishLargeMuzzleClearsFloor() => CheckRise("longsnout", false, 480);

        IEnumerator CheckRise(string model, bool faceUp, ushort strong = 0)
        {
            UseForm(model, strong, 0, strong);
            yield return null;
            var ragdoll = _player.GetComponent("PlayerRagdoll");
            var cc = _player.GetComponent<CharacterController>();
            using var mesh = new HeadContact(_animator, Displayed(HumanBodyBones.Head));
            float floor = _floor.bounds.max.y;
            float Surface(float z) => floor;
            DropAt(_start + Vector3.down * .61f, Quaternion.AngleAxis(faceUp ? -90f : 90f, Vector3.right));
            yield return new WaitForSeconds(.85f);
            Assert.That(_animator.enabled, Is.False);
            Assert.That(mesh.Clearance(Surface), Is.InRange(-.015f, .14f), "Settled head contact");
            ragdoll.GetType().GetMethod("BeginGettingUp").Invoke(ragdoll, null);
            yield return null;
            string state = faceUp ? "GettingUpBack" : "GettingUp";
            Assert.That(_animator.GetCurrentAnimatorStateInfo(0).IsName(state), Is.True, state);
            var chest = _animator.GetBoneTransform(HumanBodyBones.UpperChest);
            for (int i = 0; i < 32; i++)
            {
                yield return null;
                if (i % 3 == 0)
                    Assert.That(mesh.Clearance(Surface), Is.GreaterThan(-.015f), $"{model}, {state}, frame {i}");
                if (faceUp)
                    Assert.That(chest.forward.y, Is.GreaterThan(0), "Rolling should not flip the torso face down");
            }
            yield return new WaitForSeconds(1.95f);
            Assert.That(cc.enabled && Grounded, Is.True);
            Assert.That(Height, Is.EqualTo(0).Within(.02f));
        }

        // Same step dimensions and grade as PlyukhDebug, away from other scene colliders.
        public enum FallPose { Prone, Back, Side, Across, Downhill, LargeMuzzle, StoutSide }

        static readonly FallPose[] Falls = (FallPose[])System.Enum.GetValues(typeof(FallPose));

        [UnityTest]
        public IEnumerator TerrainRiseOnStairs([ValueSource(nameof(Falls))] FallPose pose) =>
            RiseOnTerrain(pose, 0f);

        [UnityTest]
        public IEnumerator TerrainRiseOnRamp([ValueSource(nameof(Falls))] FallPose pose) =>
            RiseOnTerrain(pose, 17f);

        [UnityTest]
        public IEnumerator TerrainRiseOnSteepSlope() => RiseOnTerrain(FallPose.Side, 30f);

        IEnumerator RiseOnTerrain(FallPose pose, float angle)
        {
            bool steps = angle == 0f;
            bool side = pose == FallPose.Side || pose == FallPose.StoutSide;
            bool back = pose == FallPose.Back;
            string model = pose == FallPose.LargeMuzzle ? "longsnout" : pose == FallPose.StoutSide ? "stout" : "soft-plyukh";
            ushort size = (ushort)(pose == FallPose.LargeMuzzle ? 480 : 0);
            UseForm(model, size, 0, size);
            yield return null;
            var ramp = Quaternion.AngleAxis(-angle, Vector3.right);
            float gradient = Mathf.Tan(angle * Mathf.Deg2Rad);
            float Surface(float z) => steps ? .25f * Mathf.Clamp(Mathf.Floor(z + 1.5f) + 1, 0, 4) : z * gradient;
            if (steps)
            {
                for (int i = 1; i <= 4; i++)
                    Block("Step " + i, new Vector3(_start.x, .125f * i, i - 2f), new Vector3(3f, .25f * i, 1f));
            }
            else
                _floor.transform.SetPositionAndRotation(new Vector3(_start.x, 0, 0) + ramp * (Vector3.down * .5f), ramp);

            // Across deliberately places the pelvis closer to a riser than a standing capsule fits.
            float z = pose == FallPose.Across ? .36f : pose == FallPose.Downhill ? .2f : .03f;
            float yaw = pose == FallPose.Across ? 90 : pose == FallPose.Downhill || back ? 180 : 0;
            var rotation = ramp * Quaternion.Euler(0, yaw, 0) * Quaternion.AngleAxis(back ? -90 : 90, Vector3.right)
                * Quaternion.AngleAxis(side ? 90 : 0, Vector3.up);
            DropAt(new Vector3(_start.x, Surface(z) + .47f, z), rotation);
            yield return new WaitForSeconds(.85f);

            var ragdoll = _player.GetComponent("PlayerRagdoll");
            var cc = _player.GetComponent<CharacterController>();
            var hips = _animator.GetBoneTransform(HumanBodyBones.Hips);
            var chest = _animator.GetBoneTransform(HumanBodyBones.UpperChest);
            var neck = Displayed(HumanBodyBones.Neck);
            var head = Displayed(HumanBodyBones.Head);
            Vector3 fallen = hips.position;
            float ground = Surface(fallen.z);
            bool faceUp = Vector3.Dot(chest.forward, ramp * Vector3.up) > 0;
            if (!side) Assert.That(faceUp, Is.EqualTo(back));
            Assert.That(_animator.enabled, Is.False);
            using var mesh = new HeadContact(_animator, head);
            Assert.That(mesh.Clearance(Surface), Is.GreaterThan(-.015f));
            ragdoll.GetType().GetMethod("BeginGettingUp").Invoke(ragdoll, null);
            yield return null;
            Assert.That(_animator.GetCurrentAnimatorStateInfo(0).IsName(faceUp ? "GettingUpBack" : "GettingUp"), Is.True);
            Assert.That(Vector3.Distance(hips.position, fallen), Is.LessThan(.09f));

            var hand = Displayed(HumanBodyBones.LeftHand);
            var foot = Displayed(HumanBodyBones.LeftFoot);
            var wrist = _animator.GetBoneTransform(HumanBodyBones.LeftHand);
            var ankle = _animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var knee = Displayed(HumanBodyBones.LeftLowerLeg);
            var joint = _animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            int frame = 0;
            while (!cc.enabled && frame < 135)
            {
                Assert.That(Height - ground, Is.InRange(-.16f, .22f), $"Body height at frame {frame}");
                Assert.That(Vector3.Distance(head.position, neck.position), Is.LessThan(.25f), $"Neck at frame {frame}");
                if (frame >= 16)
                {
                    Assert.That(knee.position.y, Is.GreaterThanOrEqualTo(joint.position.y - .01f), $"Knee at frame {frame}");
                    Assert.That(Vector3.Distance(hand.position, wrist.position), Is.LessThan(.02f), $"Grip at frame {frame}");
                    Assert.That(Vector3.Distance(foot.position, ankle.position), Is.LessThan(.02f), $"Foot at frame {frame}");
                }
                if (frame % 2 == 0)
                    Assert.That(mesh.Clearance(Surface), Is.GreaterThan(-.015f), $"Head at frame {frame}");
                frame++;
                yield return null;
            }
            Assert.That(cc.enabled, Is.True);
            Assert.That(frame, Is.InRange(90, 134));
            Vector3 standing = _player.transform.position;
            yield return new WaitForSeconds(.25f);
            Assert.That(Grounded, Is.True);
            Assert.That(Vector3.Distance(standing, _player.transform.position), Is.LessThan(.05f), "Capsule pushed off support");
            Move(Vector2.right);
            yield return new WaitForSeconds(.35f);
            Assert.That(_player.transform.position.x - standing.x, Is.GreaterThan(.3f));
        }

        sealed class HeadContact : System.IDisposable
        {
            readonly SkinnedMeshRenderer _skin;
            readonly Mesh _mesh = new();
            readonly System.Collections.Generic.List<Vector3> _vertices = new();
            readonly System.Collections.Generic.List<int> _skull = new();

            public HeadContact(Animator animator, Transform head)
            {
                _skin = System.Array.Find(animator.GetComponentsInChildren<SkinnedMeshRenderer>(), s => s.name == "Plyukh Skin");
                int skull = System.Array.IndexOf(_skin.bones, head);
                var weights = _skin.sharedMesh.boneWeights;
                for (int j = 0; j < weights.Length; j++)
                    if (weights[j].boneIndex0 == skull && weights[j].weight0 > .5f)
                        _skull.Add(j);
                Assert.That(_skull, Is.Not.Empty);
            }

            public float Clearance(System.Func<float, float> surface)
            {
                _skin.BakeMesh(_mesh, true);
                _mesh.GetVertices(_vertices);
                float y = float.PositiveInfinity;
                foreach (int i in _skull)
                {
                    Vector3 point = _skin.transform.TransformPoint(_vertices[i]);
                    y = Mathf.Min(y, point.y - surface(point.z));
                }
                return y;
            }

            public void Dispose() => Object.Destroy(_mesh);
        }

        [UnityTest]
        public IEnumerator PlyukhPolishStopAccentsSettleWithoutMovingFeet([ValueSource(nameof(ClayForms))] string model)
        {
            UseForm(model, 0);
            Move(Vector2.up);
            yield return new WaitForSeconds(1f);
            Move(Vector2.zero);
            yield return new WaitForSeconds(.42f);
            var head = Displayed(HumanBodyBones.Head);
            var hips = Displayed(HumanBodyBones.Hips);
            var ankle = Displayed(HumanBodyBones.LeftFoot);
            // Measure reach in the chest frame. Stout also tips its whole torso forward.
            var chest = Displayed(HumanBodyBones.UpperChest);
            Vector3 NeckOffset() => Quaternion.Inverse(chest.rotation) * (head.position - chest.position);
            Vector3 reach = NeckOffset();
            float height = hips.position.y;
            Vector3 foot = ankle.position;
            yield return new WaitForSeconds(.36f);
            float forward = Vector3.Distance(reach, NeckOffset());
            float sink = hips.position.y - height;
            Assert.That(forward, Is.EqualTo(model == "longsnout" ? .075f : 0f).Within(.035f));
            Assert.That(sink, Is.EqualTo(model == "stout" ? .065f : 0f).Within(.035f));
            Assert.That(Vector3.Distance(foot, ankle.position), Is.LessThan(.055f));
        }

        [UnityTest]
        public IEnumerator PlyukhPolishFollowsAThrownPropBrieflyWithoutTurningThePlayer()
        {
            UseForm("soft-plyukh", 0);
            var grab = _player.GetComponent("PlayerGrab");
            var prop = PickUp(grab);
            yield return new WaitForSeconds(.52f);
            grab.GetType().GetMethod("Throw").Invoke(grab, null);
            yield return new WaitForSeconds(.14f);
            // Put the moving target off-centre so the usual forward look cannot satisfy this check.
            var rb = prop.GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.position = _start + new Vector3(2f, .55f, 2f);
            yield return new WaitForSeconds(.2f);
            var head = Displayed(HumanBodyBones.Head);
            Assert.That(head.forward.x, Is.GreaterThan(.19f));
            Assert.That(_animator.transform.forward, Is.EqualTo(Vector3.forward));
            yield return new WaitForSeconds(.32f);
            Assert.That(head.forward.x, Is.LessThan(.15f));
        }

        [UnityTest]
        public IEnumerator PlyukhPolishJumpLeadsWithOnePawAndAbsorbsTheLanding()
        {
            UseForm("soft-plyukh", 0);
            yield return null;
            var hips = Displayed(HumanBodyBones.Hips);
            float standing = hips.position.y;
            var left = Displayed(HumanBodyBones.LeftHand);
            var right = Displayed(HumanBodyBones.RightHand);
            Jump();
            float separation = 0f, dip = 0f;
            for (int i = 0; i < 48; i++)
            {
                yield return null;
                if (!Grounded)
                    separation = Mathf.Max(separation, Mathf.Abs(left.position.y - right.position.y));
                else
                    dip = Mathf.Max(dip, standing - hips.position.y);
            }
            Assert.That(separation, Is.InRange(.2f, .65f));
            Assert.That(dip, Is.InRange(.15f, .29f));
            Assert.That(Grounded, Is.True);
        }

        [UnityTest]
        public IEnumerator StepWalkWithoutJumpCanPauseAndBackOffTheRiser()
        {
            Block("Tread", new Vector3(_start.x, .125f, 2f), new Vector3(4f, .25f, 2f));
            Move(Vector2.up * .25f);
            for (int i = 0; i < 80 && Height < .055f; i++)
            {
                yield return null;
                Assert.That(Grounded, Is.True, "Approaching the riser");
            }

            // The rounded base is climbing, but the centre is still over the lower floor.
            Move(Vector2.zero);
            for (int i = 0; i < 20; i++)
            {
                yield return null;
                Assert.That(Grounded, Is.True, "Standing between treads");
            }
            Assert.That(_player.transform.position.z, Is.LessThan(1f));
            Assert.That(Height, Is.InRange(.04f, .24f));

            Move(Vector2.down * .25f);
            for (int i = 0; i < 20; i++)
            {
                yield return null;
                Assert.That(Grounded, Is.True, "Retreating to the lower floor");
            }
            Assert.That(Height, Is.EqualTo(0f).Within(.02f));
        }

        [UnityTest]
        public IEnumerator HighShelfStillNeedsAJump()
        {
            Block("High shelf", new Vector3(_start.x, .25f, 3f), new Vector3(4f, .5f, 4f));
            Move(Vector2.up);
            yield return new WaitForSeconds(.65f);
            Assert.That(_player.transform.position.z, Is.LessThan(1f));
            Assert.That(Height, Is.EqualTo(0f).Within(.02f));
            Jump();
            yield return new WaitForSeconds(.9f);
            Assert.That(_player.transform.position.z, Is.GreaterThan(1.5f));
            Assert.That(Height, Is.EqualTo(.5f).Within(.02f));
        }

        [UnityTest]
        public IEnumerator WalkingOffAShelfSkipsTakeoffAndDoesNotSnapDown()
        {
            SetEdge(.8f);
            Block("Lower path", new Vector3(_start.x, -1f, 4.8f), new Vector3(6f, 1f, 8f));
            Move(Vector2.up);
            for (int i = 0; i < 30 && Grounded; i++) yield return null;
            Assert.That(Grounded, Is.False);
            Assert.That(Height, Is.GreaterThan(-.25f));
            yield return null;
            Assert.That(_animator.GetFloat("AirPhase"), Is.GreaterThan(.8f));
            yield return new WaitForSeconds(.4f);
            Assert.That(Grounded, Is.True);
            Assert.That(Height, Is.EqualTo(-.5f).Within(.02f));
        }

        [UnityTest]
        public IEnumerator JumpUsesTheStrideAtTheApex([ValueSource(nameof(ClayForms))] string model)
        {
            UseForm(model, 0);
            yield return null;
            var left = Displayed(HumanBodyBones.LeftFoot);
            var right = Displayed(HumanBodyBones.RightFoot);
            var hand = Displayed(HumanBodyBones.LeftHand);
            var other = Displayed(HumanBodyBones.RightHand);
            float standing = 0f;
            foreach (bool sprint in new[] { false, true })
            {
                if (sprint)
                {
                    Move(Vector2.up, true);
                    yield return new WaitForSeconds(.55f);
                }
                Jump();
                float peak = 0f, stride = 0f, width = 0f;
                for (int i = 0; i < 47; i++)
                {
                    yield return null;
                    if (Height > peak)
                    {
                        peak = Height;
                        stride = left.position.z - right.position.z;
                    }
                    width = Mathf.Max(width, Mathf.Abs(hand.position.x - other.position.x));
                }
                Assert.That(Grounded, Is.True);
                Assert.That(peak, Is.EqualTo(1.2f).Within(.025f));
                Assert.That(width, Is.LessThan(1.1f), "Free arms should stay close through landing");
                if (!sprint) standing = stride;
                else Assert.That(stride, Is.GreaterThan(standing + .2f), "Lead knee and trailing heel separate in a leap");
            }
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
