#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using SporeSlop.Genetics;
using UnityEngine;
using UnityEngine.TestTools;

namespace SporeSlop.Tests.PlayMode
{
    public partial class NetworkPlayerSceneTests
    {
        Component Plants => _network.GetComponent("ShorePlants");
        static readonly Vector3 Meadow = new(5.43f, 0f, 5.08f);

        void CalmShore()
        {
            SetRate(Plants, "breezeDegrees", 0f);
            Plants.GetType().GetMethod("ResetPlants", NonPublic).Invoke(Plants, null);
        }

        // Probe the rendered mesh, including its import rotation and scale, rather
        // than inferring success from a trigger or an animation state.
        sealed class Leaf
        {
            readonly MeshFilter _filter;
            readonly int _index;
            readonly Vector3 _atRest;
            public Vector3 Point => _filter.transform.TransformPoint(_filter.sharedMesh.vertices[_index]);
            public Vector3 Delta => Point - _atRest;

            internal Leaf(string name, Vector3 near, bool bottom = false)
            {
                _filter = GameObject.Find("BrineRun/" + name).GetComponent<MeshFilter>();
                var vertices = _filter.sharedMesh.vertices;
                float best = float.MinValue;
                for (int i = 0; i < vertices.Length; ++i)
                {
                    Vector3 world = _filter.transform.TransformPoint(vertices[i]);
                    Vector3 delta = world - near;
                    if (delta.x * delta.x + delta.z * delta.z > .56f) continue;
                    float score = bottom ? -world.y : world.y;
                    if (score <= best) continue;
                    best = score;
                    _index = i;
                    _atRest = world;
                }
                Assert.That(best, Is.GreaterThan(float.MinValue), name);
            }
        }

        [UnityTest]
        public IEnumerator ShorePlantsBreezeLeavesCpuGeometryAtRestAndKeepsEachBudTogether()
        {
            var groups = (IEnumerable)Plants.GetType().GetField("_plants", NonPublic).GetValue(Plants);
            int flowers = 0;
            foreach (object p in groups)
            {
                if (p.GetType().GetField("Type", NonPublic).GetValue(p).ToString() != "Flower") continue;
                var vertices = (ICollection)p.GetType().GetField("Vertices", NonPublic).GetValue(p);
                Assert.That(vertices.Count, Is.EqualTo(140), "One stem, one bud, one cap");
                ++flowers;
            }
            Assert.That(flowers, Is.EqualTo(58));
            var leaf = new Leaf("Fronds", Meadow);
            var stem = new Leaf("Fronds", Meadow, true);
            var filter = GameObject.Find("BrineRun/Fronds").GetComponent<MeshFilter>();
            var mat = filter.GetComponent<MeshRenderer>().sharedMaterial;
            var puff = GameObject.Find("Loose pollen").GetComponent<ParticleSystem>();
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Ignore("The wind needs a graphics device.");
            Assert.That(mat.shader.name, Is.EqualTo("SporeSlop/Shore Wind"));
            var data = new System.Collections.Generic.List<Vector4>();
            filter.sharedMesh.GetUVs(3, data);
            Assert.That(data.Count, Is.EqualTo(filter.sharedMesh.vertexCount));
            Assert.That(data.Any(p => p.w > .99f) && data.Any(p => p.w == 0f));
            var wind = mat.GetVector("_ShoreWind");
            yield return Until(() => mat.GetVector("_ShoreWind").x != wind.x, "Shared wind clock advances");
            Assert.That(mat.GetVector("_ShoreWind").y, Is.EqualTo(2.4f * Mathf.Deg2Rad).Within(.00001f));
            Assert.That(leaf.Delta.magnitude, Is.LessThan(.0001f), "Idle wind must leave CPU geometry at rest");
            Assert.That(stem.Delta.magnitude, Is.LessThan(.0001f));
            Assert.That(puff.particleCount, Is.Zero);

            var pollenMaterial = puff.GetComponent<ParticleSystemRenderer>().sharedMaterial;
            Assert.That(pollenMaterial.shader, Is.Not.SameAs(mat.shader));
            Assert.That(mat.GetTexture("_BaseMap"), Is.SameAs(pollenMaterial.GetTexture("_BaseMap")));
            CalmShore();
            yield return null;
            Assert.That(mat.GetVector("_ShoreWind").y, Is.Zero);
        }

        [Test]
        public void ShorePlantsShaderBendsTipsAndYieldsToContact()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Ignore("The wind needs a graphics device.");
            var mat = GameObject.Find("BrineRun/Fronds").GetComponent<MeshRenderer>().sharedMaterial;
            // Exercise the real vertex shader. One isolated blade, opposite phases,
            // no camera motion or lighting differences. Read the depth pass silhouette.
            var blade = new Mesh();
            var target = RenderTexture.GetTemporary(128, 128, 24, RenderTextureFormat.ARGB32);
            var pixels = new Texture2D(128, 128, TextureFormat.RGBA32, false, true);
            var previous = RenderTexture.active;
            try
            {
                var rest = new[] { new Vector3(-.03f,0,0), new Vector3(-.03f,1,0),
                                   new Vector3(.03f,1,0), new Vector3(.03f,0,0) };
                blade.vertices = rest;
                blade.triangles = new[] { 0,1,2, 0,2,3, 0,2,1, 0,3,2 };
                var tip = new Vector4(0,0,0,1);
                blade.SetUVs(3, new[] { Vector4.zero, tip, tip, Vector4.zero });
                blade.SetUVs(4, rest);
                int pass = mat.FindPass("DepthOnly");
                Assert.That(pass, Is.GreaterThanOrEqualTo(0));
                var props = new MaterialPropertyBlock();
                Vector2 Silhouette(float phase)
                {
                    props.SetVector("_ShoreWind", new Vector4(phase, 2.4f * Mathf.Deg2Rad, 0, 0));
                    using var cmd = new UnityEngine.Rendering.CommandBuffer();
                    cmd.SetRenderTarget(target);
                    cmd.ClearRenderTarget(true, true, Color.black);
                    cmd.SetViewProjectionMatrices(Matrix4x4.Translate(new Vector3(0, -.5f, -2)),
                        Matrix4x4.Ortho(-.25f, .25f, -.55f, .55f, .1f, 4f));
                    cmd.DrawMesh(blade, Matrix4x4.identity, mat, 0, pass, props);
                    Graphics.ExecuteCommandBuffer(cmd);
                    RenderTexture.active = target;
                    pixels.ReadPixels(new Rect(0, 0, 128, 128), 0, 0);
                    float Midpoint(int row)
                    {
                        int n = 0, sum = 0;
                        for (int x = 0; x < 128; ++x)
                            if (pixels.GetPixel(x, row).r > .01f) { n++; sum += x; }
                        Assert.That(n, Is.InRange(10, 22), "Blade rendered");
                        return (float)sum / n;
                    }
                    return new Vector2(Midpoint(9), Midpoint(118));
                }
                var delta = Silhouette(.55f) - Silhouette(1.25f);
                // GPU backends can flip the render texture vertically.
                Assert.That(Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y)), Is.InRange(9f, 19f), "Moving tip");
                Assert.That(Mathf.Min(Mathf.Abs(delta.x), Mathf.Abs(delta.y)), Is.LessThan(2f), "Fixed stem");
                blade.vertices = rest.Select(v => v + Vector3.right * .13f).ToArray();
                Assert.That((Silhouette(.55f) - Silhouette(1.25f)).magnitude, Is.LessThan(1f), "Contact wins");
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(pixels);
                Object.Destroy(blade);
            }
        }

        [UnityTest, Category("ActiveMutations")]
        public IEnumerator ShorePlantsLargeCrownMovesWithoutShiftingTheGroundMarker()
        {
            CalmShore();
            var high = new Leaf("Fruiting crown", new Vector3(40.9f, 0f, .18f));
            var mark = new Leaf("Fruiting crown", new Vector3(36.5f, 0f, 0f), true);
            PlacePlayer(new Vector3(38.1f, 3.14f, -.6f), Vector3.right);
            GiveAction(MutationAction.Sneeze);
            FireAction(MutationAction.Sneeze);
            yield return Until(() => high.Delta.x > .15f, "Gust bends the tall crown");
            Assert.That(mark.Delta.magnitude, Is.LessThan(.001f));
        }

        [UnityTest]
        public IEnumerator ShorePlantsWalkDisturbsOnlyTheLocalFlowersAndRecovers()
        {
            CalmShore();
            var tip = new Leaf("Fronds", Meadow);
            var stem = new Leaf("Fronds", Meadow, true);
            var flower = new Leaf("Pollen", Meadow);
            var away = new Leaf("Fronds", new Vector3(-5.3f, 0, 3.13f));
            var dust = GameObject.Find("Loose pollen").GetComponent<ParticleSystem>();
            PlacePlayer(new Vector3(3.2f, 1.08f, Meadow.z), Vector3.right);
            var mover = _player.GetComponent("PlayerMovement");
            Drive(mover, Vector2.right);
            yield return Until(() => _player.transform.position.x >= 5.25f, "Walk into the tall leaves");
            Drive(mover, Vector2.zero);
            yield return Until(() => dust.particleCount > 0 && tip.Delta.magnitude > .2f, "Local brush and pollen");
            Assert.That(flower.Delta.magnitude, Is.GreaterThan(.04f));
            Assert.That(stem.Delta.magnitude, Is.LessThan(.015f));
            Assert.That(away.Delta.magnitude, Is.LessThan(.001f));
            PlacePlayer(Vector3.up * 1.08f, Vector3.left);
            yield return new WaitForSeconds(1.6f);
            Assert.That(tip.Delta.magnitude, Is.LessThan(.005f));
            Assert.That(flower.Delta.magnitude, Is.LessThan(.005f));
            Assert.That(dust.particleCount, Is.Zero);
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator ShorePlantsSlowEntryCanStillReleasePollenOnce()
        {
            CalmShore();
            var dust = GameObject.Find("Loose pollen").GetComponent<ParticleSystem>();
            PlacePlayer(new Vector3(4.67f, 1.08f, Meadow.z), Vector3.right);
            yield return new WaitForSeconds(.25f);
            Assert.That(dust.particleCount, Is.Zero, "A grazing touch should not shed pollen");
            var mover = _player.GetComponent("PlayerMovement");
            Drive(mover, Vector2.right * .36f);
            yield return Until(() => _player.transform.position.x >= 5.2f, "Enter flowers gradually");
            Drive(mover, Vector2.zero);
            yield return Until(() => dust.particleCount > 0, "Slow initial contact must not suppress a later bend");
            yield return new WaitForSeconds(1.7f);
            Assert.That(dust.particleCount, Is.Zero, "Resting against the same stem cannot keep triggering it");
        }

        [UnityTest]
        public IEnumerator ShorePlantsStoneHoldsDownReleasesAndRestartClears()
        {
            CalmShore();
            var tip = new Leaf("Fronds", Meadow);
            float height = tip.Point.y;
            var body = Boulder;
            var start = body.position;
            body.position = new Vector3(3.35f, .9f, Meadow.z);
            body.linearVelocity = Vector3.right * 3.1f;
            yield return Until(() => tip.Point.y < height * .38f, "Stone reaches the patch");
            yield return new WaitForSeconds(.45f);
            Assert.That(tip.Point.y, Is.LessThan(height * .4f));
            body.position = start;
            body.linearVelocity = body.angularVelocity = Vector3.zero;
            yield return new WaitForSeconds(.25f);
            Assert.That(tip.Delta.magnitude, Is.GreaterThan(.45f), "Trail behind the stone");
            yield return new WaitForSeconds(1.9f);
            Assert.That(tip.Delta.magnitude, Is.LessThan(.005f));
            body.position = Meadow + Vector3.up * .9f;
            yield return Until(() => tip.Point.y < height * .38f, "Parked stone still presses");
            var run = Nest().GetComponent("NetworkForage");
            run.GetType().GetMethod("Restart", NonPublic).Invoke(run, null);
            Assert.That(tip.Delta.magnitude, Is.LessThan(.001f));
            yield return PushTicks(5);
            Assert.That(tip.Delta.magnitude, Is.LessThan(.001f));
        }

        [UnityTest, Category("ActiveMutations")]
        public IEnumerator ShorePlantsGustRespectsWallDirectionAndDistance()
        {
            CalmShore();
            var tip = new Leaf("Fronds", Meadow);
            var at = new Vector3(3.1f, 1.08f, Meadow.z);
            GiveAction(MutationAction.Sneeze);
            PlacePlayer(at, Vector3.left);
            FireAction(MutationAction.Sneeze);
            yield return new WaitForSeconds(.15f);
            Assert.That(tip.Delta.magnitude, Is.LessThan(.001f));
            yield return new WaitForSeconds(1f);
            PlacePlayer(at, Vector3.right);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.SetPositionAndRotation(at + Vector3.right, Quaternion.identity);
            wall.transform.localScale = new Vector3(.1f, 3f, 3f);
            Physics.SyncTransforms();
            FireAction(MutationAction.Sneeze);
            Object.Destroy(wall);
            yield return new WaitForSeconds(.15f);
            Assert.That(tip.Delta.magnitude, Is.LessThan(.001f));
            yield return new WaitForSeconds(1f);
            FireAction(MutationAction.Sneeze);
            yield return Until(() => tip.Delta.x > .43f, "Open gust bends with the wind");
            var filter = GameObject.Find("BrineRun/Fronds").GetComponent<MeshFilter>();
            var copy = filter.sharedMesh;
            var renderer = filter.GetComponent<MeshRenderer>();
            var wind = renderer.sharedMaterial;
            ((Behaviour)Plants).enabled = false;
            Assert.That(renderer.sharedMaterial, Is.Not.SameAs(wind));
            Assert.That(renderer.sharedMaterial.name, Is.EqualTo("Estuary"));
            Assert.That(filter.sharedMesh, Is.Not.SameAs(copy));
            Assert.That(tip.Delta.magnitude, Is.LessThan(.001f));
            ((Behaviour)Plants).enabled = true;
            Assert.That(tip.Delta.magnitude, Is.LessThan(.001f));
        }

        [UnityTest, Category("ActiveMutations")]
        public IEnumerator ShorePlantsTailPulseRequiresAnActualBounce()
        {
            CalmShore();
            var tip = new Leaf("Fronds", Meadow);
            GiveAction(MutationAction.SpringTail);
            PlacePlayer(new Vector3(3.5f, 1.08f, Meadow.z), Vector3.right);
            FireAction(MutationAction.SpringTail);
            yield return PushTicks(8);
            Assert.That(tip.Delta.magnitude, Is.LessThan(.001f));
            var cone = Cones()[0].GetComponent<Rigidbody>();
            cone.position = new Vector3(4.46f, .42f, Meadow.z);
            cone.linearVelocity = Vector3.down;
            yield return Until(() => cone.linearVelocity.y > 3f, "A cone springs off the pad");
            yield return Until(() => tip.Delta.x > .25f, "Leaves flare away from the pad");
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator ShorePlantsReefPlatesReachPastBareSkin()
        {
            CalmShore();
            var tip = new Leaf("Fronds", Meadow);
            PlacePlayer(new Vector3(4.41f, 1.08f, Meadow.z), Vector3.right);
            yield return new WaitForSeconds(.32f);
            Assert.That(tip.Delta.magnitude, Is.LessThan(.001f));
            var genes = _player.GetComponent("NetworkGenes");
            var rules = (DiploidGenome)genes.GetType().GetMethod("CreateRules", NonPublic).Invoke(genes, null);
            var trait = rules.Loci.Single(l => l.Plates > 0f);
            Assert.That(genes.GetType().GetMethod("TryAbsorb", NonPublic).Invoke(genes,
                new object[] { trait, System.Array.Empty<LocusDefinition>() }), Is.True);
            yield return Until(() => tip.Delta.x > .07f, "Plates touch a wider patch without changing the capsule");
        }
    }
}
#endif
