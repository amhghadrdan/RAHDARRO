using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EscapeWay.Editor
{
    public static class AndroidProbe
    {
        public static void Build()
        {
            PlayerSettings.companyName = "Beyond"; PlayerSettings.productName = "Escape Way";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.beyond.escapeway.probe");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            string tools = System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile), ".cache/escapeway/tools/android");
            UnityEditor.Android.AndroidExternalToolsSettings.jdkRootPath = tools + "/OpenJDK";
            UnityEditor.Android.AndroidExternalToolsSettings.sdkRootPath = tools + "/SDK";
            UnityEditor.Android.AndroidExternalToolsSettings.ndkRootPath = tools + "/NDK";
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("PortraitCamera").AddComponent<Camera>();
            camera.backgroundColor = new Color(.02f, .08f, .14f); camera.clearFlags = CameraClearFlags.SolidColor;
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube); cube.transform.position = new Vector3(0, 0, 5);
            cube.transform.rotation = Quaternion.Euler(30, 45, 0);
            cube.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Unlit/Color")) { color = Color.cyan };
            EditorSceneManager.SaveScene(scene, "Assets/EscapeWay/Scenes/AndroidProbe.unity");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/EscapeWay/Scenes/AndroidProbe.unity" },
                target = BuildTarget.Android, locationPathName = "Builds/AndroidProbe.apk", options = BuildOptions.Development });
            if (report.summary.result != BuildResult.Succeeded) throw new System.Exception("Android probe failed: " + report.summary.result);
            Debug.Log("ESCAPE_ANDROID_PROBE_SUCCESS");
        }
    }
}
