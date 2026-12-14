#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SporeSlop.Tests.PlayMode
{
    public abstract class KeyboardPlayModeTest
    {
        InputSettings _original;
        InputSettings _temporary;

        float _originalFrameStep;

        [SetUp]
        public void RouteTestKeyboardToGame()
        {
            if (!Application.isBatchMode)
                return;

            // Batch runs have no focused Game view and can advance thousands of frames per second.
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
