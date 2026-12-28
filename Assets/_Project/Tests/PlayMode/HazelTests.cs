#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using SporeSlop.Genetics;
using UnityEngine.InputSystem;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace SporeSlop.Tests.PlayMode
{
    public partial class NetworkPlayerSceneTests
    {
        Component ArchBranch => Nest().transform.Find("Salt Bay/Arch rosette").GetComponent("HazelBranch");

        IEnumerator WaitForHazel()
        {
            yield return Until(() => Field<bool>(ArchBranch, "Ripe") &&
                Orchard().All(n => Field<bool>(n.GetComponent("SaltNut"), "Ripe")), "Both levels ripen");
        }

        [UnityTest]
        public IEnumerator HazelShakeCatchEatAndRegrow()
        {
            var branch = ArchBranch;
            _keyboard = InputSystem.AddDevice<Keyboard>();
            var high = branch.transform.Find("Bent stem/Crown/High nut");
            var hint = _hud.Find("LedgeHint/Label").GetComponent<Text>();
            var bush = branch.transform.position;
            PlacePlayer(new Vector3(bush.x + .8f, 1.08f, bush.z), Vector3.left);
            SetRate(Nest().GetComponent("SaltOrchard"), "growDelay", .4f);
            yield return WaitForHazel();
            yield return Until(() => hint.text.Contains("Тряхнуть"), "Prompt for the upper nut");
            var low = Orchard();
            Assert.That(low.Length, Is.EqualTo(2));
            Grab();
            var nut = Orchard().Except(low).Single();
            Assert.That(high.gameObject.activeInHierarchy, Is.False);
            Assert.That(nut.transform.position.y, Is.GreaterThan(2.4f));
            Grab();
            yield return PushTicks(5);
            Assert.That(Field<float>(branch, "Bend"), Is.GreaterThan(6f));
            yield return Until(() => nut.GetComponent<Rigidbody>().isKinematic, "Catch the falling fruit with E");
            Assert.That(Field<ulong>(nut.GetComponent("NetworkGrabbable"), "HolderClientId"), Is.EqualTo(0UL));
            Assert.That(Orchard().Length, Is.EqualTo(3), "Two presses yield one fruit");
            yield return new WaitForSeconds(.7f);
            Assert.That(Field<bool>(branch, "Growing"), Is.False, "Held food does not generate another serving");
            yield return PressEggKey(Key.Q);
            Assert.That(Field<bool>(nut.GetComponent("SaltNut"), "IsShell"));
            yield return Until(() => Field<bool>(branch, "Ripe"), "Replacement after eating");
            Assert.That(high.gameObject.activeInHierarchy, Is.True);
            Assert.That(Field<float>(branch, "Bend"), Is.LessThan(.25f));
            Assert.That(Orchard(), Does.Contain(nut));
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator HazelWalkBrushesSprintHarvestsAndRestartClearsDrop()
        {
            yield return WaitForHazel();
            var branch = ArchBranch;
            var p = branch.transform.position;
            var start = new Vector3(p.x + 2.7f, 1.08f, p.z);
            PlacePlayer(start, Vector3.left);
            var mover = _player.GetComponent("PlayerMovement");
            Drive(mover, Vector2.left * .6f);
            yield return Until(() => Field<float>(branch, "Bend") > 2f, "Brush the leaves");
            Drive(mover, Vector2.zero);
            Assert.That(Field<bool>(branch, "Ripe"));
            PlacePlayer(start, Vector3.left);
            yield return PushTicks(32);
            mover.GetType().GetMethod("SetWorldMoveInput").Invoke(mover, new object[] { Vector2.left, true });
            yield return Until(() => !Field<bool>(branch, "Growing"), "Sprint into the stalk");
            Drive(mover, Vector2.zero);
            var crop = Orchard();
            Assert.That(crop.Length, Is.EqualTo(3));
            PlacePlayer(Vector3.up * 1.08f, Vector3.right);
            var run = Nest().GetComponent("NetworkForage");
            run.GetType().GetMethod("Restart", NonPublic).Invoke(run, null);
            yield return PushTicks(4);
            Assert.That(Field<bool>(branch, "Growing"));
            Assert.That(Orchard().Length, Is.EqualTo(2));
            Assert.That(Orchard().Intersect(crop), Is.Empty);
        }

        [UnityTest]
        public IEnumerator HazelPushTheActualStoneAndHitOnlyOneBush()
        {
            yield return WaitForHazel();
            var branch = ArchBranch;
            var stone = Boulder;
            var dir = Vector3.ProjectOnPlane(branch.transform.position - stone.position, Vector3.up).normalized;
            var start = stone.position - dir * 1.41f;
            PlacePlayer(new Vector3(start.x, 1.08f, start.z), dir);
            var mover = _player.GetComponent("PlayerMovement");
            Drive(mover, new Vector2(dir.x, dir.z));
            yield return Until(() => Pushing(mover), "Walk into the stone");
            yield return Until(() => !Field<bool>(branch, "Growing"), "Boulder shakes branch");
            Drive(mover, Vector2.zero);
            Assert.That(Vector3.Distance(_player.transform.position, branch.transform.position), Is.GreaterThan(2f));
            yield return PushTicks(32);
            Assert.That(Orchard().Length, Is.EqualTo(3));
            var ridge = Nest().transform.Find("Salt Bay/Ridge rosette").GetComponent("HazelBranch");
            Assert.That(Field<bool>(ridge, "Ripe"));
        }

        [UnityTest]
        public IEnumerator HazelThrowConeFromHands()
        {
            yield return WaitForHazel();
            var branch = ArchBranch;
            var p = branch.transform.position;
            var cone = Cones()[0].GetComponent<Rigidbody>();
            cone.position = new Vector3(p.x + 1.55f, .4f, p.z);
            PlacePlayer(new Vector3(p.x + 2.15f, 1.08f, p.z), Vector3.left);
            yield return PushTicks(6);
            Grab();
            Assert.That(cone.isKinematic);
            yield return PushTicks(20);
            Grab(true);
            yield return Until(() => !Field<bool>(branch, "Growing"), "Cone thrown from the hand strikes stem");
            Assert.That(cone.isKinematic, Is.False);
            Assert.That(Orchard().Length, Is.EqualTo(3));
            CheckQuiet();
        }

        [UnityTest, Category("ActiveMutations")]
        public IEnumerator HazelGustRespectsFacingAndBlockers()
        {
            yield return WaitForHazel();
            var branch = ArchBranch;
            var p = branch.transform.position;
            GiveAction(MutationAction.Sneeze);
            var at = new Vector3(p.x + 2f, 1.08f, p.z);
            PlacePlayer(at, Vector3.right);
            FireAction(MutationAction.Sneeze);
            Assert.That(Field<bool>(branch, "Ripe"));
            yield return new WaitForSeconds(1.1f);
            PlacePlayer(at, Vector3.left);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = p + Vector3.right + Vector3.up * 1.4f;
            Physics.SyncTransforms();
            FireAction(MutationAction.Sneeze);
            Object.Destroy(wall);
            Assert.That(Field<bool>(branch, "Ripe"));
            yield return new WaitForSeconds(1.1f);
            FireAction(MutationAction.Sneeze);
            Assert.That(Field<bool>(branch, "Growing"), Is.False);
            var fruit = Orchard().OrderByDescending(o => o.NetworkObjectId).First();
            Assert.That(fruit.GetComponent<Rigidbody>().linearVelocity.x, Is.LessThan(-3f));
        }

        [UnityTest]
        public IEnumerator HazelLowFruitHasPriorityAndLostHighFruitReturnsOnce()
        {
            yield return WaitForHazel();
            var p = ArchBranch.transform.position;
            PlacePlayer(new Vector3(p.x + .5f, 1.08f, p.z + .29f), Vector3.left);
            yield return PushTicks(6);
            var low = Orchard();
            Grab();
            Assert.That(low.Single(o => o.transform.position.x < 0).GetComponent<Rigidbody>().isKinematic);
            Assert.That(Field<bool>(ArchBranch, "Ripe"));
            Grab(true);
            yield return PushTicks(8);
            if (Field<bool>(ArchBranch, "Ripe")) Grab();
            var nut = Orchard().Except(low).Single();
            var body = nut.GetComponent<Rigidbody>();
            body.position = Vector3.down * 10f;
            yield return PushTicks(3);
            Assert.That(body.position.y, Is.GreaterThan(0f));
            Assert.That(Field<bool>(ArchBranch, "Growing"), Is.False);
            Assert.That(Orchard().Length, Is.EqualTo(3));
        }

        void ClearLowerNut()
        {
            var low = Orchard().Single(o => o.transform.position.x < 0f).GetComponent<Rigidbody>();
            low.position = new Vector3(-1.5f, .35f, 4.65f);
            low.linearVelocity = Vector3.zero;
            Physics.SyncTransforms();
        }

        [UnityTest, Category("ActiveMutations")]
        public IEnumerator HazelTailBouncesOnlyTheReleasedNut()
        {
            yield return WaitForHazel();
            ClearLowerNut();
            var lower = Orchard();
            var p = ArchBranch.transform.position;
            PlacePlayer(new Vector3(p.x + .96f, 1.08f, p.z), Vector3.left);
            GiveAction(MutationAction.SpringTail);
            yield return PushTicks(5);
            FireAction(MutationAction.SpringTail);
            Assert.That(Field<bool>(ArchBranch, "Ripe"));
            Grab();
            var body = Orchard().Except(lower).Single().GetComponent<Rigidbody>();
            yield return Until(() => body.linearVelocity.y > 4f, "Tail catches the descending nut");
            Assert.That(Orchard().Length, Is.EqualTo(3));
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator HazelDropOnHeadGivesOnePropReaction()
        {
            yield return WaitForHazel();
            var p = ArchBranch.transform.position;
            ClearLowerNut();
            PlacePlayer(new Vector3(p.x, 1.08f, p.z + .66f), Vector3.back);
            yield return PushTicks(6);
            float before = HitAt;
            Grab();
            Assert.That(Orchard().Length, Is.EqualTo(3));
            yield return Until(() => HitAt > before, "Falling nut clips the head");
            Assert.That(LastStoneHit, Is.EqualTo("Prop"));
            float first = HitAt;
            yield return PushTicks(50);
            Assert.That(HitAt, Is.EqualTo(first));
        }
    }
}
#endif
