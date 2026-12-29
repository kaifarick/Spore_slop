#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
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
    public partial class NetworkPlayerSceneTests : KeyboardPlayModeTest
    {
        const string ScenePath = "Assets/_Project/Scenes/NetworkPlayer.unity";
        Scene _scene;
        NetworkManager _network;
        GameObject _player;
        Transform _hud;
        Keyboard _keyboard;
        bool _runInBackground;
        const string ProfileOverride = "SPORESLOP_CREATURE_PROFILE_DIR";
        string _oldProfileDirectory, _testDirectory;

        [UnitySetUp]
        public IEnumerator StartRun()
        {
            // Start the real session code without ever reading or altering a player's profile.
            _oldProfileDirectory = Environment.GetEnvironmentVariable(ProfileOverride);
            _testDirectory = System.IO.Path.Combine(Application.temporaryCachePath, "NestTests-" + Guid.NewGuid().ToString("N"));
            Environment.SetEnvironmentVariable(ProfileOverride, _testDirectory);
            _runInBackground = Application.runInBackground;
            Assert.That(SceneManager.GetSceneByPath(ScenePath).isLoaded, Is.False);
            yield return LoadPlaytestScene(ScenePath, useTestProfile: true);
            _scene = SceneManager.GetSceneByPath(ScenePath);
            SceneManager.SetActiveScene(_scene);
            _network = NetworkManager.Singleton;
            Assert.That(_network, Is.Not.Null);
            // The test runner can lose window focus between key events. Only the
            // virtual keyboard owned by this fixture gets focus in that case.
            var view = _network.GetComponent("NetworkPlayerView");
            view.GetType().GetField("HasFocus", NonPublic).SetValue(view,
                (Func<bool>)(() => Application.isFocused || (_keyboard != null && Keyboard.current == _keyboard)));
            yield return null;

            // Let the OS choose a port so a standalone playtest can use the authored port.
            _network.GetComponent<UnityTransport>().SetConnectionData("127.0.0.1", 0);
            _scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Button>(true))
                .Single(button => button.name == "Create run").onClick.Invoke();

            yield return Until(() => _network.IsHost && _network.LocalClient?.PlayerObject != null, "Host player spawned");
            _player = _network.LocalClient.PlayerObject.gameObject;
            _hud = _scene.GetRootGameObjects().Single(root => root.name == "PlayerHUD").transform;
            Assert.That(_hud.gameObject.activeInHierarchy, Is.True);
            yield return null;
        }

        NetworkObject[] Spores() => _network.SpawnManager.SpawnedObjects.Values
            .Where(obj => obj.GetComponent("Evolugen") != null).OrderBy(obj => obj.NetworkObjectId).ToArray();

        // Restrict only this spawned instance when a test needs one specific outcome.
        static NetworkObject SelectTrait(NetworkObject pod, string name = null)
        {
            using var source = new SerializedObject(pod.GetComponent("Evolugen"));
            var pool = source.FindProperty("randomPool");
            var trait = name == null ? null : Enumerable.Range(0, pool.arraySize)
                .Select(i => pool.GetArrayElementAtIndex(i).objectReferenceValue).Single(t => t.name == name);
            pool.arraySize = trait == null ? 0 : 1;
            if (trait != null)
                pool.GetArrayElementAtIndex(0).objectReferenceValue = trait;
            source.ApplyModifiedPropertiesWithoutUndo();
            return pod;
        }

        IEnumerator Absorb(NetworkObject pod, bool exhausted = false)
        {
            yield return new WaitForFixedUpdate();
            pod.transform.position = _player.transform.position + _player.transform.Find("Visual").forward * 0.7f - Vector3.up * 1.07f;
            Physics.SyncTransforms();
            var hint = _hud.Find("LedgeHint/Label").GetComponent<Text>();
            yield return Until(() => hint.text.Contains(exhausted ? "уже есть" : "Поглотить"), "Spore is in reach");
            var controller = _player.GetComponent("NetworkPlayerController");
            var id = pod.NetworkObjectId;
            controller.GetType().GetMethod("GrabRpc", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(controller, new object[] { false });
            yield return new WaitForSeconds(0.78f);
            Assert.That(_network.SpawnManager.SpawnedObjects.ContainsKey(id), Is.EqualTo(exhausted));
        }

        [UnityTest]
        public IEnumerator ModularBindingsCoverEveryCombinationAndResumeInterruptedGrowth()
        {
            // Operate on a separate visual rig so no synthetic allele reaches the save.
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Plyukh.prefab");
            var rig = UnityEngine.Object.Instantiate(prefab);
            try
            {
                var genes = _player.GetComponent("NetworkGenes");
                var rules = genes.GetType().GetMethod("CreateRules", NonPublic).Invoke(genes, null);
                var look = rig.GetComponent("PlyukhAppearance");
                var type = look.GetType();
                var skin = rig.GetComponentsInChildren<SkinnedMeshRenderer>().Single(s => s.enabled);
                var mounts = rig.GetComponentsInChildren<Transform>(true);
                Transform Socket(string name) => mounts.Single(t => t.name == name);
                float Shape(string key) => skin.GetBlendShapeWeight(skin.sharedMesh.GetBlendShapeIndex(key));
                void Show(int mask, float time) => type.GetMethod("Show", NonPublic).Invoke(look,
                    new object[] { rules, new BodyExpression((ushort)mask), time });
                void Blend(float t) => type.GetMethod("Blend", NonPublic).Invoke(look, new object[] { t });
                var forms = (Array)type.GetField("forms").GetValue(look);
                var ids = forms.Cast<object>().Select(f => (string)f.GetType().GetField("id").GetValue(f)).ToArray();
                CollectionAssert.IsSubsetOf(new[] { "plyukh-ochre", "grebnik", "soft-plyukh", "longsnout", "stout" }, ids);
                foreach (string model in ids)
                {
                    type.GetMethod("BindForm", NonPublic).Invoke(look, new[] { model, rules });
                    for (int mask = 0; mask < 32; mask++)
                    {
                        Show(mask, 0);
                        // Bits in ordinal locus ID order, from fan-gills through rush-fins.
                        bool On(int bit) => (mask & bit) != 0;
                        Assert.That(Shape("GillFan"), Is.EqualTo(On(1) ? 100f : 0f));
                        Assert.That(Shape("ForearmL"), Is.EqualTo(On(2) ? 100f : 0f));
                        Assert.That(Shape("ForearmR"), Is.EqualTo(Shape("ForearmL")));
                        Assert.That(Socket("Back plates").gameObject.activeSelf, Is.EqualTo(On(4)));
                        Assert.That(Shape("Girth"), Is.EqualTo(On(8) ? 100f : 0f));
                        Assert.That(Socket("Left fin").gameObject.activeSelf, Is.EqualTo(On(16)));
                        Assert.That(Socket("Right fin").gameObject.activeSelf, Is.EqualTo(On(16)));
                        Assert.That(Socket("Caudal fin").gameObject.activeSelf, Is.EqualTo(On(16) && model == "grebnik"));
                        if (model == "grebnik") Assert.That(Shape("FanCrest"), Is.EqualTo(Shape("GillFan")));
                    }
                    var sacs = rig.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Air sacs");
                    var spring = rig.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Coiled tail");
                    for (int mask = 0; mask < 4; mask++)
                    {
                        Show((mask << 9) | 511, 0);
                        Assert.That(sacs.gameObject.activeSelf, Is.EqualTo((mask & 1) != 0));
                        Assert.That(spring.gameObject.activeSelf, Is.EqualTo((mask & 2) != 0));
                        Assert.That(Socket("Caudal fin").gameObject.activeSelf, Is.EqualTo(model == "grebnik"));
                    }
                    Show(0, 0);
                    Show(1, .65f);
                    Blend(.4f);
                    Show(17, .65f);
                    Blend(0);
                    Assert.That(Shape("GillFan"), Is.EqualTo(40f).Within(.001f));
                    Blend(1);
                    Assert.That(Shape("GillFan"), Is.EqualTo(100f));
                    Assert.That(Socket("Right fin").localScale, Is.EqualTo(Vector3.one));
                }
                yield return null;
            }
            finally
            {
                UnityEngine.Object.Destroy(rig);
            }
        }

        [UnityTest]
        public IEnumerator ModularFounderSelectionWaitsForDeathAndExcludesArchivedForms()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            var type = _player.GetComponent("NetworkGenes").GetType();
            string Model() => (string)type.GetProperty("ModelId").GetValue(_player.GetComponent("NetworkGenes"));
            Assert.That(Model(), Is.EqualTo("soft-plyukh"));
            _network.Shutdown();
            yield return Until(() => !_network.IsListening && !_network.ShutdownInProgress, "Return to menu");
            yield return null;
            var menu = GameObject.Find("Session and item").GetComponent<Text>();
            Assert.That(menu.text, Does.Not.Contain("Охристый").And.Not.Contain("Гребник"));
            yield return PressEggKey(Key.Digit1);
            Assert.That(menu.text, Does.Contain("[1  Плюх]"));
            yield return PressEggKey(Key.Digit3);
            Assert.That(menu.text, Does.Contain("[3  Крепыш]"));
            yield return PressEggKey(Key.Digit2);
            Assert.That(menu.text, Does.Contain("[2  Длинноморд]"));
            Assert.That(_network.StartHost(), Is.True);
            yield return Until(() => _network.LocalClient.PlayerObject != null, "Rejoin as the same creature");
            var original = _network.LocalClient.PlayerObject;
            _player = original.gameObject;
            Assert.That(Model(), Is.EqualTo("soft-plyukh"));
            var vitals = _player.GetComponent("CreatureVitals");
            SetRate(vitals, "hungerPerSecond", 5000f);
            SetRate(vitals, "starvationDamagePerSecond", 5000f);
            yield return Until(() => _network.LocalClient.PlayerObject != null &&
                _network.LocalClient.PlayerObject != original, "New founder");
            _player = _network.LocalClient.PlayerObject.gameObject;
            Assert.That(Model(), Is.EqualTo("longsnout"));
        }

        [UnityTest]
        public IEnumerator BaseSandboxPreservesInheritedActionCopiesWithoutEquippingThem()
        {
            var genes = _player.GetComponent("NetworkGenes");
            var rules = (DiploidGenome)genes.GetType().GetMethod("CreateRules", NonPublic).Invoke(genes, null);
            var inherited = rules.Founder();
            foreach (var locus in rules.Loci.Where(l => l.Action != MutationAction.None))
            {
                // Homozygous parents model a previous generation, independent of the random draw.
                inherited = inherited.WithAllele(locus.Id, 0, locus.Dominant)
                                     .WithAllele(locus.Id, 1, locus.Dominant);
            }
            var session = _network.GetComponent("PickupSession");
            var profiles = session.GetType().GetProperty("Profiles", NonPublic).GetValue(session);
            var local = (CreatureProfile)profiles.GetType().GetProperty("Local").GetValue(profiles);
            _network.Shutdown();
            yield return Until(() => !_network.IsListening && !_network.ShutdownInProgress, "Return to menu");
            var parent = local.Active.WithMutation(inherited);
            var child = parent.Offspring(CreatureRecord.Founder(rules).WithMutation(inherited), rules, new System.Random(5));
            local.Confirm(child);
            Assert.That(_network.StartHost());
            yield return Until(() => _network.LocalClient.PlayerObject != null, "Rejoin with inherited actions");
            _player = _network.LocalClient.PlayerObject.gameObject;
            genes = _player.GetComponent("NetworkGenes");
            var raw = Field<Genotype>(genes, "OwnGenotype");
            Assert.That(rules.PackCopies(raw), Is.EqualTo(rules.PackCopies(child.Genes)));
            Assert.That(rules.Express(raw).Actions, Is.EqualTo(MutationAction.SpringTail | MutationAction.Sneeze));
            var actor = _player.GetComponent("MutationActions");
            Assert.That(((Behaviour)actor).enabled, Is.False);
            foreach (var action in new[] {MutationAction.Sneeze, MutationAction.SpringTail})
                genes.GetType().GetMethod("UseMutationRpc", NonPublic).Invoke(genes, new object[] {action});
            yield return PushTicks(8);
            Assert.That((bool)actor.GetType().GetProperty("Armed", NonPublic).GetValue(actor), Is.False);
            Assert.That(GameObject.Find("Gust"), Is.Null);
            Assert.That(GameObject.Find("Coiled tail"), Is.Null);
            Assert.That(GameObject.Find("Air sacs"), Is.Null);
            Assert.That(genes.GetType().GetProperty("KnownActions", NonPublic).GetValue(genes),
                Is.EqualTo(MutationAction.None));
        }

        [UnityTest]
        public IEnumerator ArchivedGrebnikCanRejoinAndGrowIndependentTailAndCrest()
        {
            var genes = _player.GetComponent("NetworkGenes");
            var rules = (DiploidGenome)genes.GetType().GetMethod("CreateRules", NonPublic).Invoke(genes, null);
            var session = _network.GetComponent("PickupSession");
            var profiles = session.GetType().GetProperty("Profiles", NonPublic).GetValue(session);
            var local = (CreatureProfile)profiles.GetType().GetProperty("Local").GetValue(profiles);
            var accept = profiles.GetType().GetMethod("AcceptFounder", NonPublic);
            foreach (string model in new[] { "plyukh-ochre", "grebnik" })
                Assert.That(accept.Invoke(profiles, new object[] { 17UL, System.Text.Encoding.UTF8.GetBytes(model) }), Is.False);

            _network.Shutdown();
            yield return Until(() => !_network.IsListening && !_network.ShutdownInProgress, "Return to menu");
            local.Confirm(CreatureRecord.Founder(rules, model: "grebnik"));
            Assert.That(_network.StartHost(), Is.True);
            yield return Until(() => _network.LocalClient.PlayerObject != null, "Rejoin with an archived form");
            _player = _network.LocalClient.PlayerObject.gameObject;
            genes = _player.GetComponent("NetworkGenes");
            Assert.That(genes.GetType().GetProperty("ModelId").GetValue(genes), Is.EqualTo("grebnik"));
            var skin = _player.GetComponentsInChildren<SkinnedMeshRenderer>().Single(s => s.enabled);
            var capsule = _player.GetComponent<CharacterController>();
            var dimensions = (capsule.radius, capsule.height, capsule.center);
            var socket = _player.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Caudal fin");
            Assert.That(socket.gameObject.activeSelf, Is.False);
            Assert.That(socket.parent.name, Does.EndWith("Hips"));
            int crest = skin.sharedMesh.GetBlendShapeIndex("FanCrest");
            Assert.That(crest, Is.GreaterThanOrEqualTo(0));
            Assert.That(skin.GetBlendShapeWeight(crest), Is.Zero);
            var mesh = new Mesh();
            var pods = Spores();
            try
            {
                skin.BakeMesh(mesh, true);
                var neutral = Array.ConvertAll(mesh.vertices, skin.transform.TransformPoint);
                skin.SetBlendShapeWeight(crest, 100);
                skin.BakeMesh(mesh, true);
                var raised = Array.ConvertAll(mesh.vertices, skin.transform.TransformPoint);
                int changed = Enumerable.Range(0, neutral.Length).Count(i => (neutral[i] - raised[i]).sqrMagnitude > 1e-8f);
                Assert.That(changed, Is.InRange(10, neutral.Length / 8), "Crest pulled unrelated vertices");
                skin.SetBlendShapeWeight(crest, 0);
                yield return Absorb(SelectTrait(pods[0], "FanGills"));
                Assert.That(skin.GetBlendShapeWeight(crest), Is.EqualTo(100f));
                Assert.That(socket.gameObject.activeSelf, Is.False);
                yield return Absorb(SelectTrait(pods[1], "RushFins"));
                var tail = socket.GetComponentInChildren<SkinnedMeshRenderer>();
                Assert.That(tail.bones.Length, Is.EqualTo(3));
                Assert.That(tail.bounds.size.magnitude, Is.InRange(0.1f, 6f));
                Assert.That(socket.GetComponentsInChildren<Collider>(), Is.Empty);
                var tip = tail.bones.Last();
                var start = tip.localRotation;
                float angle = 0;
                for (int i = 0; i < 30; i++)
                {
                    yield return null;
                    angle = Mathf.Max(angle, Quaternion.Angle(tip.localRotation, start));
                }
                Assert.That(angle, Is.GreaterThan(.1f));
                yield return Absorb(SelectTrait(pods[2], "PowerArms"));
                yield return Absorb(SelectTrait(pods[3], "RoundBelly"));
                yield return Absorb(SelectTrait(pods[4], "ReefPlates"));
                Assert.That((capsule.radius, capsule.height, capsule.center), Is.EqualTo(dimensions));
                Assert.That(Value(_player.GetComponent("PlayerGrab"), "ThrowSpeed"), Is.EqualTo(7.5f));
                Assert.That(skin.bones.Length, Is.EqualTo(65));
                foreach (string key in new[] { "ForearmL", "ForearmR", "GillFan", "FanCrest", "Girth" })
                    Assert.That(skin.GetBlendShapeWeight(skin.sharedMesh.GetBlendShapeIndex(key)), Is.EqualTo(100f));
                skin.BakeMesh(mesh, true);
                var world = Array.ConvertAll(mesh.vertices, skin.transform.TransformPoint);
                Assert.That(world.Max(p => p.y) - world.Min(p => p.y), Is.InRange(1.7f, 2.6f));
                _network.LocalClient.PlayerObject.Despawn(false);
                Assert.That(socket.gameObject.activeSelf, Is.False);
                Assert.That(skin.GetBlendShapeWeight(crest), Is.Zero);
                UnityEngine.Object.Destroy(_player);
            }
            finally
            {
                UnityEngine.Object.Destroy(mesh);
            }
        }

        [UnityTest]
        public IEnumerator NestCountdownStaysInRangeWhenGuestTimeLagsBehindHost()
        {
            var nest = _network.SpawnManager.SpawnedObjects.Values
                .Single(x => x.GetComponent("NetworkNest") != null).GetComponent("NetworkNest");
            var countdown = nest.GetType().GetMethod("SecondsLeft", BindingFlags.Instance | BindingFlags.NonPublic);
            var prompt = Activator.CreateInstance(countdown.GetParameters()[0].ParameterType);
            int Seconds(double offset)
            {
                prompt.GetType().GetField("Deadline").SetValue(prompt, _network.ServerTime.Time + offset);
                return (int)countdown.Invoke(nest, new[] { prompt });
            }
            using var settings = new SerializedObject(nest);
            var limit = settings.FindProperty("invitationSeconds").floatValue;
            Assert.That(Seconds(limit + .1), Is.EqualTo(Mathf.CeilToInt(limit)));
            Assert.That(Seconds(.1), Is.EqualTo(1));
            Assert.That(Seconds(-.1), Is.Zero);
            yield return null;
        }

        const BindingFlags NonPublic = BindingFlags.Instance | BindingFlags.NonPublic;

        Component Nest() => _network.SpawnManager.SpawnedObjects.Values
            .Single(x => x.GetComponent("NetworkNest") != null).GetComponent("NetworkNest");

        string NestHint()
        {
            var label = _hud.Find("NestHint/Label").GetComponent<Text>();
            return label.gameObject.activeInHierarchy ? label.text : "";
        }

        IEnumerator PressEggKey(Key key)
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
        }

        static NetworkObject[] LooseEggs(NetworkManager network) => network.SpawnManager.SpawnedObjects.Values
            .Where(item => item.GetComponent("PhysicalEgg")).ToArray();

        static int SelectedEgg(Component actor)
        {
            var choice = actor.GetType().GetProperty("Choice", NonPublic).GetValue(actor);
            return (int)choice.GetType().GetField("Number").GetValue(choice);
        }

        // A single Editor host cannot supply a second player's vote. Exercise the
        // world switch in isolation. EggRun tests the real gate with 2–4 processes.
        internal static void CompletePreparedIsland(Component nest, NetworkManager network, int number)
        {
            Assert.That(SelectedEgg(network.LocalClient.PlayerObject.GetComponent("NetworkGenes")), Is.EqualTo(number));
            var state = nest.GetType().GetProperty("Flock", NonPublic).GetValue(nest);
            Assert.That(state.GetType().GetField("EndsAt").GetValue(state), Is.EqualTo(0d), "Never start solo");
            nest.GetType().GetMethod("StartNextRun", NonPublic).Invoke(nest, null);
        }

        // Arrange an already delivered clutch for lineage tests. Exercise real E/Q separately.
        internal static void StoreLooseEggs(NetworkManager network)
        {
            PrepareNest(network);
            var actor = network.LocalClient.PlayerObject;
            var genes = actor.GetComponent("NetworkGenes");
            var grab = actor.GetComponent("PlayerGrab");
            foreach (var item in LooseEggs(network))
            {
                var egg = item.GetComponent("PhysicalEgg");
                int slot = (int)egg.GetType().GetProperty("Slot", NonPublic).GetValue(egg);
                grab.GetType().GetMethod("Grab", NonPublic).Invoke(grab, new[] { item.GetComponent("Grabbable") });
                genes.GetType().GetMethod("DepositRpc", NonPublic).Invoke(genes, new object[] { slot + 1 });
                Assert.That(item.IsSpawned, Is.False, $"Storing egg {slot + 1}");
            }
        }

        [UnityTest]
        public IEnumerator PhysicalEggCanBeDroppedThrownRecoveredAndStoredOnlyByHand()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            var nest = Nest();
            var parent = _player.GetComponent("NetworkGenes");
            var partner = UnityEngine.Object.Instantiate(_network.NetworkConfig.PlayerPrefab,
                new Vector3(1.5f, 1.08f, 1.6f), Quaternion.identity).GetComponent<NetworkObject>();
            partner.Spawn();
            var start = new Vector3(1.5f, 1.08f, 0);
            PlacePlayer(start, Vector3.forward);
            nest.GetType().GetMethod("Conceive", NonPublic).Invoke(nest,
                new[] { parent, partner.GetComponent("NetworkGenes") });
            partner.Despawn();
            var egg = LooseEggs(_network).Single();
            var body = egg.GetComponent<Rigidbody>();
            var shape = egg.GetComponent<CapsuleCollider>();
            var id = egg.NetworkObjectId;
            Assert.That(Vector3.Distance(egg.transform.position, start), Is.LessThan(1.2f));
            var looseShell = egg.transform.Find("GripVisual/Shell");
            Assert.That(looseShell.GetComponent<MeshRenderer>(), Is.Not.Null);
            var pattern = looseShell.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(GameObject.Find("Nest egg 1"), Is.Null);
            yield return new WaitForSeconds(.5f);
            PlacePlayer(start, Vector3.ProjectOnPlane(body.position - start, Vector3.up));
            yield return new WaitForFixedUpdate();
            Grab();
            yield return null;
            Assert.That(body.isKinematic && !shape.enabled, Is.True,
                $"E grabs the shell at {body.position} from {_player.transform.position} facing {_player.transform.Find("Visual").forward}");
            yield return PressEggKey(Key.Q);
            Assert.That(body.isKinematic && egg.IsSpawned, Is.True, "Q outside the nest");
            parent.GetType().GetMethod("DepositRpc", NonPublic).Invoke(parent, new object[] { 1 });
            Assert.That(egg.IsSpawned, Is.True, "Host rejects delivery outside the nest");
            Grab(true);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.That(body.linearVelocity.magnitude, Is.GreaterThan(4f));
            Assert.That(shape.enabled, Is.True);
            body.position = Vector3.down * 20;
            yield return Until(() => body.position.y > -3, "Same egg returns from sea");
            Assert.That(LooseEggs(_network).Single().NetworkObjectId, Is.EqualTo(id));

            var home = new Vector3(-2, 1.08f, -3.8f);
            PlacePlayer(home, Vector3.forward);
            PrepareNest(_network);
            body.position = home + Vector3.forward * .58f;
            body.linearVelocity = Vector3.zero;
            Physics.SyncTransforms();
            yield return new WaitForFixedUpdate();
            yield return PressEggKey(Key.B);
            Assert.That(NestHint(), Does.Not.Contain("Я готов"), "Proximity is not delivery");
            Grab();
            yield return null;
            Assert.That(body.isKinematic, Is.True);
            Grab();
            yield return new WaitForFixedUpdate();
            Assert.That(egg.IsSpawned && !body.isKinematic && shape.enabled, Is.True, "E still drops at home");
            Grab();
            string Hint() => (string)parent.GetType().GetMethod("Hint").Invoke(parent, null);
            yield return Until(() => Hint()?.Contains("Положить в гнездо") == true, "Delivery hint");
            parent.GetType().GetMethod("DepositRpc", NonPublic).Invoke(parent, new object[] { 2 });
            Assert.That(egg.IsSpawned, Is.True, "Stale request cannot claim another egg");
            yield return PressEggKey(Key.Q);
            yield return Until(() => GameObject.Find("Nest egg 1") != null, "Shell moved to the rim");
            var delivered = GameObject.Find("Nest egg 1").transform;
            Assert.That(delivered.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(pattern));
            Assert.That(delivered.parent.Find("Clutch 1").GetComponent<Renderer>().enabled, Is.True);
            Assert.That(delivered.parent.Find("Clutch 2") == null, Is.True, "No phantom second player");
            Assert.That(LooseEggs(_network), Is.Empty);
            yield return PressEggKey(Key.Q);
            yield return PressEggKey(Key.B);
            yield return Until(() => NestHint().Contains("№1"), "Only this delivered egg");
            PlacePlayer(start, Vector3.forward);
            yield return Until(() => !NestHint().Contains("Я готов"), "Leaving closes the selection");
            yield return PressEggKey(Key.Y);
            Assert.That(_network.LocalClient.PlayerObject.gameObject, Is.SameAs(_player));
        }

        [UnityTest]
        public IEnumerator PhysicalEggInTransitIsSkippedAndRetiredFromAnotherPlayersHands()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            PlacePlayer(new Vector3(-2, 1.08f, -3.8f), Vector3.forward);
            PrepareNest(_network);
            var nest = Nest();
            var partner = UnityEngine.Object.Instantiate(_network.NetworkConfig.PlayerPrefab,
                new Vector3(1.5f, 1.08f, 1.6f), Quaternion.identity).GetComponent<NetworkObject>();
            partner.Spawn();
            var pair = new[] { _player.GetComponent("NetworkGenes"), partner.GetComponent("NetworkGenes") };
            for (int i = 0; i < 3; i++)
                nest.GetType().GetMethod("Conceive", NonPublic).Invoke(nest, pair);
            var eggs = LooseEggs(_network).OrderBy(o => o.NetworkObjectId).ToArray();
            Assert.That(eggs.Length, Is.EqualTo(3));
            void Hold(Component grab, NetworkObject item) =>
                grab.GetType().GetMethod("Grab", NonPublic).Invoke(grab, new[] { item.GetComponent("Grabbable") });
            var courier = partner.GetComponent("PlayerGrab");
            Hold(courier, eggs[0]);
            void Store(int index)
            {
                Hold(_player.GetComponent("PlayerGrab"), eggs[index]);
                pair[0].GetType().GetMethod("DepositRpc", NonPublic).Invoke(pair[0], new object[] { index + 1 });
            }
            Store(2);
            yield return Until(() => NestHint().Contains("Осмотреть"), "Third egg arrived first");
            yield return PressEggKey(Key.B);
            yield return Until(() => NestHint().Contains("№3"), "Skip the two travelling eggs");
            Assert.That(NestHint(), Does.Not.Contain("Листать"));
            yield return PressEggKey(Key.G);
            Store(1);
            yield return PressEggKey(Key.B);
            yield return Until(() => NestHint().Contains("№2"), "Only delivered eggs in conception order");
            yield return PressEggKey(Key.Z);
            yield return Until(() => NestHint().Contains("№3"), "Previous skips the undelivered egg");
            var old = _network.LocalClient.PlayerObject;
            yield return PressEggKey(Key.Y);
            Assert.That(_network.LocalClient.PlayerObject, Is.SameAs(old), "Readiness is not a hatch");
            Assert.That(LooseEggs(_network).Length, Is.EqualTo(1));
            CompletePreparedIsland(nest, _network, 3);
            yield return null;
            yield return null;
            Assert.That(LooseEggs(_network), Is.Empty);
            Assert.That(courier.GetType().GetProperty("Held").GetValue(courier), Is.Null);
            Assert.That(GameObject.Find("Nest egg 1"), Is.Null);
            Assert.That(GameObject.Find("Nest egg 2"), Is.Null, "Unused egg does not cross islands");
            partner.Despawn();
        }

        [UnityTest]
        public IEnumerator NestEggsAreInTheWorldAndOnlyTheChosenOneHatches()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            var nest = Nest();
            var partner = UnityEngine.Object.Instantiate(_network.NetworkConfig.PlayerPrefab).GetComponent<NetworkObject>();
            partner.Spawn();
            var parent = _player.GetComponent("NetworkGenes");
            var conceive = nest.GetType().GetMethod("Conceive", NonPublic);
            for (int i = 0; i < 9; i++)
                conceive.Invoke(nest, new[] { parent, partner.GetComponent("NetworkGenes") });
            partner.Despawn();
            PlacePlayer(new Vector3(-2, 1.08f, -3.8f), Vector3.forward);
            StoreLooseEggs(_network);
            yield return Until(() => NestHint().Contains("Мои яйца 9"), "Nine eggs in a single clutch");
            var world = _scene.GetRootGameObjects().Single(root => root.name == "Nest").transform;
            var shell = world.Find("Nest egg 9");
            Assert.That(shell, Is.Not.Null);
            Assert.That(shell.GetComponent<Collider>(), Is.Null);
            var band = world.Find("Clutch 1");
            Assert.That(band.GetComponent<Collider>(), Is.Null);
            for (int i = 1; i <= 9; i++)
            {
                var at = band.InverseTransformPoint(world.Find($"Nest egg {i}").position);
                Assert.That(at.z, Is.GreaterThan(Mathf.Abs(at.x)), $"Egg {i} left its quarter");
            }
            yield return PressEggKey(Key.B);
            yield return Until(() => NestHint().Contains("№1"), "First egg");
            yield return PressEggKey(Key.Z);
            yield return Until(() => NestHint().Contains("№9"), "Wrap to the last egg");
            var label = _hud.Find("NestHint/Label").GetComponent<Text>();
            Assert.That(label.cachedTextGenerator.lineCount, Is.EqualTo(3), label.text);
            Assert.That(label.preferredHeight, Is.LessThanOrEqualTo(label.rectTransform.rect.height + 1), label.text);
            Assert.That(shell.localPosition.y, Is.GreaterThan(.25f));
            var previous = _network.LocalClient.PlayerObject;
            yield return PressEggKey(Key.G);
            yield return PressEggKey(Key.Y);
            Assert.That(_network.LocalClient.PlayerObject, Is.SameAs(previous));
            yield return PressEggKey(Key.B);
            yield return PressEggKey(Key.X);
            yield return Until(() => NestHint().Contains("№2"), "Select second egg");
            var heading = _network.GetComponent("PickupSession").GetType().GetMethod("PlayerStart")
                .Invoke(_network.GetComponent("PickupSession"), new object[] { previous.OwnerClientId }) as Transform;
            var body = Seed().GetComponent<Rigidbody>();
            body.position = _player.transform.position + _player.transform.Find("Visual").forward * .7f;
            body.linearVelocity = Vector3.zero;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Grab();
            yield return null;
            Assert.That(body.isKinematic, Is.True);
            yield return PressEggKey(Key.Y);
            Assert.That(_network.LocalClient.PlayerObject, Is.SameAs(previous));
            Assert.That(SelectedEgg(parent), Is.EqualTo(2));
            Assert.That(body.isKinematic && shell, Is.True, "Consent preserves hands and siblings");
            yield return PressEggKey(Key.B);
            yield return Until(() => NestHint().Contains("№2"), "Editing starts with the chosen egg");
            Assert.That(SelectedEgg(parent), Is.Zero, "Editing withdraws readiness");
            yield return PressEggKey(Key.X);
            yield return PressEggKey(Key.Y);
            Assert.That(SelectedEgg(parent), Is.EqualTo(3));
            yield return PressEggKey(Key.G);
            Assert.That(SelectedEgg(parent), Is.Zero);
            yield return PressEggKey(Key.B);
            yield return PressEggKey(Key.X);
            yield return PressEggKey(Key.Y);
            CompletePreparedIsland(nest, _network, 2);
            yield return null;
            yield return null;
            Assert.That(_network.LocalClient.PlayerObject, Is.Not.SameAs(previous));
            var nextTarget = _network.LocalClient.PlayerObject.transform.Find("CameraTarget");
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(heading.eulerAngles.y, nextTarget.eulerAngles.y)), Is.LessThan(1f));
            Assert.That(body == null, Is.True, "Old fruit retired with the island");
            Assert.That(Seed().GetComponent<Rigidbody>().isKinematic, Is.False);
            Assert.That(world.Find("Nest egg 2") == null, Is.True);
            Assert.That(shell == null, Is.True);
            Assert.That(band.GetComponent<Renderer>().enabled, Is.False);
            Assert.That(Stage(ProjectOf(_network)), Is.EqualTo("Empty"));
            Assert.That(Materials(_network).Length, Is.EqualTo(6));
            yield return PressEggKey(Key.B);
            Assert.That(NestHint(), Does.Not.Contain("Я готов"));
        }

        [UnityTest]
        public IEnumerator DeathDuringEggSelectionStartsNewLineAndRestartClearsNest()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            var nest = Nest();
            var previous = _network.LocalClient.PlayerObject;
            var parent = _player.GetComponent("NetworkGenes");
            var partner = UnityEngine.Object.Instantiate(_network.NetworkConfig.PlayerPrefab).GetComponent<NetworkObject>();
            partner.Spawn();
            var conceive = nest.GetType().GetMethod("Conceive", NonPublic);
            var pair = new[] { parent, partner.GetComponent("NetworkGenes") };
            conceive.Invoke(nest, pair);
            conceive.Invoke(nest, pair);
            partner.Despawn();
            PlacePlayer(new Vector3(-2, 1.08f, -3.8f), Vector3.right);
            StoreLooseEggs(_network);
            yield return Until(() => NestHint().Contains("Осмотреть"), "Two personal eggs");
            yield return PressEggKey(Key.B);
            yield return Until(() => NestHint().Contains("Я готов"), "Inspect first egg");
            var vitals = _player.GetComponent("CreatureVitals");
            SetRate(vitals, "hungerPerSecond", 5000f);
            SetRate(vitals, "starvationDamagePerSecond", 5000f);
            yield return Until(() => _network.LocalClient.PlayerObject != null &&
                _network.LocalClient.PlayerObject != previous, "Death while browsing");
            _player = _network.LocalClient.PlayerObject.gameObject;
            var founder = _player.GetComponent("NetworkGenes");
            var type = founder.GetType();
            Assert.That(type.GetProperty("Generation").GetValue(founder), Is.EqualTo(1));
            Assert.That(type.GetProperty("EggCount", NonPublic).GetValue(founder), Is.EqualTo(0));
            Assert.That(nest.GetType().GetProperty("Conceived").GetValue(nest), Is.EqualTo(0));
            var id = type.GetProperty("CreatureId").GetValue(founder);
            yield return PressEggKey(Key.Y);
            Assert.That(type.GetProperty("CreatureId").GetValue(founder), Is.EqualTo(id));

            // End with a live egg as well as spent shells, then start with the same manager.
            partner = UnityEngine.Object.Instantiate(_network.NetworkConfig.PlayerPrefab).GetComponent<NetworkObject>();
            partner.Spawn();
            conceive.Invoke(nest, new[] { founder, partner.GetComponent("NetworkGenes") });
            partner.Despawn();
            yield return Until(() => LooseEggs(_network).Length == 1, "A new egg in transit");
            _network.Shutdown();
            yield return Until(() => !_network.IsListening, "Session ends");
            yield return null;
            Assert.That(GameObject.Find("Nest egg 1") == null && GameObject.Find("Nest egg 3") == null, Is.True);
            Assert.That(GameObject.Find("Nest").transform.Find("Clutch 1") == null, Is.True, "Rim released");
            Assert.That(_hud.Find("Clutches") == null, Is.True, "No stale clutch overlay");
            Assert.That(_network.StartHost(), Is.True);
            yield return Until(() => _network.LocalClient.PlayerObject != null, "Restart with same host");
            yield return null;
            _player = _network.LocalClient.PlayerObject.gameObject;
            Assert.That(type.GetProperty("EggCount", NonPublic).GetValue(_player.GetComponent("NetworkGenes")), Is.Zero);
            Assert.That(type.GetProperty("CreatureId").GetValue(_player.GetComponent("NetworkGenes")), Is.EqualTo(id));
            yield return PressEggKey(Key.L);
            Assert.That(GameObject.Find("Lineage/Founder").GetComponent<Text>().text, Does.Contain("Нет известных предков"));
            yield return PressEggKey(Key.Tab);
            Assert.That(GameObject.Find("Lineage/Title").GetComponent<Text>().text, Does.Contain("АРХИВ"));
            Assert.That(_network.LocalClient.PlayerObject.gameObject, Is.SameAs(_player));
            Assert.That(Nest().GetType().GetProperty("Conceived").GetValue(Nest()), Is.Zero);
            Assert.That(LooseEggs(_network), Is.Empty);
            Assert.That(GameObject.Find("Nest egg 1") == null, Is.True);
        }

        [UnityTest]
        public IEnumerator HatchSummaryRevealsOnlyVisibleVariants()
        {
            var genes = _player.GetComponent("NetworkGenes");
            var rules = (DiploidGenome)genes.GetType().GetField("_rules", NonPublic).GetValue(genes);
            var describe = genes.GetType().GetMethod("ExpressedNames", BindingFlags.Static | BindingFlags.NonPublic);
            string[] Names(Genotype g) =>
                (string[])describe.Invoke(null, new object[] { rules, rules.Appearance(g) });
            var empty = rules.Founder();
            Assert.That(Names(empty), Is.Empty);
            foreach (var locus in rules.Loci.Where(l => l.Dimension != Proportion.None))
            {
                var shortForm = empty.WithAllele(locus.Id, 0, locus.Opposite);
                var mixed = shortForm.WithAllele(locus.Id, 1, locus.Dominant);
                Assert.That(Names(mixed), Is.EqualTo(new[] { locus.OppositeName }));
                Assert.That(Names(mixed), Is.EqualTo(Names(shortForm)));
                Assert.That(Names(shortForm.WithAllele(locus.Id, 1, locus.Opposite)),
                    Is.EqualTo(new[] { locus.OppositeName + " ×2" }));
            }
            foreach (var locus in rules.Loci.Where(l => l.Action != MutationAction.None))
                Assert.That(Names(empty.WithAllele(locus.Id, 0, locus.Dominant)), Is.Empty);
            Assert.That(genes.GetType().GetProperty("BirthTraits", NonPublic).GetValue(genes), Is.Null);
            yield return null;
        }

        [UnityTest]
        public IEnumerator OffspringOfMutatedPlayerSpawnsWithInheritedArmsAndNoSporeReaction()
        {
            yield return Absorb(SelectTrait(Spores().First(), "PowerArms"));
            var parent = _player.GetComponent("NetworkGenes");
            var type = parent.GetType();
            var prefab = _network.NetworkConfig.PlayerPrefab;
            var partner = UnityEngine.Object.Instantiate(prefab).GetComponent<NetworkObject>();
            partner.Spawn();
            var other = partner.GetComponent("NetworkGenes");
            // Bypass only the second connection. The loopback test exercises both players' consent.
            var nest = Nest();
            nest.GetType().GetField("_random", NonPublic).SetValue(nest, new System.Random(1));
            nest.GetType().GetMethod("Conceive", NonPublic).Invoke(nest, new[] { parent, other });
            partner.Despawn();
            yield return Absorb(SelectTrait(Spores().First(), "RoundBelly"));
            Assert.That(Value(_player.GetComponent("PlayerMovement"), "JumpHeight"), Is.LessThan(1f));
            PlacePlayer(new Vector3(-2, 1.08f, -3.8f), Vector3.forward);
            StoreLooseEggs(_network);
            _keyboard = InputSystem.AddDevice<Keyboard>();
            yield return Until(() => NestHint().Contains("Осмотреть"), "Personal egg at the nest");
            yield return PressEggKey(Key.B);
            yield return Until(() => NestHint().Contains("Я готов"), "Inspect unrevealed offspring");
            Assert.That(NestHint(), Does.Not.Contain("лап"));
            var previous = _network.LocalClient.PlayerObject;
            yield return PressEggKey(Key.Y);
            CompletePreparedIsland(nest, _network, 1);
            yield return Until(() => _network.LocalClient.PlayerObject != null &&
                _network.LocalClient.PlayerObject != previous, "Confirm voluntary rebirth");
            var next = _network.LocalClient.PlayerObject;
            var genes = next.GetComponent("NetworkGenes");
            _player = next.gameObject;
            yield return null;
            Assert.That(Vector2.Distance(Position(), new Vector2(-1.5f, 0)), Is.LessThan(.25f));
            var skin = next.GetComponentsInChildren<SkinnedMeshRenderer>().Single(s => s.enabled);
            float Shape(string key) => skin.GetBlendShapeWeight(skin.sharedMesh.GetBlendShapeIndex(key));
            Assert.That(Shape("ForearmL"), Is.EqualTo(100f));
            Assert.That(Shape("Girth"), Is.Zero);
            Assert.That(Value(next.GetComponent("PlayerGrab"), "ThrowSpeed"), Is.EqualTo(7.5f));
            Assert.That(Value(next.GetComponent("PlayerMovement"), "JumpHeight"), Is.EqualTo(1.2f).Within(.001f));
            Assert.That(_network.LocalClient.PlayerObject, Is.SameAs(next));
            Assert.That(((Behaviour)next.GetComponent("LocalPlayerInput")).enabled, Is.True);
            Assert.That(_hud.gameObject.activeInHierarchy, Is.True);
            Assert.That(type.GetProperty("Generation").GetValue(genes), Is.EqualTo(2));
            Assert.That(type.GetField("_growing", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(genes), Is.False);
            Assert.That(type.GetMethod("Hint").Invoke(genes, null), Does.Contain("Родители"));
            var inherited = (string[])type.GetProperty("BirthTraits", NonPublic).GetValue(genes);
            Assert.That(inherited, Is.EqualTo(new[] { "Мощные лапы" }),
                "Only the expressed trait fixed at conception belongs to the birth summary");
            var shell = GameObject.Find("Hatch 1");
            Assert.That(shell, Is.Not.Null);
            Assert.That(shell.transform.childCount, Is.EqualTo(6));
            Assert.That(shell.GetComponentInChildren<Collider>(), Is.Null);
            Assert.That(shell.GetComponentInChildren<Rigidbody>(), Is.Null);
            using (var fields = new SerializedObject(nest))
                foreach (var key in new[] { "shellTap", "shellBreak", "shellDebris" })
                    Assert.That(fields.FindProperty(key).objectReferenceValue, Is.TypeOf<AudioClip>(), key);
            yield return PressEggKey(Key.L);
            var familyPanel = GameObject.Find("Lineage").transform;
            var born = familyPanel.Find("At birth").GetComponent<Text>();
            Assert.That(born.gameObject.activeInHierarchy && born.text.Contains("Мощные лапы"), Is.True);
            Assert.That(born.rectTransform.rect.height, Is.GreaterThanOrEqualTo(born.preferredHeight));
            var firstCard = familyPanel.Find("Parents/FirstParent/Name").GetComponent<Text>();
            var secondCard = familyPanel.Find("Parents/SecondParent/Name").GetComponent<Text>();
            Assert.That(firstCard.gameObject.activeInHierarchy && secondCard.gameObject.activeInHierarchy, Is.True);
            Assert.That(firstCard.preferredHeight, Is.LessThanOrEqualTo(firstCard.rectTransform.rect.height));
            yield return PressEggKey(Key.I);
            Assert.That(familyPanel.Find("Founder").gameObject.activeInHierarchy, Is.True);
            Assert.That(born.gameObject.activeSelf, Is.False, "No child traits on an ancestor");
            Assert.That(familyPanel.Find("Path").GetComponent<Text>().text, Does.Contain("Потомок"));
            yield return PressEggKey(Key.Backspace);
            Assert.That(firstCard.gameObject.activeInHierarchy, Is.True);
            yield return PressEggKey(Key.L);
            Assert.That(familyPanel.gameObject.activeSelf, Is.False);
            var start = next.transform.position;
            var input = next.GetComponent("NetworkPlayerController");
            var move = input.GetType().GetMethod("RequestMove", BindingFlags.Instance | BindingFlags.NonPublic);
            for (float end = Time.time + 0.35f; Time.time < end;)
            {
                move.Invoke(input, new object[] { Vector2.right, false, false });
                yield return null;
            }
            Assert.That(next.transform.position.x, Is.GreaterThan(start.x + .25f));
            yield return Until(() => shell == null, "Fragments settle and disappear while the child moves");
            var summary = _hud.Find("Flock").GetComponentsInChildren<Text>();
            Assert.That(summary.Any(row => row.text.Contains("Мощные лапы")), Is.True,
                $"After crack {Time.time - (float)type.GetProperty("CrackTime", NonPublic).GetValue(genes)} s, recap " +
                string.Join(" / ", _hud.Find("Flock").GetComponentsInChildren<Text>(true).Select(row => row.text)));
            Assert.That(summary.Any(row => row.text.Contains("Тяжёлое брюхо")), Is.False);
        }

        [UnityTest]
        public IEnumerator ProportionsGrowOnTheOwnerWithoutResizingTheControllerAndResetOnDespawn()
        {
            var anim = _player.GetComponentInChildren<Animator>();
            var skin = _player.GetComponentsInChildren<SkinnedMeshRenderer>().Single(s => s.enabled);
            var grab = _player.GetComponent("PlayerGrab");
            var motor = _player.GetComponent("PlayerMovement");
            var cc = _player.GetComponent<CharacterController>();
            var baseline = (cc.center, cc.height, cc.radius, Value(grab, "ThrowSpeed"), Value(motor, "JumpHeight"),
                Value(motor, "SprintSpeed"), Value(motor, "SprintDrain"), Value(motor, "StaggerDistance"));
            // Plyukh already uses the display skeleton at rest for its shoulder spacing.
            // Despawn must restore every original rig transform in the mesh's binding order.
            var rig = anim.GetComponentsInChildren<Transform>(true);
            var original = skin.bones.Select(b => b.name.StartsWith("Skin ", StringComparison.Ordinal)
                ? rig.Single(t => t.name == b.name.Substring(5)) : b).ToArray();
            var pods = Spores();
            var parts = new[] { "LongArms", "LongLegs", "LargeHead", "BroadBuild" };
            var genes = _player.GetComponent("NetworkGenes");
            var rules = (DiploidGenome)genes.GetType().GetMethod("CreateRules", NonPublic).Invoke(genes, null);
            for (int i = 0; i < parts.Length; ++i)
            {
                yield return Absorb(SelectTrait(pods[i], parts[i]));
                Assert.That((cc.center, cc.height, cc.radius, Value(grab, "ThrowSpeed"), Value(motor, "JumpHeight"),
                    Value(motor, "SprintSpeed"), Value(motor, "SprintDrain"), Value(motor, "StaggerDistance")), Is.EqualTo(baseline));
                Assert.That(skin.bones.Length, Is.EqualTo(original.Length));
                Assert.That(anim.GetBoneTransform(HumanBodyBones.Head).localScale, Is.EqualTo(Vector3.one));
            }
            Transform View(HumanBodyBones key) => skin.bones.Single(t => t.name == "Skin " + anim.GetBoneTransform(key).name);
            var own = (Genotype)genes.GetType().GetProperty("OwnGenotype").GetValue(genes);
            var delta = rules.Express(own).Proportions;
            Assert.That(View(HumanBodyBones.LeftUpperArm).localScale.y, Is.EqualTo(1 + delta.x).Within(.002f));
            Assert.That(View(HumanBodyBones.RightUpperLeg).localScale.y, Is.EqualTo(1 + delta.y).Within(.015f));
            Assert.That(View(HumanBodyBones.Head).localScale.x, Is.EqualTo(1 + delta.z).Within(.002f));
            Assert.That(View(HumanBodyBones.Chest).localScale.x, Is.EqualTo(1 + delta.w).Within(.002f));
            Assert.That((View(HumanBodyBones.Hips).position.y - anim.GetBoneTransform(HumanBodyBones.Hips).position.y)
                / delta.y, Is.InRange(.62f, .91f));
            _network.LocalClient.PlayerObject.Despawn(false);
            Assert.That(skin.bones, Is.EqualTo(original));
            UnityEngine.Object.Destroy(_player);
        }

        [UnityTest]
        public IEnumerator ProportionsNineDistinctTraitsAndExhaustionLeaveSourceForOthers()
        {
            var pods = Spores();
            Assert.That(pods.Length, Is.EqualTo(5));
            // Five spawns per run. Simulate four more finds for a returning creature.
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Evolugen.prefab");
            for (int i = 0; i < 4; i++)
                UnityEngine.Object.Instantiate(prefab, Vector3.up * (40 + 2 * i), Quaternion.identity)
                    .GetComponent<NetworkObject>().Spawn();
            pods = Spores();
            var messages = new string[9];
            var sounds = new string[9];
            var body = _player.GetComponentInChildren<Animator>().transform.Find("Plyukh Body").GetComponent<AudioSource>();
            var hint = _hud.Find("LedgeHint/Label").GetComponent<Text>();
            for (int i = 0; i < pods.Length; i++)
            {
                yield return Absorb(pods[i]);
                messages[i] = hint.text.Split('\n')[0] switch
                {
                    "Короткие лапы" => "Длинные лапы", "Короткие ноги" => "Ходули",
                    "Маленькая голова" => "Большая голова", "Тонкий стан" => "Широкая кость",
                    var name => name
                };
                Assert.That(body.clip, Is.Not.Null);
                sounds[i] = body.clip.name;
                Assert.That(hint.cachedTextGenerator.lineCount, Is.EqualTo(2), hint.text);
                Assert.That(hint.preferredHeight, Is.LessThanOrEqualTo(hint.rectTransform.rect.height + 1f), hint.text);
            }
            Assert.That(messages, Is.EquivalentTo(new[] { "Мощные лапы", "Жабры-веера", "Тяжёлое брюхо",
                "Беговые плавники", "Рифовый панцирь", "Длинные лапы", "Ходули", "Большая голова", "Широкая кость" }));
            Assert.That(sounds, Is.EquivalentTo(new[] { "GrowArms", "GrowGills", "GrowBelly", "GrowFins", "GrowPlates",
                "GrowArms", "GrowFins", "GrowGills", "GrowPlates" }));
            var skin = _player.GetComponentsInChildren<SkinnedMeshRenderer>().Single(s => s.enabled);
            foreach (string shape in new[] { "ForearmL", "ForearmR", "Girth", "GillFan" })
                Assert.That(skin.GetBlendShapeWeight(skin.sharedMesh.GetBlendShapeIndex(shape)), Is.EqualTo(100f));
            foreach (var (name, bone) in new[] { ("Left fin", "LeftLeg"), ("Right fin", "RightLeg"), ("Back plates", "Spine1") })
            {
                var mount = _player.GetComponentsInChildren<Transform>().Single(t => t.name == name);
                Assert.That(mount.parent.name, Does.EndWith(bone));
                Assert.That(mount.localScale, Is.EqualTo(Vector3.one));
                var mesh = mount.GetComponentInChildren<MeshRenderer>();
                Assert.That(mesh.enabled, Is.True);
                Assert.That(mesh.bounds.size.magnitude, Is.InRange(0.1f, 1.6f));
            }
            var movement = _player.GetComponent("PlayerMovement");
            Assert.That(Value(movement, "SprintSpeed"), Is.EqualTo(7f).Within(0.001f));
            Assert.That(Value(movement, "JumpHeight"), Is.EqualTo(1.17f).Within(0.001f));
            Assert.That(Value(movement, "SprintDrain"), Is.EqualTo(9f).Within(0.001f));
            Assert.That(Value(_player.GetComponent("PlayerGrab"), "ThrowSpeed"), Is.EqualTo(7.5f));
            var extra = UnityEngine.Object.Instantiate(prefab).GetComponent<NetworkObject>();
            extra.Spawn();
            body.Stop();
            body.clip = null;
            yield return Absorb(extra, true);
            Assert.That(hint.text, Does.Contain("уже есть"));
            Assert.That(body.clip, Is.Null);
        }

        [UnityTest]
        public IEnumerator MutationPoseOnArmsDipsThenRaisesTheHandsAndRelaxes()
        {
            var rig = _player.GetComponentInChildren<Animator>();
            var hips = rig.GetBoneTransform(HumanBodyBones.Hips);
            var hand = rig.GetBoneTransform(HumanBodyBones.LeftHand);
            var speaker = rig.transform.Find("Plyukh Body").GetComponent<AudioSource>();
            var pod = SelectTrait(Spores().First(), "PowerArms");
            var prop = Seed();
            prop.GetComponent<Rigidbody>().position = Vector3.forward * 6f + Vector3.up;
            yield return new WaitForSeconds(0.35f);
            var start = _player.transform.position;
            float waist = hips.position.y;
            float palm = hand.position.y;
            pod.transform.position = start + _player.transform.Find("Visual").forward * 0.7f - Vector3.up * 1.07f;
            Physics.SyncTransforms();
            var controller = _player.GetComponent("NetworkPlayerController");
            controller.GetType().GetMethod("GrabRpc", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(controller, new object[] { false });
            float time = Time.time;
            float dip = 0f, raised = 0f;
            while (Time.time - time < 1.2f)
            {
                yield return null;
                dip = Mathf.Max(dip, waist - hips.position.y);
                if (Time.time - time > 0.55f)
                    raised = Mathf.Max(raised, hand.position.y - palm);
            }
            Assert.That(speaker.clip.name, Is.EqualTo("GrowArms"));
            Debug.Log($"[MutationPose] swallow={dip:F3} palm={raised:F3}");
            Assert.That(dip, Is.InRange(0.045f, 0.14f));
            Assert.That(raised, Is.InRange(0.23f, 0.6f));
            yield return new WaitForSeconds(0.72f);
            Assert.That(hand.position.y - palm, Is.LessThan(0.1f));
            Assert.That(Vector3.Distance(_player.transform.position, start), Is.LessThan(0.025f));
        }

        [UnityTest]
        public IEnumerator EvolugenBellyLimitsJumpButAllowsTheWholeRouteWithRescueOff()
        {
            yield return Absorb(SelectTrait(Spores().First(), "RoundBelly"));
            var movement = _player.GetComponent("PlayerMovement");
            Assert.That(Value(movement, "SprintSpeed"), Is.EqualTo(5.6f).Within(0.01f));
            var controller = _player.GetComponent("NetworkPlayerController");
            float start = _player.transform.position.y;
            controller.GetType().GetMethod("RequestMove", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(controller, new object[] { Vector2.zero, false, true });
            float peak = 0f;
            float deadline = Time.time + 1.1f;
            while (Time.time < deadline)
            {
                peak = Mathf.Max(peak, _player.transform.position.y - start);
                yield return null;
            }
            Debug.Log($"[Spores] Belly jump = {peak:F3} m");
            Assert.That(peak, Is.InRange(0.60f, 0.85f));
            var rescue = _player.GetComponent("LedgeRescue");
            Assert.That(rescue.GetType().GetProperty("CanHelp", BindingFlags.NonPublic | BindingFlags.Instance)
                .GetValue(rescue), Is.False);
            yield return WalkRoute();
        }

        [UnityTest]
        public IEnumerator EvolugenPlatesReduceKnockbackAndFinsAndGillsChangeSprint()
        {
            var pods = Spores();
            yield return Absorb(SelectTrait(pods[0], "ReefPlates"));
            var movement = _player.GetComponent("PlayerMovement");
            var atRest = _player.transform.position;
            movement.GetType().GetMethod("HitByProp", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(movement, new object[] { Vector3.forward, 5f });
            yield return new WaitForSeconds(0.6f);
            Assert.That(_player.transform.position.z - atRest.z, Is.EqualTo(0.098f).Within(0.025f));
            yield return Absorb(SelectTrait(pods[1], "RushFins"));
            yield return Absorb(SelectTrait(pods[2], "FanGills"));
            var controller = _player.GetComponent("NetworkPlayerController");
            var move = controller.GetType().GetMethod("RequestMove", BindingFlags.Instance | BindingFlags.NonPublic);
            float start = Time.time;
            float stamina = Value(movement, "CurrentStamina");
            while (Time.time - start < 0.65f)
            {
                move.Invoke(controller, new object[] { Vector2.right, true, false });
                yield return null;
            }
            Assert.That(Value(movement, "HorizontalSpeed"), Is.EqualTo(8.75f).Within(0.2f));
            Assert.That((stamina - Value(movement, "CurrentStamina")) / (Time.time - start), Is.EqualTo(9f).Within(0.6f));
            move.Invoke(controller, new object[] { Vector2.zero, false, false });
        }

        [UnityTest]
        public IEnumerator EvolugenChangesBothArmsAndTheActualThrowOnce()
        {
            var controller = _player.GetComponent("NetworkPlayerController");
            var request = controller.GetType().GetMethod("GrabRpc", BindingFlags.Instance | BindingFlags.NonPublic);
            void Interact(bool toss = false) => request.Invoke(controller, new object[] { toss });
            var grab = _player.GetComponent("PlayerGrab");
            var genes = _player.GetComponent("NetworkGenes");
            var skin = _player.GetComponentsInChildren<SkinnedMeshRenderer>().Single(s => s.enabled);
            float Shape(string name) => skin.GetBlendShapeWeight(skin.sharedMesh.GetBlendShapeIndex(name));
            var prop = Seed();
            var pod = SelectTrait(Spores().First());
            var id = pod.NetworkObjectId;
            var body = prop.GetComponent<Rigidbody>();
            var collider = _player.GetComponent<CharacterController>();
            float height = collider.height;
            Assert.That(Value(grab, "ThrowSpeed"), Is.EqualTo(5f));
            Assert.That(Shape("ForearmL"), Is.Zero);
            Assert.That(genes.GetType().GetProperty("OwnGenotype").GetValue(genes), Is.Not.Null);
            body.position = _player.transform.position + _player.transform.Find("Visual").forward * 0.75f;
            yield return new WaitForFixedUpdate();
            Interact();
            Assert.That(body.isKinematic, Is.True);
            var facing = _player.transform.Find("Visual").forward;
            var point = _player.transform.position + facing * 0.7f;
            pod.transform.position = new Vector3(point.x, 0f, point.z);
            Physics.SyncTransforms();
            Interact(true);
            yield return new WaitForSeconds(0.55f);
            Assert.That(_network.SpawnManager.SpawnedObjects.ContainsKey(id), Is.True);
            var hint = _hud.Find("LedgeHint/Label").GetComponent<Text>();
            yield return Until(() => hint.text.Contains("спору"), "Owner can see the use hint");
            Interact();
            Interact();
            Assert.That(_network.SpawnManager.SpawnedObjects.ContainsKey(id), Is.False);
            Assert.That(Value(grab, "ThrowSpeed"), Is.EqualTo(7.5f));
            yield return new WaitForSeconds(0.22f);
            Assert.That(Shape("ForearmL"), Is.InRange(1f, 99f));
            yield return new WaitForSeconds(0.57f);
            Assert.That(hint.text, Does.Contain("Мощные"));
            Assert.That(Shape("ForearmL"), Is.EqualTo(100f));
            Assert.That(Shape("ForearmR"), Is.EqualTo(100f));
            Assert.That(Shape("Girth"), Is.Zero);
            Assert.That(collider.height, Is.EqualTo(height));
            body.position = point;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.WakeUp();
            yield return new WaitForFixedUpdate();
            Interact();
            Assert.That(body.isKinematic, Is.True);
            Interact(true);
            yield return new WaitForFixedUpdate();
            Assert.That(Vector3.Dot(body.linearVelocity, facing), Is.InRange(7.1f, 7.6f));
        }

        [UnityTest]
        public IEnumerator EvolugenChecksCurrentReachAndLineOfSight()
        {
            var controller = _player.GetComponent("NetworkPlayerController");
            var request = controller.GetType().GetMethod("GrabRpc", BindingFlags.Instance | BindingFlags.NonPublic);
            var pod = SelectTrait(Spores().First());
            var prop = Seed();
            var face = _player.transform.Find("Visual").forward;
            var wall = new GameObject("Blocked approach");
            SceneManager.MoveGameObjectToScene(wall, _scene);
            wall.transform.position = _player.transform.position + face * 0.56f;
            wall.AddComponent<BoxCollider>().size = new Vector3(0.04f, 2f, 1f);
            prop.GetComponent<Rigidbody>().position = _player.transform.position + face * 4f;
            yield return new WaitForFixedUpdate();
            foreach (float distance in new[] { 2f, -0.65f, 0.76f })
            {
                pod.transform.position = _player.transform.position + face * distance - Vector3.up;
                Physics.SyncTransforms();
                request.Invoke(controller, new object[] { false });
                Assert.That(pod.IsSpawned, Is.True);
                Assert.That(Value(_player.GetComponent("PlayerGrab"), "ThrowSpeed"), Is.EqualTo(5f));
            }
            wall.SetActive(false);
            yield return null;
            Assert.That(pod.IsSpawned, Is.True, "An empty E must not consume a later target");
            request.Invoke(controller, new object[] { false });
            Assert.That(Value(_player.GetComponent("PlayerGrab"), "ThrowSpeed"), Is.EqualTo(7.5f));
        }

        [UnityTest]
        public IEnumerator HostSignalsOnlyForAnIncomingPassAndIgnoresStationaryProps()
        {
            var controller = _player.GetComponent("NetworkPlayerController");
            var request = controller.GetType().GetMethod("GrabRpc", BindingFlags.Instance | BindingFlags.NonPublic);
            var grab = _player.GetComponent("PlayerGrab");
            var ready = grab.GetType().GetProperty("ReadyToCatch");
            var animator = _player.GetComponentInChildren<Animator>();
            var prop = Seed();
            var shared = prop.GetComponent("NetworkGrabbable");
            var holder = shared.GetType().GetProperty("HolderClientId");
            var body = prop.GetComponent<Rigidbody>();
            var facing = _player.transform.Find("Visual").forward;
            Vector3 start = _player.transform.position + facing * 2.5f + Vector3.up * 0.3f;
            body.useGravity = false;
            body.linearVelocity = Vector3.zero;
            body.position = start;
            yield return new WaitForFixedUpdate();

            request.Invoke(controller, new object[] { false });
            Assert.That((bool)ready.GetValue(grab), Is.True);
            yield return null;
            Assert.That(animator.GetBool("IsHolding"), Is.False);
            Assert.That(holder.GetValue(shared), Is.EqualTo(ulong.MaxValue));
            body.position = _player.transform.position + facing * 0.7f;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.That(holder.GetValue(shared), Is.EqualTo(ulong.MaxValue), "Standing near a prop cannot auto-grab it");
            yield return Until(() => !(bool)ready.GetValue(grab), "The catch window expires");
            Assert.That(animator.GetLayerWeight(animator.GetLayerIndex("UpperBody")), Is.Zero);

            body.position = start;
            yield return new WaitForFixedUpdate();
            body.useGravity = true;
            body.linearVelocity = -facing * 5f + Vector3.up;
            request.Invoke(controller, new object[] { false });
            Assert.That((bool)ready.GetValue(grab), Is.True);
            yield return Until(() => animator.GetBool("IsHolding"), "Signal a pass before it arrives");
            Assert.That(body.isKinematic, Is.False);
            yield return Until(() => body.isKinematic, "The host receives the moving item");
            Assert.That(holder.GetValue(shared), Is.EqualTo(_network.LocalClientId));
            Assert.That((bool)ready.GetValue(grab), Is.False);
            Assert.That(prop.transform.parent, Is.Null);
            request.Invoke(controller, new object[] { true });
            Assert.That(holder.GetValue(shared), Is.EqualTo(ulong.MaxValue));
            yield return new WaitForFixedUpdate();
            Assert.That(Vector3.Dot(body.linearVelocity, facing), Is.GreaterThan(1f));
        }

        object CurrentBody()
        {
            var genes = _player.GetComponent("NetworkGenes");
            return genes.GetType().GetProperty("Individual", NonPublic).GetValue(genes);
        }

        static double Life(object body, string field) => (double)body.GetType().GetProperty(field).GetValue(body);

        static void SetAge(object body, double elapsed) =>
            body.GetType().GetMethod("ConfirmAge").Invoke(body, new object[] { elapsed });

        [UnityTest]
        public IEnumerator AgingStopsWhenIdleAndRestartsWithoutChargingThePause()
        {
            var body = CurrentBody();
            var label = _hud.Find("Lifetime").GetComponent<Text>();
            var vitals = _player.GetComponent("NetworkPlayerVitals");
            SetRate(vitals, "idleAfterSeconds", .25f);
            yield return Until(() => label.text.Contains("на паузе"), "Idle pause is visible");
            double paused = Life(body, "AgeSeconds");
            yield return new WaitForSeconds(.4f);
            Assert.That(Life(body, "AgeSeconds"), Is.EqualTo(paused));
            Grab();
            yield return Until(() => Life(body, "AgeSeconds") > paused, "Interaction resumes the clock");
            yield return new WaitForSeconds(.4f);
            Assert.That(Life(body, "AgeSeconds") - paused, Is.EqualTo(.25).Within(.001));
            Assert.That(Value(_player.GetComponent("CreatureVitals"), "Satiety"), Is.EqualTo(100));
        }

        [UnityTest]
        public IEnumerator AgingFruitExtendsOnlyTheHolderAndSurvivesRestart()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            object body = CurrentBody();
            double limit = Life(body, "LifespanSeconds");
            SetAge(body, limit - 25);
            var label = _hud.Find("Lifetime").GetComponent<Text>();
            yield return Until(() => label.text.Contains("Осталось"), "Warn before the final age");
            yield return PressEggKey(Key.Q);
            Assert.That(Life(body, "ExtensionSeconds"), Is.Zero, "A distant request cannot spend the shared juice");
            var fruit = Seed();
            PlacePlayer(new Vector3(37.4f, 3.08f, .55f), Vector3.back);
            yield return new WaitForSeconds(.25f);
            Grab();
            var hint = _hud.Find("LedgeHint/Label").GetComponent<Text>();
            yield return Until(() => hint.text.Contains("Выпить сок"), "Drink prompt at the real fruiting plant");
            Assert.That(hint.text, Does.Contain("Одна порция"));
            Assert.That(hint.preferredHeight, Is.LessThanOrEqualTo(hint.rectTransform.rect.height));
            Assert.That(label.preferredHeight, Is.LessThanOrEqualTo(label.rectTransform.rect.height));
            yield return PressEggKey(Key.Q);
            yield return PressEggKey(Key.Q);
            Assert.That(Life(body, "LifespanSeconds"), Is.EqualTo(limit + 1800));
            Assert.That(fruit.GetComponent<Rigidbody>().isKinematic, Is.True, "Keep the seed in hand");
            Grab(true);
            Assert.That(fruit.GetComponent<Rigidbody>().isKinematic, Is.False, "The spent seed can be thrown");
            SetAge(body, limit + 2);
            yield return new WaitForSeconds(.2f);
            Assert.That(CurrentBody(), Is.SameAs(body));
            Assert.That(label.text, Does.Contain("продлена"));
            string file = System.IO.Path.Combine(_testDirectory, "Plyukh/Local-1/lineage.json");
            Assert.That(System.IO.File.ReadAllText(file), Does.Contain("\"extensionSeconds\":1800"));
            _network.Shutdown();
            yield return Until(() => !_network.IsListening, "End first world");
            yield return null;
            Assert.That(_network.StartHost(), Is.True);
            yield return Until(() => _network.LocalClient.PlayerObject != null, "Rejoin as extended body");
            _player = _network.LocalClient.PlayerObject.gameObject;
            var restored = CurrentBody();
            Assert.That(Life(restored, "AgeSeconds"), Is.GreaterThan(limit));
            Assert.That(Life(restored, "LifespanSeconds"), Is.EqualTo(limit + 1800));
            PlacePlayer(new Vector3(37.4f, 3.08f, .55f), Vector3.back);
            yield return new WaitForSeconds(.25f);
            Grab();
            yield return Until(() => hint.text.Contains("Передайте плод"), "New fruit belongs to another party member");
            yield return PressEggKey(Key.Q);
            var plant = Nest().GetComponent("NetworkForage");
            Assert.That(plant.GetType().GetProperty("JuiceTaken").GetValue(plant), Is.False);
            Assert.That(Life(restored, "LifespanSeconds"), Is.EqualTo(limit + 1800));
        }

        [UnityTest]
        public IEnumerator AgingAtTheLimitCancelsAnEggAndSimultaneousStarvationOnlyOnce()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            var nest = Nest();
            var partner = UnityEngine.Object.Instantiate(_network.NetworkConfig.PlayerPrefab).GetComponent<NetworkObject>();
            partner.Spawn();
            var genes = _player.GetComponent("NetworkGenes");
            nest.GetType().GetMethod("Conceive", NonPublic).Invoke(nest, new[] { genes, partner.GetComponent("NetworkGenes") });
            partner.Despawn();
            PlacePlayer(new Vector3(-2, 1.08f, -3.8f), Vector3.right);
            StoreLooseEggs(_network);
            yield return Until(() => NestHint().Contains("Осмотреть"), "Prepared egg");
            yield return PressEggKey(Key.B);
            yield return Until(() => NestHint().Contains("Я готов"), "Old body is choosing");
            var old = CurrentBody();
            var vitals = _player.GetComponent("CreatureVitals");
            vitals.GetType().GetMethod("AdjustSatiety").Invoke(vitals, new object[] { -100f });
            SetRate(vitals, "starvationDamagePerSecond", 100000f);
            SetAge(old, Life(old, "LifespanSeconds"));
            yield return PressEggKey(Key.Y);
            yield return Until(() => _network.LocalClient.PlayerObject != null &&
                _network.LocalClient.PlayerObject.gameObject != _player, "Exactly one replacement");
            _player = _network.LocalClient.PlayerObject.gameObject;
            var next = _player.GetComponent("NetworkGenes");
            Assert.That(next.GetType().GetProperty("Generation").GetValue(next), Is.EqualTo(1));
            Assert.That(nest.GetType().GetProperty("Conceived").GetValue(nest), Is.Zero);
            Assert.That(Life(CurrentBody(), "AgeSeconds"), Is.LessThan(1));
            var notice = _hud.Find("LedgeHint/Label").GetComponent<Text>();
            Assert.That(notice.text, Does.Contain("от старости"));
            Assert.That(notice.preferredHeight, Is.LessThanOrEqualTo(notice.rectTransform.rect.height));
            string file = System.IO.Path.Combine(_testDirectory, "Plyukh/Local-1/lineage.json");
            Assert.That(System.IO.File.ReadAllText(file).Split("\"family\"").Length, Is.EqualTo(3),
                "One current line and exactly one archived line");
        }

        [UnityTest]
        public IEnumerator HostWalksLongRouteAndCarriesTheFruitHome() => WalkRoute();

        Component AimCamera() => _scene.GetRootGameObjects().Single(r => r.name == "Third Person Aim Camera")
            .GetComponent("CinemachinePanTilt");

        Component ScriptedCamera()
        {
            // These shots supply their own pan and tilt. Ignore live mouse deltas
            // when the Editor regains focus from a standalone player during the test.
            var aim = AimCamera();
            ((Behaviour)aim.GetComponent("PlayerCameraInput")).enabled = false;
            return aim;
        }

        static void SetPan(SerializedObject axes, float yaw)
        {
            axes.Update();
            axes.FindProperty("PanAxis.Value").floatValue = yaw;
            axes.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SlipAtNest(GameObject actor)
        {
            var ledge = (Behaviour)actor.GetComponent("LedgeRescue");
            ledge.enabled = true;
            ledge.GetType().GetMethod("OnBump", NonPublic).Invoke(ledge,
                new object[] { Vector3.back, Vector3.back, (LayerMask)Physics.DefaultRaycastLayers });
            Assert.That(ledge.GetType().GetProperty("Phase").GetValue(ledge).ToString(), Is.EqualTo("Teetering"));
        }

        [Test]
        public void NestLedgeLeavesRoomForGripAndSwing()
        {
            var shore = _scene.GetRootGameObjects().Single(r => r.name == "BrineRun");
            // Reserve the whole open span, including the space swept by the feet.
            // The rock face can keep a shallow relief below the palms.
            var swing = new Bounds();
            swing.SetMinMax(new Vector3(-3.8f, -2.35f, -8.1f), new Vector3(3.8f, 1.65f, -6.53f));
            var grip = new Bounds();
            grip.SetMinMax(new Vector3(-3.8f, .02f, -6.54f), new Vector3(3.8f, .5f, -6.23f));
            foreach (var filter in shore.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                var points = mesh.vertices;
                var indices = mesh.triangles;
                var world = filter.transform.localToWorldMatrix;
                for (int i = 0; i < points.Length; i++)
                    points[i] = world.MultiplyPoint3x4(points[i]);
                for (int i = 0; i < indices.Length; i += 3)
                {
                    var face = new Bounds(points[indices[i]], Vector3.zero);
                    face.Encapsulate(points[indices[i + 1]]);
                    face.Encapsulate(points[indices[i + 2]]);
                    if (face.Intersects(swing) || face.Intersects(grip))
                        Assert.Fail($"{filter.name} intrudes into the nest rescue span at {face}");
                }
            }
        }

        [UnityTest]
        public IEnumerator CameraMotionFastTurnAtArchKeepsPanAndLimitsAutomaticPitch()
        {
            PlacePlayer(new Vector3(-2.16f, 1.08f, -1.85f), Vector3.right);
            using var axes = new SerializedObject(ScriptedCamera());
            SetPan(axes, 55f);
            yield return new WaitForSeconds(.45f);
            var view = Camera.main.transform;
            float prior = view.eulerAngles.x;
            float maximum = 0f;
            for (int i = 1; i <= 50; i++)
            {
                float yaw = Mathf.DeltaAngle(0f, 55f + i * 6f);
                SetPan(axes, yaw);
                yield return null;
                var angles = view.eulerAngles;
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(yaw, angles.y)), Is.LessThan(.15f));
                maximum = Mathf.Max(maximum, Mathf.Abs(Mathf.DeltaAngle(prior, angles.x)) /
                    Mathf.Max(.001f, Time.deltaTime));
                prior = angles.x;
            }
            Assert.That(maximum, Is.LessThan(115f), "Limit automatic tilt while panning through the arch");
            yield return new WaitForSeconds(1.2f);
            Assert.That(view.eulerAngles.x, Is.EqualTo(21f).Within(.2f));
        }

        static GameObject LedgePartner(float z, Quaternion rotation)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab");
            var other = UnityEngine.Object.Instantiate(prefab, new Vector3(0, 1.08f, z), rotation);
            ((Behaviour)other.GetComponent("LocalPlayerInput")).enabled = false;
            ((Behaviour)other.GetComponent("LedgeRescue")).enabled = true;
            other.GetComponentInChildren<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return other;
        }

        [UnityTest]
        public IEnumerator CameraMotionClimberLookingInlandDoesNotPitchAgainOnCrossingTheLip()
        {
            PlacePlayer(new Vector3(0, 1.08f, -6.24f), Vector3.forward);
            using var axes = new SerializedObject(ScriptedCamera());
            SetPan(axes, 0f);
            var helper = LedgePartner(-5.44f, Quaternion.Euler(0, 180f, 0));
            yield return new WaitForSeconds(.45f);
            SlipAtNest(_player);
            yield return new WaitForSeconds(1.25f);
            var grab = helper.GetComponent("PlayerGrab");
            grab.GetType().GetMethod("Interact").Invoke(grab, null);
            var ledge = _player.GetComponent("LedgeRescue");
            Assert.That(ledge.GetType().GetProperty("Phase").GetValue(ledge).ToString(), Is.EqualTo("Climbing"));
            var view = Camera.main.transform;
            var pitch = view.eulerAngles.x;
            float end = Time.time + 1.25f;
            while (Time.time < end)
            {
                yield return null;
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(view.eulerAngles.x, pitch)), Is.LessThan(2f));
            }
            Assert.That(_player.transform.position.y, Is.GreaterThan(.95f));
        }

        [UnityTest]
        public IEnumerator CameraMotionRescuerSeesOverLipUntilBothAreSafe()
        {
            ((Behaviour)_player.GetComponent("LedgeRescue")).enabled = true;
            PlacePlayer(new Vector3(0, 1.08f, -5.44f), Vector3.back);
            using var axes = new SerializedObject(ScriptedCamera());
            SetPan(axes, 180f);
            var other = LedgePartner(-6.24f, Quaternion.identity);
            yield return new WaitForSeconds(.5f);
            var view = Camera.main;
            var start = view.transform.position;
            SlipAtNest(other);
            var ledge = _player.GetComponent("LedgeRescue");
            string Read(string name) => ledge.GetType().GetProperty(name).GetValue(ledge).ToString();
            yield return Until(() => Read("Offer") == "Pull", "Rescue prompt at the lip");
            yield return new WaitForSeconds(.6f);
            Assert.That(view.transform.position.y, Is.GreaterThan(start.y + .8f));
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(view.transform.eulerAngles.y, 180f)), Is.LessThan(.15f));
            var face = other.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head);
            var point = view.WorldToViewportPoint(face.position);
            Assert.That(point.y, Is.InRange(.17f, .8f));
            Assert.That(point.x, Is.InRange(.12f, .88f));
            Grab();
            yield return new WaitForSeconds(.2f);
            Assert.That(Read("Phase"), Is.EqualTo("Helping"));
            Assert.That(view.transform.position.y, Is.GreaterThan(start.y + .8f));
            yield return new WaitForSeconds(1.9f);
            Assert.That(Read("Phase"), Is.EqualTo("Free"));
            Assert.That(view.transform.position.y, Is.EqualTo(start.y).Within(.08f));
            Assert.That(view.transform.eulerAngles.x, Is.EqualTo(21f).Within(.3f));
        }

        [UnityTest]
        public IEnumerator CameraMotionHangingAndFallingStayAboveSceneryAndReturnToSpawn()
        {
            using var axes = new SerializedObject(ScriptedCamera());
            var spawn = _player.transform.position;
            PlacePlayer(new Vector3(0, 1.08f, -6.24f), Vector3.forward);
            yield return new WaitForSeconds(.4f);
            var view = Camera.main.transform;
            float initialYaw = view.eulerAngles.y;
            SlipAtNest(_player);
            yield return new WaitForSeconds(1.2f);
            Assert.That(_player.transform.position.y, Is.LessThan(-.3f));
            Assert.That(view.position.y, Is.InRange(1.9f, 2.6f), "Do not dip as far as the hanging body");
            SetPan(axes, 180f);
            yield return new WaitForSeconds(.65f);
            Assert.That(view.position.y, Is.GreaterThan(3f), "Look over the rim when facing the sea");
            Assert.That(view.eulerAngles.x, Is.GreaterThan(39f));
            SetPan(axes, initialYaw);
            yield return Until(() => _player.transform.position.y < -5f, "Grip timed out");
            yield return null;
            Assert.That(view.position.y, Is.GreaterThan(.5f));
            var fade = view.GetComponentsInChildren<Image>(true).Single(image => image.name == "Fall fade");
            Assert.That(fade.color.a, Is.GreaterThan(.95f));
            yield return Until(() => Vector3.Distance(_player.transform.position, spawn) < .25f, "Returned to spawn");
            yield return new WaitForSeconds(.6f);
            Assert.That(fade.enabled, Is.False);
            Assert.That(view.position.y, Is.EqualTo(spawn.y + 2f).Within(.08f));
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(view.eulerAngles.y, initialYaw)), Is.LessThan(.1f));
        }

        [UnityTest]
        public IEnumerator CameraClearanceStopsBeforeWallAndEasesBackWithoutSteering()
        {
            ScriptedCamera();
            yield return new WaitForSeconds(.45f);
            var camera = Camera.main.transform;
            Vector3 start = camera.position;
            Vector3 forward = Vector3.ProjectOnPlane(camera.forward, Vector3.up).normalized;
            Vector3 focus = _player.transform.position + Vector3.up * .5f;
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.SetPositionAndRotation(focus - forward * 1.5f, Quaternion.LookRotation(forward));
            wall.transform.localScale = new Vector3(8, 6, .12f);
            var collider = wall.GetComponent<BoxCollider>();
            collider.isTrigger = true;
            Physics.SyncTransforms();
            yield return null;
            yield return null;
            Assert.That(Vector3.Distance(camera.position, start), Is.LessThan(.02f));
            collider.isTrigger = false;
            Physics.SyncTransforms();
            yield return null;
            yield return null;
            float gap = Vector3.Dot(camera.position - wall.transform.position, forward) - .06f;
            Assert.That(gap, Is.GreaterThan(.16f), "Keep the lens on the actor's side of the wall");
            Assert.That(Vector3.Angle(forward, Vector3.ProjectOnPlane(camera.forward, Vector3.up)), Is.LessThan(.1f));
            collider.enabled = false;
            yield return null;
            Assert.That(Vector3.Distance(camera.position, start), Is.GreaterThan(.25f), "Avoid an instant zoom out");
            yield return new WaitForSeconds(1.1f);
            Assert.That(Vector3.Distance(camera.position, start), Is.LessThan(.04f));
        }

        [UnityTest]
        public IEnumerator CameraClearanceUsesCrownOnlyForTheLocalView()
        {
            var root = ScriptedCamera().gameObject;
            var extension = (Behaviour)root.GetComponent("CoopCameraClearance");
            using var settings = new SerializedObject(extension);
            var scenery = settings.FindProperty("scenery");
            Assert.That(scenery.arraySize, Is.GreaterThan(0));
            for (int i = 0; i < scenery.arraySize; i++)
            {
                var source = (MeshFilter)scenery.GetArrayElementAtIndex(i).objectReferenceValue;
                Assert.That(source.sharedMesh.isReadable, Is.True, $"Standalone needs collision data for {source.name}");
                Assert.That(source.GetComponent<Collider>(), Is.Null, "Decorations must stay out of gameplay physics");
            }
            using var aim = new SerializedObject(root.GetComponent("CinemachinePanTilt"));
            aim.FindProperty("PanAxis.Value").floatValue = 0f;
            aim.ApplyModifiedPropertiesWithoutUndo();
            PlacePlayer(new Vector3(37.4f, 3.06f, .88f), Vector3.forward);
            yield return new WaitForSeconds(.65f);
            var camera = Camera.main.transform;
            var safe = camera.position;
            var count = SceneManager.sceneCount;
            extension.enabled = false;
            yield return Until(() => SceneManager.sceneCount == count - 1, "The camera releases its query scene");
            yield return null;
            Assert.That(Vector3.Distance(camera.position, safe), Is.GreaterThan(.3f), "Crown occludes the original view");
            extension.enabled = true;
            yield return new WaitForSeconds(.4f);
            Assert.That(SceneManager.sceneCount, Is.EqualTo(count));
            Assert.That(Vector3.Distance(camera.position, safe), Is.LessThan(.06f));
        }

        [UnityTest]
        public IEnumerator CameraClearanceFramesHeldPropAndReturnsAfterThrow()
        {
            ScriptedCamera();
            yield return new WaitForSeconds(.45f);
            var camera = Camera.main;
            var start = camera.transform.position;
            var right = camera.transform.right;
            var fruit = Seed().GetComponent<Rigidbody>();
            fruit.position = _player.transform.position + _player.transform.Find("Visual").forward * .7f;
            yield return new WaitForFixedUpdate();
            yield return null;
            Grab();
            yield return new WaitForSeconds(.95f);
            Assert.That(fruit.isKinematic, Is.True);
            Assert.That(Vector3.Dot(camera.transform.position - start, right), Is.GreaterThan(.45f));
            var point = camera.WorldToViewportPoint(fruit.position);
            Assert.That(point.z, Is.GreaterThan(0));
            Assert.That(point.x, Is.InRange(.1f, .9f));
            Assert.That(point.y, Is.InRange(.1f, .9f));
            var forward = Vector3.Cross(right, Vector3.up);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.localScale = new Vector3(7, 7, .12f);
            var focus = _player.transform.position + Vector3.up * .5f;
            wall.transform.SetPositionAndRotation(focus + right * .85f, Quaternion.LookRotation(right));
            Physics.SyncTransforms();
            yield return new WaitForSeconds(.85f);
            Assert.That(Vector3.Dot(camera.transform.position - focus, right), Is.LessThan(.65f));
            Assert.That(camera.transform.position.y, Is.GreaterThan(start.y + .5f), "Look over the blocked shoulder");
            var mesh = fruit.GetComponentInChildren<MeshRenderer>();
            var head = _player.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head);
            var overShoulder = camera.WorldToViewportPoint(mesh.bounds.center);
            Assert.That(overShoulder.y, Is.GreaterThan(camera.WorldToViewportPoint(head.position).y + .04f),
                "The held fruit needs vertical separation from the head beside a wall");
            wall.transform.SetPositionAndRotation(focus - forward * .75f, Quaternion.LookRotation(forward));
            Physics.SyncTransforms();
            yield return new WaitForSeconds(.8f);
            var close = camera.WorldToViewportPoint(mesh.bounds.center);
            Assert.That(close.z, Is.GreaterThan(camera.nearClipPlane));
            Assert.That(close.y, Is.InRange(.16f, .85f), "The fruit must not slide off the lower edge");
            wall.SetActive(false);
            Grab(true);
            yield return new WaitForSeconds(1.25f);
            Assert.That(fruit.isKinematic, Is.False);
            Assert.That(Vector3.Distance(camera.transform.position, start), Is.LessThan(.04f));
        }

        NetworkObject Seed()
        {
            var forage = Nest().GetComponent("NetworkForage");
            var target = (Component)forage.GetType().GetProperty("Target").GetValue(forage);
            return target.GetComponent<NetworkObject>();
        }

        Vector2 Position() => new(_player.transform.position.x, _player.transform.position.z);

        void Grab(bool toss = false)
        {
            var controller = _player.GetComponent("NetworkPlayerController");
            controller.GetType().GetMethod("GrabRpc", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(controller, new object[] { toss });
        }

        IEnumerator Walk(params Vector2[] targets)
        {
            var controller = _player.GetComponent("NetworkPlayerController");
            var move = controller.GetType().GetMethod("RequestMove", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (var target in targets)
            {
                var deadline = Time.time + 12f;
                while (Vector2.Distance(Position(), target) > 0.13f && Time.time < deadline)
                {
                    var direction = Vector2.ClampMagnitude(target - Position(), 1f);
                    move.Invoke(controller, new object[] { direction, false, false });
                    yield return null;
                }
                move.Invoke(controller, new object[] { Vector2.zero, false, false });
                yield return new WaitForSeconds(0.2f);
                Assert.That(Vector2.Distance(Position(), target), Is.LessThan(0.32f),
                    $"Stopped at {_player.transform.position} approaching {target}");
            }
        }

        IEnumerator WalkRoute()
        {
            var west = new Vector2(3.5f, 12);
            var east = new Vector2(37.4f, 12);
            var approach = new Vector2(3.5f, 1);
            var fruit = Seed();
            yield return Walk(approach, west, east, new Vector2(37.4f, 0.55f));
            Assert.That(_player.transform.position.y, Is.InRange(3f, 3.2f));
            Grab();
            var body = fruit.GetComponent<Rigidbody>();
            Assert.That(body.isKinematic, Is.True, "Picked up at the plant");
            yield return Walk(east, west, approach, new Vector2(-2, -3.8f));
            Assert.That(body.isKinematic, Is.True, "Still carrying at the nest");
            Grab();
            yield return new WaitForFixedUpdate();
            Assert.That(Seed(), Is.EqualTo(fruit), "Free exploration keeps the same fruit at home");
            Assert.That(body.isKinematic, Is.False);
        }

        void PlacePlayer(Vector3 position, Vector3 facing)
        {
            var movement = _player.GetComponent("PlayerMovement");
            movement.GetType().GetMethod("ResetState").Invoke(movement,
                new object[] { position, Quaternion.LookRotation(facing), true, null });
            Physics.SyncTransforms();
        }

        [UnityTest, Category("ActiveMutations")]
        public IEnumerator JumpConsumesAnotherPlayersTailOnlyOnceAndSavedRunsRejectFreeGenes()
        {
            PlacePlayer(new Vector3(1.5f, 1.08f, 0), Vector3.forward);
            var local = _player.GetComponent("NetworkGenes");
            var rules = (DiploidGenome)local.GetType().GetMethod("CreateRules", NonPublic).Invoke(local, null);
            local.GetType().GetMethod("TestMutationRpc", NonPublic).Invoke(local, new object[] { MutationAction.SpringTail });
            var localGenes = (Genotype)local.GetType().GetProperty("OwnGenotype").GetValue(local);
            Assert.That(rules.Express(localGenes).Actions, Is.EqualTo(MutationAction.None));
            var partner = UnityEngine.Object.Instantiate(_network.NetworkConfig.PlayerPrefab).GetComponent<NetworkObject>();
            partner.Spawn();
            yield return null; // PlayerRespawn.Start places the new actor at the session's spawn.
            var helper = partner.GetComponent("PlayerMovement");
            helper.GetType().GetMethod("ResetState").Invoke(helper,
                new object[] { new Vector3(1.5f, 1.08f, -.98f), Quaternion.identity, true, null });
            PlacePlayer(new Vector3(1.5f, 1.08f, 0), Vector3.forward);
            var other = partner.GetComponent("NetworkGenes");
            var trait = rules.Loci.Single(l => l.Action == MutationAction.SpringTail);
            Assert.That(other.GetType().GetMethod("TryAbsorb", NonPublic).Invoke(other,
                new object[] { trait, Array.Empty<LocusDefinition>() }), Is.True);
            yield return new WaitForSeconds(.2f);
            var spring = partner.GetComponent("MutationActions");
            bool Open() => (bool)spring.GetType().GetProperty("Armed", NonPublic).GetValue(spring);
            Assert.That(spring.GetType().GetMethod("TryUse", NonPublic).Invoke(spring,
                new object[] { MutationAction.SpringTail }), Is.True);
            yield return new WaitForSeconds(.1f);
            Assert.That(Open(), Is.True, "Waiting on the pad must not launch a player");
            var move = _player.GetComponent("PlayerMovement");
            float start = _player.transform.position.y;
            move.GetType().GetMethod("TryJump").Invoke(move, null);
            yield return Until(() => Value(move, "VerticalVelocity") > 0, "Deliberate jump");
            Assert.That(Open(), Is.False, $"Jumper {_player.transform.position}, pad {spring.GetType().GetProperty("Pad", NonPublic).GetValue(spring)}");
            float peak = 0;
            while (Value(move, "VerticalVelocity") > 0)
            {
                peak = Mathf.Max(peak, _player.transform.position.y - start);
                yield return null;
            }
            Assert.That(peak, Is.InRange(1.31f, 1.52f));
            partner.Despawn();
        }

        [UnityTest]
        public IEnumerator LateSprintAndRepeatedJumpCannotOverrideANewerStop()
        {
            PlacePlayer(new Vector3(1.5f, 1.08f, 0), Vector3.forward);
            yield return new WaitForSeconds(.25f);
            var controller = _player.GetComponent("NetworkPlayerController");
            var apply = controller.GetType().GetMethod("ApplyMove", BindingFlags.Instance | BindingFlags.NonPublic);
            void Receive(Vector2 direction, uint sequence, uint jump) =>
                apply.Invoke(controller, new object[] { direction, true, sequence, jump });

            // The echo for stop 3 overtakes the original sprint and jump 2.
            var start = _player.transform.position;
            Receive(Vector2.zero, 3, 2);
            Receive(Vector2.up, 2, 2);
            yield return new WaitForSeconds(.28f);
            Assert.That(_player.transform.position.y - start.y, Is.GreaterThan(.85f));
            yield return new WaitForSeconds(.65f);
            Assert.That(Vector3.Distance(_player.transform.position, start), Is.LessThan(.05f));
            Receive(Vector2.up, 3, 2);
            Receive(Vector2.zero, 4, 2);
            yield return new WaitForSeconds(.25f);
            Assert.That(Vector3.Distance(_player.transform.position, start), Is.LessThan(.05f));
            Receive(Vector2.zero, 5, 5);
            yield return new WaitForSeconds(.25f);
            Assert.That(_player.transform.position.y - start.y, Is.GreaterThan(.8f));
        }

        [UnityTest]
        public IEnumerator RouteMissLandsOnShelfAndCanBeCarriedOut()
        {
            var fruit = Seed();
            var body = fruit.GetComponent<Rigidbody>();
            body.position = new Vector3(17.3f, 3.5f, 0);
            yield return new WaitForSeconds(1f);
            Assert.That(body.position.y, Is.EqualTo(0.8f).Within(0.04f));
            PlacePlayer(new Vector3(17.3f, 1.59f, 0.7f), Vector3.back);
            yield return new WaitForFixedUpdate();
            Grab();
            Assert.That(body.isKinematic, Is.True);
            yield return Walk(new Vector2(17.3f, 12), new Vector2(13, 12));
            Assert.That(Seed(), Is.EqualTo(fruit));
            Assert.That(body.isKinematic, Is.True);
            Assert.That(_player.transform.position.y, Is.InRange(1.48f, 1.62f));
        }

        [UnityTest]
        public IEnumerator RouteFinsOpenTheHighStep()
        {
            yield return Absorb(SelectTrait(Spores().First(), "RushFins"));
            PlacePlayer(new Vector3(32.9f, 1.6f, 0), Vector3.right);
            yield return new WaitForSeconds(.3f);
            var controller = _player.GetComponent("NetworkPlayerController");
            var move = controller.GetType().GetMethod("RequestMove", BindingFlags.Instance | BindingFlags.NonPublic);
            move.Invoke(controller, new object[] { Vector2.right, false, true });
            yield return new WaitForSeconds(.79f);
            move.Invoke(controller, new object[] { Vector2.zero, false, false });
            yield return new WaitForSeconds(.4f);
            Assert.That(Position().x, Is.GreaterThan(34.4f));
            Assert.That(_player.transform.position.y, Is.InRange(3f, 3.2f));
        }

        [UnityTest]
        public IEnumerator RouteFruitLostAtSeaReturnsWithSameIdentity()
        {
            var fruit = Seed();
            var id = fruit.NetworkObjectId;
            var body = fruit.GetComponent<Rigidbody>();
            body.position = new Vector3(1, -6, -12);
            body.linearVelocity = Vector3.forward * 6f;
            yield return new WaitForSeconds(.8f);
            Assert.That(Seed().NetworkObjectId, Is.EqualTo(id));
            Assert.That(Vector3.Distance(body.position, new Vector3(37.4f, 2.35f, 0)), Is.LessThan(.05f));
            Assert.That(body.linearVelocity.magnitude, Is.LessThan(.1f));
            Assert.That(body.isKinematic, Is.False);
        }

        [UnityTest]
        public IEnumerator HostJumpBlendsBackToASupportedLanding()
        {
            var controller = _player.GetComponent("NetworkPlayerController");
            var move = controller.GetType().GetMethod("RequestMove", BindingFlags.Instance | BindingFlags.NonPublic);
            var animator = _player.GetComponentInChildren<Animator>();
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            Assert.That(_player.GetComponent<Unity.Netcode.Components.NetworkAnimator>().Animator, Is.EqualTo(animator));
            Assert.That(animator.cullingMode, Is.EqualTo(AnimatorCullingMode.AlwaysAnimate));
            var skin = animator.GetComponentsInChildren<SkinnedMeshRenderer>().Single(s => s.enabled);
            Assert.That(skin.rootBone, Is.EqualTo(hips));
            Assert.That(animator.GetComponent("LocomotionBalance"), Is.Not.Null);
            yield return new WaitForSeconds(0.35f);
            float start = _player.transform.position.y;
            float rest = hips.position.y;
            move.Invoke(controller, new object[] { Vector2.zero, false, true });
            yield return Until(() => animator.GetCurrentAnimatorStateInfo(0).IsName("Air"), "Jump reaches Air");
            yield return Until(() => _player.transform.position.y > start + 1f, "Host clears one metre");
            yield return Until(() => animator.GetBool("IsGrounded"), "Ground contact");
            float lowest = hips.position.y;
            float end = Time.time + 0.25f;
            while (Time.time < end)
            {
                lowest = Mathf.Min(lowest, hips.position.y);
                yield return null;
            }
            yield return new WaitForSeconds(0.25f);
            Debug.Log($"[Locomotion] host landing dip={rest - lowest:F3} recovery={hips.position.y - rest:F3}");
            Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Locomotion"), Is.True);
            Assert.That(_player.transform.position.y, Is.EqualTo(start).Within(0.03f));
            Assert.That(rest - lowest, Is.InRange(0.04f, 0.3f));
            Assert.That(hips.position.y, Is.EqualTo(rest).Within(0.04f));
        }

        [UnityTest]
        public IEnumerator SprintExhaustsAndRestoresTheHostReserve()
        {
            var movement = _player.GetComponent("PlayerMovement");
            var controller = _player.GetComponent("NetworkPlayerController");
            var sendMove = controller.GetType().GetMethod("RequestMove", BindingFlags.Instance | BindingFlags.NonPublic);
            var fill = Bar("Stamina");
            var animator = _player.GetComponentInChildren<Animator>();
            Assert.That(animator.GetFloat("Exertion"), Is.Zero);
            float maximum = Value(movement, "MaxStamina");
            Assert.That(Value(movement, "CurrentStamina"), Is.EqualTo(maximum));
            Assert.That(fill.anchorMax.x, Is.EqualTo(1f));
            SetRate(movement, "sprintDrainPerSecond", maximum);
            SetRate(movement, "restRecoveryPerSecond", maximum);

            // Exercise the movement request on the host. Window focus and device input have a two-window test.
            sendMove.Invoke(controller, new object[] { Vector2.up, true, false });
            yield return Until(() => fill.anchorMax.x is > 0f and < 1f, "Sprint drains the host's HUD bar");
            Assert.That(Value(movement, "TargetMoveSpeed"), Is.EqualTo(Value(movement, "SprintSpeed")));
            yield return Until(() => fill.anchorMax.x == 0f, "Stamina reaches zero");
            Assert.That(Value(movement, "CurrentStamina"), Is.Zero);
            Assert.That(animator.GetFloat("Exertion"), Is.EqualTo(1f));
            Assert.That(Value(movement, "TargetMoveSpeed"), Is.EqualTo(Value(movement, "WalkSpeed")));

            sendMove.Invoke(controller, new object[] { Vector2.zero, true, false });
            yield return Until(() => fill.anchorMax.x == 1f, "Rest fills the host's HUD bar");
            Assert.That(Value(movement, "CurrentStamina"), Is.EqualTo(maximum));
            Assert.That(animator.GetFloat("Exertion"), Is.Zero);
        }

        [UnityTest]
        public IEnumerator LedgeRescueOffHostHasNoPromptPullOrWeightSwitch()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            var ledge = (Behaviour)_player.GetComponent("LedgeRescue");
            Assert.That(ledge.enabled, Is.False);
            yield return TogglePanel();
            Assert.That(_hud.Find("CheatPanel/ToggleWeight").gameObject.activeInHierarchy, Is.False);
            Assert.That(_hud.Find("CheatPanel/AddSatiety").gameObject.activeInHierarchy, Is.True);
            var controller = _player.GetComponent("NetworkPlayerController");
            controller.GetType().GetMethod("ToggleHeavyRpc").Invoke(controller, null);
            yield return TogglePanel();
            Assert.That(ledge.GetType().GetProperty("IsHeavy").GetValue(ledge), Is.False);

            // A test-only hanging target must not divert the live player's Interact.
            PlacePlayer(new Vector3(0, 1.08f, -5.44f), Vector3.back);
            using var axes = new SerializedObject(ScriptedCamera());
            SetPan(axes, 180f);
            var other = LedgePartner(-6.24f, Quaternion.identity);
            yield return new WaitForSeconds(.45f);
            SlipAtNest(other);
            yield return new WaitForSeconds(1.05f);
            var target = other.GetComponent("LedgeRescue");
            string Phase() => target.GetType().GetProperty("Phase").GetValue(target).ToString();
            Assert.That(Phase(), Is.EqualTo("Hanging"));
            Assert.That(ledge.GetType().GetProperty("Offer").GetValue(ledge).ToString(), Is.EqualTo("None"));
            Grab();
            yield return new WaitForSeconds(.25f);
            Assert.That(Phase(), Is.EqualTo("Hanging"));
            Assert.That(ledge.GetType().GetProperty("Phase").GetValue(ledge).ToString(), Is.EqualTo("Free"));
        }

        [UnityTest]
        public IEnumerator HostCanSwitchRescueWeightWhenExperimentIsEnabled()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            var rescue = (Behaviour)_player.GetComponent("LedgeRescue");
            rescue.enabled = true;
            var weight = rescue.GetType().GetProperty("IsHeavy");
            var button = _hud.Find("CheatPanel/ToggleWeight").GetComponent<Button>();
            var label = button.GetComponentInChildren<UnityEngine.UI.Text>(true);
            button.onClick.Invoke();
            Assert.That(weight.GetValue(rescue), Is.False);
            yield return TogglePanel();
            button.onClick.Invoke();
            yield return Until(() => label.text.Contains("Тяжёлый"), "Heavy weight shown in F2");
            Assert.That(weight.GetValue(rescue), Is.True);
            button.onClick.Invoke();
            yield return Until(() => label.text.Contains("Обычный"), "Regular weight restored");
            Assert.That(weight.GetValue(rescue), Is.False);
            yield return TogglePanel();
        }

        [UnityTest]
        public IEnumerator HungerAndCheatButtonsUpdateTheHostHud()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            var input = (Behaviour)_player.GetComponent("LocalPlayerInput");
            var vitals = _player.GetComponent("CreatureVitals");
            var health = Bar("Health");
            var satiety = Bar("Satiety");
            var panel = _hud.Find("CheatPanel");
            var fillFood = panel.Find("AddSatiety").GetComponent<Button>();
            var removeFood = panel.Find("SubtractSatiety").GetComponent<Button>();
            float fullHp = Value(vitals, "MaxHealth");
            float fullSatiety = Value(vitals, "MaxSatiety");

            Assert.That(panel.gameObject.activeSelf, Is.False);
            Assert.That(Value(vitals, "Satiety"), Is.EqualTo(fullSatiety), "Passive hunger is suspended until food is playable");
            SetRate(vitals, "hungerPerSecond", 1f);
            yield return Until(() => satiety.anchorMax.x < 1f, "Explicitly enabled hunger drains satiety");
            Assert.That(Value(vitals, "Health"), Is.EqualTo(fullHp));
            SetRate(vitals, "hungerPerSecond", 0f);
            yield return TogglePanel();
            Assert.That(panel.gameObject.activeInHierarchy, Is.True);
            Assert.That(input.enabled, Is.False);

            fillFood.onClick.Invoke();
            yield return Until(() => satiety.anchorMax.x == 1f, "F2 add button fills satiety");
            removeFood.onClick.Invoke();
            Assert.That(Value(vitals, "Satiety"), Is.EqualTo(fullSatiety - 25f));

            SetRate(vitals, "hungerPerSecond", 150f);
            SetRate(vitals, "starvationDamagePerSecond", 20f);
            yield return Until(() => satiety.anchorMax.x == 0f && health.anchorMax.x < 0.99f, "Starvation drains health");
            Assert.That(Value(vitals, "Health"), Is.InRange(1f, fullHp - 1f));
            SetRate(vitals, "hungerPerSecond", 0f);
            fillFood.onClick.Invoke();
            float fedHp = Value(vitals, "Health");
            yield return Until(() => satiety.anchorMax.x > 0f, "Food is reflected in the HUD");
            yield return new WaitForSeconds(0.2f);
            Assert.That(Value(vitals, "Health"), Is.EqualTo(fedHp));
            Assert.That(health.anchorMax.x, Is.EqualTo(fedHp / fullHp).Within(0.001f));

            SetRate(vitals, "starvationDamagePerSecond", 1000f);
            removeFood.onClick.Invoke();
            var oldBody = _player.GetComponent<NetworkObject>();
            var genes = _player.GetComponent("NetworkGenes");
            var id = genes.GetType().GetProperty("CreatureId");
            var previousId = id.GetValue(genes);
            yield return Until(() => _network.LocalClient.PlayerObject != null &&
                _network.LocalClient.PlayerObject != oldBody, "Starvation starts a new line");
            _player = _network.LocalClient.PlayerObject.gameObject;
            yield return null;
            var founder = _player.GetComponent("NetworkGenes");
            Assert.That(id.GetValue(founder), Is.Not.EqualTo(previousId));
            Assert.That(founder.GetType().GetProperty("Generation").GetValue(founder), Is.EqualTo(1));
            Assert.That(Value(_player.GetComponent("CreatureVitals"), "Health"), Is.EqualTo(fullHp));
            Assert.That(health.anchorMax.x, Is.EqualTo(1f));
            Assert.That(panel.gameObject.activeSelf, Is.False);
            Assert.That(((Behaviour)_player.GetComponent("LocalPlayerInput")).enabled, Is.True);
        }

        RectTransform Bar(string name) => (RectTransform)_hud.Find(name + "/Track/Fill");

        IEnumerator TogglePanel()
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.F2));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
        }

        static IEnumerator Until(Func<bool> condition, string description)
        {
            float deadline = Time.realtimeSinceStartup + 6f;
            while (!condition() && Time.realtimeSinceStartup < deadline)
                yield return null;

            Assert.That(condition(), Is.True, description);
        }

        static float Value(Component component, string name) =>
            (float)component.GetType().GetProperty(name).GetValue(component);

        static void SetRate(Component component, string name, float rate)
        {
            using var settings = new SerializedObject(component);
            settings.FindProperty(name).floatValue = rate;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        [UnityTearDown]
        public IEnumerator StopRun()
        {
            Environment.SetEnvironmentVariable(ProfileOverride, _oldProfileDirectory);
            if (_keyboard != null)
                InputSystem.RemoveDevice(_keyboard);
            if (_network != null)
            {
                _network.Shutdown();
                yield return Until(() => !_network.IsListening, "Host shuts down");
                UnityEngine.Object.Destroy(_network.gameObject);
                yield return null;
            }

            Application.runInBackground = _runInBackground;
            if (_scene.IsValid() && _scene.isLoaded)
            {
                // Disabling the camera schedules a second, asynchronous scene unload.
                // Finish disposing its mesh colliders before the next test reloads the same FBX.
                var camera = AimCamera().GetComponent("CoopCameraClearance");
                var scenery = SceneManager.GetSceneByName("Camera scenery " + camera.GetInstanceID());
                yield return SceneManager.UnloadSceneAsync(_scene);
                yield return Until(() => !scenery.IsValid(), "Camera scenery unloaded");
            }
            if (System.IO.Directory.Exists(_testDirectory))
                System.IO.Directory.Delete(_testDirectory, true);
        }
    }
}
#endif
