using System;
using System.IO;
using UnityEngine;

namespace SporeSlop.NetworkPickup
{
    public sealed class PickupProfile
    {
        readonly string _directory;
        readonly string _firstPickupFile;
        public bool FirstPickupUnlocked { get; private set; }
        public bool SaveFailed { get; private set; }

        public PickupProfile()
        {
            _directory = Path.Combine(Application.persistentDataPath, "NetworkPickup");
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Separate local Players on the same machine can represent distinct devices.
            string testDirectory = Environment.GetEnvironmentVariable("SPORESLOP_PICKUP_PROFILE_DIR");
            if (!string.IsNullOrEmpty(testDirectory))
                _directory = testDirectory;
#endif
            _firstPickupFile = Path.Combine(_directory, "first-pickup.unlock");
            FirstPickupUnlocked = File.Exists(_firstPickupFile);
        }

        public void RecordFirstPickup()
        {
            if (FirstPickupUnlocked)
                return;
            try
            {
                Directory.CreateDirectory(_directory);
                // The presence of this empty file is the entire unlock.
                File.WriteAllBytes(_firstPickupFile, Array.Empty<byte>());
                FirstPickupUnlocked = true;
                SaveFailed = false;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                SaveFailed = true;
                Debug.LogWarning($"Could not save First pickup: {error.Message}");
            }
        }
    }
}
