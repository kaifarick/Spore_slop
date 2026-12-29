#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace SporeSlop.Tests.PlayMode
{
    public partial class NetworkPlayerSceneTests
    {
        BoxCollider[] DenWalls => Crab.transform.Find("Den/Cave").GetComponents<BoxCollider>();

        [UnityTest]
        public IEnumerator ShoreContactNestArchBlocksBothPostsAndLeavesTheOpeningClear()
        {
            var controller = _player.GetComponent<CharacterController>();
            float WalkAcross(float z)
            {
                PlacePlayer(new Vector3(-3.3f, 1.04f, z), Vector3.left);
                for (int i = 0; i < 36; ++i) controller.Move(new Vector3(-.085f, -.012f, 0));
                return _player.transform.position.x;
            }
            Assert.That(WalkAcross(-3.8f), Is.LessThan(-6.1f), "Path through the arch");
            Assert.That(WalkAcross(-5.76f), Is.GreaterThan(-5.15f), "Seaward post");
            Assert.That(WalkAcross(-1.88f), Is.GreaterThan(-4.65f), "Inland post");
            yield return null;
        }

        [UnityTest]
        public IEnumerator ShoreContactCollectorStopsWalkingButStillAllowsPickup()
        {
            var crab = Crab;
            var start = CrabAt;
            var controller = _player.GetComponent<CharacterController>();
            PlacePlayer(start + new Vector3(-1.45f, 1.04f, 0), Vector3.right);
            for (int i = 0; i < 30; ++i) controller.Move(new Vector3(.085f, -.012f, 0));
            Assert.That(_player.transform.position.x, Is.LessThan(start.x - .44f), "Walk into the carapace");
            Physics.SyncTransforms();
            Grab();
            yield return Until(() => CrabState == "Held", "Pick up while touching the shell");
            Assert.That(crab.transform.Find("Collector").GetComponentsInChildren<Collider>().Any(c => c.enabled),
                Is.False, "No walking obstacle in the hands");
            Grab();
            yield return Until(() => CrabState != "Held" && CrabState != "Flight", "Landed");
            Assert.That(crab.transform.Find("Collector").GetComponentsInChildren<Collider>().Any(c => c.enabled),
                Is.True, "Walking obstacle restored");
        }

        [UnityTest]
        public IEnumerator ShoreContactCrabTurnsSmoothlyDuringPursuitAtTheCave()
        {
            var display = Crab.transform.Find("Collector");
            PlacePlayer(CrabAt + new Vector3(0, 1.04f, -.85f), Vector3.forward);
            yield return Until(() => CrabState == "Flee", "Flee from the entrance");
            float swept = 0, peak = 0, largestChange = 0, previousSpeed = 0;
            bool sampled = false;
            float until = Time.time + 3.8f;
            var previous = display.eulerAngles.y;
            while (Time.time < until)
            {
                var radial = Quaternion.Euler(0, (until - Time.time) * 195f, 0) * Vector3.back;
                PlacePlayer(CrabAt + radial * .87f + Vector3.up * 1.04f, -radial);
                yield return null;
                if (Time.deltaTime <= 0f) continue;
                float yaw = display.eulerAngles.y;
                float speed = Mathf.DeltaAngle(previous, yaw) / Time.deltaTime;
                swept += Mathf.Abs(Mathf.DeltaAngle(previous, yaw));
                peak = Mathf.Max(peak, Mathf.Abs(speed));
                if (sampled) largestChange = Mathf.Max(largestChange, Mathf.Abs(speed - previousSpeed));
                sampled = true;
                previousSpeed = speed;
                previous = yaw;
            }
            Assert.That(swept, Is.GreaterThan(35f), "The crab still turns to watch the player");
            Assert.That(peak, Is.LessThan(250f), $"Sharpest frame-to-frame change {largestChange:F1} deg/s");
            Assert.That(largestChange, Is.LessThan(90f), "Acceleration and braking stay gradual");
        }

        [UnityTest]
        public IEnumerator DenCoverHidesFromBothPathsButLeavesTheFlanksOpen()
        {
            var stone = DenWalls;
            bool Blocked(Vector3 eye, Vector3 target)
            {
                var ray = new Ray(eye, target - eye);
                return stone.Any(c => c.Raycast(ray, out _, Vector3.Distance(eye, target)));
            }

            // Camera positions from the approaches in NetworkPlayer. Check feet,
            // chest and head on the central waiting spot, plus a revealed runner.
            var gap = new Vector3(17.5f, 3.58f, -2.33f);
            var trail = new Vector3(17.84f, 3.58f, 15.38f);
            var reeds = new Vector3(10.75f, 3.58f, 12.6f);
            foreach (float y in new[] { .64f, 1.53f, 2.45f })
            {
                var middle = new Vector3(19.25f, y, 8.14f);
                Assert.That(Blocked(gap, middle), "Gap");
                Assert.That(Blocked(trail, middle), "North");
                Assert.That(Blocked(reeds, middle), "Reeds");
                Assert.That(Blocked(new Vector3(15, 2, 8.14f), middle), Is.False, "West flank");
                Assert.That(Blocked(new Vector3(22, 2, 8.14f), middle), Is.False, "Water flank");
                Assert.That(Blocked(gap, new Vector3(17.3f, y, 8.14f)), Is.False, "Emerging from cover");
            }
            Assert.That(Blocked(reeds, new Vector3(17.15f, 1.6f, 9.35f)), "Separate rock by the fork");
            yield return null;
        }

        [UnityTest]
        public IEnumerator DenCoverCarryThroughBothEntrancesAndReturnAlongTheShore()
        {
            var body = Seed().GetComponent<Rigidbody>();
            body.position = new Vector3(17.3f, .82f, 7.98f);
            PlacePlayer(new Vector3(17.3f, 1.58f, 7.26f), Vector3.forward);
            yield return new WaitForSeconds(.25f);
            Grab();
            Assert.That(body.isKinematic);
            yield return Walk(new Vector2(17.3f, 8.18f), new Vector2(19.25f, 8.18f),
                new Vector2(21.33f, 8.18f), new Vector2(21.33f, 5.2f),
                new Vector2(17.3f, 5.2f), new Vector2(17.3f, 11.9f));
            Assert.That(body.isKinematic);
            Assert.That(_player.transform.position.y, Is.InRange(1.48f, 1.62f));
            Grab();
            yield return new WaitForFixedUpdate();
            Assert.That(body.isKinematic, Is.False);
            Assert.That(body.GetComponent<Collider>().enabled);
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator DenCoverBlocksThrowsButAllowsAnAmbushFromTheSide()
        {
            var body = Seed().GetComponent<Rigidbody>();
            var spot = new Vector3(19.25f, 1.58f, 8.22f);
            foreach (var direction in new[] { Vector3.back, Vector3.left })
            {
                PlacePlayer(spot, direction);
                body.position = spot + direction * .69f - Vector3.up * .74f;
                body.linearVelocity = body.angularVelocity = Vector3.zero;
                yield return new WaitForSeconds(.28f);
                Grab();
                Assert.That(body.isKinematic);
                yield return new WaitForSeconds(.32f);
                Grab(true);
                Assert.That(body.isKinematic, Is.False);
                if (direction == Vector3.back)
                {
                    for (int i = 0; i < 20; ++i)
                    {
                        yield return new WaitForFixedUpdate();
                        Assert.That(body.position.z, Is.GreaterThan(7.08f), "Throw through the cache wall");
                    }
                }
                else yield return Until(() => body.position.x < 17.1f, "Free throw across the fork");
            }
        }

        [UnityTest]
        public IEnumerator DenCoverCrabCanSearchUnderTheRoofWithoutCrossingWalls()
        {
            var shore = Crab.GetType().GetField("_shore", NonPublic).GetValue(Crab);
            var clear = shore.GetType().GetMethod("Clear", NonPublic);
            bool Open(Vector3 a, Vector3 b) => (bool)clear.Invoke(shore, new object[] { a, b });

            var hidden = new Vector3(19.25f, .5f, 8.14f);
            Assert.That(Open(CrabAt, hidden), Is.False);
            Assert.That(Open(hidden, new Vector3(19.25f, .5f, 11.6f)), Is.False);
            Assert.That(Open(hidden, new Vector3(17.3f, .5f, 8.14f)));
            Assert.That(Open(new Vector3(17.3f, .5f, 9.33f), new Vector3(15, .5f, 9.33f)), Is.False);
            PlacePlayer(hidden + Vector3.up * 1.08f, Vector3.left);
            yield return new WaitForSeconds(.46f);
            Assert.That(CrabState, Is.EqualTo("Home"), "A hidden player should not attract the crab");
            yield return Walk(new Vector2(17.3f, 8.14f), new Vector2(17.3f, 5.2f));
            yield return Until(() => CrabState == "Watch", "Crab notices the exposed player");
        }
    }
}
#endif
