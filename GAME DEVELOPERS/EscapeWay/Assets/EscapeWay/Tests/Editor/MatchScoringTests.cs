using EscapeWay.Domain;
using NUnit.Framework;

namespace EscapeWay.Tests
{
    public sealed class MatchScoringTests
    {
        [TestCase(240,120,100)] [TestCase(240,119.99,99)]
        [TestCase(600,150,50)] [TestCase(240,0,0)]
        public void LiveScoreUsesTheExistingTimeRatioAndRoundsDown(int total,double remaining,int expected)
        {
            var state=new MatchEngine(new MatchConfig {totalSeconds=total}).State;
            state.players[0].secondsLeft=remaining;
            Assert.AreEqual(expected,MatchScoring.Current(state,0));Assert.AreEqual(100,MatchScoring.Current(state,1));
            CollectionAssert.AreEqual(new[]{0,0},state.scores,"Reading live scores must not change persisted results");
        }
        [Test] public void FinishingAwardsTheWinnerBonusAndLiveDisplayUsesTheStoredResult()
        {
            var engine=new MatchEngine(new MatchConfig());var state=engine.State;
            state.players[1].secondsLeft=90;
            Assert.True(engine.Execute(new MatchCommand {id=1,turn=1,player=0,kind=CommandKind.Ready}).accepted);
            Assert.True(engine.AdvanceClock(121));
            Assert.AreEqual(MatchPhase.Finished,state.phase);
            Assert.AreEqual(0,MatchScoring.Current(state,0));Assert.AreEqual(1075,MatchScoring.Current(state,1));
            state.players[1].secondsLeft=0;Assert.AreEqual(1075,MatchScoring.Current(state,1),"Saved final scores are authoritative");
        }
        [TestCase(102.9,204)] [TestCase(60,120)] [TestCase(.9,0)]
        public void IllustratedScoringUsesWholeSecondsAndUnusedWalls(double seconds,int timePoints)
        {
            var state=new MatchEngine(new MatchConfig {scoringVersion=1}).State;state.players[0].secondsLeft=seconds;
            var score=MatchScoring.Breakdown(state,0);
            Assert.AreEqual(timePoints,score.timePoints);Assert.AreEqual(270,score.remainingWallPoints);
            Assert.AreEqual(0,score.winPoints);Assert.AreEqual(timePoints+270,MatchScoring.Current(state,0));
            Assert.AreEqual(1,MatchSnapshots.Copy(state).config.scoringVersion);Assert.AreEqual(1,state.config.Rematch().scoringVersion);
        }
        [Test] public void OnlyOwnedUndamagedPlacedWallsEarnHealthyWallPoints()
        {
            var state=new MatchEngine(new MatchConfig {scoringVersion=1}).State;
            state.players[0].wallsLeft=6;state.players[0].wallInventory[0]=6;state.players[1].wallsLeft=8;state.players[1].wallInventory[0]=8;
            state.walls.Add(new WallState {id=1,owner=0,x=0,y=0,health=100});
            state.walls.Add(new WallState {id=2,owner=0,x=2,y=0,health=99});
            state.walls.Add(new WallState {id=3,owner=0,x=4,y=0,health=0});
            state.walls.Add(new WallState {id=4,owner=1,x=6,y=0,health=100});
            var score=MatchScoring.Breakdown(state,0);Assert.AreEqual(1,score.healthyWalls);Assert.AreEqual(10,score.healthyWallPoints);Assert.AreEqual(180,score.remainingWallPoints);
        }
        [Test] public void IllustratedVictoryBreakdownSumsToTheStoredFinalScore()
        {
            var engine=new MatchEngine(new MatchConfig {scoringVersion=1});var state=engine.State;state.players[1].secondsLeft=90;
            Assert.True(engine.Execute(new MatchCommand {id=1,turn=1,player=0,kind=CommandKind.Ready}).accepted);Assert.True(engine.AdvanceClock(121));
            Assert.AreEqual(750,state.scores[1]);Assert.AreEqual(300,MatchScoring.Breakdown(state,1).winPoints);
            Assert.AreEqual(state.scores[1],MatchScoring.Breakdown(state,1).Total);Assert.AreEqual(270,state.scores[0]);
            var invalid=state.config.Copy();invalid.scoringVersion=2;Assert.False(MatchEngine.ValidConfig(invalid));
        }
    }
}
