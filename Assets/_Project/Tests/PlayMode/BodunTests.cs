#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using SporeSlop.Genetics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace SporeSlop.Tests.PlayMode
{
    public partial class NetworkPlayerSceneTests
    {
        Component Ram => Residents("Bodun").Single();
        string RamPhase => Field<object>(Ram, "Phase").ToString();
        Vector3 RamAt => Field<Vector3>(Ram, "Position");
        // The orchard and clay are fixed landmarks. Nothing in the scene triggers a rush here.
        Vector3 OrchardLane => Pasture + Ram.transform.forward * 6.27f;

        Vector3 Pasture => Ram.transform.position;
        Vector3 Lane(float distance, float height) =>
            Pasture + (OrchardLane - Pasture).normalized * distance + Vector3.up * height;

        static void SendDown(Rigidbody body, Vector3 surface)
        {
            body.position = surface + Vector3.up * .94f;
            body.rotation = Quaternion.identity;
            body.angularVelocity = Vector3.zero;
            body.linearVelocity = Vector3.down * 3f;
        }

        IEnumerator Provoke(float side = 0)
        {
            var toward = (OrchardLane + Vector3.right * side - RamAt).normalized;
            PlacePlayer(RamAt + toward * 1.7f + Vector3.up * 1.08f, -toward);
            yield return Until(() => RamPhase == "Warn", "Lingering too close provokes one warning");
            PlacePlayer(Pasture + new Vector3(3.2f, 1.08f, 0), Vector3.left);
        }

        [UnityTest]
        public IEnumerator BodunIgnoresAQuickVisitorAndOrdinaryLandings()
        {
            Assert.That(Ram.transform.Find("Ringing plate"), Is.Null);
            PlacePlayer(Lane(1.7f, 1.08f), Vector3.back);
            yield return Until(() => RamPhase == "Watch", "First looks at the visitor");
            PlacePlayer(Pasture + Vector3.right * 3f + Vector3.up * 1.08f, Vector3.left);
            SendDown(Cones()[0].GetComponent<Rigidbody>(), OrchardLane);
            double end = _network.ServerTime.Time + 1.7;
            while (_network.ServerTime.Time < end)
            {
                Assert.That(RamPhase, Is.Not.EqualTo("Warn"));
                yield return null;
            }
            Assert.That(Field<bool>(ArchBranch, "Ripe"));
        }

        [UnityTest]
        public IEnumerator BodunReactsToARealHitAndHoldsTheDirection()
        {
            var cone = Cones()[0].GetComponent<Rigidbody>();
            PlacePlayer(Pasture + Vector3.right * 4f + Vector3.up * 1.08f, Vector3.left);
            cone.position = RamAt + new Vector3(2.2f, .69f, 0);
            cone.linearVelocity = Vector3.left * 9f;
            yield return Until(() => RamPhase == "Warn", "A flying cone reached the animal");
            SendDown(cone, Vector3.right * 4f);
            PlacePlayer(Lane(1.6f, 1.08f), Vector3.back);
            yield return Until(() => RamPhase == "Rush", "A single warning");
            Assert.That(Field<Vector3>(Ram, "Destination").x, Is.GreaterThan(Pasture.x + 1f));
            Assert.That(Field<Vector3>(Ram, "Destination").z, Is.EqualTo(Pasture.z).Within(.15f));
        }

        [UnityTest]
        public IEnumerator BodunRespectsAPropTakenAwayDuringWarning()
        {
            var cone = Cones()[1].GetComponent<Rigidbody>();
            cone.position = Lane(2.3f, .41f);
            yield return Provoke();
            PlacePlayer(Lane(2.3f, 1.08f) + Vector3.left * .6f, Vector3.right);
            yield return PushTicks(8);
            Grab();
            Assert.That(cone.isKinematic);
            PlacePlayer(Pasture + new Vector3(2f, 1.08f, .9f), Vector3.left);
            yield return Until(() => RamPhase == "Butt", "The player cleared the line in time");
            Assert.That(Field<bool>(ArchBranch, "Growing"), Is.False);
            Assert.That(cone.isKinematic);
            Assert.That(Field<ulong>(cone.GetComponent("NetworkGrabbable"), "HolderClientId"), Is.Zero);
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator BodunWaitsIgnoresNewTargetsAndStopsAtFirstCone()
        {
            var cones = Cones();
            SendDown(cones[0].GetComponent<Rigidbody>(), OrchardLane + Vector3.right * 2.7f);
            yield return PushTicks(24);
            Assert.That(RamPhase, Is.Not.EqualTo("Warn"), "Sand is quiet");
            yield return Provoke();
            var start = RamAt;
            SendDown(cones[1].GetComponent<Rigidbody>(), OrchardLane + Vector3.right * 1.2f);
            var shot = cones[2].GetComponent<Rigidbody>();
            shot.position = Lane(2.05f, .38f);
            shot.linearVelocity = Vector3.zero;
            yield return new WaitForSeconds(.7f);
            Assert.That(RamPhase, Is.EqualTo("Warn"));
            Assert.That(RamAt, Is.EqualTo(start));
            yield return Until(() => RamPhase == "Rush", "Wind-up ends");
            Assert.That(Field<Vector3>(Ram, "Destination").x, Is.EqualTo(OrchardLane.x).Within(.35f));
            yield return Until(() => RamPhase == "Butt", "Hits the movable target");
            Assert.That(RamAt.z, Is.LessThan(shot.position.z));
            Assert.That(shot.linearVelocity.z, Is.GreaterThan(2f));
            Assert.That(Field<bool>(ArchBranch, "Ripe"));
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator BodunBoulderTakesOneBoundedKickThenRamReturns()
        {
            var stone = Boulder;
            yield return Provoke();
            stone.position = Lane(2.65f, .94f);
            stone.linearVelocity = stone.angularVelocity = Vector3.zero;
            yield return Until(() => RamPhase == "Butt", "Boulder blocks the line");
            Assert.That(stone.linearVelocity.z, Is.InRange(.6f, 3.05f));
            Assert.That(RamAt.z, Is.LessThan(stone.position.z - 1f));
            yield return Until(() => RamPhase == "Graze", "Return to pasture");
            Assert.That((RamAt - Pasture).magnitude, Is.LessThan(.05f));
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator BodunAngledRushReachesTheUnmovedBoulder()
        {
            PlacePlayer(OrchardLane + new Vector3(3f, 1.06f, -2f), Vector3.left);
            var stone = Boulder;
            var before = stone.position;
            yield return Provoke(1.28f);
            yield return Until(() => RamPhase == "Butt", "The boulder intercepts the rush");
            Assert.That(stone.linearVelocity.z, Is.GreaterThan(.6f), $"Stone {before}, ram {RamAt}");
            Assert.That(Field<bool>(ArchBranch, "Ripe"));
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator BodunMissesWhenBothTargetsLeaveAndDoesNotRunAgain()
        {
            PlacePlayer(OrchardLane + new Vector3(3f, 1.06f, -2f), Vector3.left);
            var cone = Cones()[0].GetComponent<Rigidbody>();
            yield return Provoke(1.28f);
            SendDown(cone, Vector3.right * 3);
            SendDown(Boulder, Vector3.right * 5);
            yield return Until(() => RamPhase == "Miss", "The horn reaches the empty spot");
            Assert.That((RamAt - OrchardLane).magnitude, Is.LessThan(1.6f));
            yield return Until(() => RamPhase == "Graze", "Return after a miss");
            yield return new WaitForSeconds(1f);
            Assert.That(RamPhase, Is.EqualTo("Graze"));
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator BodunTossesPlayerAndPreservesGrip()
        {
            yield return PickSnack();
            var snack = Orchard().Single(o => o.GetComponent<Rigidbody>().isKinematic);
            yield return Provoke();
            yield return TakeHorn(0f, .34f, .52f, .63f, .81f);
            Assert.That(snack.GetComponent<Rigidbody>().isKinematic);
            Assert.That(Field<ulong>(snack.GetComponent("NetworkGrabbable"), "HolderClientId"), Is.Zero);
            Assert.That(Field<bool>(ArchBranch, "Ripe"));
        }

        IEnumerator TakeHorn(float offset, float minHeight, float maxHeight, float minTravel, float maxTravel)
        {
            var movement = _player.GetComponent("PlayerMovement");
            var vitals = _player.GetComponent("CreatureVitals");
            float hp = Value(vitals, "Health");
            var direction = (OrchardLane - RamAt).normalized;
            var side = Vector3.Cross(Vector3.up, direction);
            PlacePlayer(RamAt + direction * 2.26f + side * offset + Vector3.up * 1.08f, -direction);
            yield return Until(() => LastStoneHit == "Startle", "First exposed player notices the horns");
            var start = _player.transform.position;
            float time = HitAt;
            yield return Until(() => RamPhase == "Rush", "One warning before takeoff");
            Assert.That(HitAt, Is.EqualTo(time), "No repeated startles");
            Assert.That(Vector3.Distance(_player.transform.position, start), Is.LessThan(.05f));
            yield return Until(() => RamPhase == "Snort", "Animal stops on contact");
            Assert.That(LastStoneHit, Is.EqualTo(minHeight > 0 ? "Toss" : "Stumble"));
            float contact = HitAt;
            float apex = 0f;
            while (Time.time - contact < .68f)
            {
                apex = Mathf.Max(apex, _player.transform.position.y - start.y);
                yield return null;
            }
            var delta = Vector3.ProjectOnPlane(_player.transform.position - start, Vector3.up);
            Debug.Log($"[Bodun] offset={offset:F2} lift={apex:F3} travel={delta.magnitude:F3}");
            Assert.That(apex, Is.InRange(minHeight, maxHeight));
            Assert.That(delta.magnitude, Is.InRange(minTravel, maxTravel));
            Assert.That(Vector3.Dot(delta, direction), Is.Positive);
            if (offset != 0) Assert.That(Vector3.Dot(delta, side) * Mathf.Sign(offset), Is.GreaterThan(.16f));
            Assert.That(Field<bool>(movement, "IsGrounded"));
            Assert.That(HitAt, Is.EqualTo(contact), "Only one impulse on contact");
            Assert.That(Value(vitals, "Health"), Is.EqualTo(hp - 10f), "One hit, including grazes and armoured bodies");
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator BodunGlancesOffTheOutsideHorn()
        {
            yield return Provoke();
            yield return TakeHorn(-.55f, 0, .04f, .22f, .53f);
        }

        [UnityTest]
        public IEnumerator BodunReefPlatesKeepFeetOnSand()
        {
            yield return Absorb(SelectTrait(Spores().First(), "ReefPlates"));
            yield return Provoke();
            yield return TakeHorn(0, 0, .04f, .20f, .29f);
        }

        [UnityTest]
        public IEnumerator BodunPlatesStillProtectWithRushFins()
        {
            var pods = Spores();
            yield return Absorb(SelectTrait(pods[0], "ReefPlates"));
            yield return Absorb(SelectTrait(pods[1], "RushFins"));
            yield return Provoke();
            yield return TakeHorn(0, 0, .04f, .20f, .29f);
        }

        [UnityTest]
        public IEnumerator BodunHeavyBellyReducesLift()
        {
            yield return Absorb(SelectTrait(Spores().First(), "RoundBelly"));
            yield return Provoke();
            yield return TakeHorn(0, .21f, .34f, .63f, .81f);
        }

        [UnityTest]
        public IEnumerator BodunRushFinsIncreaseLift()
        {
            yield return Absorb(SelectTrait(Spores().First(), "RushFins"));
            yield return Provoke();
            yield return TakeHorn(0, .54f, .7f, .63f, .81f);
        }

        [UnityTest]
        public IEnumerator BodunStartleLeavesTimeToDodge()
        {
            yield return Provoke();
            PlacePlayer(Lane(2.26f, 1.08f), Vector3.back);
            yield return Until(() => LastStoneHit == "Startle", "See the warning");
            var mover = _player.GetComponent("PlayerMovement");
            float warning = HitAt;
            Drive(mover, Vector2.left);
            yield return new WaitForSeconds(.45f);
            Drive(mover, Vector2.zero);
            yield return Until(() => RamPhase == "Butt", "No homing after a real sidestep");
            Assert.That(Field<bool>(ArchBranch, "Growing"), Is.False);
            Assert.That(HitAt, Is.EqualTo(warning));
            CheckQuiet();
        }

        enum JumpContact { None, Horns, Back }

        [UnityTest]
        public IEnumerator BodunLateJumpRetainsItsOwnArc() => JumpPastHorns(JumpContact.Horns);

        [UnityTest]
        public IEnumerator BodunTimedJumpClearsHornsAndExposesBush() => JumpPastHorns(JumpContact.None);

        [UnityTest]
        public IEnumerator BodunEarlyJumpClearsHornsButLandsOnTheBack() => JumpPastHorns(JumpContact.Back);

        IEnumerator JumpPastHorns(JumpContact contact)
        {
            // The test keyboard normally forces a 60 Hz capture step. NGO server
            // time keeps advancing in real seconds. Synchronise these two clocks
            // for a jump timed to the rush. The fixture restores the original step.
            Time.captureDeltaTime = 0f;
            yield return Provoke();
            PlacePlayer(Lane(contact == JumpContact.Horns ? 1.54f : 2.45f, 1.08f), Vector3.back);
            yield return Until(() => LastStoneHit == "Startle", "Player noticed Bodun");
            if (contact == JumpContact.Back)
            {
                yield return new WaitForSeconds(.95f);
                Assert.That(RamPhase, Is.EqualTo("Warn"));
            }
            else yield return Until(() => RamPhase == "Rush", "Jump as the rush starts");
            var vitals = _player.GetComponent("CreatureVitals");
            float hp = Value(vitals, "Health");
            float start = _player.transform.position.y;
            var mover = _player.GetComponent("PlayerMovement");
            mover.GetType().GetMethod("TryJump").Invoke(mover, null);
            yield return Until(() => !Field<bool>(mover, "IsGrounded"), "Takeoff");
            float peak = 0f, deadline = Time.time + 1.2f;
            bool stoppedInAir = false;
            while (!Field<bool>(mover, "IsGrounded") && Time.time < deadline)
            {
                peak = Mathf.Max(peak, _player.transform.position.y - start);
                stoppedInAir |= RamPhase == "Snort";
                yield return null;
            }
            Assert.That(Field<bool>(mover, "IsGrounded"), "Returned to the ground");
            bool clear = contact == JumpContact.None;
            Assert.That(peak, Is.EqualTo(Value(mover, "JumpHeight")).Within(.06f), $"contact={contact} phase={RamPhase}");
            Assert.That(stoppedInAir, Is.EqualTo(!clear), $"contact={contact} phase={RamPhase}");
            Assert.That(Value(vitals, "Health"), Is.EqualTo(clear ? hp : hp - 10f));
            if (contact == JumpContact.Back)
                Assert.That(RamAt.z, Is.GreaterThan(_player.transform.position.z - .63f), "Horns have passed");
            Assert.That(LastStoneHit, Is.EqualTo("Startle"), "No second impact on an airborne player");
            if (clear) yield return Until(() => RamPhase == "Butt", "The bush takes the impact");
            Assert.That(Field<bool>(ArchBranch, "Growing"), Is.EqualTo(!clear));
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator BodunDoesNotScareThroughCover()
        {
            yield return Provoke();
            var cone = Cones()[1].GetComponent<Rigidbody>();
            cone.position = Lane(1.72f, .4f);
            PlacePlayer(Lane(2.84f, 1.08f), Vector3.back);
            yield return Until(() => RamPhase == "Rush", "Shielded through the warning");
            Assert.That(LastStoneHit, Is.Not.EqualTo("Startle"));
            yield return Until(() => RamPhase == "Butt", "The cone takes the hit");
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator BodunResetCancelsChargeAndOldContact()
        {
            yield return Provoke();
            yield return Until(() => RamPhase == "Rush", "Reached the rush");
            var run = Nest().GetComponent("NetworkForage");
            run.GetType().GetMethod("Restart", NonPublic).Invoke(run, null);
            Assert.That(RamPhase, Is.EqualTo("Graze"));
            yield return WaitForHazel();
            Assert.That((RamAt - Pasture).magnitude, Is.LessThan(.05f));
            Assert.That(Field<bool>(ArchBranch, "Ripe"));
            CheckQuiet();
        }

        [UnityTest, Category("ActiveMutations")]
        public IEnumerator BodunWatchesWithoutReactingToASneeze()
        {
            GiveAction(MutationAction.Sneeze);
            PlacePlayer(RamAt + new Vector3(2.25f, 1.06f, 0), Vector3.left);
            yield return Until(() => RamPhase == "Watch", "Turns to inspect the player");
            FireAction(MutationAction.Sneeze);
            Assert.That(RamPhase, Is.EqualTo("Watch"));
            CheckQuiet();
        }
    }
}
#endif
