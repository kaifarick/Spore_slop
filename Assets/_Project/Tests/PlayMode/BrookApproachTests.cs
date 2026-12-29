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
        public IEnumerator BrookApproachBanksMatchTheGroundAndLeaveDryChoices()
        {
            var clay = Nest().transform.Find("Salt Bay/Wet clay").GetComponent("WetClay");
            var coverage = clay.GetType().GetMethod("Coverage");
            float GripLoss(Vector3 point) => (float)coverage.Invoke(clay, new object[] { point });
            var sand = GameObject.Find("BrineRun/Ground").GetComponent<MeshCollider>();
            var shore = GameObject.Find("Island shore").GetComponent<MeshCollider>();
            foreach (var ground in new[] { sand, shore })
                Assert.That(ground.sharedMesh, Is.SameAs(ground.GetComponent<MeshFilter>().sharedMesh));

            Vector3 Surface(float x, float z)
            {
                var ground = z < 8.5f ? sand : shore;
                Assert.That(ground.Raycast(new Ray(new Vector3(x, 2, z), Vector3.down), out var hit, 3),
                    $"Missing ground at {x}, {z}");
                return hit.point;
            }

            var mesh = sand.sharedMesh;
            var verts = mesh.vertices;
            var top = mesh.GetTriangles(0);
            float maxSlope = 0;
            for (int i = 0; i < top.Length; i += 3)
            {
                var a = sand.transform.TransformPoint(verts[top[i]]);
                var b = sand.transform.TransformPoint(verts[top[i + 1]]);
                var c = sand.transform.TransformPoint(verts[top[i + 2]]);
                var normal = Vector3.Cross(b - a, c - a);
                Assert.That(normal.y, Is.Positive);
                maxSlope = Mathf.Max(maxSlope, Vector3.Angle(normal, Vector3.up));
            }
            Assert.That(maxSlope, Is.LessThan(_player.GetComponent<CharacterController>().slopeLimit),
                "Even the outside shoulder must be walkable");

            // The seam must work across both banks, including the dry bypass.
            for (float x = -6.94f; x < -1.5f; x += .125f)
                Assert.That(Mathf.Abs(Surface(x, 8.495f).y - Surface(x, 8.505f).y), Is.LessThan(.012f));
            var crest = Surface(-4.83f, 6.85f);
            Assert.That(crest.y, Is.GreaterThan(.2f));
            float previous = crest.y;
            for (float z = 7.05f; z < 9.5f; z += .2f)
            {
                var floor = Surface(-4.96f, z);
                Assert.That(floor.y, Is.LessThan(previous), $"Uphill at {floor}");
                Assert.That(GripLoss(floor), Is.GreaterThan(.95f), $"Dry patch at {floor}");
                Assert.That(GripLoss(floor + Vector3.up * .32f), Is.Zero, "Air above the clay");
                Assert.That(GripLoss(Surface(-2.44f, z)), Is.Zero, "Dry return");
                previous = floor.y;
            }
            Assert.That(GripLoss(Surface(-2.83f, 5.43f)), Is.Zero, "Dry patch behind the hazel");
            Assert.That(GripLoss(Surface(-3.31f, 4.02f)), Is.GreaterThan(.8f), "Join to the cross strip");
            yield return null;
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator BrookApproachWalkDownClayAndReturnBesideThePlate()
        {
            var move = _player.GetComponent("PlayerMovement");
            var slip = move.GetType().GetProperty("FootSlip", NonPublic);
            float Slip() => (float)slip.GetValue(move);
            PlacePlayer(new Vector3(-4.83f, 1.08f, 4.18f), Vector3.forward);
            Drive(move, Vector2.up);
            yield return Until(() => Position().y > 6, "Climb past the hazel without jumping");
            yield return Until(() => Slip() > .35f && Position().y > 7.1f, "Feet on the wet descent");
            Assert.That(Position().y, Is.LessThan(9.75f));
            yield return Until(() => Position().y > 10.7f, "Walk into the spring");
            Assert.That(Slip(), Is.Zero);
            Drive(move, Vector2.right);
            yield return Until(() => Position().x > -2.52f, "Cross to the dry bank");
            Drive(move, Vector2.down);
            yield return Until(() => Position().y < 8, "Return across the seam");
            Assert.That(Slip(), Is.Zero);
            yield return Until(() => Position().y < 5.3f, "Reach the dry patch without jumping");
            Drive(move, Vector2.zero);
            yield return PushTicks(25);
            Assert.That(_player.transform.position.y, Is.InRange(.95f, 1.15f));
            Assert.That(Slip(), Is.Zero);
            Assert.That(Field<bool>(move, "IsGrounded"));
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator BrookApproachRollingStoneFreesNutBeforeBothReachWater()
        {
            yield return WaitForHazel();
            var before = Orchard();
            var move = _player.GetComponent("PlayerMovement");
            var stone = Boulder;
            var oldStep = Time.captureDeltaTime;
            try
            {
                // A short run from the founder pad, then angle left past the tree.
                Time.captureDeltaTime = 1f / 30;
                PlacePlayer(new Vector3(-1.5f, 1.08f, 0), Vector3.forward);
                yield return PushTicks(12);
                Drive(move, new Vector2(.16f, 1).normalized);
                for (int i = 0; i < 4; ++i) yield return null;
                Drive(move, Vector2.up);
                for (int i = 0; i < 4; ++i) yield return null;
                Drive(move, new Vector2(-.57f, 1).normalized);
                yield return Until(() => Pushing(move), "Contact on the clearing");
                yield return Until(() => stone.position.z > 7.23f, "Reach the crest");
                Drive(move, Vector2.zero);
                var nut = Orchard().Except(before).Single().GetComponent<Rigidbody>();
                Assert.That(nut.position.z, Is.LessThan(10f));
                yield return Until(() => stone.position.z > 11.2f && nut.position.z > 12, "Coast and float");
                Assert.That(stone.position.y, Is.LessThan(.57f));
                Assert.That(nut.position.y, Is.LessThan(0));
                Assert.That(Position().y, Is.LessThan(8.5f), "No chase or extra push");
                Assert.That(Pushing(move), Is.False);
                Assert.That(nut.isKinematic, Is.False);
            }
            finally
            {
                Time.captureDeltaTime = oldStep;
                Drive(move, Vector2.zero);
            }
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator BrookApproachThrowFromTheClearingSkimsThenFloats()
        {
            var start = new Vector3(-3.54f, 0, 4.52f);
            var toward = (new Vector3(-5.09f, 0, 10.22f) - start).normalized;
            var cone = Cones()[0].GetComponent<Rigidbody>();
            var hull = cone.GetComponent<Collider>();
            var dry = hull.sharedMaterial;
            PlacePlayer(start + Vector3.up * 1.08f, toward);
            SetInBrook(cone, start + Vector3.up * .46f + toward * .52f);
            yield return PushTicks(12);
            Grab();
            yield return Until(() => cone.isKinematic, "Acquire cone");
            yield return PushTicks(18);
            Grab(true);
            yield return Until(() => !cone.isKinematic && hull.sharedMaterial != dry, "Skim along the clay");
            Assert.That(cone.position.z, Is.LessThan(9.75f));
            yield return Until(() => cone.position.z > 12f, "Current takes over");
            Assert.That(hull.sharedMaterial, Is.EqualTo(dry), "Reset before the fork");
            CheckQuiet();
        }
    }
}
#endif
