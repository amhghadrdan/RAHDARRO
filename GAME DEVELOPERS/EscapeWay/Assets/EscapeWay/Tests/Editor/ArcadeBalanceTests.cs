using System;
using System.IO;
using System.Linq;
using System.Threading;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using NUnit.Framework;
using UnityEngine;

namespace EscapeWay.Tests
{
    public sealed class ArcadeBalanceTests
    {
        private sealed class Six : IDiceSource { public int Next() => 6; }
        private static MatchConfig Config() => new MatchConfig {
            rulesVersion=3, balanceVersion=1, mode=MatchMode.Arcade, initialWalls=6, solo=true };
        private static CommandResult Send(MatchEngine e, CommandKind kind, BombKind bomb=BombKind.Standard, int wall=-1, Cell target=default)
        {
            var s=e.State;
            return e.Execute(new MatchCommand {id=s.lastCommandId+1,turn=s.turn,player=s.activePlayer,
                kind=kind,bombKind=bomb,wallId=wall,target=target});
        }
        private static void Ready(MatchEngine e)
        {
            Assert.True(Send(e,CommandKind.Ready).accepted);
            Assert.True(Send(e,CommandKind.Roll).accepted);
        }
        private static WallState Add(MatchEngine e, WallKind kind)
        {
            var definition=WallDefinition.Get(kind);
            var w=new WallState {id=1,owner=1,kind=kind,x=3,y=3,health=definition.health,shield=definition.shield};
            e.State.walls.Add(w);e.State.players[1].wallsLeft--;e.State.players[1].wallInventory[(int)kind]--;
            return w;
        }
        [Test] public void CurrentCatalogUsesSixEqualWallsAndCompetitiveRetainsNine()
        {
            var balance=ScriptableObject.CreateInstance<MatchBalance>();
            try {
                var e=new MatchEngine(balance.CreateConfig(MatchMode.Arcade));
                Assert.AreEqual(1,e.State.config.balanceVersion);
                foreach(var p in e.State.players){Assert.AreEqual(6,p.wallsLeft);CollectionAssert.AreEqual(new[]{3,1,1,1},p.wallInventory);}
                Assert.True(MatchEngine.IsValidSnapshot(e.State));
                var competitive=new MatchEngine(balance.CreateConfig());
                Assert.AreEqual(0,competitive.State.config.balanceVersion);Assert.AreEqual(9,competitive.State.players[0].wallsLeft);
                Assert.True(MatchEngine.IsValidSnapshot(competitive.State));
            } finally { UnityEngine.Object.DestroyImmediate(balance); }
        }
        [TestCase(WallKind.Standard)] [TestCase(WallKind.Iron)]
        [TestCase(WallKind.Magic)] [TestCase(WallKind.Diamond)]
        public void EveryNewBombRespectsEachWallDefenseAndConsumesOneAction(WallKind kind)
        {
            foreach(BombKind bomb in Enum.GetValues(typeof(BombKind))) {
                var e=new MatchEngine(Config(),new Six());var w=Add(e,kind);Ready(e);e.State.players[0].charge=5;
                var b=BombDefinition.Get(bomb,1);var d=WallDefinition.Get(kind);
                Assert.True(Send(e,CommandKind.Bomb,bomb,w.id).accepted,bomb.ToString());
                int damage=b.piercing?b.damage:Math.Max(0,b.damage-d.resistance);
                int expected=d.health-Math.Max(0,damage-(b.piercing?0:d.shield));
                Assert.AreEqual(Math.Max(0,expected),w.health,bomb.ToString());
                Assert.AreEqual(5-b.cost,e.State.players[0].charge);Assert.AreEqual(2,e.State.turn);
                Assert.True(MatchEngine.IsValidSnapshot(e.State));
            }
        }
        [Test] public void ThreeChargeBrickBombOpensStandardWallWithOneAction()
        {
            var e=new MatchEngine(Config(),new Six());var w=Add(e,WallKind.Standard);Ready(e);e.State.players[0].charge=3;
            Assert.True(Send(e,CommandKind.Bomb,BombKind.Brick,w.id).accepted);
            Assert.False(w.Alive);Assert.AreEqual(0,e.State.players[0].charge);Assert.AreEqual(1,e.State.activePlayer);
            Assert.True(MatchEngine.IsValidSnapshot(e.State));
        }
        [Test] public void AffordablePlantDestroysStandardWallAfterTwoSubsequentActions()
        {
            var e=new MatchEngine(Config(),new Six());var w=Add(e,WallKind.Standard);Ready(e);
            Assert.True(Send(e,CommandKind.Bomb,BombKind.Plant,w.id).accepted);Assert.AreEqual(60,w.health);
            Ready(e);Assert.True(Send(e,CommandKind.Move,target:new Cell(3,8)).accepted);Assert.AreEqual(30,w.health);
            Ready(e);Assert.True(Send(e,CommandKind.Move,target:new Cell(3,0)).accepted);Assert.False(w.Alive);
            Assert.True(MatchEngine.IsValidSnapshot(e.State));
        }
        [Test] public void OldAndNewEconomiesRoundTripWithoutChangingOldSave()
        {
            var path=Path.Combine(Path.GetTempPath(),"EscapeBalance-"+Guid.NewGuid().ToString("N"));
            try {
                var store=new MatchSaveStore(path,version:3);var old=new MatchEngine(new MatchConfig {rulesVersion=3,mode=MatchMode.Arcade});
                Assert.True(store.Save(old.State));string bytes=File.ReadAllText(store.PathName);
                var restored=store.Load();Assert.AreEqual(0,restored.config.balanceVersion);Assert.AreEqual(9,restored.players[0].wallsLeft);
                Assert.AreEqual(75,BombDefinition.Get(BombKind.Brick,restored.config.balanceVersion).damage);
                Assert.AreEqual(bytes,File.ReadAllText(store.PathName));
                var e=new MatchEngine(Config(),new Six());Add(e,WallKind.Iron);Ready(e);
                Assert.True(Send(e,CommandKind.Bomb,BombKind.Plant,1).accepted);Assert.True(store.Save(e.State));
                var current=store.Load();Assert.AreEqual(1,current.config.balanceVersion);Assert.AreEqual(1,current.config.Rematch().balanceVersion);
                Assert.AreEqual(110,current.walls.Single().health);Assert.AreEqual(2,current.walls.Single().plantTicks);
                Assert.True(MatchEngine.IsValidSnapshot(current));
                Assert.AreEqual(1,MatchSnapshots.Copy(current).config.balanceVersion);
            } finally { if(Directory.Exists(path))Directory.Delete(path,true); }
        }
        [Test] public void InvalidEconomyCannotDisguiseIncorrectInventory()
        {
            var c=Config();c.initialWalls=9;Assert.False(MatchEngine.ValidConfig(c));
            c=Config();c.balanceVersion=2;Assert.False(MatchEngine.ValidConfig(c));
            c=Config();c.mode=MatchMode.Competitive;Assert.False(MatchEngine.ValidConfig(c));
        }
        [Test] public void BotDefendsImmediateGoalWithSpecialWallAfterStandardInventoryIsEmpty()
        {
            var config=Config();config.firstPlayer=1;var e=new MatchEngine(config,new Six());
            for(int i=0;i<3;i++) {
                e.State.walls.Add(new WallState {id=i+1,owner=1,kind=WallKind.Standard,x=i*2,y=2,health=100});
                e.State.players[1].wallsLeft--;e.State.players[1].wallInventory[0]--;
            }
            e.State.players[0].position=new Cell(4,7);e.State.players[1].position=new Cell(4,4);Ready(e);
            Assert.True(MatchEngine.IsValidSnapshot(e.State));
            var choice=new OfflineBot().Decide(MatchSnapshots.Copy(e.State),MatchPacing.BotDecisionMilliseconds,CancellationToken.None);
            Assert.AreEqual(CommandKind.PlaceWall,choice.command.kind);
            Assert.AreNotEqual(WallKind.Standard,choice.command.wallKind);
            choice.command.id=e.State.lastCommandId+1;choice.command.player=1;choice.command.turn=e.State.turn;
            Assert.True(e.Execute(choice.command).accepted);Assert.Greater(BoardRules.GoalPath(e.State,0,false).Count,1);
            Assert.True(MatchEngine.IsValidSnapshot(e.State));
        }
    }
}
