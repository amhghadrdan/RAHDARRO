using System;
using System.IO;
using NUnit.Framework;

namespace EscapeWay.Tests
{
    [SetUpFixture]
    public sealed class IsolatedPlayModeProfile
    {
        private const string Variable = "ESCAPEWAY_TEST_DATA_DIR";
        private string previous;
        private string directory;

        [OneTimeSetUp]
        public void CreateIndependentProfile()
        {
            previous = Environment.GetEnvironmentVariable(Variable);
            directory = Path.Combine(Path.GetTempPath(), "EscapeWayPlayMode-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            Environment.SetEnvironmentVariable(Variable, directory);
        }

        [OneTimeTearDown]
        public void RestoreProfileDirectory()
        {
            Environment.SetEnvironmentVariable(Variable, previous);
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }
}
