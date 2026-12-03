using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using EscapeWay.Application;
using EscapeWay.Domain;
using EscapeWay.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace EscapeWay.Tests
{
    public class LocalInterfacePreview
    {
        private string savedDirectory;
        private readonly string[] keys = { "character1", "character2" };
        private bool[] existed;
        private int[] values;
        [UnitySetUp] public IEnumerator IsolateProfile()
        {
            savedDirectory = Environment.GetEnvironmentVariable("ESCAPEWAY_TEST_DATA_DIR");
            Environment.SetEnvironmentVariable("ESCAPEWAY_TEST_DATA_DIR", Path.Combine(Path.GetTempPath(), "EscapeWayInterface-" + Guid.NewGuid().ToString("N")));
            existed = keys.Select(PlayerPrefs.HasKey).ToArray();
            values = keys.Select(key => PlayerPrefs.GetInt(key)).ToArray();
            if (GameSession.Instance != null) Object.Destroy(GameSession.Instance.gameObject);
            if (GameAudio.Instance != null) Object.Destroy(GameAudio.Instance.gameObject);
            yield return null;
        }
        [UnityTearDown] public IEnumerator RestoreProfile()
        {
            if (GameSession.Instance != null) Object.Destroy(GameSession.Instance.gameObject);
            if (GameAudio.Instance != null) Object.Destroy(GameAudio.Instance.gameObject);
            yield return null;
            Environment.SetEnvironmentVariable("ESCAPEWAY_TEST_DATA_DIR", savedDirectory);
            for (int i = 0; i < keys.Length; i++)
                if (existed[i]) PlayerPrefs.SetInt(keys[i], values[i]); else PlayerPrefs.DeleteKey(keys[i]);
            PlayerPrefs.Save();
        }
        static void Press(string name)
        {
            var button = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b => b.name == name);
            Assert.That(button.interactable, Is.True, name);
            Canvas.ForceUpdateCanvases();
            var rect = (RectTransform)button.transform;
            var click = new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)),
                button = PointerEventData.InputButton.Left
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(click, hits);
            Assert.That(hits, Is.Not.Empty,
                $"{name} at {click.position} in {Screen.width}×{Screen.height}. Graphic depth {button.targetGraphic.depth}.");
            Assert.That(hits[0].gameObject.GetComponentInParent<Button>(), Is.SameAs(button), name);
            ExecuteEvents.Execute(button.gameObject, click, ExecuteEvents.pointerClickHandler);
        }
        static void Shot(string name)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            Directory.CreateDirectory("Library/InterfaceReview");
            var capture = typeof(DesktopSmokeTests).GetMethod("Capture", BindingFlags.Static | BindingFlags.NonPublic);
            foreach (int height in new[] { 960, 1200 })
                capture.Invoke(null, new object[] { Path.GetFullPath($"Library/InterfaceReview/{name}-{height}.png"), height });
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator PortalsAndModeCardsRenderInTheGameViewAndRespondToTheirShape()
        {
            if (UnityEngine.Application.isBatchMode) Assert.Ignore("Capturing the Game View requires editor rendering.");
            SceneManager.LoadScene("Bootstrap");
            yield return null;
            float deadline = Time.realtimeSinceStartup + 15;
            while (Object.FindFirstObjectByType<MenuPresenter>() == null && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return null;
            var menu = Object.FindFirstObjectByType<MenuPresenter>();
            Assert.That(menu, Is.Not.Null);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainMenu"));
            using var gameView = new GameViewReview();
            yield return gameView.Resize(540, 960);
            Press("StartSetup");
            yield return null;

            var arcade = menu.arcadeButton;
            var rect = (RectTransform)arcade.transform;
            var title = menu.pages[1].transform.Find("HeadingPlate/Heading").GetComponent<RectTransform>();
            string directory = "Builds/ModeSelectionReview";
            Directory.CreateDirectory(directory);
            CheckModeHitTargets(arcade, rect, title);
            yield return gameView.Capture(Path.Combine(directory, "ModeSelection-9x16.png"));
            yield return gameView.Resize(540, 1200);
            CheckModeHitTargets(arcade, rect, title);
            yield return gameView.Capture(Path.Combine(directory, "ModeSelection-9x20.png"));
            yield return gameView.Resize(540, 960);

            var pointer = new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)),
                button = PointerEventData.InputButton.Left
            };
            ExecuteEvents.Execute(arcade.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            yield return new WaitForSecondsRealtime(.10f);
            yield return gameView.Capture(Path.Combine(directory, "ModeSelection-Pressed.png"));
            ExecuteEvents.Execute(arcade.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            Press("Arcade");
            Assert.That(menu.pages[2].activeSelf, Is.True);
            yield return null;
            yield return gameView.Capture(Path.Combine(directory, "ModeSelection-Entry.png"));
            Press("Back");
            Assert.That(menu.pages[1].activeSelf, Is.True);
            yield return new WaitForEndOfFrame();
            Press("Back");
            Assert.That(menu.pages[0].activeSelf, Is.True);
            yield return null;
            yield return gameView.Capture(Path.Combine(directory, "ModeSelection-Back.png"));

            Press("StartSetup");
            yield return new WaitForEndOfFrame();
            Press("QuickStart");
            Assert.That(Object.FindFirstObjectByType<MatchLoading>(), Is.Not.Null);
            var config = GameSession.Instance.Engine.State.config;
            Assert.That(config.mode, Is.EqualTo(MatchMode.Arcade));
            Assert.That(config.firstPlayer, Is.Zero);
            Assert.That(config.totalSeconds, Is.EqualTo(menu.catalog.balance.secondsPerPlayer * 2));
            yield return null;
        }

        private static void CheckModeHitTargets(Button arcade, RectTransform rect, RectTransform title)
        {
            Canvas.ForceUpdateCanvases();
            Assert.That(HitButton(title, title.rect.center), Is.Null);
            Assert.That(HitButton(rect, rect.rect.min + Vector2.one * 3), Is.Null);
            Assert.That(HitButton(rect, rect.rect.center), Is.SameAs(arcade));
        }

        private static Button HitButton(RectTransform rect, Vector2 localPoint)
        {
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(localPoint)),
                button = PointerEventData.InputButton.Left
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            return hits.Count == 0 ? null : hits[0].gameObject.GetComponentInParent<Button>();
        }

        private sealed class GameViewReview : IDisposable
        {
            private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            private readonly EditorWindow view;
            private readonly PropertyInfo sizeIndex;
            private readonly object group;
            private readonly Type gameViewSize;
            private readonly object fixedResolution;
            private readonly int original;
            private readonly Dictionary<Vector2Int, int> indices = new Dictionary<Vector2Int, int>();
            private readonly List<int> added = new List<int>();
            private Vector2Int expected;

            public GameViewReview()
            {
                var editor = typeof(EditorWindow).Assembly;
                var viewType = editor.GetType("UnityEditor.GameView", true);
                view = EditorWindow.GetWindow(viewType);
                view.Focus();
                sizeIndex = viewType.GetProperty("selectedSizeIndex", Members);
                original = (int)sizeIndex.GetValue(view);
                var sizes = editor.GetType("UnityEditor.GameViewSizes", true);
                var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizes);
                var instance = singleton.GetProperty("instance", BindingFlags.Public | BindingFlags.Static).GetValue(null);
                group = sizes.GetProperty("currentGroup", Members).GetValue(instance);
                gameViewSize = editor.GetType("UnityEditor.GameViewSize", true);
                fixedResolution = Enum.Parse(editor.GetType("UnityEditor.GameViewSizeType", true), "FixedResolution");
            }

            public IEnumerator Resize(int width, int height)
            {
                expected = new Vector2Int(width, height);
                if (!indices.TryGetValue(expected, out int index))
                {
                    var type = group.GetType();
                    index = (int)type.GetMethod("GetTotalCount", Members).Invoke(group, null);
                    added.Add(index);
                    var size = Activator.CreateInstance(gameViewSize, Members, null,
                        new[] { fixedResolution, (object)width, height, "Mode selection review" }, null);
                    type.GetMethod("AddCustomSize", Members).Invoke(group, new[] { size });
                    indices.Add(expected, index);
                }
                sizeIndex.SetValue(view, index);
                view.Repaint();
                float deadline = Time.realtimeSinceStartup + 8;
                while ((Screen.width != width || Screen.height != height) && Time.realtimeSinceStartup < deadline)
                {
                    EditorApplication.QueuePlayerLoopUpdate();
                    view.Repaint();
                    yield return null;
                }
                Assert.That(new Vector2Int(Screen.width, Screen.height), Is.EqualTo(expected), "Game View resolution");
                yield return null;
            }

            public IEnumerator Capture(string path)
            {
                Canvas.ForceUpdateCanvases();
                yield return new WaitForEndOfFrame();
                var image = ScreenCapture.CaptureScreenshotAsTexture();
                Assert.That(image, Is.Not.Null);
                try
                {
                    Assert.That(new Vector2Int(image.width, image.height), Is.EqualTo(expected));
                    Assert.That(image.GetPixels32().Select(pixel => (pixel.r << 16) | (pixel.g << 8) | pixel.b)
                        .Distinct().Take(32).Count(), Is.GreaterThan(16));
                    File.WriteAllBytes(path, image.EncodeToPNG());
                }
                finally { Object.Destroy(image); }
            }

            public void Dispose()
            {
                sizeIndex.SetValue(view, original);
                for (int i = added.Count - 1; i >= 0; i--)
                    group.GetType().GetMethod("RemoveCustomSize", Members).Invoke(group, new object[] { added[i] });
                view.Repaint();
            }
        }
#endif
        [UnityTest] public IEnumerator CheckScreens()
        {
            SceneManager.LoadScene("Bootstrap");
            yield return null;
            yield return null;
            Shot("Title");
            float menuDeadline = Time.realtimeSinceStartup + 15;
            while (Object.FindFirstObjectByType<MenuPresenter>() == null && Time.realtimeSinceStartup < menuDeadline) yield return null;
            yield return null;
            var m = Object.FindFirstObjectByType<MenuPresenter>();
            Assert.That(m, Is.Not.Null);
            var catalog = m.catalog;
            Shot("Home");
            Press("Guide");yield return null;Shot("Rules");Press("Close");yield return null;
            Press("Shop");yield return null;Shot("Shop");Press("Back");yield return null;
            Press("Stats");yield return null;Press("Accept");yield return null;Shot("Credits");Press("Close");yield return null;
            Press("Settings");yield return null;Shot("General");Press("Tab1");yield return null;Shot("Audio");Press("Tab2");yield return null;Shot("Controls");Press("CloseSettings");yield return null;
            Press("StartSetup");yield return null;Shot("Mode");Press("Campaign");yield return null;Shot("Maps");Press("Back");yield return null;
            Press("Competitive");yield return null;Shot("Characters");
            Press("Character2");yield return null;Shot("CharacterSelected");
            Press("CharactersNext");yield return null;Shot("Opponent");
            Press("CharactersNext");yield return null;Shot("Setup");
            Press("Time");yield return null;Shot("SetupChanged");
            Press("TimeChoice0");Press("StartingPlayer");
            for(int i=0;i<5;i++){
                var state=new MatchEngine(new MatchConfig{scoringVersion=1,progressionLevel=1}).State;state.phase=MatchPhase.Finished;state.winner=i==4?0:1;state.config.characters[0]=i%4;
                var result=ReferenceResults.Open(m.transform,catalog,state,null,null,125);yield return null;
                Shot(i==4?"Win":"Defeat"+i);Object.Destroy(result.gameObject);yield return null;
            }
            Press("StartMatch");
            Assert.That(Object.FindFirstObjectByType<MatchLoading>(), Is.Not.Null);
            yield return null;
            Shot("Loading");
            float deadline = Time.realtimeSinceStartup + 20;
            while (Object.FindFirstObjectByType<SoloMatchPresenter>() == null && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Match"));
            Assert.That(Object.FindFirstObjectByType<SoloMatchPresenter>(), Is.Not.Null);
            yield return new WaitForSecondsRealtime(1);
            Press("Pause");yield return null;Shot("Pause");Press("Accept");yield return null;
            Assert.False(GameSession.Instance.Paused);
        }
    }
}
