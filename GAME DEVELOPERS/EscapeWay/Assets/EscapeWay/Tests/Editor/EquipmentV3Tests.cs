using System;
using System.Linq;
using System.Threading;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using NUnit.Framework;
namespace EscapeWay.Tests
{
    public sealed class EquipmentV3Tests
    {
        private sealed class Six : IDiceSource {public int Next()=>6;}
        private static MatchEngine Game(MatchMode mode=MatchMode.Arcade)=>new MatchEngine(new MatchConfig {rulesVersion=3,solo=true,mode=mode},new Six());
        private static CommandResult Send(MatchEngine e,CommandKind kind,Cell target=default,int wallId=-1,BombKind bomb=BombKind.Standard,WallKind wall=WallKind.Standard)
        {var s=e.State;return e.Execute(new MatchCommand {id=s.lastCommandId+1,turn=s.turn,player=s.activePlayer,kind=kind,target=target,wallId=wallId,bombKind=bomb,wallKind=wall});}
        private static void Ready(MatchEngine e){if(e.State.handoverPending)Assert.True(Send(e,CommandKind.Ready).accepted);if(e.State.phase==MatchPhase.AwaitRoll)Assert.True(Send(e,CommandKind.Roll).accepted);}
        private static WallState Add(MatchEngine e,WallKind kind,int x=3,int y=3,int owner=1)
        {var d=WallDefinition.Get(kind);var w=new WallState {id=e.State.walls.Count+1,owner=owner,x=x,y=y,kind=kind,health=d.health,shield=d.shield};e.State.walls.Add(w);e.State.players[owner].wallsLeft--;e.State.players[owner].wallInventory[(int)kind]--;return w;}
        [TestCase(WallKind.Standard)] [TestCase(WallKind.Iron)] [TestCase(WallKind.Magic)] [TestCase(WallKind.Diamond)]
        public void EveryBombAgainstEachWall(WallKind kind)
        {
            foreach(BombKind bomb in Enum.GetValues(typeof(BombKind)))
            {
                var e=Game();var w=Add(e,kind);Ready(e);e.State.players[0].charge=5;var b=BombDefinition.Get(bomb);var d=WallDefinition.Get(kind);
                var result=Send(e,CommandKind.Bomb,wallId:w.id,bomb:bomb);Assert.True(result.accepted,bomb.ToString());
                int amount=b.piercing?b.damage:Math.Max(0,b.damage-d.resistance);int shield=b.piercing?d.shield:Math.Max(0,d.shield-amount);int hp=Math.Max(0,d.health-Math.Max(0,amount-(b.piercing?0:d.shield)));
                Assert.AreEqual(hp,w.health,bomb+" health");Assert.AreEqual(shield,w.shield,bomb+" shield");Assert.AreEqual(5-b.cost,e.State.players[0].charge);Assert.AreEqual(2,e.State.turn);
                Assert.True(result.events.Any(v=>v.kind=="damage"&&v.healthBefore==d.health&&v.healthAfter==hp));Assert.True(MatchEngine.IsValidSnapshot(e.State));
            }
        }
        [Test] public void ExactInventoryAndNoCostForRejectedOrRepeatedCommands()
        {
            var e=Game();Ready(e);CollectionAssert.AreEqual(new[]{6,1,1,1},e.State.players[0].wallInventory);
            Assert.False(Send(e,CommandKind.Bomb,wallId:99).accepted);Assert.AreEqual(2,e.State.players[0].charge);
            Assert.False(Send(e,CommandKind.PlaceWall,new Cell(-1,0),wall:WallKind.Iron).accepted);Assert.AreEqual(1,e.State.players[0].wallInventory[1]);
            Assert.True(Send(e,CommandKind.PlaceWall,new Cell(3,3),wall:WallKind.Iron).accepted);Assert.AreEqual(150,e.State.walls[0].health);Assert.AreEqual(0,e.State.players[0].wallInventory[1]);
            var command=new MatchCommand {id=e.State.lastCommandId,turn=1,player=0,kind=CommandKind.PlaceWall,target=new Cell(0,0)};Assert.False(e.Execute(command).accepted);Assert.AreEqual(1,e.State.walls.Count);
        }
        [Test] public void PlantTicksAtEndOfNextTwoTurnsAndRefreshDoesNotStack()
        {
            var e=Game();var w=Add(e,WallKind.Iron);Ready(e);e.State.players[0].charge=5;
            Assert.True(Send(e,CommandKind.Bomb,wallId:w.id,bomb:BombKind.Plant).accepted);Assert.AreEqual(120,w.health);Assert.AreEqual(2,w.plantTicks);
            Ready(e);Assert.True(Send(e,CommandKind.Move,new Cell(3,8)).accepted);Assert.AreEqual(100,w.health);Assert.AreEqual(1,w.plantTicks);
            Ready(e);e.State.players[0].charge=5;Assert.True(Send(e,CommandKind.Bomb,wallId:w.id,bomb:BombKind.Plant).accepted);Assert.AreEqual(70,w.health);Assert.AreEqual(2,w.plantTicks);
            Ready(e);Send(e,CommandKind.Move,new Cell(4,8));Assert.AreEqual(50,w.health);Ready(e);Send(e,CommandKind.Move,new Cell(3,0));Assert.AreEqual(30,w.health);Assert.AreEqual(0,w.plantTicks);
        }
        [TestCase(WallKind.Standard,30)] [TestCase(WallKind.Iron,80)] [TestCase(WallKind.Magic,50)] [TestCase(WallKind.Diamond,90)]
        public void PlantDefenseAppliesToAllHits(WallKind k,int expected)
        {var e=Game();var w=Add(e,k);Ready(e);e.State.players[0].charge=5;Send(e,CommandKind.Bomb,wallId:w.id,bomb:BombKind.Plant);Ready(e);Send(e,CommandKind.Move,new Cell(3,8));Ready(e);Send(e,CommandKind.Move,new Cell(3,0));Assert.AreEqual(expected,w.health);}
        [Test] public void MagicAffectsAdjacentFriendlyButNotDistantWalls()
        {
            var e=Game();var main=Add(e,WallKind.Standard,3,3);var own=Add(e,WallKind.Iron,3,4,0);var far=Add(e,WallKind.Magic,6,6);
            Ready(e);e.State.players[0].charge=5;Send(e,CommandKind.Bomb,wallId:main.id,bomb:BombKind.Magic);
            Assert.AreEqual(60,main.health);Assert.AreEqual(110,own.health);Assert.AreEqual(80,far.health);Assert.AreEqual(40,far.shield);Assert.AreEqual(1,e.State.players[0].charge);
        }
        [Test] public void CompetitiveRejectsAllSpecialEquipment()
        {var e=Game(MatchMode.Competitive);Ready(e);CollectionAssert.AreEqual(new[]{9,0,0,0},e.State.players[0].wallInventory);Assert.False(Send(e,CommandKind.PlaceWall,new Cell(3,3),wall:WallKind.Magic).accepted);Assert.False(e.CanUseBomb(BombKind.Standard));}
        [Test] public void SearchSnapshotIsIndependentAndBotWinsImmediateGoalWithoutLookingAtFutureDice()
        {
            var e=Game(MatchMode.Competitive);e.State.players[0].position=new Cell(4,7);e.State.players[1].position=new Cell(0,8);Ready(e);var copy=MatchSnapshots.Copy(e.State);
            var result=new OfflineBot().Decide(copy,100,CancellationToken.None);Assert.AreEqual(CommandKind.Move,result.command.kind);Assert.AreEqual(new Cell(4,8),result.command.target);
            Assert.AreEqual(new Cell(4,7),e.State.players[0].position);Assert.AreEqual(9,e.State.players[0].wallsLeft);
        }
        [Test] public void CancellationAndInvalidSnapshotFieldsAreRejected()
        {
            var e=Game();Ready(e);var cancel=new CancellationTokenSource();cancel.Cancel();Assert.Throws<OperationCanceledException>(()=>new OfflineBot().Decide(MatchSnapshots.Copy(e.State),750,cancel.Token));
            e.State.players[0].wallInventory[3]=2;Assert.False(MatchEngine.IsValidSnapshot(e.State));e.State.players[0].wallInventory[3]=1;Add(e,WallKind.Magic).shield=41;Assert.False(MatchEngine.IsValidSnapshot(e.State));
        }
        [Test] public void RunningWorkerCancelsWithoutChangingTheLiveMatch()
        {
            var e=Game(MatchMode.Competitive);Ready(e);var live=e.State;var snapshot=MatchSnapshots.Copy(live);
            using(var cancellation=new CancellationTokenSource())using(var started=new ManualResetEventSlim())
            {
                var worker=System.Threading.Tasks.Task.Run(()=>{started.Set();return new OfflineBot().Decide(snapshot,750,cancellation.Token);});
                Assert.True(started.Wait(1000));Thread.Sleep(30);cancellation.Cancel();
                Assert.True(SpinWait.SpinUntil(()=>worker.IsCompleted,1000),"Search did not stop after cancellation");
                Assert.True(worker.IsCanceled||(worker.IsFaulted&&worker.Exception.InnerExceptions.Any(x=>x is OperationCanceledException)));
                Assert.AreEqual(1,live.turn);Assert.AreEqual(new Cell(4,0),live.players[0].position);Assert.IsEmpty(live.walls);
            }
        }
        [Test] public void V3SavePreservesV2AndRoundTripsDefenseInventoryAndPlant()
        {
            string path=System.IO.Path.Combine(System.IO.Path.GetTempPath(),Guid.NewGuid().ToString());
            try{var old=Game(MatchMode.Competitive);old.State.config.rulesVersion=2;var v2=new MatchSaveStore(path);Assert.True(v2.Save(old.State));string bytes=System.IO.File.ReadAllText(v2.PathName);
                var e=Game();var w=Add(e,WallKind.Magic);w.plantTicks=2;w.plantAppliedTurn=1;var v3=new MatchSaveStore(path,version:3);Assert.True(v3.Save(e.State));var s=v3.Load();Assert.NotNull(s);Assert.AreEqual(40,s.walls[0].shield);Assert.AreEqual(2,s.walls[0].plantTicks);Assert.AreEqual(bytes,System.IO.File.ReadAllText(v2.PathName));}
            finally{if(System.IO.Directory.Exists(path))System.IO.Directory.Delete(path,true);}
        }
    }
}
