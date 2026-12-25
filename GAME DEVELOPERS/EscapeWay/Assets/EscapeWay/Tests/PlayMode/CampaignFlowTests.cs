using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using EscapeWay.Application;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using EscapeWay.Presentation;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace EscapeWay.Tests
{
    public sealed class CampaignFlowTests
    {
        private const string DataVariable = "ESCAPEWAY_TEST_DATA_DIR";
        private string originalDirectory, directory;

        [UnitySetUp]
        public IEnumerator IsolateSavedProfile()
        {
            originalDirectory = Environment.GetEnvironmentVariable(DataVariable);
            directory = Path.Combine(Path.GetTempPath(), "EscapeWayCampaignUI-" + Guid.NewGuid().ToString("N"));
            Environment.SetEnvironmentVariable(DataVariable, directory);
            if (GameSession.Instance != null) Object.Destroy(GameSession.Instance.gameObject);
            if (GameAudio.Instance != null) Object.Destroy(GameAudio.Instance.gameObject);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator RestoreSavedProfile()
        {
            if (GameSession.Instance != null) Object.Destroy(GameSession.Instance.gameObject);
            if (GameAudio.Instance != null) Object.Destroy(GameAudio.Instance.gameObject);
            yield return null;
            Environment.SetEnvironmentVariable(DataVariable, originalDirectory);
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }

        private static Button Button(string name) => Object.FindObjectsOfType<Button>().Single(button => button.name == name);

        private static void Press(string name)
        {
            var control = Button(name);
            Assert.That(control.interactable, Is.True, name);
            control.onClick.Invoke();
        }

        private static IEnumerator WaitUntil(Func<bool> condition)
        {
            float deadline = Time.realtimeSinceStartup + 18;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(condition(), Is.True, "Campaign screen or turn did not become ready.");
        }

        private static bool CanAct(GameSession session) =>
            session.ClockArmed && !session.Busy && !session.Paused && session.Engine.State.activePlayer == 0;

        private static bool WorldSelected(int index)
        {
            var stage = GameSession.Instance.catalog.campaign.stages.First(item => (int)item.environment == index);
            var title = GameObject.Find("WorldPlaque").transform.Find("Environment")
                .GetComponent<RTLTMPro.RTLTextMeshPro>();
            return title.OriginalText == CampaignText.Environment(stage);
        }

        [UnityTest]
        public IEnumerator WinUnlocksStageAndPurchaseSurvivesSceneReloadAndResume()
        {
            SceneManager.LoadScene("MainMenu");
            yield return WaitUntil(() => GameSession.Instance != null && GameSession.Instance.catalog != null);
            yield return null;
            var bar = GameObject.Find("PlayerBar").transform;
            string Displayed(string field) => bar.Find(field + "/Value").GetComponent<TMPro.TMP_Text>().text;
            Assert.AreEqual("1", Displayed("Level"));
            Assert.AreEqual("0", Displayed("Experience"));
            Assert.AreEqual("0", Displayed("Score"));
            Assert.AreEqual("0", Displayed("Wallet"));
            Press("Shop");
            Assert.IsFalse(Button("Product0").interactable);
            Press("Back");
            Press("StartSetup");
            Assert.IsNull(GameObject.Find("QuickStart"));
            Press("MapRight");
            yield return WaitUntil(() => WorldSelected(1));
            Assert.That(Button("ViewStages").interactable, Is.False);
            Assert.That(GameObject.Find("MapState").GetComponent<RTLTMPro.RTLTextMeshPro>().OriginalText, Does.Contain("قفل"));
            Press("Map0");
            yield return WaitUntil(() => WorldSelected(0));
            Assert.That(GameObject.Find("CampaignMaps"), Is.Not.Null);
            Press("ViewStages"); Press("Campaign");
            Assert.IsTrue(Button("Route1").interactable);
            Assert.IsFalse(Button("Route2").interactable);
            Assert.IsFalse(Button("Route10").interactable);
            Assert.That(Button("Stage2").interactable, Is.False);
            Assert.That(Object.FindObjectsOfType<Button>().Any(b => b.name == "Stage3"), Is.False);
            Press("StageTime0");
            Press("Characters");
            Press("Choice1");
            Press("Back");
            Press("Characters");
            Assert.That(Button("Choice1").transform.Find("SelectedMarker").gameObject.activeSelf, Is.True);
            Press("Start");

            var session = GameSession.Instance;
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == "Match" && CanAct(session));
            Assert.That(session.Engine.State.config.IsCampaign, Is.True);
            Assert.That(Path.GetDirectoryName(session.Saves.PathName), Is.EqualTo(directory).IgnoreCase);
            Assert.That(session.Engine.State.config.characters[0], Is.EqualTo(1));
            Assert.That(session.Engine.State.config.totalSeconds, Is.EqualTo(180));
            Assert.That(session.Engine.State.IsOpeningBombRoll, Is.True);
            var board = Object.FindObjectOfType<SoloBoardView>();
            Assert.That(board.physicalDice.Visible, Is.True);
            Press("Move");
            yield return WaitUntil(() => !session.Engine.State.IsOpeningBombRoll && CanAct(session));
            Assert.That(session.Engine.State.phase, Is.EqualTo(MatchPhase.Acting));
            Assert.That(board.physicalDice.Visible, Is.False);
            Press("Move");
            yield return null;
            Assert.That(session.Engine.State.telemetry.rolls, Is.EqualTo(2));
            var markers = board.transform.Cast<Transform>().Where(child => child.name == "TargetMarker");
            Assert.That(markers.Select(child => child.localPosition - Vector3.up * child.localPosition.y),
                Is.EquivalentTo(new[] { new Vector3(0, 0, -3), new Vector3(-1, 0, -4), new Vector3(1, 0, -4) }));
            Assert.That(session.Send(CommandKind.Move, new Cell(3, 8)).accepted, Is.False);
            session.Engine.State.players[0].position = new Cell(3, 7);
            Assert.That(session.Send(CommandKind.Move, new Cell(3, 8)).accepted, Is.True);

            yield return WaitUntil(() => Object.FindObjectOfType<ReferenceResults>() != null);
            var result = Object.FindObjectOfType<ReferenceResults>();
            var texts = result.GetComponentsInChildren<TMP_Text>();
            Assert.That(texts.Single(t => t.name == "HumanTimeLabel").text.Normalize(NormalizationForm.FormKC), Does.Contain("زمان شما"));
            Assert.That(texts.Single(t => t.name == "RobotTimeLabel").text.Normalize(NormalizationForm.FormKC), Does.Contain("زمان ربات"));
            Assert.That(texts.Single(t => t.name == "Experience").text, Is.EqualTo("+100"));
            Assert.That(texts.Single(t => t.name == "Coins").text, Is.EqualTo("+30"));
            Assert.That(session.Campaign.Profile.experience[1], Is.EqualTo(100));
            Assert.That(session.Campaign.Profile.coins, Is.EqualTo(30));
            Press("Continue");
            yield return WaitUntil(() => Object.FindObjectsOfType<Button>().Any(button => button.name == "Stage2"));
            Assert.That(Button("Stage2").interactable, Is.True);
            Press("Shop");
            yield return null;
            Press("Product0");
            Press("Accept");
            yield return null;
            Assert.That(session.Campaign.Profile.stock[0], Is.EqualTo(1));
            Press("Back");
            yield return null;
            Press("Stage2");
            Press("Characters");
            Press("Start");
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == "Match" && CanAct(session));
            Assert.That(session.Engine.State.config.progressionLevel, Is.EqualTo(2));
            Assert.That(session.Engine.State.config.characters[0], Is.EqualTo(1));
            Assert.That(session.Engine.State.config.totalSeconds, Is.EqualTo(180));
            Assert.That(session.Engine.State.players[0].stock[0], Is.EqualTo(1));

            string id = session.Engine.State.matchId;
            Press("Shop");
            var shop = GameObject.Find("CampaignShop").transform;
            Press("Product0");
            var accept = shop.Find("ModalOverlay/Dialog/Accept").GetComponent<Button>();
            accept.onClick.Invoke();
            accept.onClick.Invoke();
            Assert.AreEqual(2, session.Campaign.Profile.stock[0]);
            Assert.AreEqual(2, session.Engine.State.players[0].stock[0]);
            Assert.AreEqual(20, session.Campaign.Profile.coins);
            Assert.False(session.Paused);
            Press("Back");
            Assert.True(session.Save());

            Object.Destroy(session.gameObject);
            yield return null;
            SceneManager.LoadScene("MainMenu");
            yield return WaitUntil(() => GameSession.Instance != null && GameSession.Instance.catalog != null);
            yield return null;
            Press("StartSetup");
            Press("ViewStages"); Press("Campaign");
            Press("Resume");
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == "Match" && GameSession.Instance.ClockArmed);
            Assert.That(GameSession.Instance.Engine.State.matchId, Is.EqualTo(id));
            Assert.That(GameSession.Instance.Campaign.Profile.coins, Is.EqualTo(20));
            Assert.That(GameSession.Instance.Engine.State.players[0].stock[0], Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator PortalLandingIsImmediateAndTimeoutShowsRewards()
        {
            var store = new CampaignStore(directory);
            for (int number = 1; number < 7; number++)
            {
                var definition = CampaignRules.DefaultStage(number);
                var stage = new MatchEngine(CampaignRules.CreateMatch(definition, definition.characters[0], 240, 614,
                    store.Profile.stock, 1)).State;
                Assert.That(store.Start(stage), Is.True);
                stage.phase = MatchPhase.Finished; stage.winner = 0; stage.finishReason = "goal";
                Assert.That(store.Save(stage), Is.True);
            }
            SceneManager.LoadScene("MainMenu");
            yield return null;
            yield return WaitUntil(() => GameSession.Instance != null && GameSession.Instance.catalog != null);
            yield return null;
            Press("StartSetup"); Press("Map3");
            yield return WaitUntil(() => WorldSelected(3));
            Press("ViewStages"); Press("Campaign"); Press("Characters"); Press("Start");
            var session = GameSession.Instance;
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == "Match" && CanAct(session));
            Press("Move");
            yield return WaitUntil(() => !session.Engine.State.IsOpeningBombRoll && CanAct(session));
            var presenter = Object.FindFirstObjectByType<SoloMatchPresenter>();
            var state = session.Engine.State;
            Cell entry = CampaignRules.PortalEntrance(state), exit = CampaignRules.PortalExit(state);
            state.players[0].position = new[] { new Cell(entry.x - 1, entry.y), new Cell(entry.x + 1, entry.y),
                new Cell(entry.x, entry.y - 1), new Cell(entry.x, entry.y + 1) }
                .First(pos => pos.IsValid && pos != exit && pos != state.players[1].position && !CampaignRules.IsBlocked(state, pos));
            presenter.board.pawns[0].transform.position = SoloBoardView.Position(state.players[0].position);
            presenter.board.cameraRig.Sample(true, Vector3.zero, 0, Vector3.zero);
            presenter.Tap(presenter.board.boardCamera.WorldToScreenPoint(SoloBoardView.Position(entry)));
            Assert.IsNull(GameObject.Find("Confirm"));
            Assert.That(state.players[0].position, Is.EqualTo(exit));
            yield return WaitUntil(() => CanAct(session));
            state.players[0].secondsLeft = .01;
            yield return WaitUntil(() => Object.FindFirstObjectByType<ReferenceResults>() != null);
            var result = Object.FindFirstObjectByType<ReferenceResults>();
            Assert.That(result.transform.Find("Subtitle").GetComponent<RTLTMPro.RTLTextMeshPro>().OriginalText, Is.EqualTo("زمان شما تمام شد"));
            var texts = result.GetComponentsInChildren<TMP_Text>();
            Assert.That(texts.Single(t => t.name == "Experience").text, Is.EqualTo("+40"));
            Assert.That(texts.Single(t => t.name == "Coins").text, Is.EqualTo("+10"));
        }

        [UnityTest]
        public IEnumerator FinalStageShowsCampaignCompletion()
        {
            var store = new CampaignStore(directory);
            for (int number = 1; number < CampaignRules.StageCount; number++)
            {
                var stage = CampaignRules.DefaultStage(number);
                var engine = new MatchEngine(CampaignRules.CreateMatch(stage, stage.characters[0], 240, 123,
                    store.Profile.stock, 1));
                Assert.That(store.Start(engine.State), Is.True);
                engine.State.phase = MatchPhase.Finished;
                engine.State.winner = 0;
                engine.State.finishReason = "goal";
                Assert.That(store.Save(engine.State), Is.True);
            }

            SceneManager.LoadScene("MainMenu");
            yield return WaitUntil(() => GameSession.Instance != null && GameSession.Instance.catalog != null);
            yield return null;
            Press("StartSetup");
            Press("Map4");
            yield return WaitUntil(() => WorldSelected(4));
            Press("ViewStages"); Press("Campaign");
            Assert.That(Button("Stage10").interactable, Is.True);
            Press("Stage10");
            Press("Characters");
            Press("Start");
            var session = GameSession.Instance;
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == "Match" && CanAct(session));
            Press("Move");
            yield return WaitUntil(() => !session.Engine.State.IsOpeningBombRoll && CanAct(session));
            Assert.That(session.Engine.State.phase, Is.EqualTo(MatchPhase.Acting));
            session.Engine.State.players[0].position = new Cell(4, 3);
            Assert.That(session.Send(CommandKind.Move, new Cell(4, 4)).accepted, Is.True);

            yield return WaitUntil(() => Object.FindObjectOfType<ReferenceResults>() != null);
            Assert.That(GameObject.Find("CampaignComplete"), Is.Not.Null);
            Assert.That(session.Campaign.Profile.completed[9], Is.True);
            Assert.That(session.Campaign.Profile.lastReward.completedCampaign, Is.True);
            Assert.That(Object.FindObjectsOfType<Button>().Any(button => button.name == "Continue"), Is.False);
        }
    }
}
