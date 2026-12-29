#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace SporeSlop.Tests.PlayMode
{
    public partial class NetworkPlayerSceneTests
    {
        static Component ProjectOf(NetworkManager network) => network.SpawnManager.SpawnedObjects.Values
            .Single(o => o.GetComponent("NestBuild")).GetComponent("NestBuild");

        static NetworkObject[] Materials(NetworkManager network) => network.SpawnManager.SpawnedObjects.Values
            .Where(o => o.GetComponent("NestSupply")).OrderBy(o => o.NetworkObjectId).ToArray();

        static T PlotValue<T>(Component project, string key)
        {
            var plot = project.GetType().GetProperty("State", NonPublic).GetValue(project);
            return (T)plot.GetType().GetField(key).GetValue(plot);
        }

        static string Stage(Component project) => PlotValue<object>(project, "Stage").ToString();
        static uint VersionOf(Component project) => PlotValue<uint>(project, "Revision");

        static void TakePiece(NetworkManager network, NetworkObject piece)
        {
            var grip = network.LocalClient.PlayerObject.GetComponent("PlayerGrab");
            grip.GetType().GetMethod("Grab", NonPublic).Invoke(grip, new[] { piece.GetComponent("Grabbable") });
        }

        static void RequestSite(NetworkManager network, NetworkObject piece, uint version, Vector3 point)
        {
            var genes = network.LocalClient.PlayerObject.GetComponent("NetworkGenes");
            genes.GetType().GetMethod("BuildRpc", NonPublic).Invoke(genes, new object[] { piece.NetworkObjectId, version, point });
        }

        static void PrepareNest(NetworkManager network)
        {
            var build = ProjectOf(network);
            if (Stage(build) == "Ready") return;
            foreach (string name in new[] { "NestFork", "NestGrass" })
            {
                var item = Materials(network).First(o => o.name.StartsWith(name));
                TakePiece(network, item);
                RequestSite(network, item, VersionOf(build), new Vector3(-2, 0, -3.8f));
                var genes = network.LocalClient.PlayerObject.GetComponent("NetworkGenes");
                Assert.That(Stage(build), Is.EqualTo(name == "NestFork" ? "Fork" : "Ready"),
                    (string)genes.GetType().GetMethod("Hint").Invoke(genes, null));
            }
        }

        string CheckSite(Vector3 point)
        {
            var site = _network.GetComponent("NestSite");
            return site.GetType().GetMethod("Check", NonPublic).Invoke(site,
                new object[] { point + Vector3.up, point, null }).ToString();
        }

        [UnityTest]
        public IEnumerator NestBuildChecksWholeRimOnTheIsland()
        {
            yield return new WaitForSeconds(.3f);
            Assert.That(CheckSite(new Vector3(-2,0,-3.8f)), Is.EqualTo("Clear"), "Arch");
            Assert.That(CheckSite(new Vector3(2,0,1)), Is.EqualTo("Clear"), "Clearing");
            Assert.That(CheckSite(new Vector3(25,.5f,13)), Is.EqualTo("Clear"), "North path");
            Assert.That(CheckSite(new Vector3(37,2,-1)), Is.EqualTo("Clear"), "Far crown");
            Assert.That(CheckSite(new Vector3(-4.8f,-.5f,12)), Is.EqualTo("Wet"), "Brook");
            Assert.That(CheckSite(new Vector3(17,2,0)), Is.EqualTo("Edge"), "Gap");
            Assert.That(CheckSite(new Vector3(35,2,2)), Is.Not.EqualTo("Clear"), "Unsupported rim");
            Assert.That(CheckSite(new Vector3(1.5f,0,-3.8f)), Is.EqualTo("Blocked"), "Solid prop");
        }

        [UnityTest]
        public IEnumerator NestBuildCarryBothStartingPiecesOnFoot()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            var build = ProjectOf(_network);
            var parent = _player.GetComponent("NetworkGenes");
            string Hint() => (string)parent.GetType().GetMethod("Hint").Invoke(parent, null);
            Vector2 Nearest(string name)
            {
                var part = Materials(_network).Where(x => x.name.StartsWith(name))
                    .OrderBy(x => x.transform.position.sqrMagnitude).First();
                return new Vector2(part.transform.position.x, part.transform.position.z);
            }
            yield return new WaitForSeconds(.45f);
            var stick = Nearest("NestFork");
            yield return Walk(stick + Vector2.up * 1.6f, stick + Vector2.up * .39f);
            Grab();
            yield return null;
            Assert.That(Hint() ?? "", Does.Contain("Развилка"), $"At {Position()} with fork at {Nearest("NestFork")}");
            var view = _network.GetComponent("NetworkPlayerView");
            var flat = (Vector2)view.GetType().GetMethod("WorldDirection").Invoke(view, new object[] { Vector2.up });
            yield return Walk(new Vector2(2, 1) - flat * 2.45f);
            yield return PressEggKey(Key.Q);
            yield return PressEggKey(Key.Q);
            Assert.That(Stage(build), Is.EqualTo("Fork"), Hint());
            var grass = Nearest("NestGrass");
            yield return Walk(grass + Vector2.up * 1.4f, grass + Vector2.up * .39f);
            Grab();
            yield return null;
            Assert.That(Hint() ?? "", Does.Contain("Основа гнезда"), $"At {Position()} with grass at {Nearest("NestGrass")}");
            yield return Walk(new Vector2(2, .15f));
            yield return PressEggKey(Key.Q);
            Assert.That(Stage(build), Is.EqualTo("Ready"), Hint());
        }

        [UnityTest]
        public IEnumerator NestBuildFindsMaterialsAndDismissesAnInvalidPreviewOnDrop()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.N));
            yield return Until(() => NestHint().Contains("Ветка") && NestHint().Contains("Трава"), "N locates both materials");
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            var bowl = GameObject.Find("BrineRun/Cradle").GetComponent<Renderer>();
            var build = ProjectOf(_network);
            var item = Materials(_network).First(o => o.name.StartsWith("NestFork"));
            var view = _network.GetComponent("NetworkPlayerView");
            var flat = (Vector2)view.GetType().GetMethod("WorldDirection").Invoke(view, new object[] { Vector2.up });
            PlacePlayer(new Vector3(1.5f,1.08f,-3.8f) - new Vector3(flat.x,0,flat.y)*2.45f, Vector3.forward);
            TakePiece(_network, item);
            yield return null;
            yield return PressEggKey(Key.Q);
            yield return PressEggKey(Key.Q);
            Assert.That(Stage(build), Is.EqualTo("Empty"));
            Assert.That(bowl.enabled && !item.GetComponent<Collider>().enabled, Is.True);
            Grab();
            yield return Until(() => !bowl.enabled, "Drop cancels preview");
            Assert.That(item.IsSpawned && item.GetComponent<Collider>().enabled, Is.True);
        }

        [UnityTest]
        public IEnumerator NestBuildPreviewCancelsAndGrassCanBeLiftedBeforeDeliveryAtANewSite()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            var build = ProjectOf(_network);
            var bowl = GameObject.Find("BrineRun/Cradle").GetComponent<Renderer>();
            var centre = GameObject.Find("Nest").transform;
            var old = centre.position;
            var here = new Vector3(2,0,1);
            var parent = _player.GetComponent("NetworkGenes");
            string Hint() => (string)parent.GetType().GetMethod("Hint").Invoke(parent, null);
            var partner = UnityEngine.Object.Instantiate(_network.NetworkConfig.PlayerPrefab).GetComponent<NetworkObject>();
            partner.Spawn();
            var nest = Nest();
            nest.GetType().GetMethod("Conceive", NonPublic).Invoke(nest,
                new[] { parent, partner.GetComponent("NetworkGenes") });
            partner.Despawn();
            var egg = LooseEggs(_network).Single();
            var grass = Materials(_network).First(o => o.name.StartsWith("NestGrass"));
            yield return new WaitForSeconds(.35f);
            PlacePlayer(grass.transform.position - Vector3.forward * .48f + Vector3.up * .94f, Vector3.forward);
            yield return new WaitForFixedUpdate();
            Grab();
            yield return Until(() => Hint()?.Contains("Пучок травы") == true, "E takes grass");
            var view = _network.GetComponent("NetworkPlayerView");
            var flat = (Vector2)view.GetType().GetMethod("WorldDirection").Invoke(view, new object[] { Vector2.up });
            PlacePlayer(here + Vector3.up * 1.08f - new Vector3(flat.x,0,flat.y)*2.45f, Vector3.forward);
            yield return new WaitForSeconds(.15f);
            yield return PressEggKey(Key.Q);
            Assert.That(bowl.enabled && Stage(build) == "Empty" && centre.position == old, Is.True, Hint());
            yield return PressEggKey(Key.G);
            Assert.That(bowl.enabled, Is.False);
            yield return PressEggKey(Key.Q);
            yield return PressEggKey(Key.Q);
            Assert.That(Stage(build), Is.EqualTo("Grass"), Hint());
            Assert.That(centre.Find("Clutch 1") == null, Is.True, "Unfinished bowl");
            Assert.That(Vector3.Distance(centre.position, here), Is.LessThan(.15f));
            var revision = VersionOf(build);
            PlacePlayer(centre.position + Vector3.up * 1.08f - Vector3.forward * .49f, Vector3.forward);
            yield return new WaitForFixedUpdate();
            Grab();
            yield return Until(() => Stage(build) == "Empty", "Lift foundation with E");
            Assert.That(bowl.enabled, Is.False);
            RequestSite(_network, grass, revision, here);
            Assert.That(Stage(build), Is.EqualTo("Empty"));
            RequestSite(_network, grass, VersionOf(build), here);
            Assert.That(Stage(build), Is.EqualTo("Grass"));
            TakePiece(_network, Materials(_network).First(o => o.name.StartsWith("NestFork")));
            yield return null;
            yield return PressEggKey(Key.Q);
            Assert.That(Stage(build), Is.EqualTo("Ready"), Hint());
            yield return Until(() => centre.Find("Clutch 1") != null, "Empty place before delivery");
            Assert.That(centre.Find("Nest egg 1") == null, Is.True, "Carried eggs excluded");
            Assert.That(Materials(_network).Length, Is.EqualTo(4));
            Assert.That(Vector3.Distance(bowl.bounds.center, here), Is.LessThan(.25f));
            PlacePlayer(old + Vector3.up, Vector3.forward);
            TakePiece(_network, egg);
            yield return null;
            yield return PressEggKey(Key.Q);
            Assert.That(egg.IsSpawned, Is.True, "Old arch cannot take an egg");
            PlacePlayer(here + Vector3.up, Vector3.forward);
            yield return Until(() => Hint()?.Contains("Положить в гнездо") == true, "Delivery hint");
            yield return PressEggKey(Key.Q);
            yield return Until(() => GameObject.Find("Nest egg 1") != null, "Shell moved to new nest");
            Assert.That(LooseEggs(_network), Is.Empty);
            Assert.That(Vector3.Distance(GameObject.Find("Nest egg 1").transform.position, here), Is.LessThan(1.8f));
        }

        [UnityTest]
        public IEnumerator NestBuildBlocksRemoteAndStalePlacementsAndRecoversLoosePieces()
        {
            var build = ProjectOf(_network);
            var bowl = GameObject.Find("BrineRun/Cradle").GetComponent<Renderer>();
            Assert.That(Stage(build), Is.EqualTo("Empty"));
            Assert.That(bowl.enabled, Is.False);
            var item = Materials(_network)[0];
            var body = item.GetComponent<Rigidbody>();
            var source = body.position;
            body.position = Vector3.down * 50;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.That(Vector3.Distance(body.position, source), Is.LessThan(.4f));
            var here = new Vector3(-2, 0, -3.8f);
            PlacePlayer(here + Vector3.up, Vector3.forward);
            TakePiece(_network, item);
            var revision = VersionOf(build);
            RequestSite(_network, item, revision, here + Vector3.right * 20);
            RequestSite(_network, item, revision + 1, here);
            RequestSite(_network, Materials(_network)[1], revision, here);
            Assert.That(Stage(build), Is.EqualTo("Empty"));
            Assert.That(body.isKinematic && !item.GetComponent<Collider>().enabled, Is.True);
            RequestSite(_network, item, revision, here);
            Assert.That(Stage(build), Is.EqualTo("Fork"), CheckSite(here));
            Assert.That(body.isKinematic && item.GetComponent<Collider>().enabled, Is.True);
            var twin = Materials(_network)[1];
            TakePiece(_network, twin);
            RequestSite(_network, twin, VersionOf(build), here);
            Assert.That(Stage(build), Is.EqualTo("Fork"));
            Assert.That(twin.GetComponent<Collider>().enabled, Is.False);
            build.GetType().GetMethod("Restart", NonPublic).Invoke(build, null);
            yield return null;
            Assert.That(Stage(build), Is.EqualTo("Empty"));
            Assert.That(bowl.enabled, Is.False);
            Assert.That(Materials(_network).Length, Is.EqualTo(6));
            Assert.That(item == null && twin == null, Is.True);
        }
    }
}
#endif
