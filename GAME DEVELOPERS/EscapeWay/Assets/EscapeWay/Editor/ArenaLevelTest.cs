using System;
using System.IO;
using EscapeWay.Application;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace EscapeWay.Editor
{
    [InitializeOnLoad]
    internal static class ArenaLevelTest
    {
        private const string TestDataVariable = "ESCAPEWAY_TEST_DATA_DIR";
        private const string ActiveKey = "EscapeWay.ArenaLevelTest.Active";
        private const string LevelKey = "EscapeWay.ArenaLevelTest.Level";
        private const string PreviousDirectoryKey = "EscapeWay.ArenaLevelTest.PreviousDirectory";
        private const string BootstrapScene = "Assets/EscapeWay/Scenes/Bootstrap.unity";

        static ArenaLevelTest()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        [MenuItem("Escape Way/Test Arena/01 Forest")]
        private static void Stage1() => Start(1);
        [MenuItem("Escape Way/Test Arena/02 Forest")]
        private static void Stage2() => Start(2);
        [MenuItem("Escape Way/Test Arena/03 Volcano")]
        private static void Stage3() => Start(3);
        [MenuItem("Escape Way/Test Arena/04 Volcano")]
        private static void Stage4() => Start(4);
        [MenuItem("Escape Way/Test Arena/05 Ice")]
        private static void Stage5() => Start(5);
        [MenuItem("Escape Way/Test Arena/06 Ice")]
        private static void Stage6() => Start(6);
        [MenuItem("Escape Way/Test Arena/07 Shadow")]
        private static void Stage7() => Start(7);
        [MenuItem("Escape Way/Test Arena/08 Shadow")]
        private static void Stage8() => Start(8);
        [MenuItem("Escape Way/Test Arena/09 Neon")]
        private static void Stage9() => Start(9);
        [MenuItem("Escape Way/Test Arena/10 Neon")]
        private static void Stage10() => Start(10);

        private static void Start(int level)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Arena test", "Stop Play Mode, then choose an arena.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EditorSceneManager.OpenScene(BootstrapScene);
            string project = Path.GetDirectoryName(UnityEngine.Application.dataPath);
            string testDirectory = Path.Combine(project, "Library", "EscapeWayArenaTestData");
            Directory.CreateDirectory(testDirectory);
            SessionState.SetString(PreviousDirectoryKey, Environment.GetEnvironmentVariable(TestDataVariable) ?? "");
            SessionState.SetInt(LevelKey, level);
            SessionState.SetBool(ActiveKey, true);
            Environment.SetEnvironmentVariable(TestDataVariable, testDirectory);
            EditorApplication.isPlaying = true;
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (!SessionState.GetBool(ActiveKey, false))
                return;
            if (change == PlayModeStateChange.EnteredPlayMode)
                EditorApplication.update += StartMatchWhenReady;
            if (change == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.update -= StartMatchWhenReady;
                string previous = SessionState.GetString(PreviousDirectoryKey, "");
                Environment.SetEnvironmentVariable(TestDataVariable, previous.Length == 0 ? null : previous);
                SessionState.SetBool(ActiveKey, false);
            }
        }

        private static void StartMatchWhenReady()
        {
            var session = GameSession.Instance;
            if (session == null || SceneManager.GetActiveScene().name != "MainMenu")
                return;

            EditorApplication.update -= StartMatchWhenReady;
            session.StartCampaignPreview(SessionState.GetInt(LevelKey, 1));
            SceneManager.LoadScene("Match");
        }
    }
}
