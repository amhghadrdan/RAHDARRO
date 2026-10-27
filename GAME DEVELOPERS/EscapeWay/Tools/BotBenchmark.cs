using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using EscapeWay.Domain;

// Compiled with Unity's Mono against the identical pure-domain sources used by the APK.
public static class BotBenchmark
{
    private static MatchCommand Stamp(MatchState s,MatchCommand c){c.id=s.lastCommandId+1;c.player=s.activePlayer;c.turn=s.turn;return c;}
    private static MatchCommand Greedy(MatchState s,int strategy,Random random)
    {
        var engine=new MatchEngine(s);var commands=new List<MatchCommand>();var a=s.players[s.activePlayer].position;
        foreach(var d in new[]{new Cell(0,1),new Cell(1,0),new Cell(0,-1),new Cell(-1,0)}){var to=new Cell(a.x+d.x,a.y+d.y);if(BoardRules.CanStep(s,a,to))commands.Add(new MatchCommand {kind=CommandKind.Move,target=to});}
        if(s.players[s.activePlayer].wallsLeft>0)
        {
            var path=BoardRules.GoalPath(s,1-s.activePlayer);var previous=s.players[1-s.activePlayer].position;
            var anchors=new HashSet<int>();
            foreach(var next in (path??new List<Cell>()).Take(4))
            {
                for(int k=0;k<2;k++){int x=previous.x==next.x?previous.x-k:Math.Min(previous.x,next.x),y=previous.x==next.x?Math.Min(previous.y,next.y):previous.y-k;
                    if(x>=0&&x<8&&y>=0&&y<8)anchors.Add(x+8*y+64*(previous.x==next.x?0:1));}previous=next;
            }
            foreach(int v in anchors)for(int k=0;k<4;k++)if(s.players[s.activePlayer].wallInventory[k]>0&&engine.CanPlace(v%8,v/8%8,(WallOrientation)(v/64),(WallKind)k)=="")commands.Add(new MatchCommand {kind=CommandKind.PlaceWall,target=new Cell(v%8,v/8%8),orientation=(WallOrientation)(v/64),wallKind=(WallKind)k});
        }
        for(int k=0;k<6;k++)if(engine.CanUseBomb((BombKind)k))foreach(var w in s.walls)if(w.Alive)commands.Add(new MatchCommand {kind=CommandKind.Bomb,wallId=w.id,bombKind=(BombKind)k});
        MatchCommand best=null;double score=double.NegativeInfinity;
        foreach(var c in commands)
        {
            var n=MatchSnapshots.Copy(s);var e=new MatchEngine(n);if(!e.Execute(Stamp(n,c)).accepted)continue;
            double value=OfflineBot.Evaluate(n,s.activePlayer);
            if(strategy==0&&c.kind==CommandKind.Move)value+=60;
            if(strategy==1&&c.kind==CommandKind.PlaceWall)value+=35;
            if(strategy==2&&c.kind==CommandKind.Bomb)value+=30;
            if(strategy==3)value+=random.NextDouble()*25;
            if(value>score){score=value;best=c;}
        }
        return best;
    }
    private static MatchCommand Baseline(MatchState s,int strategy,Random random)
    {
        var e=new MatchEngine(s);int player=s.activePlayer;var path=BoardRules.GoalPath(s,player,false);var own=BoardRules.GoalPath(s,player);var enemy=BoardRules.GoalPath(s,1-player);
        if(path!=null&&path.Count==1)return new MatchCommand {kind=CommandKind.Move,target=path[0]};
        if(s.config.mode==MatchMode.Arcade)
        {
            MatchCommand attack=null;double bestGain=0;
            for(int k=0;k<6;k++)if(e.CanUseBomb((BombKind)k))foreach(var w in s.walls)if(w.Alive)
            {
                var n=MatchSnapshots.Copy(s);var c=new MatchCommand {kind=CommandKind.Bomb,wallId=w.id,bombKind=(BombKind)k};new MatchEngine(n).Execute(Stamp(n,c));
                double gain=(own.Count-BoardRules.GoalPath(n,player).Count)*2-(enemy.Count-BoardRules.GoalPath(n,1-player).Count)*1.7;
                // Favor efficient ongoing damage when an obstructing wall is not destroyed by one hit.
                if(gain==0&&w.owner!=player&&own.Count>8)gain=.15*(w.health-n.walls.Find(v=>v.id==w.id).health)/BombDefinition.Get((BombKind)k,s.config.balanceVersion).cost;
                if(gain>bestGain){bestGain=gain;attack=c;}
            }
            if(attack!=null&&(strategy==2||random.NextDouble()<.55))return attack;
        }
        double wallChance=new[]{.03,.65,.8,.25}[strategy];
        if(s.players[player].wallsLeft>0&&(path==null||random.NextDouble()<wallChance))
        {
            MatchCommand wall=null;double best=0;
            for(int trial=0;trial<12;trial++)
            {
                int x=random.Next(8),y=random.Next(8);if(player==1){x=7-x;y=7-y;}var o=(WallOrientation)random.Next(2);
                int kind=0;for(int k=0;k<4;k++)if(s.players[player].wallInventory[k]>0)kind=k;
                if(e.CanPlace(x,y,o,(WallKind)kind)!="")continue;
                var n=MatchSnapshots.Copy(s);
                var c=new MatchCommand {kind=CommandKind.PlaceWall,target=new Cell(x,y),orientation=o,wallKind=(WallKind)kind};new MatchEngine(n).Execute(Stamp(n,c));
                double score=(BoardRules.GoalPath(n,1-player).Count-enemy.Count)*2-(BoardRules.GoalPath(n,player).Count-own.Count)*1.7;
                if(strategy==3)score+=random.NextDouble()*2;
                if(score>best||path==null&&wall==null){best=score;wall=c;}
            }
            if(wall!=null)return wall;
        }
        return path!=null&&path.Count>0?new MatchCommand {kind=CommandKind.Move,target=path[0]}:null;
    }
    public static int Main(string[] args)
    {
        int budget=args.Length>0?int.Parse(args[0]):40;
        string output=args.Length>1?args[1]:"Documentation/V04Implementation/BotBenchmark.json";
        bool greedy=args.Length>2&&args[2]=="greedy";
        int seedCount=args.Length>3?int.Parse(args[3]):100;
        int profile=args.Length>4?int.Parse(args[4]):0;
        if(seedCount<1||seedCount>1000||profile<0||profile>1)throw new ArgumentException("Invalid benchmark parameters");
        Directory.CreateDirectory(Path.GetDirectoryName(output));var records=new List<string>();var total=System.Diagnostics.Stopwatch.StartNew();
        foreach(MatchMode mode in Enum.GetValues(typeof(MatchMode)))
        {
            if(args.Length>5&&!string.IsNullOrEmpty(args[5])&&mode.ToString()!=args[5])continue;
            int wins=0,losses=0,draws=0;double maxMs=0;int maxTurn=0;
            for(int seed=0;seed<seedCount;seed++)for(int mirror=0;mirror<2;mirror++)
            {
                var engine=new MatchEngine(new MatchConfig {rulesVersion=3,solo=true,mode=mode,balanceVersion=mode==MatchMode.Arcade?profile:0,initialWalls=mode==MatchMode.Arcade&&profile==1?6:9,totalSeconds=7200,firstPlayer=seed%2},new RandomDice(20261023+seed));var random=new Random(seed);int bot=mirror;int turns=0;double decisionMs=0;
                while(engine.State.phase!=MatchPhase.Finished&&engine.State.turn<=200)
                {
                    var s=engine.State; if(s.handoverPending)engine.Execute(Stamp(s,new MatchCommand {kind=CommandKind.Ready}));
                    if(s.phase==MatchPhase.AwaitRoll){engine.Execute(Stamp(s,new MatchCommand {kind=CommandKind.Roll}));continue;}
                    MatchCommand command;var watch=System.Diagnostics.Stopwatch.StartNew();
                    if(s.activePlayer==bot){var d=new OfflineBot().Decide(MatchSnapshots.Copy(s),budget,CancellationToken.None);command=d.command;decisionMs=Math.Max(decisionMs,d.milliseconds);}
                    else command=greedy?Greedy(s,seed%4,random):Baseline(s,seed%4,random);
                    engine.AdvanceClock(watch.Elapsed.TotalSeconds);
                    if(command==null){engine.AdvanceClock(s.players[s.activePlayer].secondsLeft);break;}
                    if(!engine.Execute(Stamp(s,command)).accepted)throw new Exception("Invalid bot action");
                    if(!MatchEngine.IsValidSnapshot(s))throw new Exception("Invalid snapshot");turns=s.turn;
                }
                int winner=engine.State.winner;if(winner==bot)wins++;else if(winner>=0)losses++;else draws++;maxMs=Math.Max(maxMs,decisionMs);maxTurn=Math.Max(maxTurn,turns);
                records.Add("{\"mode\":\""+mode+"\",\"seed\":"+seed+",\"botPlayer\":"+bot+",\"baseline\":"+(seed%4)+",\"winner\":"+winner+",\"turns\":"+turns+",\"reason\":\""+engine.State.finishReason+"\",\"walls\":"+engine.State.telemetry.wallsPlaced+",\"bombs\":"+engine.State.telemetry.bombs+",\"moves\":"+engine.State.telemetry.moves+",\"maxDecisionMs\":"+decisionMs.ToString("F3",System.Globalization.CultureInfo.InvariantCulture)+"}");
                if((seed*2+mirror+1)%10==0)Console.WriteLine(mode+" "+(seed*2+mirror+1)+"/"+(seedCount*2)+" wins="+wins+" losses="+losses+" draws="+draws+" elapsed="+total.Elapsed.TotalSeconds.ToString("F0"));
                File.WriteAllText(output,"{\"baselineProfile\":\""+(greedy?"exhaustive-greedy":"updated-racer-builder-defender-explorer")+"\",\"balanceVersion\":"+profile+",\"seedCount\":"+seedCount+",\"budgetMs\":"+budget+",\"requiredWinRate\":0.8,\"mirrored\":true,\"results\":["+string.Join(",",records)+"]}");
            }
            Console.WriteLine("RESULT "+mode+" wins="+wins+" losses="+losses+" draws="+draws+" maxMs="+maxMs+" maxTurn="+maxTurn);
        }
        return 0;
    }
}
