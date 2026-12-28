#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace SporeSlop.Tests.PlayMode
{
    public partial class NetworkPlayerSceneTests
    {
        Component _lower, _upper;
        static bool Coupled(Component actor) => (bool)actor.GetType().GetProperty("Paired").GetValue(actor);
        static void OfferSeat(Component actor) => actor.GetType().GetMethod("Press", NonPublic).Invoke(actor, null);
        static void JumpFrom(Component actor)
        {
            var motor = actor.GetComponent("PlayerMovement");
            motor.GetType().GetMethod("TryJump").Invoke(motor, null);
        }

        IEnumerator ShoulderSetup(bool hostBelow = true, float startZ = 4.7f)
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            var peer = Object.Instantiate(_network.NetworkConfig.PlayerPrefab).GetComponent<NetworkObject>();
            peer.Spawn();
            yield return null;
            var local = _player.GetComponent("ShoulderRide");
            var remote = peer.GetComponent("ShoulderRide");
            _lower = hostBelow ? local : remote;
            _upper = hostBelow ? remote : local;
            void Spot(Component who, float z, Vector3 direction)
            {
                var move = who.GetComponent("PlayerMovement");
                move.GetType().GetMethod("ResetState").Invoke(move, new object[] {
                    new Vector3(-4.8f,1.08f,z),Quaternion.LookRotation(direction),true,null });
            }
            Spot(_lower, startZ, Vector3.forward);
            Spot(_upper, startZ + 1.1f, Vector3.back);
            Physics.SyncTransforms();
            yield return new WaitForSeconds(.16f);
        }

        void BoardPair()
        {
            OfferSeat(_lower);
            Assert.That(Coupled(_upper), Is.False);
            OfferSeat(_upper);
            Assert.That(Coupled(_lower) && Coupled(_upper), Is.True,"Both choose T to board");
            Assert.That(_upper.GetComponent<CharacterController>().enabled, Is.False);
        }

        [UnityTest]
        public IEnumerator ShoulderRideRequiresFreshReplyAndFreeHands()
        {
            yield return ShoulderSetup();
            yield return PressEggKey(Key.T);
            Assert.That(Coupled(_lower), Is.False);
            var genes = _upper.GetComponent("NetworkGenes");
            string Hint() => (string)genes.GetType().GetMethod("Hint").Invoke(genes,null);
            Assert.That(Hint(), Does.Contain("Забраться"));
            yield return new WaitForSeconds(2.35f);
            Assert.That(Hint() ?? "",Does.Not.Contain("Забраться"));
            Assert.That(Coupled(_upper), Is.False);
            var cone = Cones()[0].GetComponent<Rigidbody>();
            SetInBrook(cone,_lower.transform.position + Vector3.forward * .58f);
            yield return new WaitForFixedUpdate();
            yield return null;
            yield return PressEggKey(Key.E);
            var grab = _lower.GetComponent("PlayerGrab");
            Assert.That(grab.GetType().GetProperty("Held").GetValue(grab), Is.Not.Null);
            yield return new WaitForSeconds(.7f);
            OfferSeat(_lower);
            OfferSeat(_upper);
            Assert.That(Coupled(_upper),Is.False);
        }

        [UnityTest]
        public IEnumerator ShoulderRideSpaceKeepsRunAndRestoresControl()
        {
            yield return ShoulderSetup(false);
            OfferSeat(_lower);
            yield return PressEggKey(Key.T);
            Assert.That(Coupled(_upper),Is.True);
            var motor = _lower.GetComponent("PlayerMovement");
            Drive(motor,Vector2.up);
            yield return new WaitForSeconds(.45f);
            Assert.That(Value(motor,"HorizontalSpeed"),Is.EqualTo(3.2f).Within(.15f));
            Assert.That(_upper.transform.position.y - _lower.transform.position.y,Is.EqualTo(.57f).Within(.04f));
            var start = _upper.transform.position;
            yield return PressEggKey(Key.Space);
            Assert.That(Coupled(_lower) || Coupled(_upper),Is.False);
            Assert.That(_upper.GetComponent<CharacterController>().enabled);
            yield return new WaitForSeconds(.26f);
            Assert.That(_upper.transform.position.z - start.z,Is.GreaterThan(.63f));
            Assert.That(_upper.transform.position.y - start.y,Is.GreaterThan(.85f));
            yield return new WaitForSeconds(.8f);
            Assert.That(Coupled(_upper),Is.False);
        }

        [UnityTest]
        public IEnumerator ShoulderRideSharedJumpAddsMomentumOnce()
        {
            yield return ShoulderSetup();
            BoardPair();
            var start = _upper.transform.position;
            JumpFrom(_lower);
            yield return new WaitForSeconds(.095f);
            Assert.That(_upper.transform.position.y - start.y,Is.GreaterThan(.34f));
            var other = _upper.GetComponent("PlayerMovement");
            Drive(other,Vector2.right);
            JumpFrom(_upper);
            JumpFrom(_upper);
            yield return null;
            yield return null;
            Assert.That(Coupled(_upper),Is.False);
            Assert.That(Value(other,"VerticalVelocity"),Is.InRange(7f,10.8f));
            yield return new WaitForSeconds(.3f);
            Assert.That(_upper.transform.position.x-start.x,Is.GreaterThan(.55f));
            Assert.That(_upper.transform.position.y-start.y, Is.InRange(2f, 2.45f));
            yield return Until(() => Value(other, "VerticalVelocity") <= 0f, "Rider reached apex");
            Assert.That(_upper.transform.position.y-start.y, Is.EqualTo(2.4f).Within(.08f));
        }

        [UnityTest]
        public IEnumerator ShoulderRideLeafPlusRiderAddsOnlyOneJumpHeight()
        {
            yield return ShoulderSetup();
            var center = SpringPad().position + Vector3.up * 1.08f;
            PlacePlayer(center - Vector3.right * .55f, Vector3.right);
            SetRider(_upper, center + Vector3.right * .55f, Vector3.left);
            yield return PushTicks(28);
            BoardPair();
            yield return PushTicks(25);
            float seat = _upper.transform.position.y;
            JumpFrom(_lower);
            yield return new WaitForSeconds(.23f);
            Assert.That(Coupled(_upper));
            JumpFrom(_upper);
            yield return Until(() => !Coupled(_upper), "Rider left the spring pair");
            var motor = _upper.GetComponent("PlayerMovement");
            yield return Until(() => Value(motor, "VerticalVelocity") <= 0f, "Rider reached apex");
            Assert.That(_upper.transform.position.y - seat, Is.EqualTo(2.45f + 1.2f).Within(.12f));
        }

        [UnityTest]
        public IEnumerator ShoulderRideEdgeFixPreservesSoloJumpFromLeafCentre()
        {
            float previous = Time.captureDeltaTime;
            var motor = _player.GetComponent("PlayerMovement");
            try
            {
                foreach (int fps in new[] { 30, 60 })
                {
                    Time.captureDeltaTime = 1f / fps;
                    // Centre start barely touches the rounded lip before the
                    // projected centre crosses it. The player keeps moving in.
                    PlacePlayer(new Vector3(31.27f, 1.79f, -2.61f), Vector3.right);
                    yield return new WaitForSeconds(.4f);
                    Drive(motor, Vector2.right);
                    LeafJump(motor);
                    yield return new WaitForSeconds(1.15f);
                    Drive(motor, Vector2.zero);
                    Assert.That(_player.transform.position.x, Is.GreaterThan(34f), $"{fps} Hz");
                    Assert.That(_player.transform.position.y, Is.EqualTo(3.13f).Within(.05f));
                }
            }
            finally
            {
                Time.captureDeltaTime = previous;
            }
        }

        [UnityTest]
        public IEnumerator ShoulderRideNoAirStepOntoDenFromLowerTrail()
        {
            yield return ShoulderSetup();
            var start = new Vector3(19.45f, 1.58f, 4.22f);
            PlacePlayer(start, Vector3.forward);
            SetRider(_upper, start + new Vector3(.91f, 0f, .48f), Vector3.back);
            yield return new WaitForSeconds(.25f);
            BoardPair();
            var capsule = _upper.GetComponent<CharacterController>();
            float step = capsule.stepOffset;
            Assert.That(step, Is.GreaterThan(.2f));
            var motor = _upper.GetComponent("PlayerMovement");
            Drive(motor, Vector2.up);
            JumpFrom(_lower);
            yield return new WaitForSeconds(.11f);
            JumpFrom(_upper);
            yield return Until(() => !Coupled(_upper), "Rider leapt towards the den");
            yield return new WaitForSeconds(1.15f);
            Drive(motor, Vector2.zero);
            Assert.That(_upper.transform.position.z, Is.GreaterThan(5.35f), "Reached the lip");
            Assert.That(_upper.transform.position.y, Is.EqualTo(start.y).Within(.08f));
            Assert.That(capsule.stepOffset, Is.EqualTo(step));
        }

        [UnityTest]
        public IEnumerator ShoulderRideRockEdgeCannotSupportTwoDanglingFeet()
        {
            yield return ShoulderSetup();
            // The missed sideways jump beside the brook. The bottom of the
            // capsule catches a triangle but both paws are over the sand.
            SetRider(_upper, new Vector3(-1.343f, 3.30f, 8.039f), Vector3.right);
            yield return new WaitForSeconds(.85f);
            Assert.That(_upper.transform.position.y, Is.EqualTo(1.08f).Within(.05f));
            var motor = _upper.GetComponent("PlayerMovement");
            Assert.That((bool)motor.GetType().GetProperty("IsGrounded").GetValue(motor));
            JumpFrom(_upper);
            yield return new WaitForSeconds(.14f);
            Assert.That(_upper.transform.position.y, Is.GreaterThan(1.6f));

            // The narrow fin at the den uses a box rather than the brook mesh.
            SetRider(_upper, new Vector3(16.75f, 4.38f, 9.5f), Vector3.forward);
            yield return new WaitForSeconds(.95f);
            Assert.That(_upper.transform.position.y, Is.EqualTo(1.58f).Within(.05f));
            Assert.That((bool)motor.GetType().GetProperty("IsGrounded").GetValue(motor));
        }

        [UnityTest]
        public IEnumerator ShoulderRideRockEdgePlantsBothPawsAndLetsRiderJumpAgain()
        {
            yield return ShoulderSetup();
            SetRider(_upper, new Vector3(-.48f, 3.56f, 7.99f), Vector3.right);
            var rig = _upper.GetComponentInChildren<Animator>();
            rig.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            yield return new WaitForSeconds(.8f);
            Assert.That(_upper.transform.position.y, Is.EqualTo(3.36f).Within(.05f));
            foreach (var bone in new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
            {
                var point = rig.GetBoneTransform(bone).position;
                Assert.That(Physics.Raycast(point + Vector3.up * .1f, Vector3.down, out var hit,
                    .30f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), Is.True, bone.ToString());
                Assert.That(hit.normal.y, Is.GreaterThan(.7f), bone.ToString());
                Assert.That(hit.point.y, Is.EqualTo(2.28f).Within(.04f), bone.ToString());
            }
            JumpFrom(_upper);
            yield return new WaitForSeconds(.14f);
            Assert.That(_upper.transform.position.y, Is.GreaterThan(3.9f));
        }

        [UnityTest]
        public IEnumerator ShoulderRideCarrierSetsDownAndCanUseHandsAgain()
        {
            yield return ShoulderSetup();
            BoardPair();
            yield return PressEggKey(Key.E);
            Assert.That(Coupled(_lower));
            Assert.That((bool)_lower.GetComponent("PlayerGrab").GetType().GetProperty("ReadyToCatch")
                .GetValue(_lower.GetComponent("PlayerGrab")),Is.False);
            yield return PressEggKey(Key.T);
            yield return new WaitForSeconds(.2f);
            Assert.That(Coupled(_upper),Is.False);
            Assert.That(_upper.GetComponent<CharacterController>().enabled);
            // The carrier stands on the new brook approach and the rider
            // can step down to the flat. Compare both against their own ground.
            var ground = GameObject.Find("BrineRun/Ground").GetComponent<MeshCollider>();
            float HeightAboveSand(Component actor)
            {
                var point = actor.transform.position;
                Assert.That(ground.Raycast(new Ray(point, Vector3.down), out var hit, 2f));
                return point.y - hit.point.y;
            }
            Assert.That(HeightAboveSand(_upper), Is.EqualTo(HeightAboveSand(_lower)).Within(.12f));
            Assert.That(Field<bool>(_upper.GetComponent("PlayerMovement"), "IsGrounded"));
            yield return PressEggKey(Key.E);
            Assert.That((bool)_lower.GetComponent("PlayerGrab").GetType().GetProperty("ReadyToCatch")
                .GetValue(_lower.GetComponent("PlayerGrab")),Is.True);
        }

        [UnityTest]
        public IEnumerator ShoulderRideLosesSupportOnDespawn()
        {
            yield return ShoulderSetup(false);
            BoardPair();
            _lower.GetComponent<NetworkObject>().Despawn();
            yield return null;
            Assert.That(Coupled(_upper),Is.False);
            Assert.That(_upper.GetComponent<CharacterController>().enabled);
            yield return new WaitForSeconds(.34f);
            var start = _upper.transform.position;
            yield return PressEggKey(Key.Space);
            yield return new WaitForSeconds(.21f);
            Assert.That(_upper.transform.position.y-start.y,Is.GreaterThan(.6f));
        }

        [UnityTest]
        public IEnumerator ShoulderRideOnlyStrongHitSeparates()
        {
            yield return ShoulderSetup();
            BoardPair();
            var m = _lower.GetComponent("PlayerMovement");
            var hit = m.GetType().GetMethod("HitByProp",NonPublic);
            hit.Invoke(m,new object[]{Vector3.right,2.7f});
            yield return null;
            Assert.That(Coupled(_lower));
            hit.Invoke(m,new object[]{Vector3.right,8f});
            yield return null;
            Assert.That(Coupled(_lower) || Coupled(_upper),Is.False);
            Assert.That(_upper.GetComponent<CharacterController>().enabled);
        }

        [UnityTest]
        public IEnumerator ShoulderRideResetOrDisableRestoresRider()
        {
            yield return ShoulderSetup();
            BoardPair();
            PlacePlayer(new Vector3(-3.4f,1.08f,4f), Vector3.back);
            Assert.That(Coupled(_upper) || Coupled(_lower),Is.False);
            Assert.That(_upper.GetComponent<CharacterController>().enabled);
            yield return new WaitForSeconds(.45f);
            PlacePlayer(_upper.transform.position + Vector3.forward * 1.05f,Vector3.back);
            yield return new WaitForSeconds(.12f);
            OfferSeat(_upper);
            OfferSeat(_lower);
            Assert.That(Coupled(_upper));
            ((Behaviour)_upper.GetComponent("PlayerMovement")).enabled = false;
            Assert.That(Coupled(_lower) || Coupled(_upper),Is.False);
            Assert.That(_lower.GetComponent<CharacterController>().enabled);
        }

        static void SetRider(Component upper, Vector3 position, Vector3 direction)
        {
            var motor = upper.GetComponent("PlayerMovement");
            motor.GetType().GetMethod("ResetState").Invoke(motor,
                new object[] { position, Quaternion.LookRotation(direction), true, null });
            Physics.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator ShoulderRideCameraGivesThePairRoomAtHazel()
        {
            yield return ShoulderSetup();
            using var axes = new UnityEditor.SerializedObject(ScriptedCamera());
            SetPan(axes,0f);
            axes.FindProperty("TiltAxis.Value").floatValue = 16f;
            axes.ApplyModifiedPropertiesWithoutUndo();
            BoardPair();
            yield return new WaitForSeconds(.85f);
            var view = Camera.main;
            var crown = ArchBranch.transform.Find("Bent stem/Crown").GetComponent<Renderer>();
            var head = _upper.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head);
            Vector3 a = view.WorldToViewportPoint(crown.bounds.center);
            Vector3 b = view.WorldToViewportPoint(head.position);
            Assert.That((a.x-b.x)*view.aspect,Is.GreaterThan(.23f),"Foliage blocks the passenger");
            Assert.That(b.y,Is.InRange(.15f,.84f));
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(view.transform.eulerAngles.y,0f)),Is.LessThan(.15f));
        }

        [UnityTest]
        public IEnumerator ShoulderRideForwardJumpClearsCarrier()
        {
            yield return ShoulderSetup();
            BoardPair();
            var high = _upper.GetComponent("PlayerMovement");
            Drive(high,Vector2.up);
            var position = _lower.transform.position;
            JumpFrom(_upper);
            yield return new WaitForSeconds(.65f);
            Assert.That(_upper.transform.position.z-position.z,Is.GreaterThan(.77f),
                "A forward exit should pass beyond the lower player's head");
            Assert.That(Vector3.Distance(_lower.transform.position, position),Is.LessThan(.08f));
        }

        [UnityTest]
        public IEnumerator ShoulderRideSharesLeafOnlyOnce()
        {
            yield return ShoulderSetup();
            var center = SpringPad().position + Vector3.up * 1.08f;
            PlacePlayer(center - Vector3.right * .55f,Vector3.right);
            SetRider(_upper,center + Vector3.right * .55f,Vector3.left);
            yield return PushTicks(28);
            BoardPair();
            yield return PushTicks(25);
            float takeoff = _lower.transform.position.y;
            var lower = _lower.GetComponent("PlayerMovement");
            JumpFrom(_lower);
            yield return Until(() => Value(lower,"VerticalVelocity") > 5f,"Leave spring");
            yield return Until(() => Value(lower,"VerticalVelocity") <= 0f,"Apex");
            Assert.That(Coupled(_upper));
            Assert.That(_lower.transform.position.y-takeoff,Is.InRange(2.25f,2.7f));
            Assert.That(_upper.transform.position.y-_lower.transform.position.y,Is.EqualTo(.57f).Within(.04f));
            OfferSeat(_lower);
            Assert.That(Coupled(_upper),Is.False);
            Assert.That(Value(_upper.GetComponent("PlayerMovement"),"VerticalVelocity"),
                Is.EqualTo(Value(lower,"VerticalVelocity")).Within(.01f));
        }

        [UnityTest]
        public IEnumerator ShoulderRideKeepsSlideOnClayAndPassengerCannotSteer()
        {
            yield return ShoulderSetup();
            var start = new Vector3(-.72f,1.08f,ClayZ);
            PlacePlayer(start,Vector3.right);
            SetRider(_upper,start + Vector3.right * 1.1f,Vector3.left);
            yield return PushTicks(12);
            BoardPair();
            var lower = _lower.GetComponent("PlayerMovement");
            Drive(_upper.GetComponent("PlayerMovement"),Vector2.up);
            Drive(lower,Vector2.right);
            yield return Until(() => Value(lower,"HorizontalSpeed") > 3.1f,"Gain speed on clay");
            Drive(lower,Vector2.zero);
            float x = _upper.transform.position.x;
            yield return new WaitForSeconds(.21f);
            Assert.That(Coupled(_lower));
            Assert.That(_upper.transform.position.x - x,Is.GreaterThan(.32f));
            Assert.That(_lower.transform.position.z, Is.EqualTo(ClayZ).Within(.06f));
            JumpFrom(_upper);
            yield return new WaitForSeconds(.2f);
            Assert.That(_upper.transform.position.z,Is.GreaterThan(ClayZ+.25f));
        }

        [UnityTest]
        public IEnumerator ShoulderRideRejectsLowRoofAndSeparatesAtLintel()
        {
            // Keep the entire run-up and lintel on level sand, below the brook slope.
            yield return ShoulderSetup(startZ: .4f);
            var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                roof.transform.localScale = new Vector3(3f,.2f,1.4f);
                roof.transform.position = _lower.transform.position + Vector3.up * 1.32f;
                Physics.SyncTransforms();
                OfferSeat(_lower);
                OfferSeat(_upper);
                Assert.That(Coupled(_upper),Is.False);
                roof.transform.position += Vector3.forward * 2.4f;
                Physics.SyncTransforms();
                yield return new WaitForSeconds(2.98f);
                BoardPair();
                Drive(_lower.GetComponent("PlayerMovement"),Vector2.up);
                yield return new WaitForSeconds(.83f);
                Assert.That(Coupled(_lower) || Coupled(_upper),Is.False);
                Assert.That(_upper.GetComponent<CharacterController>().enabled);
                Assert.That(_upper.transform.position.z, Is.LessThan(roof.transform.position.z-.65f));
            }
            finally { Object.Destroy(roof); }
        }
    }
}
#endif
