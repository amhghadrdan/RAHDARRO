using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading;

namespace EscapeWay.Domain
{
    public interface IBotAgent { BotDecision Decide(MatchState snapshot, int milliseconds, CancellationToken cancellation); }
    public sealed class BotDecision
    {
        public string matchId; public int turn, player, depth, nodes; public double milliseconds;
        public MatchCommand command;
    }
    public sealed class OfflineBot : IBotAgent
    {
        private Stopwatch timer;
        private CancellationToken token;
        private int limit, rootPlayer, nodes;
        private readonly Dictionary<string,double> cache=new Dictionary<string,double>();
        private sealed class Candidate { public MatchCommand command; public MatchState next; public double score; }
        private void Check() { token.ThrowIfCancellationRequested(); if(timer.ElapsedMilliseconds>=limit)throw new TimeoutException(); }
        public BotDecision Decide(MatchState snapshot,int milliseconds,CancellationToken cancellation)
        {
            // Each invocation owns its state. An agent instance is never used by two workers.
            timer=Stopwatch.StartNew();token=cancellation;limit=Math.Max(1,Math.Min(735,milliseconds));rootPlayer=snapshot.activePlayer;nodes=0;cache.Clear();
            var result=new BotDecision {matchId=snapshot.matchId,turn=snapshot.turn,player=rootPlayer};
            if(snapshot.phase==MatchPhase.Finished||snapshot.handoverPending)return result;
            if (snapshot.config.IsCampaign)
            {
                result.command = DecideCampaign(snapshot);
                result.nodes = nodes;
                result.milliseconds = timer.Elapsed.TotalMilliseconds;
                return result;
            }
            if(snapshot.phase==MatchPhase.AwaitRoll)result.command=new MatchCommand {kind=CommandKind.Roll};
            else
            {
                var p=snapshot.players[rootPlayer].position;
                var path=BoardRules.GoalPath(snapshot,rootPlayer,false);
                if(path!=null&&path.Count>0)result.command=new MatchCommand {kind=CommandKind.Move,target=path[0]};
                else foreach(var d in Directions)if(BoardRules.CanStep(snapshot,p,new Cell(p.x+d.x,p.y+d.y))){result.command=new MatchCommand {kind=CommandKind.Move,target=new Cell(p.x+d.x,p.y+d.y)};break;}
                try
                {
                    var choices=Candidates(snapshot,true);
                    if(choices.Count>0)result.command=choices[0].command;
                    for(int depth=1;depth<=6;depth++)
                    {
                        double best=double.NegativeInfinity; MatchCommand completed=null;
                        foreach(var c in choices)
                        {
                            Check();double score=Search(c.next,depth-1,double.NegativeInfinity,double.PositiveInfinity);
                            if(score>best){best=score;completed=c.command;}
                        }
                        if(completed!=null){result.command=completed;result.depth=depth;}
                        if(best>90000)break;
                    }
                }
                catch(TimeoutException) { }
            }
            token.ThrowIfCancellationRequested();result.nodes=nodes;result.milliseconds=timer.Elapsed.TotalMilliseconds;return result;
        }
        private MatchCommand DecideCampaign(MatchState state)
        {
            token.ThrowIfCancellationRequested();
            if (state.IsOpeningBombRoll) return new MatchCommand { kind = CommandKind.Roll };

            var pawn = state.players[rootPlayer];
            var moves = new List<Cell>(CampaignRules.LegalMoves(state));
            // Test the cells nearest the goal first when the time budget is tight.
            moves.Sort((a, b) => GoalDistance(a, state).CompareTo(GoalDistance(b, state)));
            MatchCommand best = moves.Count > 0
                ? new MatchCommand { kind = CommandKind.Move, target = moves[0] }
                : new MatchCommand { kind = CommandKind.EndTurn };

            double bestScore = double.NegativeInfinity;
            void Consider(MatchCommand command)
            {
                Check();
                var next = MatchSnapshots.Copy(state);
                command.id = state.lastCommandId + 1;
                command.player = rootPlayer;
                command.turn = state.turn;
                if (!MatchEngine.Search(next).Execute(command).accepted) return;
                nodes++;
                double score = Evaluate(next, rootPlayer);
                if (next.phase != MatchPhase.Finished)
                {
                    if (next.activePlayer == rootPlayer) score += 110;
                    if (next.players[rootPlayer].skipTurn) score -= 180;
                    if (command.kind == CommandKind.Move || next.players[rootPlayer].position != pawn.position) score += 15;
                    if (command.kind == CommandKind.UseItem || command.kind == CommandKind.Bomb) score -= 25;
                    if (command.kind == CommandKind.UseItem && command.item == CampaignItem.Shield)
                    {
                        var enemy = state.players[1 - rootPlayer];
                        if (command.wallId == -1 && enemy.stock[(int)CampaignItem.Shock] > 0) score += 130;
                        if (command.wallId != -1 && enemy.bombsRemaining > 0) score += 50;
                    }
                }
                if (score <= bestScore) return;
                bestScore = score;
                best = command;
            }

            try
            {
                if (moves.Count == 0) Consider(best);
                foreach (var target in moves) Consider(new MatchCommand { kind = CommandKind.Move, target = target });

                var enemyRoute = BoardRules.GoalPath(state, 1 - rootPlayer);
                var from = state.players[1 - rootPlayer].position;
                var anchors = new HashSet<int>();
                if (enemyRoute != null && pawn.wallsLeft > 0)
                    foreach (var to in enemyRoute)
                    {
                        if (from.x == to.x)
                        {
                            AddAnchor(anchors, from.x, Math.Min(from.y, to.y), 0);
                            AddAnchor(anchors, from.x - 1, Math.Min(from.y, to.y), 0);
                        }
                        else
                        {
                            AddAnchor(anchors, Math.Min(from.x, to.x), from.y, 1);
                            AddAnchor(anchors, Math.Min(from.x, to.x), from.y - 1, 1);
                        }
                        from = to;
                    }
                foreach (int packed in anchors)
                    Consider(new MatchCommand { kind = CommandKind.PlaceWall, target = new Cell(packed % 8, packed / 8 % 8),
                        orientation = (WallOrientation)(packed / 64), wallKind = state.config.campaign.wallKind });

                foreach (var wall in state.walls)
                    if (wall.Alive)
                    {
                        for (int sku = 0; sku < CampaignRules.BombTypes; sku++)
                            if (pawn.stock[sku] > 0 && pawn.bombsRemaining > 0)
                                Consider(new MatchCommand { kind = CommandKind.Bomb, wallId = wall.id, bombKind = (BombKind)sku });
                    }
                    else if (wall.owner == rootPlayer && pawn.stock[(int)CampaignItem.Repair] > 0)
                        Consider(new MatchCommand { kind = CommandKind.UseItem, item = CampaignItem.Repair, wallId = wall.id });

                if (pawn.stock[(int)CampaignItem.Shield] > 0)
                {
                    Consider(new MatchCommand { kind = CommandKind.UseItem, item = CampaignItem.Shield });
                    foreach (var wall in state.walls)
                        if (wall.owner == rootPlayer && wall.Alive && wall.health <= state.config.campaign.wallHealth / 2)
                            Consider(new MatchCommand { kind = CommandKind.UseItem, item = CampaignItem.Shield, wallId = wall.id });
                }
                if (pawn.stock[(int)CampaignItem.Shock] > 0)
                    Consider(new MatchCommand { kind = CommandKind.UseItem, item = CampaignItem.Shock });
                if (pawn.stock[(int)CampaignItem.Portal] > 0)
                    for (int y = -2; y <= 2; y++)
                        for (int x = -2; x <= 2; x++)
                            if (Math.Abs(x) + Math.Abs(y) <= 2)
                                Consider(new MatchCommand { kind = CommandKind.UseItem, item = CampaignItem.Portal, target = new Cell(pawn.position.x + x, pawn.position.y + y) });
            }
            catch (TimeoutException) { }
            token.ThrowIfCancellationRequested();
            return best;
        }

        private int GoalDistance(Cell cell, MatchState state) => state.config.goal == GoalRule.Center
            ? Math.Abs(cell.x - 4) + Math.Abs(cell.y - 4) : rootPlayer == 0 ? 8 - cell.y : cell.y;

        private double Search(MatchState s,int depth,double alpha,double beta)
        {
            Check();nodes++;
            if(s.phase==MatchPhase.Finished)return s.winner==rootPlayer?100000+depth:-100000-depth;
            if(depth<=0)return Evaluate(s,rootPlayer);
            string key=Key(s,depth); if(cache.TryGetValue(key,out var value))return value;
            if(s.phase==MatchPhase.AwaitRoll)
            {
                value=ExpectedRollValue(s,depth);
                cache[key]=value;return value;
            }
            var choices=Candidates(s,false); if(choices.Count==0)return Evaluate(s,rootPlayer)+(s.activePlayer==rootPlayer?-2000:2000);
            bool max=s.activePlayer==rootPlayer;value=max?double.NegativeInfinity:double.PositiveInfinity;bool cut=false;
            foreach(var c in choices)
            {
                double score=Search(c.next,depth-1,alpha,beta);value=max?Math.Max(value,score):Math.Min(value,score);
                if(max)alpha=Math.Max(alpha,value);else beta=Math.Min(beta,value);
                if(beta<=alpha){cut=true;break;}
            }
            if(!cut)cache[key]=value;return value;
        }
        private double ExpectedRollValue(MatchState state, int depth)
        {
            // Both opening quotas are known before the bot searches moves.
            // Only older charge-based matches roll during the search.
            int high = 0;
            for (int first = 1; first <= 6; first++)
                for (int second = 1; second <= 6; second++)
                    if (first + second >= state.config.chargeHighThreshold) high++;
            double lowValue = high == 36 ? 0 : (36 - high) / 36.0 * SearchRollOutcome(state, depth, 1, 1);
            return lowValue + high / 36.0 * SearchRollOutcome(state, depth, 6, 6);
        }

        private double SearchRollOutcome(MatchState state, int depth, int first, int second)
        {
            var next = MatchSnapshots.Copy(state);
            next.handoverPending = false;
            MatchEngine.Search(next).ApplyRoll(first, second);
            return Search(next, depth, double.NegativeInfinity, double.PositiveInfinity);
        }
        private static readonly Cell[] Directions={new Cell(0,1),new Cell(1,0),new Cell(0,-1),new Cell(-1,0)};
        private List<Candidate> Candidates(MatchState s,bool root)
        {
            var commands=new List<MatchCommand>();var p=s.players[s.activePlayer].position;
            foreach(var d in Directions){var to=new Cell(p.x+d.x,p.y+d.y);if(BoardRules.CanStep(s,p,to))commands.Add(new MatchCommand {kind=CommandKind.Move,target=to});}
            var engine=MatchEngine.Search(s);
            if(s.players[s.activePlayer].wallsLeft>0)
            {
                var anchors=new HashSet<int>();
                // Consider the first six edges on both shortest routes, including detours around the pawn.
                for(int player=0;player<2;player++)
                {
                    var path=BoardRules.GoalPath(s,player);var a=s.players[player].position;
                    if(path==null)continue;
                    for(int i=0;i<Math.Min(6,path.Count);i++)
                    {
                        var b=path[i];if(a.x==b.x){AddAnchor(anchors,a.x,Math.Min(a.y,b.y),0);AddAnchor(anchors,a.x-1,Math.Min(a.y,b.y),0);}
                        else {AddAnchor(anchors,Math.Min(a.x,b.x),a.y,1);AddAnchor(anchors,Math.Min(a.x,b.x),a.y-1,1);}a=b;
                    }
                }
                foreach(int packed in anchors)
                {
                    Check();int x=packed%8,y=packed/8%8;var o=(WallOrientation)(packed/64);
                    // Preserve rare equipment unless a route gain justifies placing it. All types remain legal.
                    for(int k=0;k<(s.config.rulesVersion==3&&s.config.mode==MatchMode.Arcade?4:1);k++)
                        if((s.players[s.activePlayer].wallInventory==null||s.players[s.activePlayer].wallInventory[k]>0) && engine.CanPlace(x,y,o,(WallKind)k)=="")
                            commands.Add(new MatchCommand {kind=CommandKind.PlaceWall,target=new Cell(x,y),orientation=o,wallKind=(WallKind)k});
                }
            }
            if(s.config.mode==MatchMode.Arcade)
                for(int k=0;k<(s.config.rulesVersion==3?6:1);k++)if(engine.CanUseBomb((BombKind)k))
                    foreach(var w in s.walls)if(w.Alive)commands.Add(new MatchCommand {kind=CommandKind.Bomb,wallId=w.id,bombKind=(BombKind)k});
            var candidates=new List<Candidate>();
            foreach(var c in commands)
            {
                Check();var n=MatchSnapshots.Copy(s);n.handoverPending=false;c.id=n.lastCommandId+1;c.player=n.activePlayer;c.turn=n.turn;
                if(!MatchEngine.Search(n).Execute(c).accepted)continue;
                n.handoverPending=false; double score=Evaluate(n,s.activePlayer);
                candidates.Add(new Candidate {command=c,next=n,score=score});
            }
            candidates.Sort((a,b)=>b.score.CompareTo(a.score));
            // Equipment variants must not crowd every pawn move out of the search beam.
            var diverse=new List<Candidate>();var families=new HashSet<string>();
            foreach(var candidate in candidates)
            {
                var c=candidate.command;string family=c.kind+":"+c.target+":"+c.orientation+":"+c.wallId;
                if(families.Add(family))diverse.Add(candidate);
            }
            int beam=root?12:6;if(diverse.Count>beam)diverse.RemoveRange(beam,diverse.Count-beam);
            return diverse;
        }
        private static void AddAnchor(HashSet<int> a,int x,int y,int o){if(x>=0&&x<8&&y>=0&&y<8)a.Add(x+8*y+64*o);}
        public static double Evaluate(MatchState s,int player)
        {
            if(s.phase==MatchPhase.Finished)return s.winner==player?100000:-100000;
            int other=1-player;
            int own=BoardRules.GoalPath(s,player)?.Count??90,opp=BoardRules.GoalPath(s,other)?.Count??90;
            int ownLegal=BoardRules.GoalPath(s,player,false)?.Count??90,oppLegal=BoardRules.GoalPath(s,other,false)?.Count??90;
            int ownBombResource = s.config.useOpeningBombQuota ? s.players[player].bombsRemaining : s.players[player].charge;
            int opponentBombResource = s.config.useOpeningBombQuota ? s.players[other].bombsRemaining : s.players[other].charge;
            double value=140*(opp-own)+5*(s.players[player].wallsLeft-s.players[other].wallsLeft)+3*(ownBombResource-opponentBombResource);
            value+=15*((oppLegal-opp)-(ownLegal-own));
            if (s.config.IsCampaign)
                foreach (var wall in s.walls)
                    value += 50.0 * wall.health / s.config.campaign.wallHealth * (wall.owner == player ? 1 : -1);
            if(s.players[player].recentPositions!=null)foreach(var c in s.players[player].recentPositions)if(c==s.players[player].position)value-=18;
            if(s.players[other].recentPositions!=null)foreach(var c in s.players[other].recentPositions)if(c==s.players[other].position)value+=18;
            if(s.activePlayer==player&&ownLegal==1)value+=1200;if(s.activePlayer==other&&oppLegal==1)value-=1200;
            foreach(var w in s.walls)if(w.Alive)value+=(w.owner==player?1:-1)*(.015*(w.health+w.shield)-.2*w.plantTicks);
            return value;
        }
        private static string Key(MatchState s,int depth)
        {
            var b=new StringBuilder();b.Append(depth).Append(':').Append(s.activePlayer).Append(':').Append((int)s.phase);
            foreach(var p in s.players){b.Append('|').Append(p.position.GetHashCode()).Append(',').Append(s.config.useOpeningBombQuota ? p.bombsRemaining : p.charge);if(p.wallInventory!=null)foreach(var n in p.wallInventory)b.Append(',').Append(n);if(p.recentPositions!=null)foreach(var c in p.recentPositions)b.Append('/').Append(c.GetHashCode());}
            foreach(var w in s.walls)b.Append(';').Append(w.id).Append(',').Append(w.x+8*w.y+64*(int)w.orientation).Append(',').Append((int)w.kind).Append(',').Append(w.health).Append(',').Append(w.shield).Append(',').Append(w.plantTicks).Append(',').Append(w.plantAppliedTurn==s.turn?1:0);
            return b.ToString();
        }
    }
}
