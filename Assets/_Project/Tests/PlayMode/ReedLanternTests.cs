#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

namespace SporeSlop.Tests.PlayMode
{
    public partial class NetworkPlayerSceneTests
    {
        Component Reeds => Nest().GetComponent("ReedLanterns");
        NetworkList<Vector3> ReedFlashes =>
            (NetworkList<Vector3>)Reeds.GetType().GetField("_flashes", NonPublic).GetValue(Reeds);

        static int FlashedCount(NetworkList<Vector3> lights)
        {
            int count = 0;
            foreach (var flash in lights)
                if (flash.y > 0) ++count;
            return count;
        }

        // Petals use server time. Captured frames can advance several times
        // faster than that clock when running without the Game view.
        IEnumerator WaitForPetals()
        {
            double at = _network.ServerTime.Time + .23;
            yield return Until(() => _network.ServerTime.Time >= at, "Reed opening interval");
            yield return null; // Material property block is written in LateUpdate.
        }

        Vector4[] RenderedCups()
        {
            var block = new MaterialPropertyBlock();
            Reeds.transform.Find("Salt Bay/Reed lanterns").GetComponent<MeshRenderer>().GetPropertyBlock(block);
            return block.GetVectorArray("_Cups");
        }

        [UnityTest]
        public IEnumerator ReedLanternsWalkLeavesLocalTrailAndStandingStillLetsItFade()
        {
            var lights = ReedFlashes;
            Assert.That(lights.Count, Is.EqualTo(24));
            PlacePlayer(new Vector3(6.42f, 1.13f, 10.44f), Vector3.right);
            yield return Walk(new Vector2(10.03f, 10.44f));
            var first = lights[0];
            Assert.That(first.y - _network.ServerTime.Time, Is.InRange(3.0, 6.0));
            Assert.That(first.x, Is.GreaterThan(.85f));
            Assert.That(lights[4].y, Is.GreaterThan(first.y));
            Assert.That(lights[8].y, Is.GreaterThan(lights[4].y));
            Assert.That(lights[16], Is.EqualTo(Vector3.zero));
            yield return WaitForPetals();
            var cups = RenderedCups();
            Assert.That(cups[0].z, Is.GreaterThan(.9f), "Petals open");
            Assert.That(cups[4].w, Is.GreaterThan(0), "Light on");
            Assert.That(cups[16], Is.EqualTo(Vector4.zero));
            // The input fixture advances captured game frames faster than the network clock.
            var endTime = _network.ServerTime.Time + 6.25;
            var deadline = Time.realtimeSinceStartup + 10f;
            while (_network.ServerTime.Time < endTime && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return null;
            var remaining = Enumerable.Range(0, lights.Count).Max(i => lights[i].y) - _network.ServerTime.Time;
            Assert.That(remaining, Is.LessThan(0), $"Last glow at {remaining}s, actor at {_player.transform.position}");
            Assert.That(RenderedCups().All(c => c == Vector4.zero), "The petals should close while standing still");
            yield return Walk(new Vector2(7.23f, 10.44f));
            Assert.That(lights[4].x, Is.LessThan(-.85f));
            Assert.That(lights[4].y, Is.GreaterThan(first.y + 6));
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator ReedLanternsJumpBreaksTheLine()
        {
            var lights = ReedFlashes;
            var movement = _player.GetComponent("PlayerMovement");
            PlacePlayer(new Vector3(6.42f, 1.13f, 10.44f), Vector3.right);
            yield return PushTicks(5);
            Drive(movement, Vector2.right);
            yield return Until(() => _player.transform.position.x >= 8f, "Approach along the bed");
            movement.GetType().GetMethod("TryJump").Invoke(movement, null);
            yield return Until(() => !Field<bool>(movement, "IsGrounded"), "Take off");
            yield return Until(() => Field<bool>(movement, "IsGrounded"), "Land");
            yield return Until(() => _player.transform.position.x > 13f, "Clear the gap in the trail");
            Drive(movement, Vector2.zero);
            Assert.That(lights[2].y, Is.GreaterThan(0));
            Assert.That(lights[8].y, Is.Zero, "A jump clears the middle flower");
            Assert.That(lights[14].y, Is.GreaterThan(0), "Landing resumes the trail");
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator ReedLanternsDryBypassAndHighPassStayDark()
        {
            var lights = ReedFlashes;
            PlacePlayer(new Vector3(6.5f, 1.14f, 12.52f), Vector3.right);
            yield return Walk(new Vector2(16.1f, 12.52f));
            Assert.That(FlashedCount(lights) == 0, "Clear north path");
            var body = Seed().GetComponent<Rigidbody>();
            body.position = new Vector3(7.03f, 2.92f, 10.45f);
            body.linearVelocity = Vector3.right * 7;
            yield return PushTicks(16);
            Assert.That(body.position.x, Is.GreaterThan(8.3f));
            Assert.That(FlashedCount(lights) == 0, "Do not draw a line under an airborne item");
            yield return Until(() => FlashedCount(lights) > 0, "Landing wakes the flowers below it");
            Assert.That(lights[0], Is.EqualTo(Vector3.zero));
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator ReedLanternsThrownConeLeavesADecoyAndRestartClosesIt()
        {
            var lights = ReedFlashes;
            var cone = Cones().First();
            var body = cone.GetComponent<Rigidbody>();
            body.position = new Vector3(6.44f, .29f, 10.46f);
            body.rotation = Quaternion.Euler(90, 0, 0);
            PlacePlayer(new Vector3(5.78f, 1.08f, 10.46f), Vector3.right);
            yield return PushTicks(20);
            Grab();
            Assert.That(body.isKinematic, Is.True);
            yield return PushTicks(15);
            Assert.That(FlashedCount(lights) == 0);
            Grab(true);
            Assert.That(body.isKinematic, Is.False);
            yield return Until(() => FlashedCount(lights) > 0, "A real throw can start a false trail");
            yield return PushTicks(20);
            Assert.That(body.position.x, Is.GreaterThan(8));
            Assert.That(lights[0], Is.EqualTo(Vector3.zero), "Flight clears the first flower");
            Assert.That(lights[23], Is.EqualTo(Vector3.zero));
            yield return WaitForPetals();
            Assert.That(RenderedCups().Any(c => c.w > .2f));
            var run = Nest().GetComponent("NetworkForage");
            run.GetType().GetMethod("Restart", NonPublic).Invoke(run, null);
            yield return PushTicks(4);
            Assert.That(FlashedCount(lights) == 0);
            Assert.That(RenderedCups().All(c => c == Vector4.zero));
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator ReedLanternsBoulderRollSweepsSeveralCups()
        {
            var lights = ReedFlashes;
            var stone = Boulder;
            stone.position = new Vector3(10.75f, 1.41f, 10.6f);
            stone.linearVelocity = new Vector3(4, 0, 0);
            stone.angularVelocity = Vector3.back * 4.4f;
            yield return PushTicks(32);
            Assert.That(stone.position.x, Is.GreaterThan(11.9f));
            Assert.That(FlashedCount(lights), Is.GreaterThanOrEqualTo(4));
            Assert.That(lights[0], Is.EqualTo(Vector3.zero), "No connection to the previous placement");
            CheckQuiet();
        }
    }
}
#endif
