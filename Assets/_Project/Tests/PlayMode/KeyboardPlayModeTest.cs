#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SporeSlop.Tests.PlayMode
{
    public abstract class KeyboardPlayModeTest
    {
        InputSettings _original;
        InputSettings _temporary;

        float _originalFrameStep;

        // A UnitySetUp fixture can load NetworkPlayer before NUnit SetUp runs.
        // Apply only explicit opt-ins to the loaded instance before PickupSession.Start.
        protected static IEnumerator LoadPlaytestScene(string path, bool useTestProfile = false)
        {
            bool actions = TestContext.CurrentContext.Test.Properties["Category"].Contains("ActiveMutations");
            void Configure(Scene scene, LoadSceneMode mode)
            {
                if (scene.path != path || scene.name != "NetworkPlayer" || (!useTestProfile && !actions)) return;
                using var session = new SerializedObject(NetworkManager.Singleton.GetComponent("PickupSession"));
                if (useTestProfile) session.FindProperty("persistCharacters").boolValue = true;
                if (actions) session.FindProperty("enableActiveMutations").boolValue = true;
                session.ApplyModifiedPropertiesWithoutUndo();
            }
            SceneManager.sceneLoaded += Configure;
            try
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Additive));
            }
            finally { SceneManager.sceneLoaded -= Configure; }
        }

        [SetUp]
        public void RouteTestKeyboardToGame()
        {
            // Editor-driven runs can also start without a focused Game view.
            // Use the same input routing and simulation step for both test runners.
            _originalFrameStep = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            _original = InputSystem.settings;
            _temporary = Object.Instantiate(_original);
            _temporary.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _temporary.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings = _temporary;
        }

        [TearDown]
        public void RestoreInputSettings()
        {
            if (_temporary == null)
                return;

            Time.captureDeltaTime = _originalFrameStep;
            InputSystem.settings = _original;
            Object.Destroy(_temporary);
        }
    }
}
#endif
