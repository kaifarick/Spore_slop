#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace SporeSlop.Tests.PlayMode
{
    public partial class NetworkPlayerSceneTests
    {
        // Sample actual render frames twice as often as physics. A raw body should
        // repeat between ticks, while its visible child must continue moving.
        static IEnumerator CheckFreeMotion(Rigidbody body, Vector3 direction)
        {
            var view = body.transform.Find("GripVisual");
            Assert.That(body.isKinematic, Is.False);
            Assert.That(body.interpolation, Is.EqualTo(RigidbodyInterpolation.Interpolate));
            Time.captureDeltaTime = Time.fixedDeltaTime * .5f;
            yield return null;
            float lastBody = Vector3.Dot(body.position, direction);
            float lastView = Vector3.Dot(view.position, direction);
            int repeated = 0;
            for (int i = 0; i < 16; ++i)
            {
                yield return null;
                float raw = Vector3.Dot(body.position, direction);
                float shown = Vector3.Dot(view.position, direction);
                if (Mathf.Abs(raw - lastBody) < .0001f) ++repeated;
                Assert.That(shown - lastView, Is.InRange(.012f, .11f), $"Frame {i} on {body.name}");
                lastBody = raw;
                lastView = shown;
            }
            Assert.That(repeated, Is.GreaterThanOrEqualTo(6), "Exercise frames between physics ticks");
        }

        [UnityTest]
        public IEnumerator PropMotionLeafLaunch()
        {
            var pad = SpringPad();
            var cone = Cones()[0].GetComponent<Rigidbody>();
            cone.position = pad.position - ShelfSide + Vector3.up * .39f;
            cone.linearVelocity = cone.angularVelocity = Vector3.zero;
            PlacePlayer(pad.position + ShelfSide + Vector3.up * 1.08f, Vector3.left);
            yield return PushTicks(54);
            LeafJump(_player.GetComponent("PlayerMovement"));
            yield return Until(() => cone.linearVelocity.y > 5f, "Cone launched by the player");
            yield return PushTicks(3);
            yield return CheckFreeMotion(cone, Vector3.up);
        }

        [UnityTest]
        public IEnumerator PropMotionSeedPickupReleaseAndThrow()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            var seed = Seed().GetComponent<Rigidbody>();
            seed.position = new Vector3(3f, .32f, 2f);
            PlacePlayer(new Vector3(2.32f, 1.08f, 2f), Vector3.right);
            yield return PushTicks(20);
            for (int i = 0; i < 2; ++i)
            {
                Grab();
                yield return Until(() => seed.isKinematic, "Pick up the same prop");
                Assert.That(seed.interpolation, Is.EqualTo(RigidbodyInterpolation.None));
                yield return PushTicks(32);
                if (i == 1)
                {
                    // Reproduce a delayed throw notification. The last visible
                    // pose is still in the hands, 65 cm behind the flight sample.
                    seed.transform.Find("GripVisual").position -= Vector3.right * .65f;
                }
                Grab(i == 1);
                yield return Until(() => !seed.isKinematic, "Release");
                Assert.That(seed.interpolation, Is.EqualTo(RigidbodyInterpolation.Interpolate));
                if (i == 0) yield return PushTicks(55);
            }
            yield return PushTicks(2);
            yield return CheckFreeMotion(seed, Vector3.right);
            yield return PushTicks(4);
            Assert.That(seed.transform.Find("GripVisual").localPosition, Is.EqualTo(Vector3.zero));
        }

        [UnityTest]
        public IEnumerator PropMotionNutToShellAndInterruptedHold()
        {
            yield return PickSnack();
            var held = _player.GetComponent("PlayerGrab");
            var nut = Field<Component>(held, "Held").GetComponent<Rigidbody>();
            Assert.That(nut.interpolation, Is.EqualTo(RigidbodyInterpolation.None));
            yield return PressEggKey(Key.Q);
            Assert.That(Field<bool>(nut.GetComponent("SaltNut"), "IsShell"));
            Assert.That(nut.interpolation, Is.EqualTo(RigidbodyInterpolation.None));
            held.GetType().GetMethod("ForceRelease").Invoke(held, null);
            Assert.That(nut.isKinematic, Is.False);
            Assert.That(nut.interpolation, Is.EqualTo(RigidbodyInterpolation.Interpolate));
        }
    }

    // The older pickup scene uses network parenting and has no Grabbable.
    public class PropMotionPickupTest : KeyboardPlayModeTest
    {
        const string Profile = "SPORESLOP_PICKUP_PROFILE_DIR";
        string _oldDirectory, _directory;
        NetworkManager _manager;
        Scene _scene;
        bool _background;

        [UnityTest]
        public IEnumerator PropMotionParentedPickupOnlyInterpolatesDuringFlight()
        {
            _background = Application.runInBackground;
            _oldDirectory = System.Environment.GetEnvironmentVariable(Profile);
            _directory = System.IO.Path.Combine(Application.temporaryCachePath, "Throw-" + System.Guid.NewGuid().ToString("N"));
            System.Environment.SetEnvironmentVariable(Profile, _directory);
            const string path = "Assets/_Project/Scenes/NetworkPickup.unity";
            yield return LoadPlaytestScene(path);
            _scene = SceneManager.GetSceneByPath(path);
            SceneManager.SetActiveScene(_scene);
            yield return null;
            _manager = NetworkManager.Singleton;
            _manager.GetComponent<UnityTransport>().SetConnectionData("127.0.0.1", 0);
            Assert.That(_manager.StartHost());
            yield return null;
            var item = _manager.SpawnManager.SpawnedObjects.Values.Single(o => o.GetComponent("NetworkPickupItem"));
            var body = item.GetComponent<Rigidbody>();
            var pickup = item.GetComponent("NetworkPickupItem");
            void Request(string method) => pickup.GetType().GetMethod(method).Invoke(pickup, new object[] { default(RpcParams) });
            Request("RequestPickupRpc");
            Assert.That(item.transform.parent, Is.EqualTo(_manager.LocalClient.PlayerObject.transform));
            Assert.That(body.interpolation, Is.EqualTo(RigidbodyInterpolation.None));
            Request("RequestThrowRpc");
            Assert.That(body.isKinematic, Is.False);
            Assert.That(body.interpolation, Is.EqualTo(RigidbodyInterpolation.Interpolate));
            for (int i = 0; i < 250 && !body.isKinematic; ++i)
                yield return new WaitForFixedUpdate();
            Assert.That(body.isKinematic);
            Assert.That(body.interpolation, Is.EqualTo(RigidbodyInterpolation.None));
            Assert.That(item.transform.parent, Is.Null);
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            System.Environment.SetEnvironmentVariable(Profile, _oldDirectory);
            if (_manager)
            {
                _manager.Shutdown();
                yield return null;
                Object.Destroy(_manager.gameObject);
                yield return null;
            }
            if (_scene.IsValid() && _scene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(_scene);
            Application.runInBackground = _background;
            if (System.IO.Directory.Exists(_directory))
                System.IO.Directory.Delete(_directory, true);
        }
    }
}
#endif
