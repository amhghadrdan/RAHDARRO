using System.IO;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using NUnit.Framework;

namespace EscapeWay.Tests
{
    public sealed class SaveStoreTests
    {
        private string directory;
        private MatchSaveStore store;
        [SetUp] public void SetUp() { directory = Path.Combine(Path.GetTempPath(), "EscapeWayTests-" + System.Guid.NewGuid()); store = new MatchSaveStore(directory); }
        [TearDown] public void TearDown() { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
        [Test] public void RoundTripPreservesBoardClockAndTurn()
        {
            var state = new MatchEngine(new MatchConfig { mode = MatchMode.Arcade }).State;
            state.players[0].secondsLeft = 44.125; state.turn = 7;
            state.players[1].wallsLeft--;
            state.walls.Add(new WallState { id = 1, x = 2, y = 2, owner = 1, health = 25 });
            Assert.That(store.Save(state), Is.True); var loaded = store.Load();
            Assert.That(loaded.turn, Is.EqualTo(7)); Assert.That(loaded.players[0].secondsLeft, Is.EqualTo(44.125)); Assert.That(loaded.walls[0].health, Is.EqualTo(25));
        }
        [Test] public void CorruptPrimaryRecoversPreviousAtomicBackup()
        {
            var state = new MatchEngine(new MatchConfig()).State; store.Save(state); state.turn = 3; store.Save(state);
            File.WriteAllText(store.PathName, "truncated"); var loaded = store.Load(); Assert.That(loaded, Is.Not.Null); Assert.That(loaded.turn, Is.EqualTo(1));
        }
        [Test] public void ModifiedPayloadFailsChecksumAndDoesNotResume()
        { store.Save(new MatchEngine(new MatchConfig()).State); var text = File.ReadAllText(store.PathName).Replace("240", "300"); File.WriteAllText(store.PathName, text); Assert.That(store.Load(), Is.Null); }
        [Test] public void ArcadeRollAndChargeCannotBeRepeatedAfterRestore()
        {
            var e = new MatchEngine(new MatchConfig { mode = MatchMode.Arcade }, new RandomDice(44));
            e.Execute(new MatchCommand { id=1,turn=1,player=0,kind=CommandKind.Ready });
            e.Execute(new MatchCommand { id=2,turn=1,player=0,kind=CommandKind.Roll });
            e.AdvanceClock(4.75); store.Save(e.State); var restored = new MatchEngine(store.Load());
            int charge = restored.State.players[0].charge;
            Assert.That(restored.Execute(new MatchCommand { id=3,turn=1,player=0,kind=CommandKind.Roll }).accepted, Is.False);
            Assert.That(restored.State.players[0].charge, Is.EqualTo(charge));
            Assert.That(restored.State.players[0].secondsLeft, Is.EqualTo(115.25));
        }
        [Test] public void HandoverAndDuplicateGuardSurviveRestore()
        {
            var e = new MatchEngine(new MatchConfig());
            e.Execute(new MatchCommand { id=1,turn=1,player=0,kind=CommandKind.Ready });
            e.Execute(new MatchCommand { id=2,turn=1,player=0,kind=CommandKind.Move,target=new Cell(4,1) });
            store.Save(e.State); var restored = new MatchEngine(store.Load());
            Assert.That(restored.State.handoverPending, Is.True); restored.AdvanceClock(999);
            Assert.That(restored.State.players[1].secondsLeft, Is.EqualTo(120));
            Assert.That(restored.Execute(new MatchCommand { id=2,turn=1,player=0,kind=CommandKind.Move,target=new Cell(4,1) }).accepted, Is.False);
            Assert.That(restored.State.turn, Is.EqualTo(2));
        }
        [TestCase(MatchMode.Competitive)]
        [TestCase(MatchMode.Arcade)]
        public void SelectedArenaSurvivesResumeAndRematchWithoutChangingPlayerLevel(MatchMode mode)
        {
            for (int map = 0; map < 5; map++)
            {
                var config = new MatchConfig { mode = mode, arenaId = map + 1, progressionLevel = map * 2 };
                Assert.False(MatchEngine.ValidConfig(config));
                config.progressionLevel++;
                Assert.True(MatchEngine.ValidConfig(config));
                config.progressionLevel = 10;
                Assert.True(store.Save(new MatchEngine(config).State));
                var rematch = store.Load().config.Rematch();
                Assert.AreEqual(map + 1, rematch.arenaId);
                Assert.AreEqual(10, rematch.progressionLevel);
            }
            Assert.False(PlayerProgression.CanEnterDuel(-1, 10));
            Assert.False(PlayerProgression.CanEnterDuel(5, 10));
        }

        [Test] public void CompletedMatchHistoryIsWrittenOnceWithTelemetry()
        {
            var e = new MatchEngine(new MatchConfig());
            e.Execute(new MatchCommand { id=1,turn=1,player=0,kind=CommandKind.Ready });
            e.AdvanceClock(120); var history = new MatchHistoryStore(directory); history.Record(e.State); history.Record(e.State);
            var files = Directory.GetFiles(Path.Combine(directory, "MatchHistory"), "*.json");
            Assert.That(files.Length, Is.EqualTo(1)); StringAssert.Contains("timeout", File.ReadAllText(files[0]));
            StringAssert.Contains("decisionSeconds", File.ReadAllText(files[0]));
        }
        [Test] public void ProgressionAwardsOnlyTrackedHumanWinsOnceAcrossRestarts()
        {
            var history = new MatchHistoryStore(directory);
            var win = CompletedSoloMatch(level: 1, timedOutPlayer: 1);
            Assert.That(history.Record(win), Is.True);
            Assert.That(history.Record(win), Is.True);
            Assert.That(history.Record(CompletedSoloMatch(level: 1, timedOutPlayer: 0)), Is.True);
            Assert.That(history.Record(CompletedSoloMatch(level: 0, timedOutPlayer: 1)), Is.True);

            var reopened = new MatchHistoryStore(directory);
            Assert.That(reopened.Contains(win.matchId), Is.True);
            Assert.That(reopened.ReadExperience(), Is.EqualTo(25));
            Assert.That(reopened.Record(CompletedSoloMatch(level: 10, timedOutPlayer: 1)), Is.True);
            Assert.That(history.ReadExperience(), Is.EqualTo(50));
        }

        private static MatchState CompletedSoloMatch(int level, int timedOutPlayer)
        {
            var engine = new MatchEngine(new MatchConfig
            {
                rulesVersion = 3, solo = true, progressionLevel = level, firstPlayer = timedOutPlayer
            });
            engine.Execute(new MatchCommand { id = 1, turn = 1, player = timedOutPlayer, kind = CommandKind.Ready });
            engine.AdvanceClock(120);
            return engine.State;
        }
        [Test] public void AbruptKillChargesAutosaveGapInsteadOfRefundingTime()
        {
            var now = new System.DateTime(2026,10,23,0,0,0,System.DateTimeKind.Utc);
            var timedStore = new MatchSaveStore(directory, () => now); var e = new MatchEngine(new MatchConfig());
            e.Execute(new MatchCommand { id=1,turn=1,player=0,kind=CommandKind.Ready });
            e.AdvanceClock(10); timedStore.Save(e.State,true); now = now.AddSeconds(4.5);
            var restored = timedStore.Load(); Assert.That(restored.players[0].secondsLeft,Is.EqualTo(105.5));
            now = now.AddSeconds(200); restored = timedStore.Load(); Assert.That(restored.phase,Is.EqualTo(MatchPhase.Finished));
            Assert.That(restored.winner,Is.EqualTo(1));
        }
        [Test] public void OrderlyPauseDoesNotChargeOfflineTime()
        {
            var now = System.DateTime.UtcNow; var timedStore = new MatchSaveStore(directory, () => now);
            var e = new MatchEngine(new MatchConfig()); e.Execute(new MatchCommand { id=1,turn=1,player=0,kind=CommandKind.Ready });
            e.AdvanceClock(10); timedStore.Save(e.State,false); now = now.AddDays(1);
            Assert.That(timedStore.Load().players[0].secondsLeft,Is.EqualTo(110));
        }
        [Test] public void FinishedMatchCannotBeResumed()
        { var e = new MatchEngine(new MatchConfig()); store.Save(e.State); e.Execute(new MatchCommand { id=1,turn=1,player=0,kind=CommandKind.Ready }); e.AdvanceClock(999); store.Save(e.State); Assert.That(store.Load(), Is.Null); }
    }
}
