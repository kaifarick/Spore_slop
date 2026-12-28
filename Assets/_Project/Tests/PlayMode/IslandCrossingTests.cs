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
        [UnityTest]
        public IEnumerator IslandCrossingsMatchBothRoadsAndKeepTheGap()
        {
            var floor = GameObject.Find("BrineRun/Ground").GetComponent<MeshCollider>();
            Assert.That(floor.sharedMesh, Is.SameAs(floor.GetComponent<MeshFilter>().sharedMesh));
            float Height(float x, float z)
            {
                Assert.That(floor.Raycast(new Ray(new Vector3(x, 6, z), Vector3.down), out var hit, 8),
                    $"Missing ground at {x}, {z}");
                return hit.point.y;
            }

            // Across the worn strip and both shoulders. A narrow slot in
            // the first east bank could trap a boulder above the sea.
            foreach (float x in new[] { 10.77f, 11.6f, 12.22f, 24.62f, 25.9f, 27.1f, 28.1f, 28.79f })
            {
                float last = Height(x, 2.98f);
                for (int i = 0; i <= 65; i++)
                {
                    float y = Height(x, 3.01f + .1f * i);
                    Assert.That(Mathf.Abs(y - last), Is.LessThan(.081f), $"Step at {x}, sample {i}");
                    last = y;
                }
                Assert.That(last, Is.EqualTo(.5f).Within(.01f));
            }

            // The original launch, landing and lower shelf are unchanged.
            Assert.That(Height(15.96f, 0), Is.EqualTo(2).Within(.01f));
            Assert.That(Height(18.64f, 0), Is.EqualTo(2).Within(.01f));
            Assert.That(Height(17.3f, 0), Is.EqualTo(.5f).Within(.01f));
            foreach (float x in new[] { 8.86f, 22.94f })
                Assert.That(floor.Raycast(new Ray(new Vector3(x, 6, 6), Vector3.down), out _, 7), Is.False);
            yield return null;
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator IslandCrossingsCarryOneConeFromSpawnThroughDenToCrownAndBack()
        {
            var cone = Cones()[0].GetComponent<Rigidbody>();
            yield return Walk(new Vector2(.8f, 2), new Vector2(.8f, 4.22f));
            Grab();
            yield return Until(() => cone.isKinematic, "Pick up on the clearing");
            yield return Walk(new Vector2(4, 1.4f), new Vector2(11.45f, 1.55f),
                new Vector2(11.35f, 7.17f), new Vector2(10.47f, 11.1f));
            Assert.That(FlashedCount(ReedFlashes), Is.Positive);
            yield return Walk(new Vector2(14.55f, 11.4f), new Vector2(14.58f, 7.63f),
                new Vector2(19.05f, 8.15f), new Vector2(21.3f, 8.13f), new Vector2(21.3f, 11.64f));
            Assert.That(cone.isKinematic);
            yield return Walk(new Vector2(25.95f, 11.4f), new Vector2(25.75f, 7.12f),
                new Vector2(24.67f, 2.1f), new Vector2(24.71f, -1.85f),
                new Vector2(28.1f, -1.94f), new Vector2(31, -2));
            Assert.That(SpringPad().position.y, Is.LessThan(.696f), "Walk onto leaf from the incline");
            yield return Walk(new Vector2(31, 8.5f), new Vector2(36, 10.6f), new Vector2(36.7f, 1.52f));
            Assert.That(_player.transform.position.y, Is.InRange(3f, 3.2f));
            yield return Walk(new Vector2(36.7f, 12), new Vector2(3.5f, 12), new Vector2(3.5f, 1));
            Assert.That(cone.isKinematic, "Same item on the dry return");
            Grab();
            yield return Until(() => !cone.isKinematic, "Release at home");
            Assert.That(cone.position.z, Is.LessThan(2));
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator IslandCrossingsStoneRollsIntoReedsAfterLettingGo()
        {
            var stone = Boulder;
            var move = _player.GetComponent("PlayerMovement");
            SetInBrook(stone, new Vector3(12.24f, 2.95f, 1));
            PlacePlayer(new Vector3(12.24f, 3.08f, -.36f), Vector3.forward);
            Drive(move, Vector2.up);
            yield return Until(() => Pushing(move), "Hands on the boulder");
            yield return Until(() => stone.position.z > 4.5f, "Enter the west slope");
            Drive(move, Vector2.zero);
            yield return Until(() => stone.position.z > 10 && FlashedCount(ReedFlashes) >= 3, "Roll into the cups");
            Assert.That(Position().y, Is.LessThan(6), "Lights came from the stone");
            Assert.That(Pushing(move), Is.False);
            Assert.That(stone.position.y, Is.InRange(1.2f, 1.6f));
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator IslandCrossingsEasternEdgeCannotWedgeTheStone()
        {
            var stone = Boulder;
            SetInBrook(stone, new Vector3(26, 2.19f, 2.79f));
            stone.linearVelocity = Vector3.forward * 2.27f;
            yield return Until(() => stone.position.z > 6, "Pass the former slot");
            yield return PushTicks(122);
            Assert.That(stone.position.x, Is.InRange(24, 32));
            Assert.That(stone.position.z, Is.GreaterThan(7.5f));
            Assert.That(stone.position.y, Is.InRange(1.36f, 1.75f), "Stay on the island");
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator IslandCrossingsThrowFromEastRoadLoadsTheLeafForAJump()
        {
            var cone = Cones()[0].GetComponent<Rigidbody>();
            var pad = SpringPad();
            float rest = pad.position.y;
            PlacePlayer(new Vector3(24.7f, 2.655f, -1.31f), Vector3.right);
            SetInBrook(cone, new Vector3(25.22f, 1.815f, -1.31f));
            yield return PushTicks(12);
            Grab();
            yield return Until(() => cone.isKinematic, "Hold the cone");
            yield return PushTicks(18);
            Grab(true);
            yield return Until(() => !cone.isKinematic && cone.position.x > 29.6f && pad.position.y < rest - .01f,
                "The cone reaches the blade beyond the old lip");
            yield return Walk(new Vector2(27, .32f), new Vector2(31.75f, .32f), new Vector2(31.75f, -1.45f));
            Assert.That(pad.position.y, Is.LessThan(rest - .055f));
            LeafJump(_player.GetComponent("PlayerMovement"));
            yield return Until(() => cone.position.y > 3, "Landing launches the loose cone");
            CheckQuiet();
        }
    }
}
#endif
