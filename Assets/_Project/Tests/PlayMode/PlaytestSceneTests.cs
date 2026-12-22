#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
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
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Additive));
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
            Assert.That(cards.Select(c => c.texture).Where(t => t != null).Distinct().Count(), Is.EqualTo(5));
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
            NetworkObject Fruit() => network.SpawnManager.SpawnedObjectsList
                .Single(o => o.GetComponent("NetworkGrabbable") != null);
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
            yield return Press(Key.Digit2);
            yield return Press(Key.Enter);
            yield return Wait(() => network.LocalClient.PlayerObject != null);
            var next = network.LocalClient.PlayerObject.GetComponent("NetworkGenes");
            Assert.That(Read<string>(next, "ModelId"), Is.EqualTo("grebnik"));
            Assert.That(Read<Guid>(next, "CreatureId"), Is.Not.EqualTo(id));
            Assert.That(GameObject.Find("Confirm founder"), Is.Null);
            network.Shutdown();
            yield return Wait(() => GameObject.Find("Create run") != null);
            Assert.That(File.ReadAllText(path), Is.EqualTo("untouched"));
            Assert.That(Directory.GetFiles(dir), Is.EquivalentTo(new[] { path }));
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
            yield return ClickWithMouse("Preview soft-plyukh");
            Click("stretch-arms minus");
            Click("wide-head plus");
            Click("wide-head plus");
            yield return new WaitForSeconds(.7f);
            Assert.That(skin.sharedMesh, Is.Not.SameAs(first));
            Assert.That(Read<float>(move, "JumpHeight"), Is.EqualTo(jump));
            Assert.That(Read<float>(grab, "ThrowSpeed"), Is.EqualTo(speed));
            Click("power-arms");
            Assert.That(Read<float>(grab, "ThrowSpeed"), Is.GreaterThan(speed));
            yield return Press(Key.Digit5);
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
