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
        public IEnumerator ShelfPathMissAndWalkBackWithTheSameFruit()
        {
            // Miss the jump on foot. Only the initial setup places the player.
            var fruit = Seed();
            var body = fruit.GetComponent<Rigidbody>();
            body.position = new Vector3(17.3f, 3.5f, 0);
            PlacePlayer(new Vector3(14.5f, 3.08f, .8f), Vector3.right);
            yield return Walk(new Vector2(17.3f, .8f), new Vector2(17.3f, .5f));
            Assert.That(_player.transform.position.y, Is.InRange(1.48f, 1.62f));
            Assert.That(body.position.y, Is.EqualTo(.8f).Within(.04f));
            Grab();
            Assert.That(body.isKinematic, Is.True);

            yield return Walk(new Vector2(17.3f, 7.6f), new Vector2(14.55f, 7.3f),
                new Vector2(14.55f, 1));
            Assert.That(_player.transform.position.y, Is.InRange(2.98f, 3.12f));
            Assert.That(body.isKinematic, Is.True);

            yield return Walk(new Vector2(14.55f, 7.3f), new Vector2(14.2f, 12));
            Assert.That(_player.transform.position.y, Is.InRange(1.48f, 1.62f));
            Assert.That(Seed(), Is.EqualTo(fruit));
            Assert.That(body.isKinematic, Is.True);
        }

        [UnityTest]
        public IEnumerator ShelfPathDroppedNutRollsAcrossTheFoot()
        {
            yield return PickSnack();
            var nut = Orchard().Single(o => o.GetComponent<Rigidbody>().isKinematic);
            var body = nut.GetComponent<Rigidbody>();
            PlacePlayer(new Vector3(14.55f, 3.08f, 2.92f), Vector3.forward);
            yield return new WaitForSeconds(.4f);
            Grab();
            Assert.That(body.isKinematic, Is.False);
            Assert.That(body.position.z, Is.InRange(3f, 4.5f));
            yield return Until(() => body.position.z > 6.85f, "Nut rolls onto the flat path without a throw");
            Assert.That(body.position.x, Is.InRange(13.45f, 15.65f));
            Assert.That(body.position.y, Is.InRange(.5f, 1.1f));
            Assert.That(Field<bool>(nut.GetComponent("SaltNut"), "Ripe"), Is.True);
        }

        [UnityTest]
        public IEnumerator ShelfPathKeepsTheCrabLaneAndTheJumpOpen()
        {
            var shore = Crab.GetType().GetField("_shore", NonPublic).GetValue(Crab);
            var clear = shore.GetType().GetMethod("Clear", NonPublic);
            var lane = new Vector3(17.3f, .5f, 4.85f);
            bool CanReachDirectly(Vector3 to) =>
                (bool)clear.Invoke(shore, new object[] { lane, to });
            Assert.That(CanReachDirectly(new Vector3(17.3f, .5f, 0)), Is.True);
            Assert.That(CanReachDirectly(new Vector3(14.55f, .5f, 4.85f)), Is.False);

            var ground = GameObject.Find("Ground").GetComponent<MeshCollider>();
            Assert.That(ground.sharedMesh, Is.SameAs(ground.GetComponent<MeshFilter>().sharedMesh));
            float Height(float x, float z)
            {
                Assert.That(ground.Raycast(new Ray(new Vector3(x, 6, z), Vector3.down), out var hit, 8));
                return hit.point.y;
            }

            Assert.That(Height(15.95f, 0), Is.EqualTo(2).Within(.01f));
            Assert.That(Height(18.65f, 0), Is.EqualTo(2).Within(.01f));
            for (float z = 0; z <= 12; z += .25f)
                Assert.That(Height(17.3f, z), Is.EqualTo(.5f).Within(.01f));
            foreach (float x in new[] { 13.55f, 14.55f, 15.55f })
            {
                float last = Height(x, 2.9f);
                for (float z = 3; z < 7; z += .1f)
                {
                    float y = Height(x, z);
                    Assert.That(last - y, Is.InRange(-.001f, .05f), $"Step at {x}, {z}");
                    last = y;
                }
                Assert.That(last, Is.EqualTo(.5f).Within(.01f));
            }
            yield return null;
        }
    }
}
#endif
