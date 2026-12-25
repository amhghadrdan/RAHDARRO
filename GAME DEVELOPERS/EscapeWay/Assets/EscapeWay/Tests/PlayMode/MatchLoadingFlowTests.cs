using System;
using System.Collections;
using System.IO;
using System.Linq;
using EscapeWay.Application;
using EscapeWay.Domain;
using EscapeWay.Presentation;
using NUnit.Framework;
using RTLTMPro;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace EscapeWay.Tests
{
    public sealed class MatchLoadingFlowTests
    {
        private const string DataVariable = "ESCAPEWAY_TEST_DATA_DIR";
        private string originalDirectory, directory;

        [UnitySetUp]
        public IEnumerator PrepareProfile()
        {
            originalDirectory = Environment.GetEnvironmentVariable(DataVariable);
            Assert.That(originalDirectory, Is.Not.Null.And.Not.Empty, "IsolatedPlayModeProfile must be active.");
            directory = Path.Combine(originalDirectory, "MatchLoading-" + Guid.NewGuid().ToString("N"));
            Environment.SetEnvironmentVariable(DataVariable, directory);
            yield return ReloadMenu();
        }

        [UnityTearDown]
        public IEnumerator RestoreProfile()
        {
            if (GameSession.Instance != null) Object.Destroy(GameSession.Instance.gameObject);
            if (GameAudio.Instance != null) Object.Destroy(GameAudio.Instance.gameObject);
            yield return null;
            Environment.SetEnvironmentVariable(DataVariable, originalDirectory);
            if (directory != null && Directory.Exists(directory)) Directory.Delete(directory, true);
        }

        [UnityTest]
        public IEnumerator ErrorReturnsToMenuAndBothSavedDestinationsLoadFromHome()
        {
            var session = GameSession.Instance;
            var duel = session.catalog.balance.CreateConfig(MatchMode.Competitive);
            duel.rulesVersion = 3;
            duel.solo = true;
            session.NewMatch(duel);
            string duelId = session.Engine.State.matchId;
            var stage = session.catalog.campaign.Stage(1);
            Assert.That(session.StartCampaign(stage.number, stage.characters[0], 240), Is.True);
            string stageId = session.Engine.State.matchId;

            yield return ReloadMenu();
            var menu = Object.FindFirstObjectByType<MenuPresenter>();
            Assert.That(GameSession.Instance.Engine, Is.Null);
            Assert.That(GameSession.Instance.HasSavedMatch, Is.True);
            Assert.That(GameSession.Instance.Campaign.Profile.activeMatch, Is.Not.Empty);
            MatchLoading.Open(menu.transform, menu.catalog);
            yield return Await(() => ActiveButton("Cancel") != null);
            Press("Accept");
            yield return Await(() => ActiveButton("Cancel") != null);
            Press("Cancel");
            yield return Await(() => Object.FindFirstObjectByType<MatchLoading>() == null && ActiveButton("ResumeMatch") != null);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainMenu"));

            Press("ResumeMatch");
            Press("Accept");
            yield return AssertArrival(duelId, "Loading", "رقابتی");

            yield return ReloadMenu();
            Press("ResumeMatch");
            Press("Cancel");
            yield return AssertArrival(stageId, $"Stage{stage.number:00}", CampaignText.Environment(stage));
        }

        [UnityTest]
        public IEnumerator CancellingQuickStartKeepsTheSavedDuelAndTheFullSetupChoices()
        {
            var session = GameSession.Instance;
            var duel = session.catalog.balance.CreateConfig(MatchMode.Competitive);
            duel.rulesVersion = 3;
            duel.solo = true;
            session.NewMatch(duel);
            string duelId = session.Engine.State.matchId;

            Press("StartSetup"); Press("ViewStages");
            OpenCompetitiveSetup();
            string time = session.catalog.balance.secondsPerPlayer == 180 ? "TimeChoice2" : "Time";
            Press(time);
            Press("StarterChoice1");
            Sprite selectedTime = ActiveButton(time).image.sprite;
            Sprite selectedStarter = ActiveButton("StarterChoice1").image.sprite;
            Assert.That(selectedTime, Is.Not.SameAs(ActiveButton("TimeChoice0").image.sprite));
            Assert.That(selectedStarter, Is.Not.SameAs(ActiveButton("StartingPlayer").image.sprite));

            Press("Back");
            Press("Back");
            Press("Back");
            Press("QuickStart");
            Assert.That(ActiveButton("Cancel"), Is.Not.Null);
            Press("Cancel");
            Assert.That(Object.FindFirstObjectByType<MatchLoading>(), Is.Null);
            Assert.That(session.Engine.State.matchId, Is.EqualTo(duelId));
            Assert.That(session.HasSavedMatch, Is.True);

            OpenCompetitiveSetup();
            Assert.That(ActiveButton(time).image.sprite, Is.SameAs(selectedTime));
            Assert.That(ActiveButton("StarterChoice1").image.sprite, Is.SameAs(selectedStarter));
            yield return null;
        }

        private static void OpenCompetitiveSetup()
        {
            Press("Competitive");
            Press("CharactersNext");
            Press("CharactersNext");
        }

        private IEnumerator ReloadMenu()
        {
            if (GameSession.Instance != null) Object.Destroy(GameSession.Instance.gameObject);
            yield return null;
            SceneManager.LoadScene("MainMenu");
            yield return Await(() => GameSession.Instance != null && ActiveButton("StartSetup") != null);
            Assert.That(Path.GetDirectoryName(GameSession.Instance.Saves.PathName), Is.EqualTo(directory).IgnoreCase);
        }

        private static IEnumerator AssertArrival(string matchId, string art, string title)
        {
            var page = Object.FindFirstObjectByType<MatchLoading>();
            Assert.That(page, Is.Not.Null);
            Assert.That(page.GetComponentsInChildren<RawImage>().Single(image => image.transform.parent.name == "ArenaArtwork")
                .texture.name, Is.EqualTo(art));
            Assert.That(page.GetComponentsInChildren<RTLTextMeshPro>().Single(text => text.name == "DestinationTitle")
                .OriginalText, Does.Contain(title));

            var percentage = page.GetComponentsInChildren<TMP_Text>().Single(text => text.name == "LoadingValue");
            var fill = page.transform.Find("TravelProgress/EmptyTrack/Well/Fill").GetComponent<RectTransform>();
            float previous = 0;
            yield return Await(() =>
            {
                if (page == null) return true;
                Assert.That(fill.anchorMax.x, Is.GreaterThanOrEqualTo(previous));
                previous = fill.anchorMax.x;
                if (percentage.text == "100%") Assert.That(previous, Is.EqualTo(1));
                return false;
            });
            Assert.That(previous, Is.EqualTo(1), "The ready state should be visible before scene activation.");
            yield return Await(() => SceneManager.GetActiveScene().name == "Match" && GameSession.Instance.ClockArmed);
            Assert.That(GameSession.Instance.Engine.State.matchId, Is.EqualTo(matchId));
        }

        private static IEnumerator Await(Func<bool> ready)
        {
            float deadline = Time.realtimeSinceStartup + 20;
            while (!ready() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(ready(), Is.True, "The expected loading or menu state did not become ready.");
        }

        private static Button ActiveButton(string name) =>
            Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(button => button.name == name);

        private static void Press(string name)
        {
            var button = ActiveButton(name);
            Assert.That(button, Is.Not.Null, name);
            Assert.That(button.IsInteractable(), Is.True, name);
            button.onClick.Invoke();
        }
    }
}
