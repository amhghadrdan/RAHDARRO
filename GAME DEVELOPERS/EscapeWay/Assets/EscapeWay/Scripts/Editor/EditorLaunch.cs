using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using EscapeWay.Infrastructure;

namespace EscapeWay.Editor
{
    public static class EditorLaunch
    {
        public const string Bootstrap = "Assets/EscapeWay/Scenes/Bootstrap.unity";

        public static void Open()
        {
            EditorSceneManager.OpenScene("Assets/EscapeWay/Scenes/MainMenu.unity");
            Debug.Log("ESCAPE_PROJECT_OPEN " + Path.GetFullPath("."));
        }

        [MenuItem("Escape Way/Play Game", false, 1)]
        public static void Play()
        {
            if (!UnityEngine.Application.isBatchMode &&
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            PlayModeWindow.GetRenderingResolution(out uint width, out uint height);
            if (width >= height) PlayModeWindow.SetCustomRenderingResolution(540, 960, "Escape Way");
            PlayModeWindow.SetPlayModeFocused(true);
            EditorSceneManager.OpenScene(Bootstrap);
            EditorApplication.isPlaying = true;
        }

        public static void ValidateProject()
        {
            if (!File.Exists(Bootstrap)) throw new FileNotFoundException("Bootstrap scene is missing.");
            var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/EscapeWay/Settings/GameCatalog.asset");
            if (catalog == null || catalog.font == null || catalog.visuals == null)
                throw new InvalidOperationException("Game catalog or runtime art/font references are missing.");
            Debug.Log("ESCAPE_PROJECT_CHECK_SUCCESS " + UnityEngine.Application.platform + " " + UnityEngine.Application.unityVersion);
        }

        public static void ValidateAndroid()
        {
            ValidateProject();
            AndroidToolchain.Configure();
            Debug.Log("ESCAPE_ANDROID_CHECK_SUCCESS");
        }
    }
}
