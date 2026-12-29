#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SporeSlop.Genetics;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace SporeSlop.Tests.PlayMode
{
    public sealed class PlaytestSceneTests : KeyboardPlayModeTest
    {
        const string ProfileRoot = "SPORESLOP_CREATURE_PROFILE_DIR";
        string _oldRoot, _scratch;
        Scene _scene;
        Keyboard _keyboard;
        Mouse _mouse;
        bool _background;

        [SetUp]
        public void SetUp()
        {
            _background = Application.runInBackground;
            _oldRoot = Environment.GetEnvironmentVariable(ProfileRoot);
            _scratch = Path.Combine(Application.temporaryCachePath, "CleanRun-" + Guid.NewGuid().ToString("N"));
            Environment.SetEnvironmentVariable(ProfileRoot, _scratch);
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
        }

        IEnumerator Open(string name)
        {
            string path = "Assets/_Project/Scenes/" + name + ".unity";
            yield return LoadPlaytestScene(path);
            _scene = SceneManager.GetSceneByPath(path);
            SceneManager.SetActiveScene(_scene);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            InputSystem.RemoveDevice(_keyboard);
            InputSystem.RemoveDevice(_mouse);
            var network = NetworkManager.Singleton;
            if (network != null)
            {
                network.Shutdown();
                yield return Wait(() => !network.IsListening);
                UnityEngine.Object.Destroy(network.gameObject);
                yield return null;
            }
            if (_scene.IsValid() && _scene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(_scene);
            Application.runInBackground = _background;
            Environment.SetEnvironmentVariable(ProfileRoot, _oldRoot);
            if (Directory.Exists(_scratch)) Directory.Delete(_scratch, true);
        }

        static IEnumerator Wait(Func<bool> done)
        {
            for (int i = 0; i < 180 && !done(); i++) yield return null;
            Assert.That(done(), Is.True);
        }

        IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
        }

        static void Click(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();

        IEnumerator ClickWithMouse(string name)
        {
            Canvas.ForceUpdateCanvases();
            var rect = GameObject.Find(name).GetComponent<RectTransform>();
            var canvas = rect.GetComponentInParent<Canvas>().rootCanvas;
            var point = RectTransformUtility.WorldToScreenPoint(canvas.worldCamera, rect.position);
            var mouse = new MouseState { position = point };
            InputSystem.QueueStateEvent(_mouse, mouse);
            yield return null;
            InputSystem.QueueStateEvent(_mouse, mouse.WithButton(MouseButton.Left));
            yield return null;
            InputSystem.QueueStateEvent(_mouse, mouse.WithButton(MouseButton.Left, false));
            yield return null;
        }

        static T Read<T>(Component target, string field) =>
            (T)target.GetType().GetProperty(field).GetValue(target);

        [UnityTest]
        public IEnumerator FreshRunPreservesDiskAndWaitsForChoiceAfterLastDeath()
        {
            var dir = Path.Combine(_scratch, "Plyukh/Local-1");
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, "lineage.json");
            File.WriteAllText(path, "untouched");
            yield return Open("NetworkPlayer");
            var network = NetworkManager.Singleton;
            network.GetComponent<UnityTransport>().SetConnectionData("127.0.0.1", 0);
            var cards = GameObject.Find("LAN menu").GetComponentsInChildren<RawImage>();
            Assert.That(cards.Select(c => c.texture).Where(t => t != null).Distinct().Count(), Is.EqualTo(3));
            Assert.That(GameObject.Find("Founder plyukh-ochre"), Is.Null);
            Assert.That(GameObject.Find("Founder grebnik"), Is.Null);
            yield return ClickWithMouse("Founder stout");
            Click("Create run");
            yield return Wait(() => network.LocalClient?.PlayerObject != null);
            var original = network.LocalClient.PlayerObject;
            var genes = original.GetComponent("NetworkGenes");
            Assert.That(Read<string>(genes, "ModelId"), Is.EqualTo("stout"));
            var id = Read<Guid>(genes, "CreatureId");
            yield return Press(Key.F1);
            Assert.That(GameObject.Find("Controls"), Is.Not.Null);
            yield return Press(Key.F1);
            Assert.That(GameObject.Find("Controls"), Is.Null);

            NetworkObject[] Spores() => network.SpawnManager.SpawnedObjectsList
                .Where(o => o.GetComponent("Evolugen") != null).ToArray();
            NetworkObject Fruit()
            {
                var forage = network.SpawnManager.SpawnedObjectsList.Single(o => o.GetComponent("NetworkForage"));
                return Read<Component>(forage.GetComponent("NetworkForage"), "Target").GetComponent<NetworkObject>();
            }
            NetworkObject[] Nuts() => network.SpawnManager.SpawnedObjectsList
                .Where(o => o.GetComponent("SaltNut")).ToArray();
            var nuts = Nuts();
            Assert.That(nuts.Length, Is.EqualTo(2));
            var fruit = Fruit();
            var pods = Spores();
            Assert.That(pods, Has.Length.EqualTo(5));
            pods[0].Despawn();
            var vitals = original.GetComponent("CreatureVitals");
            using (var settings = new SerializedObject(vitals))
            {
                settings.FindProperty("hungerPerSecond").floatValue = 5000;
                settings.FindProperty("starvationDamagePerSecond").floatValue = 5000;
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
            yield return Wait(() => GameObject.Find("Confirm founder") != null);
            yield return null;
            Assert.That(network.IsHost, Is.True);
            Assert.That(network.LocalClient.PlayerObject == null, Is.True);
            Assert.That(GameObject.Find("Create run"), Is.Null);
            Assert.That(Spores().Length, Is.EqualTo(5));
            Assert.That(pods.All(p => p == null || !p.IsSpawned), Is.True);
            Assert.That(Fruit(), Is.Not.SameAs(fruit));
            Assert.That(Nuts(), Has.Length.EqualTo(2));
            Assert.That(Nuts().Intersect(nuts), Is.Empty);
            yield return Press(Key.Digit2);
            yield return Press(Key.Enter);
            yield return Wait(() => network.LocalClient.PlayerObject != null);
            var next = network.LocalClient.PlayerObject.GetComponent("NetworkGenes");
            Assert.That(Read<string>(next, "ModelId"), Is.EqualTo("longsnout"));
            Assert.That(Read<Guid>(next, "CreatureId"), Is.Not.EqualTo(id));
            Assert.That(GameObject.Find("Confirm founder"), Is.Null);
            network.Shutdown();
            yield return Wait(() => GameObject.Find("Create run") != null);
            Assert.That(File.ReadAllText(path), Is.EqualTo("untouched"));
            Assert.That(Directory.GetFiles(dir), Is.EquivalentTo(new[] { path }));
        }

        [UnityTest]
        public IEnumerator ActiveMutationsRespectWallsCooldownAndRagdoll()
        {
            yield return Open("PlyukhDebug");
            var player = GameObject.Find("Player");
            var actions = player.GetComponent("MutationActions");
            const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.NonPublic |
                                                          System.Reflection.BindingFlags.Instance;
            bool Try(MutationAction action) => (bool)actions.GetType().GetMethod("TryUse", hidden)
                .Invoke(actions, new object[] { action });
            bool Armed() => (bool)actions.GetType().GetProperty("Armed", hidden).GetValue(actions);
            Assert.That(Try(MutationAction.Sneeze), Is.False);
            Assert.That(Try(MutationAction.SpringTail), Is.False);
            Click("wind-sneeze");
            Click("wound-tail");
            var body = _scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Rigidbody>())
                .Single(rb => rb.GetComponent("Grabbable") && !rb.isKinematic);
            var forward = player.transform.Find("Visual").forward;
            var wall = new GameObject("Solid wind blocker");
            SceneManager.MoveGameObjectToScene(wall, _scene);
            wall.transform.SetPositionAndRotation(player.transform.position + forward, Quaternion.LookRotation(forward));
            wall.AddComponent<BoxCollider>().size = new Vector3(3, 4, .18f);
            body.position = player.transform.position + forward * 2f;
            body.linearVelocity = Vector3.zero;
            Physics.SyncTransforms();
            Assert.That(Try(MutationAction.Sneeze), Is.True);
            Assert.That(body.linearVelocity.sqrMagnitude, Is.Zero, "A solid wall blocks the impulse");
            Assert.That(Try(MutationAction.Sneeze), Is.False, "Cannot repeat on the same frame");
            Assert.That(Try(MutationAction.SpringTail), Is.True);
            Assert.That(Armed(), Is.True);
            yield return Press(Key.R);
            Assert.That(Armed(), Is.False, "Ragdoll closes the spring");
            Assert.That(Try(MutationAction.SpringTail), Is.False);
        }

        [UnityTest]
        public IEnumerator DebugSpringLaunchThenSneezePreservesVerticalSpeed()
        {
            yield return Open("PlyukhDebug");
            var player = GameObject.Find("Player");
            var grab = player.GetComponent("PlayerGrab");
            var forward = player.transform.Find("Visual").forward;
            float previous = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60;
            try
            {
                yield return Press(Key.E);
                var prop = Read<Component>(grab, "Held");
                Assert.That(prop != null, Is.True, "Lab cube in hands");
                var body = prop.GetComponent<Rigidbody>();
                Click("wind-sneeze");
                Click("wound-tail");
                yield return Press(Key.V);
                Assert.That(body.isKinematic, Is.True, "No spring launch while held");
                yield return Press(Key.E);
                for (int i = 0; i < 50 && body.linearVelocity.y < 3f; i++) yield return null;
                Assert.That(body.linearVelocity.y, Is.GreaterThan(3f), "One bounce on the dropped cube");
                yield return Press(Key.C);
                Assert.That(Vector3.Dot(body.linearVelocity, forward), Is.GreaterThan(4f), "Horizontal pass");
                Assert.That(body.linearVelocity.y, Is.GreaterThan(2f), "Sneeze preserves spring motion");
                yield return new WaitForSeconds(.7f);
                Assert.That(GameObject.Find("Air sacs"), Is.Not.Null);
                Assert.That(GameObject.Find("Coiled tail"), Is.Not.Null);
                Click("Clear traits");
                yield return new WaitForSeconds(.8f);
                Assert.That(GameObject.Find("Air sacs"), Is.Null);
                Assert.That(GameObject.Find("Coiled tail"), Is.Null);
            }
            finally { Time.captureDeltaTime = previous; }
        }

        [UnityTest]
        public IEnumerator BaseSandboxHidesActionsAndRejectsGrantsWhilePassiveTraitsWork()
        {
            yield return Open("NetworkPlayer");
            var network = NetworkManager.Singleton;
            network.GetComponent<UnityTransport>().SetConnectionData("127.0.0.1", 0);
            Click("Create run");
            yield return Wait(() => network.LocalClient?.PlayerObject != null);
            var first = network.LocalClient.PlayerObject;
            var genes = first.GetComponent("NetworkGenes");
            const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.NonPublic |
                                                          System.Reflection.BindingFlags.Instance;
            var rules = (DiploidGenome)genes.GetType().GetMethod("CreateRules", hidden).Invoke(genes, null);
            var view = network.GetComponent("NetworkPlayerView");
            view.GetType().GetField("HasFocus", hidden).SetValue(view, (Func<bool>)(() => Keyboard.current == _keyboard));
            yield return Press(Key.F1);
            var help = GameObject.Find("Controls").GetComponentsInChildren<Text>();
            Assert.That(help.Any(t => t.text.Contains("C / V") || t.text.Contains("Чих") ||
                t.text.Contains("мутации")), Is.False);
            Assert.That(help.Any(t => t.text.Contains("F2")));
            yield return Press(Key.F1);
            yield return Press(Key.F2);
            var panel = GameObject.Find("PlayerHUD").GetComponent("CheatPanel");
            Assert.That(Read<bool>(panel, "IsOpen"));
            Assert.That(GameObject.Find("Mutation lab"), Is.Null);
            yield return Press(Key.F2);

            var acts = rules.Loci.Where(l => l.Action != MutationAction.None).ToArray();
            Assert.That(acts, Has.Length.EqualTo(2));
            bool Absorb(LocusDefinition fixedTrait, params LocusDefinition[] pool) =>
                (bool)genes.GetType().GetMethod("TryAbsorb", hidden).Invoke(genes, new object[] {fixedTrait, pool});
            foreach (var locus in acts)
            {
                genes.GetType().GetMethod("TestMutationRpc", hidden).Invoke(genes, new object[] { locus.Action });
                Assert.That(Absorb(locus), Is.False);
            }
            Assert.That(Absorb(null, acts), Is.False);
            Assert.That(rules.PackCopies(Read<Genotype>(genes, "OwnGenotype")), Is.Zero);
            var plates = rules.Loci.Single(l => l.Plates > 0);
            Assert.That(Absorb(null, acts.Append(plates).ToArray()));
            var traits = rules.Express(Read<Genotype>(genes, "OwnGenotype"));
            Assert.That(traits.Plates, Is.Positive);
            Assert.That(traits.Actions, Is.EqualTo(MutationAction.None));
        }

        [UnityTest, Category("ActiveMutations")]
        public IEnumerator FreshHostGrantsSingleCopiesAndChildCanUseBothAfterHatch()
        {
            yield return Open("NetworkPlayer");
            var network = NetworkManager.Singleton;
            const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.NonPublic |
                                                          System.Reflection.BindingFlags.Instance;
            var view = network.GetComponent("NetworkPlayerView");
            view.GetType().GetField("HasFocus", hidden).SetValue(view, (Func<bool>)(() => Keyboard.current == _keyboard));
            network.GetComponent<UnityTransport>().SetConnectionData("127.0.0.1", 0);
            Click("Create run");
            yield return Wait(() => network.LocalClient?.PlayerObject != null);
            var first = network.LocalClient.PlayerObject;
            var genes = first.GetComponent("NetworkGenes");
            var rules = (DiploidGenome)genes.GetType().GetMethod("CreateRules", hidden).Invoke(genes, null);
            var movement = first.GetComponent("PlayerMovement");
            movement.GetType().GetMethod("ResetState").Invoke(movement,
                new object[] { new Vector3(-2, 1.08f, -3.8f), Quaternion.identity, true, null });
            yield return Press(Key.F2);
            Click("Grant sneeze");
            Click("Grant sneeze");
            yield return Press(Key.F2);
            Assert.That(rules.PackCopies(Read<Genotype>(genes, "OwnGenotype")), Is.EqualTo(1UL << 18));

            var partner = UnityEngine.Object.Instantiate(network.NetworkConfig.PlayerPrefab,
                new Vector3(1f, 1.08f, 0), Quaternion.identity).GetComponent<NetworkObject>();
            partner.Spawn();
            var other = partner.GetComponent("NetworkGenes");
            var spring = rules.Loci.Single(l => l.Action == MutationAction.SpringTail);
            Assert.That(other.GetType().GetMethod("TryAbsorb", hidden).Invoke(other,
                new object[] { spring, Array.Empty<LocusDefinition>() }), Is.True);
            var nest = network.SpawnManager.SpawnedObjectsList.Single(o => o.GetComponent("NetworkNest"))
                .GetComponent("NetworkNest");
            // Choose the first copy from both parents for this one real egg.
            nest.GetType().GetField("_random", hidden).SetValue(nest, new FirstCopy());
            nest.GetType().GetMethod("Conceive", hidden).Invoke(nest, new object[] { genes, other });
            partner.Despawn();
            NetworkPlayerSceneTests.StoreLooseEggs(network);
            var hint = GameObject.Find("PlayerHUD").transform.Find("NestHint/Label").GetComponent<Text>();
            yield return Wait(() => hint.text.Contains("Мои яйца 1"));
            yield return Press(Key.B);
            yield return Wait(() => hint.text.Contains("№1"));
            yield return Press(Key.Y);
            NetworkPlayerSceneTests.CompletePreparedIsland(nest, network, 1);
            yield return Wait(() => network.LocalClient.PlayerObject != null && network.LocalClient.PlayerObject != first);
            var child = network.LocalClient.PlayerObject;
            var inherited = Read<Genotype>(child.GetComponent("NetworkGenes"), "OwnGenotype");
            Assert.That(rules.Express(inherited).Actions, Is.EqualTo(MutationAction.SpringTail | MutationAction.Sneeze));
            Assert.That(inherited.TryGetAlleles(spring.Id, out var copies), Is.True);
            Assert.That(copies[1], Is.EqualTo(spring.Dominant));
            Assert.That(copies[0], Is.EqualTo(spring.Recessive));
            yield return new WaitForSeconds(.25f);
            yield return Press(Key.V);
            var coil = GameObject.Find("Spring");
            Assert.That(coil != null && coil.GetComponent<MeshRenderer>().enabled, Is.True, "Hatchling can open spring");
            yield return Press(Key.C);
            Assert.That(GameObject.Find("Gust"), Is.Not.Null, "Hatchling can sneeze");
            yield return Press(Key.F2);
            var lab = GameObject.Find("Mutation lab");
            Assert.That(lab.GetComponentsInChildren<Text>().Any(t => t.text.Contains("Чих  1/2") &&
                t.text.Contains("Хвост  1/2")), Is.True, "Both parental copies are visible to the owner");
            Assert.That(lab.GetComponentsInChildren<Button>().All(b => !b.interactable), Is.True);
        }

        sealed class FirstCopy : System.Random
        {
            public override int Next(int maxValue) => 0;
        }

        [UnityTest]
        public IEnumerator DebugRampWalkWithoutJump() => CrossTerrain("Slope", "Landing");

        [UnityTest]
        public IEnumerator DebugStairsWalkWithoutJump() => CrossTerrain("Step 1", "Step 4");

        IEnumerator CrossTerrain(string approachName, string landingName)
        {
            yield return Open("PlyukhDebug");
            var player = GameObject.Find("Player");
            ((Behaviour)player.GetComponent("LocalPlayerInput")).enabled = false;
            var move = player.GetComponent("PlayerMovement");
            var reset = move.GetType().GetMethod("ResetState");
            var input = move.GetType().GetMethod("SetWorldMoveInput");
            var approach = GameObject.Find(approachName).GetComponent<BoxCollider>().bounds;
            var landing = GameObject.Find(landingName).GetComponent<BoxCollider>().bounds;
            Vector3 start = new Vector3(approach.center.x, player.transform.position.y, approach.min.z - 1f);
            float step = Time.captureDeltaTime;
            try
            {
                // Cross both seams at a slow walk, with short frames and at sprint speed.
                foreach (var (fps, pace, sprint) in new[] { (60, .42f, false), (144, 1f, false), (30, 1f, true) })
                {
                    Time.captureDeltaTime = 1f / fps;
                    reset.Invoke(move, new object[] { start, Quaternion.identity, true, null });
                    foreach (int dir in new[] { 1, -1 })
                    {
                        // The top tread is shorter than the sprint stopping distance.
                        if (dir < 0 && landing.size.z < 2f)
                        {
                            var top = new Vector3(landing.center.x, landing.max.y + start.y, landing.center.z);
                            reset.Invoke(move, new object[] { top, Quaternion.Euler(0, 180f, 0), true, null });
                        }
                        input.Invoke(move, new object[] { Vector2.up * (dir * pace), sprint });
                        float end = dir > 0 ? Mathf.Min(landing.min.z + .8f, landing.center.z) : approach.min.z - .5f;
                        float deadline = Time.time + 3f / pace;
                        while (dir * (end - player.transform.position.z) > 0f)
                        {
                            yield return null;
                            Assert.That(Read<bool>(move, "IsGrounded"), Is.True, $"Lost contact at {player.transform.position}");
                            Assert.That(Time.time, Is.LessThan(deadline), $"Blocked at {player.transform.position}, {fps} fps, input {pace}");
                        }
                        float rise = dir > 0 ? landing.max.y : 0f;
                        Assert.That(player.transform.position.y - start.y, Is.EqualTo(rise).Within(.02f));
                    }
                }
            }
            finally
            {
                Time.captureDeltaTime = step;
            }
        }

        [UnityTest]
        public IEnumerator DebugSceneChangesLiveBodyAndRestoresBaseStatsWithoutConnecting()
        {
            yield return Open("PlyukhDebug");
            Assert.That(NetworkManager.Singleton == null, Is.True);
            var player = GameObject.Find("Player");
            var grab = player.GetComponent("PlayerGrab");
            var move = player.GetComponent("PlayerMovement");
            float speed = Read<float>(grab, "ThrowSpeed");
            float jump = Read<float>(move, "JumpHeight");
            var skin = player.GetComponentsInChildren<SkinnedMeshRenderer>().Single(s => s.enabled);
            var first = skin.sharedMesh;
            Assert.That(GameObject.Find("Preview plyukh-ochre"), Is.Null);
            Assert.That(GameObject.Find("Preview grebnik"), Is.Null);
            yield return ClickWithMouse("Preview longsnout");
            Click("stretch-arms minus");
            Click("wide-head plus");
            Click("wide-head plus");
            yield return new WaitForSeconds(.7f);
            Assert.That(skin.sharedMesh, Is.Not.SameAs(first));
            Assert.That(Read<float>(move, "JumpHeight"), Is.EqualTo(jump));
            Assert.That(Read<float>(grab, "ThrowSpeed"), Is.EqualTo(speed));
            Click("power-arms");
            Assert.That(Read<float>(grab, "ThrowSpeed"), Is.GreaterThan(speed));
            yield return Press(Key.Digit3);
            Assert.That(skin.sharedMesh.name, Is.EqualTo("Stout"));
            Assert.That(Read<float>(grab, "ThrowSpeed"), Is.GreaterThan(speed));
            Click("Random traits");
            Click("Clear traits");
            yield return new WaitForSeconds(.7f);
            Assert.That(Read<float>(grab, "ThrowSpeed"), Is.EqualTo(speed));
            Assert.That(Read<float>(move, "JumpHeight"), Is.EqualTo(jump));
            yield return Press(Key.E);
            Assert.That(Read<Component>(grab, "Held") != null, Is.True);
            yield return ClickWithMouse("power-arms");
            Assert.That(Read<float>(grab, "ThrowSpeed"), Is.GreaterThan(speed));
            Assert.That(Read<Component>(grab, "Held") != null, Is.True);
            yield return Press(Key.Enter);
            Assert.That(Read<Component>(grab, "Held") == null, Is.True);
            Assert.That(Directory.Exists(_scratch), Is.False);
        }
    }
}
#endif
