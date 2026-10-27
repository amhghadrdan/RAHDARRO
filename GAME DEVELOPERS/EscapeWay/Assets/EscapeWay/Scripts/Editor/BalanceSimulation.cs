using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using EscapeWay.Domain;
using UnityEngine;

namespace EscapeWay.Editor
{
    public static class BalanceSimulation
    {
        [Serializable] private sealed class Metrics
        {
            public string mode; public int matches,firstWins,secondWins,goals,timeouts,capped,invariantFailures,temporaryBlocks;
            public double firstWinPercent,secondWinPercent,medianTurns,meanWalls,meanBombs; public int minTurns,maxTurns;
        }
        [Serializable] private sealed class Report
        {
            public int baseSeed=20261023, mirrorVariants=4; public double elapsedSeconds;
            public string method="Four deterministic variants per seed: original; agents/sides exchanged; reflected X and opposite starter; reflected X with sides exchanged. Empty board, one-cell turns, fixed simulated decision cost 0.5-1.5 seconds, 600-action safety cap. Bots are heuristics, not optimal human play.";
            public List<Metrics> modes=new List<Metrics>(); public List<Metrics> matchups=new List<Metrics>();
        }
        private static Metrics Summarize(string name, List<SimulationMatch> rows)
        {
            var turns=rows.Select(r=>r.turns).OrderBy(x=>x).ToArray(); int n=rows.Count;
            int first=rows.Count(r=>r.winner==r.startingPlayer),second=rows.Count(r=>r.winner>=0&&r.winner!=r.startingPlayer);
            return new Metrics { mode=name,matches=n,firstWins=first,secondWins=second,firstWinPercent=100.0*first/n,secondWinPercent=100.0*second/n,
                goals=rows.Count(r=>r.reason=="goal"),timeouts=rows.Count(r=>r.reason=="timeout"),capped=rows.Count(r=>r.reason=="simulation-cap"),
                invariantFailures=rows.Count(r=>r.invariantFailure),temporaryBlocks=rows.Count(r=>r.temporaryBlock),
                medianTurns=(turns[(n-1)/2]+turns[n/2])/2.0,minTurns=turns[0],maxTurns=turns[n-1],meanWalls=rows.Average(r=>r.walls),meanBombs=rows.Average(r=>r.bombs) };
        }
        public static void Run()
        {
            var timer=Stopwatch.StartNew(); var report=new Report(); var csv=new StringBuilder("mode,seed,variant,mirrored,starter,side0,side1,winner,reason,turns,walls,bombs,rejected,temporaryBlock,invariantFailure\n");
            foreach(var mode in new[]{MatchMode.Competitive,MatchMode.Arcade})
            {
                var rows=new List<SimulationMatch>(); int seeds=mode==MatchMode.Competitive?2500:500;
                for(int seed=0;seed<seeds;seed++)
                {
                    for(int variant=0;variant<4;variant++)
                    {
                        var r=MatchSimulation.Play(report.baseSeed+seed,variant,mode); rows.Add(r);
                        csv.AppendLine($"{mode},{r.seed},{r.variant},{r.mirrored},{r.startingPlayer},{r.side0},{r.side1},{r.winner},{r.reason},{r.turns},{r.walls},{r.bombs},{r.rejected},{r.temporaryBlock},{r.invariantFailure}");
                    }
                    if(seed%250==0) UnityEngine.Debug.Log("ESCAPE_SIM "+mode+" "+(seed*4)+"/"+(seeds*4));
                }
                report.modes.Add(Summarize(mode.ToString(),rows));
                foreach(var group in rows.GroupBy(r=>r.side0+"/"+r.side1)) report.matchups.Add(Summarize(mode+" "+group.Key,group.ToList()));
            }
            report.elapsedSeconds=timer.Elapsed.TotalSeconds; Directory.CreateDirectory("Documentation/Overhaul");
            File.WriteAllText("Documentation/Overhaul/SimulationResults.json",JsonUtility.ToJson(report,true));
            File.WriteAllText("Documentation/Overhaul/SimulationMatches.csv",csv.ToString());
            if(report.modes.Any(m=>m.invariantFailures>0)) throw new Exception("Simulation topology invariant failed");
            UnityEngine.Debug.Log("ESCAPE_SIM_COMPLETE "+report.elapsedSeconds);
        }
    }
}
