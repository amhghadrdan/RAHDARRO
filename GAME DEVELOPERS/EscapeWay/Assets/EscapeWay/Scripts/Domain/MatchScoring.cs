using System;

namespace EscapeWay.Domain
{
    public sealed class ScoreBreakdown
    {
        public int seconds,remainingWalls,healthyWalls,timePoints,remainingWallPoints,healthyWallPoints,winPoints;
        public int Total=>timePoints+remainingWallPoints+healthyWallPoints+winPoints;
    }
    public static class MatchScoring
    {
        public static int TimeBonus(MatchState state,int player)
            => state.config.scoringVersion==1?(int)Math.Floor(state.players[player].secondsLeft)*2:
                (int)Math.Floor(100*state.players[player].secondsLeft/(state.config.totalSeconds/2.0));

        public static ScoreBreakdown Breakdown(MatchState state,int player)
        {
            var result=new ScoreBreakdown {seconds=(int)Math.Floor(state.players[player].secondsLeft),remainingWalls=state.players[player].wallsLeft,timePoints=TimeBonus(state,player)};
            if(state.config.scoringVersion==1) {
                foreach(var wall in state.walls) {
                    var original=WallDefinition.Get(wall.kind);
                    if(wall.owner==player&&wall.Alive&&wall.health==original.health&&wall.shield==original.shield)result.healthyWalls++;
                }
                result.remainingWallPoints=result.remainingWalls*30;result.healthyWallPoints=result.healthyWalls*10;
            }
            if(state.phase==MatchPhase.Finished&&state.winner==player)result.winPoints=state.config.scoringVersion==1?300:1000;
            return result;
        }

        // Before the result, show the time points already used by the final scoring rule.
        public static int Current(MatchState state,int player)
            => state.phase==MatchPhase.Finished?state.scores[player]:Breakdown(state,player).Total;
    }
}
