using System;
using System.Collections.Generic;
namespace EscapeWay.Domain
{
    public enum WallKind { Standard, Iron, Magic, Diamond }
    public enum BombKind { Standard, Brick, Plant, Magic, Golden, Piercing }
    [Serializable] public sealed class WallDefinition
    {
        public WallKind kind; public int health, shield, resistance;
        public static WallDefinition Get(WallKind k)
        {
            if (!Enum.IsDefined(typeof(WallKind), k)) throw new ArgumentOutOfRangeException(nameof(k));
            return new WallDefinition { kind=k, health=k==WallKind.Iron?150:k==WallKind.Magic?80:100,
                shield=k==WallKind.Magic?40:0, resistance=k==WallKind.Diamond?20:0 };
        }
    }
    [Serializable] public sealed class BombDefinition
    {
        public BombKind kind; public int cost, damage, tickDamage; public bool piercing;
        public static BombDefinition Get(BombKind k, int balanceVersion = 0)
        {
            if (!Enum.IsDefined(typeof(BombKind), k)) throw new ArgumentOutOfRangeException(nameof(k));
            var costs = balanceVersion == 1 ? new[]{2,3,2,4,5,4} : new[]{3,4,3,4,5,5};
            var damage = balanceVersion == 1 ? new[]{60,100,40,60,150,100} : new[]{50,75,30,40,100,80};
            return new BombDefinition {kind=k,cost=costs[(int)k],damage=damage[(int)k],
                tickDamage=k==BombKind.Plant?(balanceVersion==1?30:20):0,piercing=k==BombKind.Piercing};
        }
        public static List<WallState> Targets(MatchState s, int id, BombKind k)
        {
            var result=new List<WallState>(); var main=s.walls.Find(w=>w.id==id&&w.Alive);
            if(main==null) return result;
            foreach(var w in s.walls) if(w.Alive&&(w.id==id||(!s.config.IsCampaign&&k==BombKind.Magic&&Math.Abs(w.x-main.x)+Math.Abs(w.y-main.y)<=1))) result.Add(w);
            return result;
        }
    }
    public static class MatchSnapshots
    {
        // No Unity objects or shared mutable collections cross the search-thread boundary.
        public static MatchState Copy(MatchState s)
        {
            var n=new MatchState {matchId=s.matchId, config=s.config.Copy(),phase=s.phase,activePlayer=s.activePlayer,turn=s.turn,
                die1=s.die1,die2=s.die2,stepsLeft=s.stepsLeft,openingBombRollsRemaining=s.openingBombRollsRemaining,
                handoverPending=s.handoverPending,lastCommandId=s.lastCommandId,
                winner=s.winner,finishReason=s.finishReason,scores=(int[])s.scores.Clone(),players=new PlayerState[2],
                telemetry=new MatchTelemetry { source=s.telemetry.source, actions=s.telemetry.actions, moves=s.telemetry.moves, wallsPlaced=s.telemetry.wallsPlaced, bombs=s.telemetry.bombs, rolls=s.telemetry.rolls, rejectedActions=s.telemetry.rejectedActions, previewRejections=s.telemetry.previewRejections, decisionSeconds=s.telemetry.decisionSeconds }};
            for(int i=0;i<2;i++){var p=s.players[i];n.players[i]=new PlayerState {position=p.position,wallsLeft=p.wallsLeft,charge=p.charge,bombsRemaining=p.bombsRemaining,secondsLeft=p.secondsLeft,
                coins=p.coins,maintenanceUsed=p.maintenanceUsed,shieldUntil=p.shieldUntil,skipTurn=p.skipTurn,stock=p.stock==null?null:(int[])p.stock.Clone(),recentPositions=new List<Cell>(p.recentPositions??new List<Cell>()),wallInventory=p.wallInventory==null?null:(int[])p.wallInventory.Clone()};}
            foreach(var w in s.walls)n.walls.Add(new WallState {id=w.id,owner=w.owner,x=w.x,y=w.y,orientation=w.orientation,kind=w.kind,health=w.health,shield=w.shield,plantTicks=w.plantTicks,plantAppliedTurn=w.plantAppliedTurn,shieldUntil=w.shieldUntil});
            return n;
        }
    }
}
