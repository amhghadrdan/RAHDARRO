using System;
using System.Collections.Generic;

namespace EscapeWay.Domain
{
    public enum BotStrategy { Racer, Builder, Defender, Explorer }
    [Serializable] public sealed class SimulationMatch
    {
        public int seed, variant, startingPlayer, winner, turns, walls, rejected, bombs;
        public MatchMode mode;
        public BotStrategy side0, side1;
        public string reason;
        public bool mirrored, invariantFailure, temporaryBlock;
    }
    public static class MatchSimulation
    {
        private static CommandResult Send(MatchEngine e, CommandKind kind, Cell target=default(Cell), int wall=-1, WallOrientation orientation=WallOrientation.Horizontal) =>
            e.Execute(new MatchCommand { id=e.State.lastCommandId+1,turn=e.State.turn,player=e.State.activePlayer,kind=kind,target=target,wallId=wall,orientation=orientation });
        public static SimulationMatch Play(int seed, int variant, MatchMode mode)
        {
            bool swapped=(variant&1)!=0, mirrored=(variant&2)!=0;
            int first=((variant==1||variant==2)?1:0);
            var a=(BotStrategy)(seed%4); var b=(BotStrategy)((seed/4)%4);
            var strategies=swapped?new[]{b,a}:new[]{a,b};
            var agents=new[]{new Random(seed+(swapped?31:17)),new Random(seed+(swapped?17:31))};
            var e=new MatchEngine(new MatchConfig { mode=mode,firstPlayer=first },new RandomDice(seed+73));
            bool blocked=false, invariant=false;
            for(int turn=0;turn<600&&e.State.phase!=MatchPhase.Finished;turn++)
            {
                Send(e,CommandKind.Ready); var s=e.State; int player=s.activePlayer; var r=agents[player];
                e.AdvanceClock(.5+r.NextDouble());
                if(s.phase==MatchPhase.Finished) break;
                if(mode==MatchMode.Arcade) Send(e,CommandKind.Roll);
                var path=BoardRules.GoalPath(s,player,false); var own=BoardRules.GoalPath(s,player); var enemy=BoardRules.GoalPath(s,1-player);
                if(path==null||path.Count==0) blocked=true;
                bool accepted=false;
                if(e.CanBomb&&r.NextDouble()<.55)
                {
                    WallState target=null; int benefit=0;
                    foreach(var w in s.walls)
                    {
                        if(!w.Alive) continue;
                        int hp=w.health; w.health=0; var after=BoardRules.GoalPath(s,player); w.health=hp;
                        int gain=after==null?0:own.Count-after.Count;
                        if(gain>benefit) { benefit=gain; target=w; }
                    }
                    if(target!=null) accepted=Send(e,CommandKind.Bomb,wall:target.id).accepted;
                }
                double wallChance=strategies[player]==BotStrategy.Racer?.03:strategies[player]==BotStrategy.Builder?.65:strategies[player]==BotStrategy.Defender?.8:.25;
                if(!accepted&&s.players[player].wallsLeft>0&&(path==null||r.NextDouble()<wallChance))
                {
                    double bestScore=0; Cell best=default(Cell); WallOrientation direction=default(WallOrientation); bool found=false;
                    for(int trial=0;trial<12;trial++)
                    {
                        int x=r.Next(8), y=r.Next(8);
                        if(player==1) { x=7-x; y=7-y; } if(mirrored) x=7-x;
                        var o=(WallOrientation)r.Next(2);
                        if(e.CanPlace(x,y,o)!="") continue;
                        var candidate=new WallState { id=1000,owner=player,x=x,y=y,orientation=o }; s.walls.Add(candidate);
                        var ownAfter=BoardRules.GoalPath(s,player); var enemyAfter=BoardRules.GoalPath(s,1-player); s.walls.RemoveAt(s.walls.Count-1);
                        double score=(enemyAfter.Count-enemy.Count)*2-(ownAfter.Count-own.Count)*1.7;
                        if(strategies[player]==BotStrategy.Explorer) score+=r.NextDouble()*2;
                        if(score>bestScore||path==null&&!found) { bestScore=score; best=new Cell(x,y); direction=o; found=true; }
                    }
                    if(found) accepted=Send(e,CommandKind.PlaceWall,best,orientation:direction).accepted;
                }
                if(!accepted&&path!=null&&path.Count>0)
                {
                    Cell target=path[0];
                    if(strategies[player]==BotStrategy.Explorer&&r.NextDouble()<.12)
                    {
                        var options=new List<Cell>(); foreach(var d in new[]{new Cell(0,1),new Cell(1,0),new Cell(0,-1),new Cell(-1,0)})
                        { var c=new Cell(s.players[player].position.x+d.x,s.players[player].position.y+d.y); if(BoardRules.CanStep(s,s.players[player].position,c)) options.Add(c); }
                        if(options.Count>0) target=options[r.Next(options.Count)];
                    }
                    accepted=Send(e,CommandKind.Move,target).accepted;
                }
                if(!accepted) e.AdvanceClock(s.players[player].secondsLeft); // No invented pass rule: immobility can time out.
                if(!BoardRules.HasGoalPath(s,0)||!BoardRules.HasGoalPath(s,1)||s.players[0].position==s.players[1].position) { invariant=true; break; }
            }
            var state=e.State;
            return new SimulationMatch { seed=seed,variant=variant,mode=mode,mirrored=mirrored,startingPlayer=first,side0=strategies[0],side1=strategies[1],
                winner=state.winner,turns=state.telemetry.actions,walls=state.telemetry.wallsPlaced,rejected=state.telemetry.rejectedActions,bombs=state.telemetry.bombs,
                reason=state.phase==MatchPhase.Finished?state.finishReason:"simulation-cap",invariantFailure=invariant,temporaryBlock=blocked };
        }
    }
}
