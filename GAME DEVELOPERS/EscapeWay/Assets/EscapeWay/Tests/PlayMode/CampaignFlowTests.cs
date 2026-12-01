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

        [UnityTest]
        public IEnumerator WinUnlocksStageAndPurchaseSurvivesSceneReloadAndResume()
        {
            SceneManager.LoadScene("MainMenu");
            yield return WaitUntil(() => GameSession.Instance != null && GameSession.Instance.catalog != null);
            yield return null;
            Press("StartSetup");
            Press("Campaign");
            Press("Map0");
            Assert.That(Button("Stage2").interactable, Is.False);
            Press("Characters");
            Press("Choice1");
            Press("Start");

            var session = GameSession.Instance;
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == "Match" && CanAct(session));
            Assert.That(session.Engine.State.config.IsCampaign, Is.True);
            Assert.That(session.Engine.State.config.characters[0], Is.EqualTo(1));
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
            Press("Accept");
            yield return WaitUntil(() => Object.FindObjectsOfType<Button>().Any(button => button.name == "Continue"));
            var result = GameObject.Find("CampaignResult(Clone)").transform.Find("Details").GetComponent<TMP_Text>();
            Assert.That(result.text.Normalize(NormalizationForm.FormKC), Does.Contain("زمان شما").And.Contain("زمان ربات"));
            Assert.That(session.Campaign.Profile.experience[1], Is.EqualTo(100));
            Assert.That(session.Campaign.Profile.coins, Is.EqualTo(30));
            Press("Continue");
            yield return WaitUntil(() => Object.FindObjectsOfType<Button>().Any(button => button.name == "Map0"));
            Press("Map0");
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
            Assert.That(session.Engine.State.players[0].stock[0], Is.EqualTo(1));

            string id = session.Engine.State.matchId;
            session.Save(false);
            Object.Destroy(session.gameObject);
            yield return null;
            SceneManager.LoadScene("MainMenu");
            yield return WaitUntil(() => GameSession.Instance != null && GameSession.Instance.catalog != null);
            yield return null;
            Press("StartSetup");
            Press("Campaign");
            Press("Map0");
            Press("Resume");
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == "Match" && GameSession.Instance.Paused);
            Assert.That(GameSession.Instance.Engine.State.matchId, Is.EqualTo(id));
            Assert.That(GameSession.Instance.Campaign.Profile.coins, Is.EqualTo(25));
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
            Press("Campaign");
            Press("Map4");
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
            Press("Accept");
            yield return WaitUntil(() => Object.FindObjectsOfType<Transform>().Any(item => item.name == "CampaignResult(Clone)"));
            Assert.That(session.Campaign.Profile.completed[9], Is.True);
            Assert.That(session.Campaign.Profile.lastReward.completedCampaign, Is.True);
            Assert.That(Object.FindObjectsOfType<Button>().Any(button => button.name == "Continue"), Is.False);
        }
    }
}
