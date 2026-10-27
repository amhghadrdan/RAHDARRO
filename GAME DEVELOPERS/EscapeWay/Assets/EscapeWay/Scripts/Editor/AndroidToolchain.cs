using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace EscapeWay.Editor
{
    public static class AndroidToolchain
    {
        // Resolve each tool independently: explicit override, valid user preference,
        // tools supplied with this Editor, then the existing Linux-only tool cache.
        public static string ResolveToolPath(string requested, string configured,
            string bundled, string linuxFallback, string executable)
        {
            if (!string.IsNullOrWhiteSpace(requested))
            {
                if (!File.Exists(Path.Combine(requested, executable)))
                    throw new DirectoryNotFoundException("Android tool override is missing " + executable + ": " + requested);
                return Path.GetFullPath(requested);
            }
            foreach (string path in new[] { configured, bundled, linuxFallback })
                if (!string.IsNullOrWhiteSpace(path) && File.Exists(Path.Combine(path, executable)))
                    return Path.GetFullPath(path);
            throw new DirectoryNotFoundException("Missing Android tool " + executable +
                ". Install Android Build Support, SDK/NDK Tools and OpenJDK for this Editor in Unity Hub.");
        }

        [MenuItem("Escape Way/Tools/Configure Android tools for this computer")]
        public static void Configure()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                throw new InvalidOperationException("Install Android Build Support for Unity " +
                    UnityEngine.Application.unityVersion + " using Unity Hub.");
            // Reflection lets desktop development compile even when the optional
            // Android Editor module is not installed on this computer.
            Type settings = Type.GetType("UnityEditor.Android.AndroidExternalToolsSettings, UnityEditor.Android.Extensions")
                ?? AppDomain.CurrentDomain.GetAssemblies()
                    .Select(a => a.GetType("UnityEditor.Android.AndroidExternalToolsSettings"))
                    .FirstOrDefault(t => t != null);
            if (settings == null) throw new InvalidOperationException("Android Editor extension is unavailable. Reinstall Android Build Support in Unity Hub.");
            bool windows = UnityEngine.Application.platform == RuntimePlatform.WindowsEditor;
            string bundled = Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines", "AndroidPlayer");
            string fallback = UnityEngine.Application.platform == RuntimePlatform.LinuxEditor
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".cache", "escapeway", "tools", "android") : null;
            var sdk = Resolve(settings, "sdkRootPath", "ESCAPEWAY_ANDROID_SDK", bundled, fallback, "SDK", Path.Combine("platform-tools", windows ? "adb.exe" : "adb"));
            var ndk = Resolve(settings, "ndkRootPath", "ESCAPEWAY_ANDROID_NDK", bundled, fallback, "NDK", windows ? "ndk-build.cmd" : "ndk-build");
            var jdk = Resolve(settings, "jdkRootPath", "ESCAPEWAY_ANDROID_JDK", bundled, fallback, "OpenJDK", Path.Combine("bin", windows ? "java.exe" : "java"));
            // Validate all three before changing the user's preferences.
            settings.GetProperty("sdkRootPath").SetValue(null, sdk);
            settings.GetProperty("ndkRootPath").SetValue(null, ndk);
            settings.GetProperty("jdkRootPath").SetValue(null, jdk);
            Debug.Log("ESCAPE_ANDROID_TOOLS SDK=" + sdk + " NDK=" + ndk + " JDK=" + jdk);
        }

        private static string Resolve(Type settings, string property, string variable,
            string bundled, string fallback, string folder, string executable)
        {
            var member = settings.GetProperty(property, BindingFlags.Public | BindingFlags.Static);
            if (member == null) throw new MissingMemberException(settings.FullName, property);
            return ResolveToolPath(Environment.GetEnvironmentVariable(variable), member.GetValue(null) as string,
                Path.Combine(bundled, folder), fallback == null ? null : Path.Combine(fallback, folder), executable);
        }
    }
}
