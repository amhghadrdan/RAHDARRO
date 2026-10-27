using System;
using System.IO;
using NUnit.Framework;
using EscapeWay.Editor;

namespace EscapeWay.Tests
{
    public sealed class AndroidToolchainTests
    {
        private string root;
        private string marker;
        [SetUp] public void SetUp()
        {
            root = Path.Combine(Path.GetTempPath(), "EscapeWay tools with spaces " + Guid.NewGuid());
            marker = Path.Combine("bin", "java.exe");
            Directory.CreateDirectory(root);
        }
        [TearDown] public void TearDown() => Directory.Delete(root, true);

        private string Tool(string name)
        {
            string path = Path.Combine(root, name);
            Directory.CreateDirectory(Path.Combine(path, "bin"));
            File.WriteAllText(Path.Combine(path, marker), "fixture");
            return path;
        }

        [Test] public void ExplicitWindowsToolOverrideTakesPriorityOverExistingPreference()
        {
            string selected = Tool("JDK override");
            Assert.AreEqual(selected, AndroidToolchain.ResolveToolPath(selected, Tool("configured"), Tool("bundled"), null, marker));
        }

        [Test] public void InvalidExplicitOverrideFailsInsteadOfSilentlyUsingAnotherInstallation()
        {
            Assert.Throws<DirectoryNotFoundException>(() => AndroidToolchain.ResolveToolPath(
                Path.Combine(root, "missing"), Tool("configured"), Tool("bundled"), null, marker));
        }

        [Test] public void ExistingValidUserPreferenceIsPreserved()
        {
            string configured = Tool("custom JDK");
            Assert.AreEqual(configured, AndroidToolchain.ResolveToolPath(null, configured, Tool("bundled"), null, marker));
        }

        [Test] public void InvalidLinuxPathFallsBackToHubWindowsInstallation()
        {
            string bundled = Tool("Hub Editor JDK");
            Assert.AreEqual(bundled, AndroidToolchain.ResolveToolPath(null,
                Path.Combine(root, "old Linux path"), bundled, null, marker));
        }

        [Test] public void ExistingLinuxCacheRemainsAValidFallback()
        {
            string pinned = Tool("pinned");
            Assert.AreEqual(pinned, AndroidToolchain.ResolveToolPath(null, null, null, pinned, marker));
        }

        [Test] public void MissingToolsReportActionableHubInstallationError()
        {
            var error = Assert.Throws<DirectoryNotFoundException>(() =>
                AndroidToolchain.ResolveToolPath(null, null, null, null, marker));
            StringAssert.Contains("Unity Hub", error.Message);
        }

        [Test] public void InstalledAndroidModuleCanResolveThisComputersActualTools()
        {
            if (!UnityEditor.BuildPipeline.IsBuildTargetSupported(UnityEditor.BuildTargetGroup.Android, UnityEditor.BuildTarget.Android))
                Assert.Ignore("Android Build Support is optional for desktop development.");
            Assert.DoesNotThrow(AndroidToolchain.Configure);
        }
    }
}
