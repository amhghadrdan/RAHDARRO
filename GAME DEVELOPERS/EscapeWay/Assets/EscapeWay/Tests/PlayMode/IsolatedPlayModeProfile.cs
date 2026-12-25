using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace EscapeWay.Tests
{
    [SetUpFixture]
    public sealed class IsolatedPlayModeProfile
    {
        private const string Variable = "ESCAPEWAY_TEST_DATA_DIR";
        private static readonly string[] IntKeys =
        {
            "character1", "character2", "muted", "graphicsQuality", "moveInput", "reversePan", "showTargets", "vibration", "english"
        };
        private static readonly string[] FloatKeys =
        {
            "musicVolume", "effectsVolume", "lastMusicVolume", "lastEffectsVolume"
        };
        private readonly Dictionary<string, int> intPreferences = new Dictionary<string, int>();
        private readonly Dictionary<string, float> floatPreferences = new Dictionary<string, float>();
        private string previous;
        private string directory;

        [OneTimeSetUp]
        public void CreateIndependentProfile()
        {
            previous = Environment.GetEnvironmentVariable(Variable);
            directory = Path.Combine(Path.GetTempPath(), "EscapeWayPlayMode-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            Environment.SetEnvironmentVariable(Variable, directory);

            foreach (string key in IntKeys)
            {
                if (PlayerPrefs.HasKey(key)) intPreferences.Add(key, PlayerPrefs.GetInt(key));
                PlayerPrefs.DeleteKey(key);
            }
            foreach (string key in FloatKeys)
            {
                if (PlayerPrefs.HasKey(key)) floatPreferences.Add(key, PlayerPrefs.GetFloat(key));
                PlayerPrefs.DeleteKey(key);
            }
        }

        [OneTimeTearDown]
        public void RestoreProfileDirectory()
        {
            foreach (string key in IntKeys)
            {
                if (intPreferences.TryGetValue(key, out int value)) PlayerPrefs.SetInt(key, value);
                else PlayerPrefs.DeleteKey(key);
            }
            foreach (string key in FloatKeys)
            {
                if (floatPreferences.TryGetValue(key, out float value)) PlayerPrefs.SetFloat(key, value);
                else PlayerPrefs.DeleteKey(key);
            }
            PlayerPrefs.Save();

            Environment.SetEnvironmentVariable(Variable, previous);
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }
}
