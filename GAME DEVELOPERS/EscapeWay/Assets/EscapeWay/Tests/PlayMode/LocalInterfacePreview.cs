using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using EscapeWay.Application;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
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
        private string profileDirectory;
        private readonly string[] keys = { "character1", "character2" };
        private bool[] existed;
        private int[] values;
        [UnitySetUp] public IEnumerator IsolateProfile()
        {
            savedDirectory = Environment.GetEnvironmentVariable("ESCAPEWAY_TEST_DATA_DIR");
            profileDirectory = Path.Combine(Path.GetTempPath(), "EscapeWayInterface-" + Guid.NewGuid().ToString("N"));
            Environment.SetEnvironmentVariable("ESCAPEWAY_TEST_DATA_DIR", profileDirectory);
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
            if (Directory.Exists(profileDirectory)) Directory.Delete(profileDirectory, true);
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
        private const string ReviewDirectory = "Builds/RedesignReview";

        [UnityTest]
        public IEnumerator LiveCampaignRouteShowsTheWorldCastAndMovement()
        {
            if (UnityEngine.Application.isBatchMode) Assert.Ignore("Capturing the Game View requires editor rendering.");
            const string directory = ReviewDirectory;
            Directory.CreateDirectory(directory);
            using var view = new GameViewReview();
            yield return view.Resize(540, 960);
            SceneManager.LoadScene("Bootstrap");
            yield return new WaitForSecondsRealtime(.38f);
            yield return view.Capture(Path.Combine(directory, "Bootstrap-9x16.png"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "MainMenu");
            yield return view.Capture(Path.Combine(directory, "Home-9x16.png"));
            yield return view.Resize(540, 1200);
            yield return view.Capture(Path.Combine(directory, "Home-9x20.png"));
            Press("StartSetup");
            yield return CaptureSettled(view, "Modes-9x20");
            Press("Campaign");
            yield return CaptureSettled(view, "Environments-9x20");
            Press("MapRight");
            yield return new WaitForSecondsRealtime(.3f);
            Assert.That(GameObject.Find("MapState").GetComponent<RTLTMPro.RTLTextMeshPro>().OriginalText, Does.Contain("قفل"));
            yield return view.Capture(Path.Combine(directory, "Environment-Locked-9x20.png"));
            Press("MapLeft");
            yield return view.Resize(540, 960);
            yield return CaptureSettled(view, "Environments-9x16");
            Press("ViewStages");
            yield return CaptureSettled(view, "Stages-9x16");
            Press("Characters");
            yield return CaptureSettled(view, "CampaignCast-9x16");
            Press("Choice1");
            yield return new WaitForSecondsRealtime(.3f);
            yield return view.Capture(Path.Combine(directory, "Character-Selected-9x16.png"));
            yield return view.Resize(540, 1200);
            yield return view.Capture(Path.Combine(directory, "CampaignCast-9x20.png"));
            yield return view.Resize(1104, 720);
            yield return view.Capture(Path.Combine(directory, "CampaignCast-Wide.png"));
            Press("Start");
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "Match" && MatchReady());
            yield return view.Resize(540, 960);
            Press("Move");
            yield return WaitFor(() => MatchReady() && !GameSession.Instance.Engine.State.IsOpeningBombRoll);
            var presenter = Object.FindFirstObjectByType<SoloMatchPresenter>();
            presenter.board.cameraRig.SetZoomScale(1);
            var before = GameSession.Instance.Engine.State.players[0].position;
            var next = new Cell(before.x, before.y + 1);
            yield return view.Capture(Path.Combine(directory, "Match-9x16.png"));
            presenter.Tap(presenter.board.boardCamera.WorldToScreenPoint(SoloBoardView.Position(next)));
            yield return view.Capture(Path.Combine(directory, "Move-Preview-9x16.png"));
            Press("Confirm");
            Assert.That(GameSession.Instance.Engine.State.players[0].position, Is.EqualTo(next));
            yield return new WaitForSecondsRealtime(.40f);
            Assert.That(presenter.board.pawns[0].transform.position, Is.EqualTo(SoloBoardView.Position(next)));
            yield return view.Resize(540, 1200);
            yield return view.Capture(Path.Combine(directory, "Match-9x20.png"));
            yield return view.Resize(1280, 720);
            var items = (RectTransform)GameObject.Find("CampaignItems").transform;
            Assert.That(items.anchorMin.x, Is.GreaterThan(.80f), "Items must reflow with the wide HUD");
            var corner = presenter.board.boardCamera.WorldToScreenPoint(SoloBoardView.Position(new Cell(8, 0)));
            Assert.That(RectTransformUtility.RectangleContainsScreenPoint(items, corner), Is.False);
            yield return view.Capture(Path.Combine(directory, "Match-16x9.png"));
            yield return view.Resize(540, 1200);
            Assert.That(items.anchorMin.x, Is.EqualTo(.620f).Within(.001f));
            Press("Pause");
            yield return CaptureSettled(view, "Pause-9x20");
        }

        [UnityTest]
        public IEnumerator LiveDesktopMenusSettingsAndCompetitiveRound()
        {
            if (UnityEngine.Application.isBatchMode) Assert.Ignore("Capturing the Game View requires editor rendering.");
            Directory.CreateDirectory(ReviewDirectory);
            using var view = new GameViewReview();
            yield return view.Resize(1104, 720);
            yield return BootToMenu();
            yield return CaptureSettled(view, "Home-Wide");
            yield return ClickInGameView("Achievements");
            yield return CaptureSettled(view, "Achievements-Wide");
            yield return ClickInGameView("Cancel");
            yield return null;
            yield return ClickInGameView("Exit");
            yield return CaptureSettled(view, "ExitConfirmation-Wide");
            yield return ClickInGameView("Cancel");
            yield return null;
            yield return ClickInGameView("Settings");
            yield return CaptureSettled(view, "Settings-Wide");
            yield return view.Resize(540, 960);
            yield return CaptureSettled(view, "Settings-9x16");
            yield return ClickInGameView("Tab1");
            yield return CaptureSettled(view, "Audio-9x16");
            yield return view.Resize(540, 1200);
            yield return CaptureSettled(view, "Audio-9x20");
            yield return ClickInGameView("Tab2");
            yield return CaptureSettled(view, "Controls-9x20");
            yield return ClickInGameView("CloseSettings");
            yield return null;
            yield return ClickInGameView("Shop");
            yield return CaptureSettled(view, "Shop-9x20");
            yield return view.Resize(540, 960);
            yield return CaptureSettled(view, "Shop-9x16");
            yield return ClickInGameView("Back");
            yield return null;
            yield return ClickInGameView("StartSetup");
            yield return CaptureSettled(view, "Modes-9x16");
            yield return view.Resize(1104, 720);
            yield return CaptureSettled(view, "Modes-Wide");
            yield return ClickInGameView("Competitive");
            yield return CaptureSettled(view, "DuelCast-Wide");
            yield return ClickInGameView("CharactersNext");
            yield return CaptureSettled(view, "RobotCast-Wide");
            yield return ClickInGameView("CharactersNext");
            yield return CaptureSettled(view, "Configuration-Wide");
            yield return ClickInGameView("Time");
            yield return ClickInGameView("StartingPlayer");
            yield return ClickInGameView("StartMatch");
            yield return new WaitForSecondsRealtime(.11f);
            if (Object.FindFirstObjectByType<MatchLoading>() != null)
                yield return view.Capture(Path.Combine(ReviewDirectory, "Loading-Wide.png"));
            yield return WaitFor(MatchReady);
            var session = GameSession.Instance;
            Assert.That(session.Engine.State.config.mode, Is.EqualTo(MatchMode.Competitive));
            Assert.That(Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Any(b => b.name == "Bomb"), Is.False);
            yield return CaptureSettled(view, "Competitive-Wide");
            yield return ClickInGameView("CameraAngle");
            yield return CaptureSettled(view, "Competitive-45-Wide");
            yield return view.Resize(540, 1200);
            yield return CaptureSettled(view, "Competitive-45-9x20");
            var presenter = Object.FindFirstObjectByType<SoloMatchPresenter>();
            var board = presenter.board;
            board.cameraRig.SetZoomScale(1);
            var state = session.Engine.State;
            var target = BoardRules.GoalPath(state, 0, false)[0];
            presenter.Tap(board.boardCamera.WorldToScreenPoint(SoloBoardView.Position(target)));
            yield return null;
            yield return ClickInGameView("Cancel");
            yield return null;
            Assert.That(GameObject.Find("EquipmentPreview"), Is.Null);
            presenter.Tap(board.boardCamera.WorldToScreenPoint(SoloBoardView.Position(target)));
            yield return null;
            yield return ClickInGameView("Confirm");
            yield return WaitFor(MatchReady);
            Assert.That(state.players[0].position, Is.EqualTo(target));
            yield return ClickInGameView("Wall");
            var anchor = Enumerable.Range(0, 64).Select(id => new Cell(id % 8, id / 8))
                .First(cell => session.Engine.CanPlace(cell.x, cell.y, WallOrientation.Horizontal) == "");
            var intersection = new Vector3(anchor.x - 3.5f, .16f, anchor.y - 3.5f);
            presenter.Tap(board.boardCamera.WorldToScreenPoint(intersection));
            yield return CaptureSettled(view, "Wall-Preview-9x20");
            Assert.That(GameObject.Find("EquipmentPreview"), Is.Not.Null);
            yield return ClickInGameView("Rotate");
            yield return CaptureSettled(view, "Wall-Rotated-9x20");
            yield return ClickInGameView("Cancel");
            yield return ClickInGameView("Pause");
            yield return CaptureSettled(view, "Competitive-Pause-9x20");
            yield return ClickInGameView("Cancel");
            yield return CaptureSettled(view, "SavedMatch-Confirmation-9x20");
            yield return ClickInGameView("Accept");
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "MainMenu");
            yield return ClickInGameView("ResumeMatch");
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "Match" && session.Paused);
            Assert.That(session.Engine.State.players[0].position, Is.EqualTo(target));
        }

        [UnityTest]
        public IEnumerator CompleteCampaignMatchWithBoardInputAndReturnFromResult()
        {
            if (UnityEngine.Application.isBatchMode) Assert.Ignore("Capturing the Game View requires editor rendering.");
            Directory.CreateDirectory(ReviewDirectory);
            using var view = new GameViewReview();
            yield return view.Resize(540, 960);
            yield return BootToMenu();
            yield return ClickInGameView("StartSetup");
            yield return null;
            yield return ClickInGameView("Campaign");
            yield return null;
            yield return ClickInGameView("ViewStages");
            yield return null;
            yield return ClickInGameView("Characters");
            yield return null;
            yield return ClickInGameView("Start");
            yield return WaitFor(MatchReady);
            yield return ClickInGameView("Move");
            yield return WaitFor(() => MatchReady() && !GameSession.Instance.Engine.State.IsOpeningBombRoll);
            var state = GameSession.Instance.Engine.State;
            var presenter = Object.FindFirstObjectByType<SoloMatchPresenter>();
            presenter.board.cameraRig.SetZoomScale(1);
            int moves = 0;
            while (state.phase != MatchPhase.Finished)
            {
                var pawn = state.players[0];
                var path = BoardRules.GoalPath(state, 0, false);
                var engine = GameSession.Instance.Engine;
                var choices = CampaignRules.LegalMoves(state).OrderBy(cell => pawn.recentPositions.Count(previous => previous == cell)).ToArray();
                if (choices.Length == 0) yield return ClickInGameView("CampaignPass");
                else
                {
                    var target = path != null && path.Count > 0 && choices.Contains(path[0]) ? path[0] : choices[0];
                    Assert.That(engine.CanMove, Is.True);
                    presenter.Tap(presenter.board.boardCamera.WorldToScreenPoint(SoloBoardView.Position(target)));
                    yield return null;
                    yield return ClickInGameView("Confirm");
                    if (++moves == 1) yield return CaptureMotion(view, "03-Move", .64f);
                }
                yield return WaitFor(() => state.phase == MatchPhase.Finished || MatchReady());
            }
            Assert.That(moves, Is.GreaterThan(2));
            yield return WaitFor(() => Object.FindFirstObjectByType<ReferenceResults>() != null);
            yield return CaptureSettled(view, "CampaignResult-9x16");
            yield return view.Resize(540, 1200);
            yield return CaptureSettled(view, "CampaignResult-9x20");
            yield return view.Resize(1104, 720);
            yield return CaptureSettled(view, "CampaignResult-Wide");
            string action = state.winner == 0 ? "Continue" : "Cancel";
            yield return ClickInGameView(action);
            yield return WaitFor(() => GameObject.Find("CampaignStages") != null);
            Assert.That(GameSession.Instance.Campaign.Profile.lastReward.matchId, Is.EqualTo(state.matchId));
        }

        [UnityTest]
        public IEnumerator FiveWorldsTenStagesAndAnActualPortalItemInTheGameView()
        {
            if (UnityEngine.Application.isBatchMode) Assert.Ignore("Capturing the Game View requires editor rendering.");
            Directory.CreateDirectory(ReviewDirectory);
            var progress = new CampaignStore(profileDirectory);
            for (int i = 1; i < CampaignRules.StageCount; i++)
            {
                var stage = CampaignRules.DefaultStage(i);
                var completed = new MatchEngine(CampaignRules.CreateMatch(stage, stage.characters[0], 240, 714, progress.Profile.stock, 1)).State;
                Assert.That(progress.Start(completed), Is.True);
                completed.phase = MatchPhase.Finished;
                completed.winner = 0;
                completed.finishReason = "goal";
                Assert.That(progress.Save(completed), Is.True);
            }

            using var view = new GameViewReview();
            yield return view.Resize(540, 960);
            yield return BootToMenu();
            yield return ClickInGameView("Shop");
            yield return CaptureSettled(view, "Shop-Stocked-9x16");
            int balance = GameSession.Instance.Campaign.Profile.coins;
            yield return ClickInGameView("ShopItems");
            yield return ClickInGameView("Product" + (int)CampaignItem.Portal);
            yield return CaptureSettled(view, "Purchase-Confirm-9x16");
            yield return ClickInGameView("Accept");
            yield return null;
            Assert.That(GameSession.Instance.Campaign.Profile.coins, Is.EqualTo(balance - CampaignRules.Price((int)CampaignItem.Portal)));
            yield return ClickInGameView("Back");
            yield return null;
            yield return ClickInGameView("StartSetup");
            yield return null;
            yield return ClickInGameView("Campaign");
            yield return CaptureSettled(view, "Environment-Neon-9x16");
            Swipe("SwipeWorlds", -1);
            yield return CaptureMotion(view, "01-Environment", .65f);

            for (int world = 0; world < 5; world++)
            {
                yield return ClickInGameView("Map" + world);
                yield return CaptureSettled(view, $"World-{world + 1}-9x16");
                yield return ClickInGameView("ViewStages");
                yield return null;
                for (int entry = 1; entry <= 2; entry++)
                {
                    int number = world * 2 + entry;
                    yield return ClickInGameView("Stage" + number);
                    yield return null;
                    var stage = GameSession.Instance.catalog.campaign.Stage(number);
                    var details = GameObject.Find("Details").GetComponent<RTLTMPro.RTLTextMeshPro>();
                    var durability = GameObject.Find("WallHealth").GetComponent<RTLTMPro.RTLTextMeshPro>();
                    Assert.That(durability.OriginalText, Does.Contain(stage.wallHealth.ToString()));
                    Assert.That(details.OriginalText, Does.Contain(CampaignText.Goal(stage)));
                }
                yield return CaptureSettled(view, $"StagePair-{world + 1}-9x16");
                yield return ClickInGameView("Back");
                yield return null;
            }
            yield return ClickInGameView("Map3");
            var shadowStage = GameSession.Instance.catalog.campaign.Stage(7);
            yield return WaitFor(() => GameObject.Find("WorldPlaque").transform.Find("Environment")
                .GetComponent<RTLTMPro.RTLTextMeshPro>().OriginalText == CampaignText.Environment(shadowStage));
            yield return ClickInGameView("ViewStages");
            yield return null;
            yield return ClickInGameView("Stage7");
            yield return null;
            yield return ClickInGameView("Characters");
            yield return CaptureSettled(view, "ShadowCast-9x16");
            Swipe("SwipeStage", -1);
            yield return CaptureMotion(view, "02-Character", .68f);
            yield return ClickInGameView("Back");
            yield return null;
            Assert.That(GameObject.Find("WallHealth").GetComponent<RTLTMPro.RTLTextMeshPro>().OriginalText,
                Does.Contain(GameSession.Instance.catalog.campaign.Stage(7).wallHealth.ToString()));
            yield return ClickInGameView("Characters");
            yield return null;
            yield return ClickInGameView("Start");
            yield return WaitFor(MatchReady);
            var session = GameSession.Instance;
            var state = session.Engine.State;
            Assert.That(state.config.campaign.number, Is.EqualTo(7));
            yield return ClickInGameView("Move");
            yield return WaitFor(() => MatchReady() && !state.IsOpeningBombRoll);
            var presenter = Object.FindFirstObjectByType<SoloMatchPresenter>();
            var board = presenter.board;
            board.cameraRig.SetZoomScale(1);
            yield return ClickInGameView("CampaignItems");
            yield return CaptureSettled(view, "ItemPicker-9x16");
            yield return ClickInGameView("Portal");
            var from = state.players[0].position;
            var cells = Enumerable.Range(0, 81).Select(i => new Cell(i % 9, i / 9))
                .OrderByDescending(cell => Math.Abs(cell.x - from.x) + Math.Abs(cell.y - from.y));
            var landing = cells.First(cell => session.Engine.CanUseItem(CampaignItem.Portal, cell, -1) == "");
            presenter.Tap(board.boardCamera.WorldToScreenPoint(SoloBoardView.Position(landing)));
            yield return CaptureSettled(view, "PortalTarget-9x16");
            yield return ClickInGameView("Confirm");
            yield return CaptureMotion(view, "04-Portal", .79f);
            Assert.That(state.players[0].position, Is.EqualTo(landing));
            Assert.That(board.pawns[0].transform.position, Is.EqualTo(SoloBoardView.Position(landing)));
        }

        private static IEnumerator CaptureSettled(GameViewReview view, string name)
        {
            yield return new WaitForSecondsRealtime(.29f);
            yield return view.Capture(Path.Combine(ReviewDirectory, name + ".png"));
        }

        private static IEnumerator BootToMenu()
        {
            SceneManager.LoadScene("Bootstrap");
            yield return null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "MainMenu" && GameObject.Find("HomeLive") != null);
        }

        private static IEnumerator ClickInGameView(string name)
        {
            yield return WaitFor(() =>
            {
                var match = Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                    .FirstOrDefault(button => button.name == name);
                return match != null && match.targetGraphic.depth >= 0;
            });
            Press(name);
        }

        private static IEnumerator CaptureMotion(GameViewReview view, string clip, float length)
        {
            string folder = Path.Combine(ReviewDirectory, "Frames", clip);
            Directory.CreateDirectory(folder);
            float start = Time.realtimeSinceStartup;
            int index = 0;
            var times = new List<string>();
            do
            {
                times.Add((Time.realtimeSinceStartup - start).ToString("F4", System.Globalization.CultureInfo.InvariantCulture));
                yield return view.Capture(Path.Combine(folder, $"{index++:000}.png"));
            } while (Time.realtimeSinceStartup - start < length && index < 36);
            File.WriteAllLines(Path.Combine(folder, "time.txt"), times);
        }

        private static void Swipe(string name, int direction)
        {
            Canvas.ForceUpdateCanvases();
            var surface = (RectTransform)GameObject.Find(name).transform;
            var start = RectTransformUtility.WorldToScreenPoint(null, surface.TransformPoint(surface.rect.center));
            var ev = new PointerEventData(EventSystem.current)
            {
                position = start, pressPosition = start, button = PointerEventData.InputButton.Left
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(ev, hits);
            Assert.That(hits, Is.Not.Empty);
            var receiver = ExecuteEvents.GetEventHandler<IDragHandler>(hits[0].gameObject);
            Assert.That(receiver, Is.SameAs(surface.gameObject));
            ExecuteEvents.Execute(receiver, ev, ExecuteEvents.beginDragHandler);
            ev.position += Vector2.right * direction * Screen.width * .20f;
            ExecuteEvents.Execute(receiver, ev, ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(receiver, ev, ExecuteEvents.endDragHandler);
        }

        private static bool MatchReady() => GameSession.Instance.ClockArmed && !GameSession.Instance.Busy &&
            GameSession.Instance.Engine.State.activePlayer == 0;

        private static IEnumerator WaitFor(Func<bool> ready)
        {
            float deadline = Time.realtimeSinceStartup + 24;
            while (!ready() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(ready(), Is.True);
            yield return new WaitForEndOfFrame();
        }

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
            Canvas.ForceUpdateCanvases();
            var startRect = (RectTransform)menu.startButton.transform;
            Assert.That(HitButton(startRect, startRect.rect.min + Vector2.one * 3), Is.Null);
            Assert.That(HitButton(startRect, startRect.rect.center), Is.SameAs(menu.startButton));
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
