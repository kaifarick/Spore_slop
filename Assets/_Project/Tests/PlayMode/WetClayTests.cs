#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace SporeSlop.Tests.PlayMode
{
    public partial class NetworkPlayerSceneTests
    {
        const float ClayZ = 3.35f;
        const float DryZ = .35f;

        [UnityTest]
        public IEnumerator ClayStoppingTurningAndReefPlates()
        {
            var movement = _player.GetComponent("PlayerMovement");
            float distance = 0;
            IEnumerator Coast(float z)
            {
                PlacePlayer(new Vector3(-.72f, 1.08f, z), Vector3.right);
                Drive(movement, Vector2.right);
                yield return Until(() => Field<float>(movement, "HorizontalSpeed") > 3.95f, "Reach walk speed");
                float x = _player.transform.position.x;
                Drive(movement, Vector2.zero);
                yield return Until(() => Field<float>(movement, "HorizontalSpeed") < .06f, "Come to rest");
                distance = _player.transform.position.x - x;
                Assert.That(Field<bool>(movement, "IsGrounded"));
            }

            yield return Coast(DryZ);
            float dry = distance;
            yield return Coast(ClayZ);
            float wet = distance;
            Assert.That(wet, Is.InRange(dry * 2.7f, 1.6f));

            PlacePlayer(new Vector3(-.72f, 1.08f, ClayZ), Vector3.right);
            Drive(movement, Vector2.right);
            yield return Until(() => Field<float>(movement, "HorizontalSpeed") > 3.95f, "Approach turn");
            var at = _player.transform.position;
            Drive(movement, Vector2.down);
            yield return new WaitForSeconds(.23f);
            var delta = _player.transform.position - at;
            Assert.That(delta.x, Is.GreaterThan(.59f), "Inertia across a sharp turn");
            Assert.That(delta.z, Is.LessThan(-.045f), "Steering is still possible");
            Drive(movement, Vector2.zero);
            yield return Absorb(SelectTrait(Spores().First(), "ReefPlates"));
            yield return Coast(ClayZ);
            Debug.Log($"[Clay] stop dry={dry:F3} clay={wet:F3} plates={distance:F3}, turn={delta:F2}");
            Assert.That(distance, Is.InRange(dry * 1.15f, wet * .75f));
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator ClayExitRestoresGripWithoutBlockingJumpOrPush()
        {
            var movement = _player.GetComponent("PlayerMovement");
            PlacePlayer(new Vector3(.35f, 1.08f, ClayZ), Vector3.right);
            var stone = Boulder;
            stone.position = new Vector3(1.73f, .9f, ClayZ);
            stone.linearVelocity = stone.angularVelocity = Vector3.zero;
            Physics.SyncTransforms();
            Drive(movement, Vector2.right);
            yield return Until(() => Pushing(movement), "Hands make contact on clay");
            yield return PushTicks(20);
            Assert.That(stone.linearVelocity.x, Is.InRange(.35f, 1.4f));
            movement.GetType().GetMethod("TryJump").Invoke(movement, null);
            yield return Until(() => !Field<bool>(movement, "IsGrounded"), "Jump despite slip");
            Assert.That(Pushing(movement), Is.False);
            Drive(movement, Vector2.zero);
            yield return Until(() => Field<bool>(movement, "IsGrounded"), "Land again");

            PlacePlayer(new Vector3(.45f, 1.08f, ClayZ), Vector3.back);
            Drive(movement, Vector2.down);
            yield return Until(() => _player.transform.position.z < 2.15f, "Cross onto dry sand");
            float z = _player.transform.position.z;
            Drive(movement, Vector2.zero);
            yield return Until(() => Field<float>(movement, "HorizontalSpeed") < .06f, "Dry braking restored");
            Assert.That(z - _player.transform.position.z, Is.InRange(.19f, .4f));
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator ClayRollAndReturnToSand()
        {
            var stone = Boulder;
            float drag = stone.linearDamping;
            float distance = 0;
            IEnumerator Roll(float z)
            {
                stone.position = new Vector3(-.33f, .9f, z);
                stone.linearVelocity = Vector3.right * 3f;
                stone.angularVelocity = Vector3.back * (3f / .9f);
                yield return PushTicks(40);
                distance = stone.position.x + .33f;
            }
            PlacePlayer(new Vector3(-3f,1.08f,-1f), Vector3.left);
            yield return Roll(DryZ);
            float dry = distance;
            yield return Roll(ClayZ);
            Debug.Log($"[Clay] roll 40 ticks dry={dry:F3} clay={distance:F3}");
            Assert.That(distance, Is.GreaterThan(dry * 1.22f));
            Assert.That(stone.linearDamping, Is.LessThan(drag * .5f));
            stone.linearVelocity = Vector3.back * 3f;
            stone.angularVelocity = Vector3.left * (3f / .9f);
            yield return PushTicks(24);
            Assert.That(stone.position.z, Is.LessThan(2.42f));
            Assert.That(stone.linearDamping, Is.EqualTo(drag).Within(.001f));
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator ClayConeGlidesThenRecoversItsOwnFriction()
        {
            var body = Cones()[0].GetComponent<Rigidbody>();
            var hull = body.GetComponent<Collider>();
            float drag = body.linearDamping;
            var original = hull.sharedMaterial;
            float distance = 0;
            IEnumerator Skim(float z)
            {
                body.position = new Vector3(0, .41f, z);
                body.rotation = Quaternion.identity;
                body.linearVelocity = body.angularVelocity = Vector3.zero;
                yield return PushTicks(12);
                float x = body.position.x;
                body.linearVelocity = Vector3.right * 3f;
                yield return PushTicks(30);
                distance = body.position.x - x;
            }
            yield return Skim(DryZ);
            float dry = distance;
            yield return Skim(ClayZ);
            Debug.Log($"[Clay] cone 30 ticks dry={dry:F3} clay={distance:F3}");
            Assert.That(distance, Is.GreaterThan(dry + .32f));
            Assert.That(hull.sharedMaterial.dynamicFriction, Is.LessThan(.15f));
            body.linearVelocity = new Vector3(0, 5f, -3f);
            yield return PushTicks(5);
            Assert.That(hull.sharedMaterial, Is.EqualTo(original), "Airborne");
            Assert.That(body.linearDamping, Is.EqualTo(drag));
            yield return PushTicks(55);
            Assert.That(hull.sharedMaterial, Is.EqualTo(original), "Dry landing");
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator ClayShellRecoversOnPickupAndRunRestart()
        {
            yield return PickSnack();
            yield return PressEggKey(Key.Q);
            var body = Orchard().Single(o => Field<bool>(o.GetComponent("SaltNut"), "IsShell")).GetComponent<Rigidbody>();
            var hull = body.GetComponent<Collider>();
            var original = hull.sharedMaterial;
            float spin = body.angularDamping;
            PlacePlayer(new Vector3(.3f,1.08f,ClayZ),Vector3.right);
            yield return PushTicks(12);
            Grab();
            yield return Until(() => hull.sharedMaterial != original, "Shell reaches the clay");
            yield return new WaitForSeconds(.65f);
            PlacePlayer(new Vector3(body.position.x, 1.08f, body.position.z - .64f), Vector3.forward);
            yield return PushTicks(10);
            var scan = _player.GetComponent("PlayerInteraction");
            var detected = (Transform)scan.GetType().GetMethod("DetectInteractable", NonPublic)
                .Invoke(scan, new object[] {false});
            Assert.That(hull.sharedMaterial, Is.Not.EqualTo(original));
            Assert.That(detected, Is.EqualTo(body.transform));
            Grab();
            yield return Until(() => body.isKinematic, "Pick up the shell");
            Assert.That(hull.sharedMaterial, Is.EqualTo(original));
            Assert.That(body.angularDamping, Is.EqualTo(spin));
            var cone = Cones()[1].GetComponent<Rigidbody>();
            var normal = cone.GetComponent<Collider>().sharedMaterial;
            SendDown(cone, new Vector3(3,0,ClayZ));
            yield return Until(() => cone.GetComponent<Collider>().sharedMaterial != normal, "Cone settles");
            var run = Nest().GetComponent("NetworkForage");
            run.GetType().GetMethod("Restart", NonPublic).Invoke(run, null);
            yield return PushTicks(3);
            Assert.That(cone.GetComponent<Collider>().sharedMaterial, Is.EqualTo(normal));
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator ClaySkidStopsShortOfASecondTarget()
        {
            Time.captureDeltaTime = 0f;
            PlacePlayer(new Vector3(2f, 1.08f, 0), Vector3.left);
            var cones = Cones();
            var cone = cones[0].GetComponent<Rigidbody>();
            SendDown(cone, Plate + Vector3.right * 1.28f);
            yield return Until(() => RamPhase == "Warn", "The right rim rings");
            SendDown(cone, Vector3.right * 3);
            SendDown(Boulder, Vector3.right * 5);
            yield return Until(() => RamPhase == "Rush", "Charge");
            var stop = Field<Vector3>(Ram,"Destination");
            var forward = (stop - RamAt).normalized;
            var target = cones[1].GetComponent<Rigidbody>();
            target.position = stop + forward * 1.84f + Vector3.up * .39f;
            target.rotation = Quaternion.identity;
            target.linearVelocity = target.angularVelocity = Vector3.zero;
            yield return Until(() => RamPhase == "Miss", "No target at the ringing point");
            var before = target.position;
            yield return new WaitForSeconds(.58f);
            float slide = Vector3.Distance(stop, RamAt);
            Assert.That(slide, Is.InRange(.18f, .88f), "Coast only as far as the second prop");
            Assert.That(Vector3.Distance(before, target.position), Is.LessThan(.06f), "No second kick");
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator ClayRamOvershootsAnEmptyRimAndWalksBack()
        {
            Time.captureDeltaTime = 0f;
            PlacePlayer(new Vector3(2f, 1.08f, 0), Vector3.left);
            var cone = Cones()[0].GetComponent<Rigidbody>();
            SendDown(cone, Plate + Vector3.right * 1.28f);
            yield return Until(() => RamPhase == "Warn", "The right rim rings");
            SendDown(cone, Vector3.right * 3);
            SendDown(Boulder, Vector3.right * 5);
            yield return Until(() => RamPhase == "Rush", "Charge");
            var stop = Field<Vector3>(Ram,"Destination");
            yield return Until(() => RamPhase == "Miss", "No target");
            yield return new WaitForSeconds(.56f);
            float slide = Vector3.Distance(stop, RamAt);
            Debug.Log($"[Clay] overshoot={slide:F3} from {stop:F2} to {RamAt:F2}");
            Assert.That(slide, Is.InRange(.65f, 1.15f));
            Assert.That(Field<bool>(ArchBranch,"Ripe"));
            yield return Until(() => RamPhase == "Graze", "Return home");
            Assert.That(Vector3.Distance(RamAt, Pasture), Is.LessThan(.05f));
            CheckQuiet();
        }
    }
}
#endif
