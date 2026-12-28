#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace SporeSlop.Tests.PlayMode
{
    public partial class NetworkPlayerSceneTests
    {
        Component Sand => _network.GetComponent("SandSurface");
        Mesh Imprints => GameObject.Find("Sand impressions").GetComponent<MeshFilter>().sharedMesh;
        ParticleSystem LandingDust => GameObject.Find("Landing dust").GetComponent<ParticleSystem>();

        [UnityTest]
        public IEnumerator SandPrintsCrossBothTrianglesOfTheTexturedBeach()
        {
            var ground = GameObject.Find("BrineRun/Ground").GetComponent<MeshCollider>();
            var step = Sand.GetType().GetMethod("Step", NonPublic);
            var points = new[] { new Vector3(-4f, .10f, 4f), new Vector3(3f, .10f, -2f) };
            foreach (var point in points)
            {
                Assert.That(ground.Raycast(new Ray(point, Vector3.down), out var hit, .3f));
                Assert.That(Vector2.Distance(hit.textureCoord, hit.textureCoord2), Is.GreaterThan(.1f));
                step.Invoke(Sand, new object[] { point, Vector3.forward, 1 });
            }
            yield return null;
            foreach (var point in points)
                Assert.That(Imprints.vertices.Any(p => (p - point).sqrMagnitude < .2f), Is.True);
        }

        static List<Vector4> MarkData(Mesh mesh)
        {
            var data = new List<Vector4>();
            mesh.GetUVs(0, data);
            return data;
        }

        [UnityTest]
        public IEnumerator SandPrintsAlternateWhileMutedThenStopAndFade()
        {
            PlacePlayer(new Vector3(-4f, 1.08f, -.7f), Vector3.right);
            var mover = _player.GetComponent("PlayerMovement");
            var sound = _player.GetComponentInChildren<Animator>().GetComponent("PlyukhSound");
            ((Behaviour)sound).enabled = false;
            SetRate(Sand, "lifetime", 3f);
            yield return new WaitForSeconds(.4f);
            var mesh = Imprints;
            Assert.That(mesh.vertexCount, Is.Zero, "Initial placement and idle");
            Drive(mover, Vector2.right * .65f);
            yield return Until(() => _player.transform.position.x > 2f, "Cross sand on foot");
            Drive(mover, Vector2.zero);
            yield return new WaitForSeconds(.35f);
            var data = MarkData(mesh);
            var steps = data.GroupBy(v => v.w).Select(g => g.First().z).ToArray();
            Assert.That(steps.Length, Is.GreaterThanOrEqualTo(3));
            for (int i = 1; i < steps.Length; ++i)
                Assert.That(steps[i] * steps[i - 1], Is.EqualTo(-1f));
            Assert.That(mesh.vertices.All(p => Mathf.Abs(p.y - .004f) < .003f), Is.True);
            Assert.That(LandingDust.particleCount, Is.Zero);
            yield return Until(() => mesh.vertexCount == 0, "Sand smooths over at rest");
        }

        [UnityTest]
        public IEnumerator SandHardLandingOnlyOnSandAndDustSettles()
        {
            var dust = LandingDust;
            PlacePlayer(new Vector3(31f, 5f, 1f), Vector3.forward);
            yield return Until(() => _player.transform.position.y < 1.65f, "Land on rock");
            yield return new WaitForSeconds(.14f);
            Assert.That(dust.particleCount, Is.Zero);
            var mover = _player.GetComponent("PlayerMovement");
            Drive(mover, Vector2.up);
            yield return Until(() => _player.transform.position.z > 5f, "Walk on rock");
            Drive(mover, Vector2.zero);
            Assert.That(Imprints.vertexCount, Is.Zero);
            PlacePlayer(new Vector3(1f, 5f, -.7f), Vector3.right);
            yield return Until(() => dust.particleCount > 0, "Land on the beach");
            Assert.That(dust.particleCount, Is.InRange(10, 14));
            Assert.That(_player.transform.position.y, Is.LessThan(1.2f));
            var particles = new ParticleSystem.Particle[64];
            int count = dust.GetParticles(particles);
            Assert.That(particles.Take(count).All(p => p.velocity.y > 0f && p.position.y < .35f), Is.True);
            yield return new WaitForSeconds(.95f);
            Assert.That(dust.particleCount, Is.Zero);
            var pair = MarkData(Imprints);
            Assert.That(pair.Any(v => v.z == -1) && pair.Any(v => v.z == 1), Is.True,
                "Both planted paws remain after the cloud disperses");
        }

        [UnityTest]
        public IEnumerator SandRollBreaksAcrossAirAndRestartClearsShore()
        {
            var body = Boulder;
            var mesh = Imprints;
            yield return new WaitForSeconds(.35f);
            Assert.That(mesh.vertexCount, Is.Zero);
            var mover = _player.GetComponent("PlayerMovement");
            Approach(mover, body);
            yield return Until(() => Pushing(mover), "Start rolling");
            yield return PushTicks(38);
            Drive(mover, Vector2.zero);
            Assert.That(MarkData(mesh).Count(d => d.z == 2f), Is.GreaterThanOrEqualTo(12));
            body.position = new Vector3(2f, 4f, -2f);
            body.linearVelocity = Vector3.right * 2f;
            yield return PushTicks(15);
            Assert.That(mesh.vertices.All(p => p.z > .8f), Is.True, "No line in flight or across a teleport");
            yield return Until(() => mesh.vertices.Any(v => v.z < -1f), "Rolling again on sand");
            Assert.That(mesh.vertices.All(v => Mathf.Abs(v.z) > .8f), Is.True, "No connecting strip");
            var run = Nest().GetComponent("NetworkForage");
            run.GetType().GetMethod("Restart", NonPublic).Invoke(run, null);
            yield return PushTicks(8);
            Assert.That(mesh.vertexCount, Is.Zero, "No ghost track from the return");
        }

        [UnityTest]
        public IEnumerator SandBusyShoreRetiresOldPrintsAndClearsOnDisable()
        {
            var step = Sand.GetType().GetMethod("Step", NonPublic);
            var mesh = Imprints;
            for (int i = 0; i < 300; i++)
                step.Invoke(Sand, new object[] { new Vector3(i == 0 ? -3f : 2f, .11f, 0), Vector3.right, 1 });
            yield return null;
            Assert.That(mesh.vertexCount, Is.EqualTo(6 * 256), "One plain quad per print, bounded batch");
            Assert.That(mesh.vertices.All(v => v.x > 1f), Is.True, "Oldest retired first");
            ((Behaviour)Sand).enabled = false;
            yield return null;
            Assert.That(GameObject.Find("Sand impressions"), Is.Null);
            Assert.That(GameObject.Find("Landing dust"), Is.Null);
            ((Behaviour)Sand).enabled = true;
            yield return null;
            Assert.That(Imprints.vertexCount, Is.Zero);
        }

        [UnityTest]
        public IEnumerator SandMarksConformToRampAndStopAtLip()
        {
            var step = Sand.GetType().GetMethod("Step", NonPublic);
            step.Invoke(Sand, new object[] { new Vector3(5.94f, .11f, 0), Vector3.right, 1 });
            step.Invoke(Sand, new object[] { new Vector3(15.91f, 2.12f, 0), Vector3.right, -1 });
            step.Invoke(Sand, new object[] { new Vector3(17f, .61f, 0), Vector3.right, 1 });
            yield return null;
            var points = Imprints.vertices;
            Assert.That(points.Any(p => p.x > 15.99f), Is.True);
            Assert.That(points.Any(p => p.x < 5.95f), Is.True);
            Assert.That(points.Any(p => p.x > 6.05f && p.x < 6.3f), Is.True);
            foreach (var point in points)
            {
                Assert.That(point.x, Is.LessThanOrEqualTo(16.001f));
                float expected = Mathf.Clamp((point.x - 6f) / 3f, 0f, 2f);
                Assert.That(point.y, Is.EqualTo(expected + .004f).Within(.002f));
            }
        }
    }
}
#endif
