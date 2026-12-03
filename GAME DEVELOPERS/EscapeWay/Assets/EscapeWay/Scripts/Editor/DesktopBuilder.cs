using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace EscapeWay.Editor
{
    public static class DesktopBuilder
    {
        [MenuItem("Escape Way/Build/Windows 64-bit")]
        public static void BuildWindows64() => Build(BuildTarget.StandaloneWindows64, "Windows", "EscapeWay.exe");

        [MenuItem("Escape Way/Build/macOS")]
        public static void BuildMacOS() => Build(BuildTarget.StandaloneOSX, "macOS", "EscapeWay.app");

        [MenuItem("Escape Way/Build/Linux 64-bit")]
        public static void BuildLinux64() => Build(BuildTarget.StandaloneLinux64, "Linux", "EscapeWay.x86_64");

        private static void Build(BuildTarget target, string folder, string executable)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
                throw new InvalidOperationException("Install " + folder + " Build Support (Mono) for this Editor in Unity Hub.");
            ProjectBuilder.ConfigurePlayer();
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Standalone, ApiCompatibilityLevel.NET_Standard);
            PlayerSettings.defaultIsNativeResolution = false;
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 960;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.SetUseDefaultGraphicsAPIs(target, false);
            var graphics = target == BuildTarget.StandaloneWindows64 ? GraphicsDeviceType.Direct3D11 :
                target == BuildTarget.StandaloneOSX ? GraphicsDeviceType.Metal : GraphicsDeviceType.OpenGLCore;
            PlayerSettings.SetGraphicsAPIs(target, new[] { graphics });
            if (EditorUserBuildSettings.activeBuildTarget != target &&
                !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, target))
                throw new InvalidOperationException("Could not select " + target + ". Select it in Build Settings first.");
            if (target == BuildTarget.StandaloneOSX)
                EditorUserBuildSettings.SetPlatformSettings(BuildPipeline.GetBuildTargetName(target), "Architecture", OSArchitecture.x64ARM64.ToString());
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) throw new InvalidOperationException("No enabled scenes in Build Settings.");
            string output = Path.Combine("Builds", folder);
            Directory.CreateDirectory(output);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = scenes, target = target, locationPathName = Path.Combine(output, executable),
                options = BuildOptions.CompressWithLz4
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception(folder + " build failed: " + report.summary.result);
            Debug.Log("ESCAPE_DESKTOP_BUILD_SUCCESS " + target + " " + report.summary.totalSize);
        }
    }
}
