using System;
using System.IO;
using EscapeWay.Application;
using EscapeWay.Domain;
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

        [MenuItem("Escape Way/Test Arena/01-02 Forest")]
        private static void Forest() => Start(1);
        [MenuItem("Escape Way/Test Arena/03-04 Volcano")]
        private static void Volcano() => Start(3);
        [MenuItem("Escape Way/Test Arena/05-06 Ice")]
        private static void Ice() => Start(5);
        [MenuItem("Escape Way/Test Arena/07-08 Shadow")]
        private static void Shadow() => Start(7);
        [MenuItem("Escape Way/Test Arena/09-10 Neon")]
        private static void Neon() => Start(9);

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
            var config = session.catalog.balance.CreateConfig(MatchMode.Competitive);
            config.solo = true;
            config.progressionLevel = SessionState.GetInt(LevelKey, 1);
            session.NewMatch(config);
            SceneManager.LoadScene("Match");
        }
    }
}
