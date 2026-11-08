using System;
using EscapeWay.Domain;
using NUnit.Framework;

namespace EscapeWay.Tests
{
    public sealed class MatchEngineTests
    {
        private sealed class FixedDice : IDiceSource { private readonly int a, b; private int index; public FixedDice(int a, int b) { this.a=a; this.b=b; } public int Next() => index++ % 2 == 0 ? a : b; }
        private sealed class SequenceDice : IDiceSource
        {
            private readonly int[] values;
            private int index;
            public SequenceDice(params int[] values) { this.values = values; }
            public int Next() => values[index++];
        }
        private sealed class ForbiddenDice : IDiceSource { public int Next() { throw new Exception("Competitive must never read dice"); } }
        private static MatchEngine New(MatchMode mode = MatchMode.Competitive, int a=6, int b=6, int first=0) => new MatchEngine(new MatchConfig { mode=mode, firstPlayer=first }, mode == MatchMode.Competitive ? (IDiceSource)new ForbiddenDice() : new FixedDice(a,b));
        private static MatchEngine QuotaMatch(int firstPlayer, params int[] rolls) => new MatchEngine(new MatchConfig
        {
            mode = MatchMode.Arcade, rulesVersion = 3, firstPlayer = firstPlayer, useOpeningBombQuota = true
        }, new SequenceDice(rolls));
        private static CommandResult Send(MatchEngine e, CommandKind kind, Cell cell=default(Cell), int wallId=-1, WallOrientation orientation=WallOrientation.Horizontal) =>
            e.Execute(new MatchCommand { id=e.State.lastCommandId+1, player=e.State.activePlayer, turn=e.State.turn, kind=kind, target=cell, wallId=wallId, orientation=orientation });
        private static void Ready(MatchEngine e) { Assert.That(Send(e,CommandKind.Ready).accepted,Is.True); }
        private static void Acting(MatchEngine e) { Ready(e); if (e.State.config.mode==MatchMode.Arcade) Assert.That(Send(e,CommandKind.Roll).accepted,Is.True); }
        private static void OpeningRoll(MatchEngine engine)
        {
            Assert.That(engine.State.IsOpeningBombRoll, Is.True);
            Ready(engine);
            Assert.That(Send(engine, CommandKind.Roll).accepted, Is.True);
        }
        private static WallState Add(MatchEngine e,int x=3,int y=3,int owner=0,int hp=100,WallOrientation o=WallOrientation.Horizontal)
        { var w=new WallState { id=e.State.walls.Count+1,x=x,y=y,owner=owner,health=hp,orientation=o }; e.State.walls.Add(w); e.State.players[owner].wallsLeft--; return w; }
        [Test] public void StartsSymmetricWithTwoMinuteBanksAndNineWalls()
        { var s=New().State; Assert.That(s.players[0].position,Is.EqualTo(new Cell(4,0))); Assert.That(s.players[1].position,Is.EqualTo(new Cell(4,8))); foreach(var p in s.players) { Assert.That(p.wallsLeft,Is.EqualTo(9)); Assert.That(p.secondsLeft,Is.EqualTo(120)); Assert.That(p.coins,Is.Zero); Assert.That(p.charge,Is.Zero); } Assert.That(s.walls,Is.Empty); Assert.That(BoardRules.GoalPath(s,0).Count,Is.EqualTo(8)); Assert.That(BoardRules.GoalPath(s,1).Count,Is.EqualTo(8)); }
        [Test] public void HandoverBlocksEveryGameplayActionAndClock()
        { var e=New(); Assert.That(Send(e,CommandKind.Move,new Cell(4,1)).accepted,Is.False); e.AdvanceClock(999); Assert.That(e.State.players[0].secondsLeft,Is.EqualTo(120)); Ready(e); Assert.That(Send(e,CommandKind.Ready).accepted,Is.False); }
        [TestCase(4,1)] [TestCase(3,0)] [TestCase(5,0)] public void AdjacentMovesConsumeExactlyOneTurn(int x,int y)
        { var e=New(); Acting(e); Assert.That(Send(e,CommandKind.Move,new Cell(x,y)).accepted,Is.True); Assert.That(e.State.turn,Is.EqualTo(2)); Assert.That(e.State.activePlayer,Is.EqualTo(1)); Assert.That(e.State.handoverPending,Is.True); }
        [TestCase(4,2)] [TestCase(5,1)] [TestCase(4,8)] [TestCase(4,0)] [TestCase(-1,0)] [TestCase(9,0)] [TestCase(4,-1)] [TestCase(4,9)]
        public void InvalidMovementDoesNotConsumeResourcesOrTurn(int x,int y)
        { var e=New(); Acting(e); Assert.That(Send(e,CommandKind.Move,new Cell(x,y)).accepted,Is.False); Assert.That(e.State.turn,Is.EqualTo(1)); Assert.That(e.State.players[0].wallsLeft,Is.EqualTo(9)); }
        [Test] public void PawnCollisionAndJumpAreRejected()
        { var e=New(); e.State.players[1].position=new Cell(4,1); Acting(e); Assert.That(Send(e,CommandKind.Move,new Cell(4,1)).accepted,Is.False); Assert.That(Send(e,CommandKind.Move,new Cell(4,2)).accepted,Is.False); }
        [Test] public void FirstTurnCannotReachEitherDestinationEdge()
        { for(int first=0;first<2;first++) for(int x=0;x<9;x++) { var e=New(first:first); Acting(e); Assert.That(Send(e,CommandKind.Move,new Cell(x,first==0?8:0)).accepted,Is.False); Assert.That(e.State.winner,Is.EqualTo(-1)); } }
        [TestCase(CommandKind.Roll)] [TestCase(CommandKind.Bomb)] [TestCase(CommandKind.Repair)] [TestCase(CommandKind.Rebuild)] [TestCase(CommandKind.EndTurn)]
        public void CompetitiveRejectsChanceAndEconomy(CommandKind kind)
        { var e=New(); Acting(e); Assert.That(Send(e,kind).accepted,Is.False); Assert.That(e.State.turn,Is.EqualTo(1)); }
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] public void CharacterChoiceDoesNotChangeCompetitiveMechanics(int character)
        { var c=new MatchConfig { characters=new[]{character,3-character} }; var e=new MatchEngine(c,new ForbiddenDice()); Acting(e); Assert.That(Send(e,CommandKind.Move,new Cell(4,1)).accepted,Is.True); Assert.That(e.State.players[0].charge,Is.Zero); Assert.That(e.State.players[0].wallsLeft,Is.EqualTo(9)); }
        [Test] public void CompetitiveIgnoresExperimentalArcadeParameters()
        {
            var e = new MatchEngine(new MatchConfig { maxCharge=-1,bombCost=200,arcadeBombDamage=999,chargeLow=-5 });
            Acting(e); Assert.That(Send(e,CommandKind.Move,new Cell(4,1)).accepted,Is.True);
            Assert.That(MatchEngine.IsValidSnapshot(e.State),Is.True);
        }
        [Test] public void CompetitiveAndArcadeRejectSharedCenterConfig()
        { Assert.Throws<ArgumentException>(()=>new MatchEngine(new MatchConfig { goal=GoalRule.Center })); Assert.Throws<ArgumentException>(()=>new MatchEngine(new MatchConfig { mode=MatchMode.Arcade,goal=GoalRule.Center })); }
        [TestCase(WallOrientation.Horizontal)] [TestCase(WallOrientation.Vertical)] public void LegalWallConsumesOneWallAndTurn(WallOrientation o)
        { var e=New(); Acting(e); Assert.That(Send(e,CommandKind.PlaceWall,new Cell(3,3),orientation:o).accepted,Is.True); Assert.That(e.State.players[0].wallsLeft,Is.EqualTo(8)); Assert.That(e.State.turn,Is.EqualTo(2)); Assert.That(e.State.walls[0].health,Is.EqualTo(100)); }
        [TestCase(WallOrientation.Horizontal,3,3)] [TestCase(WallOrientation.Horizontal,4,3)] [TestCase(WallOrientation.Horizontal,2,3)] [TestCase(WallOrientation.Vertical,3,3)]
        public void RejectsOverlapAndCrossingWithoutTurnLoss(WallOrientation o,int x,int y)
        { var e=New(); Add(e); Acting(e); Assert.That(Send(e,CommandKind.PlaceWall,new Cell(x,y),orientation:o).accepted,Is.False); Assert.That(e.State.players[0].wallsLeft,Is.EqualTo(8)); Assert.That(e.State.turn,Is.EqualTo(1)); Assert.That(e.State.walls.Count,Is.EqualTo(1)); }
        [TestCase(-1,0)] [TestCase(8,0)] [TestCase(0,-1)] [TestCase(0,8)] public void WallAnchorBounds(int x,int y)
        { var e=New(); Acting(e); Assert.That(Send(e,CommandKind.PlaceWall,new Cell(x,y)).accepted,Is.False); }
        [Test] public void InvalidOrientationIsRejected()
        { var e=New(); Acting(e); Assert.That(Send(e,CommandKind.PlaceWall,new Cell(3,3),orientation:(WallOrientation)8).accepted,Is.False); }
        [Test] public void WallBlocksTwoEdgesAndBothDirections()
        { var e=New(); Add(e); Assert.That(BoardRules.CanStep(e.State,new Cell(3,3),new Cell(3,4)),Is.False); Assert.That(BoardRules.CanStep(e.State,new Cell(4,4),new Cell(4,3)),Is.False); Assert.That(BoardRules.CanStep(e.State,new Cell(5,3),new Cell(5,4)),Is.True); }
        [Test] public void LastPathCannotBeSealed()
        { var e=New(); e.State.players[0].position=new Cell(0,0); Add(e,0,0,1,100,WallOrientation.Vertical); Acting(e); var r=Send(e,CommandKind.PlaceWall,new Cell(0,1)); Assert.That(r.accepted,Is.False); StringAssert.Contains("مسیر",r.error); Assert.That(e.State.players[0].wallsLeft,Is.EqualTo(9)); }
        [Test] public void PermanentConnectivityIgnoresOpponent()
        { var e=New(); e.State.players[1].position=new Cell(4,1); Assert.That(BoardRules.HasGoalPath(e.State,0),Is.True); Assert.That(BoardRules.GoalPath(e.State,0,false).Count,Is.GreaterThan(8)); }
        [Test] public void ExhaustedInventoryCannotPlace()
        { var e=New(); e.State.players[0].wallsLeft=0; Acting(e); Assert.That(Send(e,CommandKind.PlaceWall,new Cell(3,3)).accepted,Is.False); }
        [TestCase(0)] [TestCase(1)] public void EitherPlayerWinsOnAnyCellOfOppositeEdge(int player)
        { var e=New(first:player); e.State.players[player].position=new Cell(0,player==0?7:1); e.State.players[1-player].position=new Cell(8,player==0?8:0); Acting(e); Assert.That(Send(e,CommandKind.Move,new Cell(0,player==0?8:0)).accepted,Is.True); Assert.That(e.State.winner,Is.EqualTo(player)); Assert.That(e.State.phase,Is.EqualTo(MatchPhase.Finished)); }
        [Test] public void OnlyActiveClockTicksAndHandoverIsFreeForBoth()
        { var e=New(); Acting(e); e.AdvanceClock(7.25); Assert.That(e.State.players[0].secondsLeft,Is.EqualTo(112.75)); Send(e,CommandKind.Move,new Cell(4,1)); e.AdvanceClock(20); Assert.That(e.State.players[1].secondsLeft,Is.EqualTo(120)); Ready(e); e.AdvanceClock(2); Assert.That(e.State.players[1].secondsLeft,Is.EqualTo(118)); }
        [Test] public void TimeoutBeforeCommandRejectsEvenWinningMove()
        { var e=New(); e.State.players[0].position=new Cell(0,7); Acting(e); Assert.That(e.AdvanceClock(120),Is.True); Assert.That(Send(e,CommandKind.Move,new Cell(0,8)).accepted,Is.False); Assert.That(e.State.winner,Is.EqualTo(1)); }
        [Test] public void CommittedWinCannotBeOverriddenByAnimationTime()
        { var e=New(); e.State.players[0].position=new Cell(0,7); Acting(e); e.AdvanceClock(119.99); Send(e,CommandKind.Move,new Cell(0,8)); e.AdvanceClock(10); Assert.That(e.State.winner,Is.EqualTo(0)); Assert.That(e.State.finishReason,Is.EqualTo("goal")); }
        [Test] public void DuplicateActionAndOldTurnAreRejected()
        { var e=New(); Acting(e); var c=new MatchCommand { id=2,turn=1,player=0,kind=CommandKind.Move,target=new Cell(4,1) }; Assert.That(e.Execute(c).accepted,Is.True); Assert.That(e.Execute(c).accepted,Is.False); c.id=999; Assert.That(e.Execute(c).accepted,Is.False); Assert.That(e.State.players[0].position,Is.EqualTo(new Cell(4,1))); Assert.That(e.State.turn,Is.EqualTo(2)); }
        [Test] public void WrongPlayerIsRejected()
        { var e=New(); Acting(e); Assert.That(e.Execute(new MatchCommand { id=3,turn=1,player=1,kind=CommandKind.Move,target=new Cell(4,7) }).accepted,Is.False); }
        [TestCase(1,1,1)] [TestCase(2,6,1)] [TestCase(3,6,2)] [TestCase(6,6,2)] public void ArcadeDiceOnlyAwardCharge(int a,int b,int charge)
        { var e=New(MatchMode.Arcade,a,b); Acting(e); Assert.That(e.State.stepsLeft,Is.EqualTo(1)); Assert.That(e.State.players[0].charge,Is.EqualTo(charge)); Assert.That(e.State.phase,Is.EqualTo(MatchPhase.Acting)); Assert.That(Send(e,CommandKind.Move,new Cell(4,2)).accepted,Is.False); Assert.That(Send(e,CommandKind.Move,new Cell(4,1)).accepted,Is.True); }
        [Test] public void ArcadeCannotActBeforeChargeRollOrRollTwice()
        { var e=New(MatchMode.Arcade); Ready(e); Assert.That(Send(e,CommandKind.Move,new Cell(4,1)).accepted,Is.False); Send(e,CommandKind.Roll); Assert.That(Send(e,CommandKind.Roll).accepted,Is.False); Assert.That(e.State.players[0].charge,Is.EqualTo(2)); }
        [Test] public void ArcadeChargeCapsAtFiveAndDoubleSixNeverForcesBomb()
        { var e=New(MatchMode.Arcade); Add(e); e.State.players[0].charge=4; Acting(e); Assert.That(e.State.players[0].charge,Is.EqualTo(5)); Assert.That(Send(e,CommandKind.Move,new Cell(4,1)).accepted,Is.True); }
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] public void ArcadeBombDamageIsEqualAndConsumesChargeAndTurn(int character)
        { var e=New(MatchMode.Arcade); e.State.config.characters[0]=character; e.State.players[0].charge=5; var w=Add(e); Acting(e); Assert.That(Send(e,CommandKind.Bomb,wallId:w.id).accepted,Is.True); Assert.That(w.health,Is.EqualTo(50)); Assert.That(e.State.players[0].charge,Is.Zero); Assert.That(e.State.activePlayer,Is.EqualTo(1)); Assert.That(BoardRules.CanStep(e.State,new Cell(3,3),new Cell(3,4)),Is.False); }
        [Test] public void SecondBombRemovesWallAtZeroHealth()
        { var e=New(MatchMode.Arcade); var w=Add(e,hp:50); e.State.players[0].charge=5; Acting(e); Send(e,CommandKind.Bomb,wallId:w.id); Assert.That(w.health,Is.Zero); Assert.That(BoardRules.CanStep(e.State,new Cell(3,3),new Cell(3,4)),Is.True); }
        [Test] public void InsufficientChargeOrInvalidBombDoesNotConsumeTurn()
        { var e=New(MatchMode.Arcade); Add(e); Acting(e); Assert.That(Send(e,CommandKind.Bomb,wallId:1).accepted,Is.False); e.State.players[0].charge=5; Assert.That(Send(e,CommandKind.Bomb,wallId:99).accepted,Is.False); Assert.That(e.State.players[0].charge,Is.EqualTo(5)); Assert.That(e.State.turn,Is.EqualTo(1)); }
        [TestCase(0, 1, 6, 5)]
        [TestCase(1, 6, 1, 5)]
        [TestCase(1, 4, 4, 0)]
        public void EachPlayerGetsTheirOwnOpeningRollQuota(int starter, int a, int b, int expected)
        {
            var engine = QuotaMatch(starter, a, b, 4, 2);
            Assert.That(engine.State.openingBombRollsRemaining, Is.EqualTo(2));
            Assert.That(engine.State.activePlayer, Is.EqualTo(starter));
            OpeningRoll(engine);
            Assert.That(engine.State.players[starter].bombsRemaining, Is.EqualTo(expected));
            Assert.That(engine.State.players[1 - starter].bombsRemaining, Is.Zero);
            Assert.That(engine.State.openingBombRollsRemaining, Is.EqualTo(1));
            Assert.That(engine.State.activePlayer, Is.EqualTo(1 - starter));
            Assert.That(engine.State.turn, Is.EqualTo(1));
            Assert.That(engine.State.handoverPending, Is.True);
            Assert.That(Send(engine, CommandKind.Roll).accepted, Is.False);

            Ready(engine);
            Assert.That(Send(engine, CommandKind.Move, new Cell(4, starter == 0 ? 7 : 1)).accepted, Is.False);
            Assert.That(Send(engine, CommandKind.PlaceWall, new Cell(3, 3)).accepted, Is.False);
            Assert.That(Send(engine, CommandKind.Roll).accepted, Is.True);
            Assert.That(engine.State.players[1 - starter].bombsRemaining, Is.EqualTo(2));
            Assert.That(engine.State.players[starter].bombsRemaining, Is.EqualTo(expected));
            Assert.That(engine.State.players[0].charge, Is.Zero);
            Assert.That(engine.State.players[1].charge, Is.Zero);
            Assert.That(engine.State.openingBombRollsRemaining, Is.Zero);
            Assert.That(engine.State.IsOpeningBombRoll, Is.False);
            Assert.That(engine.State.activePlayer, Is.EqualTo(starter));
            Assert.That(engine.State.turn, Is.EqualTo(1));
            Assert.That(engine.State.phase, Is.EqualTo(MatchPhase.Acting));
            Assert.That(engine.State.handoverPending, Is.True);
            Ready(engine);
            Assert.That(Send(engine, CommandKind.PlaceWall, new Cell(3, 3)).accepted, Is.True);
            Assert.That(engine.State.turn, Is.EqualTo(2));
            Assert.That(engine.State.activePlayer, Is.EqualTo(1 - starter));
        }
        [Test] public void QuotaBombConsumesOneOnlyForAValidTargetAndDoesNotReplenish()
        {
            var engine = QuotaMatch(0, 2, 3, 4, 4);
            OpeningRoll(engine);
            OpeningRoll(engine);
            Ready(engine);
            Assert.That(Send(engine, CommandKind.Move, new Cell(4, 1)).accepted, Is.True);
            Ready(engine);
            Assert.That(engine.State.phase, Is.EqualTo(MatchPhase.Acting));
            Assert.That(Send(engine, CommandKind.Roll).accepted, Is.False);
            Assert.That(Send(engine, CommandKind.PlaceWall, new Cell(3, 3)).accepted, Is.True);
            Ready(engine);
            Assert.That(engine.State.players[0].bombsRemaining, Is.EqualTo(1));
            Assert.That(engine.State.players[0].charge, Is.Zero);
            Assert.That(engine.CanUseBomb(BombKind.Golden), Is.True);
            Assert.That(Send(engine, CommandKind.Bomb, wallId: 99).accepted, Is.False);
            Assert.That(engine.State.players[0].bombsRemaining, Is.EqualTo(1));
            Assert.That(engine.State.turn, Is.EqualTo(3));

            var wall = engine.State.walls[0];
            Assert.That(Send(engine, CommandKind.Bomb, wallId: wall.id).accepted, Is.True);
            Assert.That(engine.State.players[0].bombsRemaining, Is.Zero);
            Assert.That(wall.health, Is.EqualTo(50));
            Assert.That(engine.State.turn, Is.EqualTo(4));
            Ready(engine);
            Assert.That(engine.State.players[1].bombsRemaining, Is.Zero);
            Assert.That(engine.CanBomb, Is.False);
            Assert.That(Send(engine, CommandKind.Move, new Cell(4, 7)).accepted, Is.True);
            Ready(engine);
            Assert.That(Send(engine, CommandKind.Roll).accepted, Is.False);
            Assert.That(engine.State.players[0].bombsRemaining, Is.Zero);
            Assert.That(Send(engine, CommandKind.Bomb, wallId: wall.id).accepted, Is.False);
            Assert.That(engine.State.telemetry.rolls, Is.EqualTo(2));
        }
        [Test] public void OpeningQuotaSurvivesSnapshotAndRematchRollsAgain()
        {
            var engine = QuotaMatch(1, 2, 6);
            OpeningRoll(engine);
            var snapshot = MatchSnapshots.Copy(engine.State);
            Assert.That(snapshot.config.useOpeningBombQuota, Is.True);
            Assert.That(MatchEngine.IsValidSnapshot(snapshot), Is.True);
            var resumed = new MatchEngine(snapshot, new SequenceDice(2, 3));
            Assert.That(resumed.State.activePlayer, Is.Zero);
            Assert.That(resumed.State.openingBombRollsRemaining, Is.EqualTo(1));
            Assert.That(resumed.State.players[1].bombsRemaining, Is.EqualTo(4));
            OpeningRoll(resumed);
            Assert.That(resumed.State.activePlayer, Is.EqualTo(1));
            Assert.That(resumed.State.players[0].bombsRemaining, Is.EqualTo(1));
            Assert.That(resumed.State.players[1].bombsRemaining, Is.EqualTo(4));
            Assert.That(MatchEngine.IsValidSnapshot(resumed.State), Is.True);

            var rematch = new MatchEngine(resumed.State.config.Rematch(), new FixedDice(2, 3));
            Assert.That(rematch.State.config.useOpeningBombQuota, Is.True);
            Assert.That(rematch.State.activePlayer, Is.Zero);
            Assert.That(rematch.State.openingBombRollsRemaining, Is.EqualTo(2));
            Assert.That(rematch.State.players[0].bombsRemaining, Is.Zero);
            Assert.That(rematch.State.players[1].bombsRemaining, Is.Zero);
            OpeningRoll(rematch);
            Assert.That(rematch.State.players[0].bombsRemaining, Is.EqualTo(1));
        }
        [Test] public void OpeningBombRollsAreFreeBeforeTheFirstTurnClockStarts()
        {
            var engine = QuotaMatch(1, 2, 3, 4, 5);
            Ready(engine);
            Assert.That(engine.AdvanceClock(999), Is.False);
            Assert.That(engine.State.players[1].secondsLeft, Is.EqualTo(120));
            Assert.That(Send(engine, CommandKind.Roll).accepted, Is.True);
            Ready(engine);
            Assert.That(engine.AdvanceClock(999), Is.False);
            Assert.That(engine.State.players[0].secondsLeft, Is.EqualTo(120));
            Assert.That(Send(engine, CommandKind.Roll).accepted, Is.True);
            Ready(engine);
            Assert.That(engine.AdvanceClock(2), Is.False);
            Assert.That(engine.State.players[0].secondsLeft, Is.EqualTo(120));
            Assert.That(engine.State.players[1].secondsLeft, Is.EqualTo(118));
        }
        [Test] public void OldQuotaSaveWithOneRollOnlyAsksTheOtherPlayerToRoll()
        {
            var old = QuotaMatch(1, 6, 2).State;
            old.openingBombRollsRemaining = 0;
            old.phase = MatchPhase.Acting;
            old.stepsLeft = 1;
            old.die1 = 6;
            old.die2 = 2;
            old.telemetry.rolls = 1;
            old.players[1].bombsRemaining = 4;

            var restored = new MatchEngine(old, new FixedDice(3, 3));
            Assert.That(restored.State.activePlayer, Is.Zero);
            Assert.That(restored.State.openingBombRollsRemaining, Is.EqualTo(1));
            OpeningRoll(restored);
            Assert.That(restored.State.activePlayer, Is.EqualTo(1));
            Assert.That(restored.State.players[0].bombsRemaining, Is.Zero);
            Assert.That(restored.State.players[1].bombsRemaining, Is.EqualTo(4));
        }
        [Test] public void OldQuotaSaveAfterBothOpeningRollsResumesWithoutDice()
        {
            var old = QuotaMatch(0, 6, 2).State;
            old.openingBombRollsRemaining = 0;
            old.turn = 3;
            old.telemetry.rolls = 2;
            old.players[0].bombsRemaining = 4;
            old.players[1].bombsRemaining = 2;

            var restored = new MatchEngine(old, new ForbiddenDice());
            Ready(restored);
            Assert.That(restored.State.phase, Is.EqualTo(MatchPhase.Acting));
            Assert.That(Send(restored, CommandKind.Roll).accepted, Is.False);
            Assert.That(restored.State.players[0].bombsRemaining, Is.EqualTo(4));
            Assert.That(restored.State.players[1].bombsRemaining, Is.EqualTo(2));
            Assert.That(Send(restored, CommandKind.Move, new Cell(4, 1)).accepted, Is.True);
        }
        [TestCase(CommandKind.Repair)] [TestCase(CommandKind.Rebuild)] public void ArcadeMaintenanceRemainsDisabled(CommandKind kind)
        { var e=New(MatchMode.Arcade); Add(e,hp:50); Acting(e); Assert.That(Send(e,kind,wallId:1).accepted,Is.False); }
        [Test] public void RematchCopiesRulesResetsResourcesAndReversesStarter()
        { var e=New(MatchMode.Arcade,first:1); Acting(e); Send(e,CommandKind.PlaceWall,new Cell(3,3)); var next=new MatchEngine(e.State.config.Rematch()); Assert.That(next.State.activePlayer,Is.Zero); Assert.That(next.State.turn,Is.EqualTo(1)); Assert.That(next.State.walls,Is.Empty); Assert.That(next.State.players[0].charge,Is.Zero); Assert.That(next.State.players[1].wallsLeft,Is.EqualTo(9)); Assert.That(next.State.players[1].secondsLeft,Is.EqualTo(120)); Assert.That(next.State.matchId,Is.Not.EqualTo(e.State.matchId)); }
        [Test] public void SnapshotRejectsMalformedStateAndLegacyRules()
        { var e=New(); Assert.That(MatchEngine.IsValidSnapshot(e.State),Is.True); e.State.players[0].charge=1; Assert.That(MatchEngine.IsValidSnapshot(e.State),Is.False); e.State.players[0].charge=0; e.State.config.rulesVersion=1; Assert.That(MatchEngine.IsValidSnapshot(e.State),Is.False); }
        [TestCase(0, 1, 0)] [TestCase(25, 1, 0)] [TestCase(75, 1, 0)] [TestCase(100, 2, 0)]
        [TestCase(199, 2, 0)] [TestCase(200, 3, 1)] [TestCase(399, 4, 1)] [TestCase(400, 5, 2)]
        [TestCase(600, 7, 3)] [TestCase(800, 9, 4)] [TestCase(900, 10, 4)] [TestCase(2000, 10, 4)]
        public void PlayerExperienceSelectsLevelAndArena(int experience, int level, int arena)
        {
            Assert.That(PlayerProgression.LevelForExperience(experience), Is.EqualTo(level));
            Assert.That(PlayerProgression.EnvironmentForLevel(level), Is.EqualTo(arena));
        }
        [Test] public void MatchSnapshotRetainsPinnedProgressionLevel()
        {
            var config = new MatchConfig { solo = true, progressionLevel = 7 };
            var engine = new MatchEngine(config);
            config.progressionLevel = 8;
            var resumed = new MatchEngine(MatchSnapshots.Copy(engine.State));
            Assert.That(resumed.State.config.progressionLevel, Is.EqualTo(7));
            config.progressionLevel = PlayerProgression.MaxLevel + 1;
            Assert.That(MatchEngine.ValidConfig(config), Is.False);
        }
        [Test] public void SeededWallTrialsPreserveBothPaths()
        { var r=new Random(904); for(int m=0;m<20;m++) { var e=New(); for(int t=0;t<18;t++) { Acting(e); var result=Send(e,CommandKind.PlaceWall,new Cell(r.Next(8),r.Next(8)),orientation:(WallOrientation)r.Next(2)); Assert.That(BoardRules.HasGoalPath(e.State,0)&&BoardRules.HasGoalPath(e.State,1),Is.True); if(!result.accepted) { var p=BoardRules.GoalPath(e.State,e.State.activePlayer,false); Assert.That(Send(e,CommandKind.Move,p[0]).accepted,Is.True); } } } }
    }
}
