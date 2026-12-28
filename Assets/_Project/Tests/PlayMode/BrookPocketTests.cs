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
        Component Pocket => Nest().transform.Find("Reed pocket").GetComponent("ReedPocket");
        bool Folded => Field<bool>(Pocket, "Open");
        void CheckGap(bool open)
        {
            Assert.That(Folded, Is.EqualTo(open));
            var stems = Pocket.GetComponents<BoxCollider>();
            Assert.That(stems, Has.Length.EqualTo(3));
            Assert.That(stems.All(c => c.enabled != open), "Visible and physical state agree");
        }

        [UnityTest]
        public IEnumerator BrookPocketKeepsSideFeedLeavesCentreFreeAndReleasesBothOnSprint()
        {
            var cones = Cones().Select(c => c.GetComponent<Rigidbody>()).ToArray();
            SetInBrook(cones[0],new Vector3(-3.92f,-.21f,19.72f));
            SetInBrook(cones[1],new Vector3(-3.98f,-.21f,19.24f));
            SetInBrook(cones[2],new Vector3(-4.8f,.26f,11.38f));
            yield return Until(() => cones[2].position.z > 20.8f, "Normal right current bypasses both reeds");
            Assert.That(cones[2].position.x, Is.GreaterThan(-3.5f));
            foreach (var cone in cones.Take(2))
                Assert.That(cone.position.z, Is.InRange(19f,19.91f));
            CheckGap(false);
            var mover = _player.GetComponent("PlayerMovement");
            PlacePlayer(new Vector3(-4.26f,.61f,17.4f),Vector3.forward);
            mover.GetType().GetMethod("SetWorldMoveInput").Invoke(mover, new object[]{Vector2.up,true});
            yield return Until(() => Folded, "Break with the body even with two cones at the lip");
            CheckGap(true);
            Drive(mover, Vector2.zero);
            yield return Until(() => cones.Take(2).All(c => c.position.z > 20.9f), "Both drift downstream");
            Assert.That(cones.Take(2).All(c => c.position.x > -4f && !c.isKinematic));
            var run = Nest().GetComponent("NetworkForage");
            run.GetType().GetMethod("Restart",NonPublic).Invoke(run,null);
            yield return PushTicks(4);
            CheckGap(false);
            Assert.That(cones.Take(2).All(c => c.position.z < 8));
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator BrookPocketGrabEatAndDropSameShellThenReleaseItWithAThrow()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            yield return WaitForHazel();
            var nut = Orchard().First();
            var body = nut.GetComponent<Rigidbody>();
            SetInBrook(body,new Vector3(-3.89f,-.16f,19.63f));
            PlacePlayer(new Vector3(-4.41f,.59f,19.63f),Vector3.right);
            yield return PushTicks(40);
            Assert.That(body.position.z, Is.InRange(19.2f,19.95f));
            yield return PressEggKey(Key.E);
            Assert.That(body.isKinematic,"Pick up from the sandbar");
            yield return PressEggKey(Key.Q);
            Assert.That(Field<bool>(nut.GetComponent("SaltNut"),"IsShell"));
            yield return PressEggKey(Key.E);
            yield return PushTicks(60);
            CheckGap(false);
            Assert.That(body.isKinematic, Is.False);
            Assert.That(body.position.z, Is.InRange(19.2f,19.95f));
            var cone = Cones().First().GetComponent<Rigidbody>();
            PlacePlayer(new Vector3(-4.24f,.55f,17.6f),Vector3.forward);
            SetInBrook(cone,new Vector3(-4.24f,-.11f,18.19f));
            yield return PushTicks(6);
            Grab();
            yield return PushTicks(12);
            Assert.That(cone.isKinematic, "Ready to throw");
            Grab(true);
            yield return PushTicks(40);
            CheckGap(true);
            yield return Until(() => body.position.z > 20.8f,"Shell escapes on its own");
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator BrookPocketStoneBreaksUnderSinglePlayerPush()
        {
            var stone = Boulder;
            SetInBrook(stone,new Vector3(-3.19f,-.09f,17.42f));
            var mover = _player.GetComponent("PlayerMovement");
            PlacePlayer(new Vector3(-3.22f,.25f,16.03f),Vector3.forward);
            Drive(mover,Vector2.up);
            yield return PushTicks(33);
            Assert.That(Pushing(mover), Is.True);
            yield return PushTicks(90);
            Drive(mover,Vector2.zero);
            CheckGap(true);
            Assert.That(stone.position.z, Is.GreaterThan(19.2f));
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator BrookPocketWalkAndSlowContactKeepItClosedAndOccupantsDelayReturn()
        {
            var mover = _player.GetComponent("PlayerMovement");
            PlacePlayer(new Vector3(-4.24f,.56f,17.4f), Vector3.forward);
            Drive(mover,Vector2.up);
            yield return PushTicks(60);
            Drive(mover, Vector2.zero);
            CheckGap(false);
            PlacePlayer(new Vector3(-5.3f,.6f,19),Vector3.forward);
            var cones = Cones().Select(c => c.GetComponent<Rigidbody>()).ToArray();
            SetInBrook(cones[0],new Vector3(-4.23f,.27f,19.5f));
            cones[0].linearVelocity = Vector3.forward*1.6f;
            yield return PushTicks(20);
            CheckGap(false);
            SetRate(Pocket,"returnDelay",1.3f);
            // Simultaneous hits from opposite sides, no hidden blocking face.
            SetInBrook(cones[0],new Vector3(-4.23f,.18f,19.45f));
            SetInBrook(cones[1],new Vector3(-4.23f,.18f,20.67f));
            cones[0].linearVelocity = Vector3.forward*6;
            cones[1].linearVelocity = Vector3.back*6;
            yield return PushTicks(12);
            CheckGap(true);
            SetInBrook(cones[0],new Vector3(1,.4f,5));
            SetInBrook(cones[1],new Vector3(2,.4f,5));
            PlacePlayer(new Vector3(-4.24f,.56f,20.06f),Vector3.forward);
            yield return PushTicks(95);
            CheckGap(true);
            // Keep a body on the dry part while the player leaves.
            SetInBrook(cones[1],new Vector3(-4.24f,-.12f,20.06f));
            cones[1].constraints = RigidbodyConstraints.FreezeAll;
            PlacePlayer(new Vector3(-5.3f,.6f,19),Vector3.forward);
            yield return PushTicks(20);
            CheckGap(true);
            cones[1].constraints = RigidbodyConstraints.None;
            SetInBrook(cones[1],new Vector3(2,.4f,5));
            var fold = Pocket.transform.Find("Dry fold");
            yield return Until(() => Vector3.Angle(fold.up,Vector3.up) < 52, "Visible rise starts");
            PlacePlayer(new Vector3(-4.24f,.56f,20.06f),Vector3.forward);
            yield return PushTicks(25);
            CheckGap(true);
            PlacePlayer(new Vector3(-5.3f,.6f,19),Vector3.forward);
            yield return Until(() => !Folded,"Reeds rise once everyone is clear");
            CheckGap(false);
            CheckQuiet();
        }
        [UnityTest]
        public IEnumerator BrookPocketReleasedCargoStaysInItsOwnArmWhenStoneDivertsNewCones()
        {
            var stream = GameObject.Find("Island shore").GetComponent("IslandBrook");
            SetInBrook(Boulder, new Vector3(-3.23f,-.11f,17.65f));
            var cones = Cones().Select(c => c.GetComponent<Rigidbody>()).ToArray();
            SetInBrook(cones[0],new Vector3(-3.91f,-.21f,19.65f));
            SetInBrook(cones[1],new Vector3(-4.8f,.26f,11.38f));
            yield return PushTicks(90);
            Assert.That(Value(stream,"Split"), Is.LessThan(-.5f));
            CheckGap(false);
            SetInBrook(cones[2],new Vector3(-4.47f,.23f,19.13f));
            cones[2].linearVelocity = Vector3.forward*5;
            yield return PushTicks(32);
            CheckGap(true);
            Assert.That(cones[0].position.x, Is.GreaterThan(-4.4f));
            Assert.That(Value(stream,"Split"), Is.LessThan(-.5f));
            yield return PushTicks(65);
            Assert.That(cones[1].position.x, Is.LessThan(-6.3f));
            SetInBrook(Boulder,new Vector3(-.33f,.443f,17.65f));
            yield return PushTicks(105);
            Assert.That(Value(stream,"Split"), Is.GreaterThan(.3f));
            Assert.That(cones[0].position.z, Is.GreaterThan(20.8f));
            Assert.That(cones[0].position.x, Is.GreaterThan(-4f));
            CheckQuiet();
        }

    }
}
#endif
