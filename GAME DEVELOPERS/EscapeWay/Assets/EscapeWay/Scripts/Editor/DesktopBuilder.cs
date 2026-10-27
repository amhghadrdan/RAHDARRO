using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace EscapeWay.Editor
{
    public static class DesktopBuilder
    {
        [MenuItem("Escape Way/Desktop/Build Windows 64-bit")]
        public static void BuildWindows64() => Build(BuildTarget.StandaloneWindows64, "Windows", "EscapeWay.exe");

        [MenuItem("Escape Way/Desktop/Build Linux 64-bit")]
        public static void BuildLinux64() => Build(BuildTarget.StandaloneLinux64, "Linux", "EscapeWay.x86_64");

        private static void Build(BuildTarget target, string folder, string executable)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
                throw new InvalidOperationException("Install " + folder + " Build Support (Mono) for this Editor in Unity Hub.");
            ProjectBuilder.ConfigurePlayer();
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetApiCompatibilityLevel(BuildTargetGroup.Standalone, ApiCompatibilityLevel.NET_Standard_2_0);
            PlayerSettings.defaultIsNativeResolution = false;
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 960;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.SetUseDefaultGraphicsAPIs(target, false);
            PlayerSettings.SetGraphicsAPIs(target, new[] { target == BuildTarget.StandaloneWindows64
                ? GraphicsDeviceType.Direct3D11 : GraphicsDeviceType.OpenGLCore });
            if (EditorUserBuildSettings.activeBuildTarget != target &&
                !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, target))
                throw new InvalidOperationException("Could not select " + target + ". Select it in Build Settings first.");
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) throw new InvalidOperationException("No enabled scenes in Build Settings.");
            string output = Path.Combine("Builds", folder);
            Directory.CreateDirectory(output);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = scenes, target = target, locationPathName = Path.Combine(output, executable),
                options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception(folder + " build failed: " + report.summary.result);
            File.WriteAllText(Path.Combine(output, "build-summary.txt"), "Target: " + target +
                "\nResult: " + report.summary.result + "\nBytes: " + report.summary.totalSize +
                "\nTime: " + report.summary.totalTime + "\n");
            Debug.Log("ESCAPE_DESKTOP_BUILD_SUCCESS " + target + " " + report.summary.totalSize);
        }
    }
}
