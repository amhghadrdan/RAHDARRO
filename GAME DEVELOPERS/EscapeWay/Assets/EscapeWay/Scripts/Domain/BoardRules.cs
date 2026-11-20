using System.Collections.Generic;

namespace EscapeWay.Domain
{
    public static class BoardRules
    {
        private static readonly Cell[] Directions = { new Cell(0, 1), new Cell(1, 0), new Cell(0, -1), new Cell(-1, 0) };
        public static bool IsGoal(Cell cell, int player, GoalRule rule) =>
            rule == GoalRule.Center ? cell == new Cell(4, 4) : cell.y == (player == 0 ? 8 : 0);

        public static bool Blocks(WallState wall, Cell a, Cell b)
        {
            if (!wall.Alive) return false;
            if (wall.orientation == WallOrientation.Horizontal)
                return a.x == b.x && (a.x == wall.x || a.x == wall.x + 1) &&
                       System.Math.Min(a.y, b.y) == wall.y && System.Math.Abs(a.y - b.y) == 1;
            return a.y == b.y && (a.y == wall.y || a.y == wall.y + 1) &&
                   System.Math.Min(a.x, b.x) == wall.x && System.Math.Abs(a.x - b.x) == 1;
        }

        public static bool CanStep(MatchState state, Cell a, Cell b, bool ignorePawn = false)
        {
            if (!a.IsValid || !b.IsValid || System.Math.Abs(a.x - b.x) + System.Math.Abs(a.y - b.y) != 1) return false;
            if (state.config.IsCampaign && CampaignRules.IsBlocked(state, b)) return false;
            if (!ignorePawn && state.players[1 - state.activePlayer].position == b) return false;
            foreach (var wall in state.walls) if (Blocks(wall, a, b)) return false;
            return true;
        }

        public static List<Cell> FindPath(MatchState state, Cell start, Cell target, int maxSteps = 81)
        {
            if (!start.IsValid || !target.IsValid || start == target) return null;
            return new BoardGraph(state).Path(start, c => c == target,
                state.players[1 - state.activePlayer].position.GetHashCode(), maxSteps);
        }

        public static List<Cell> GoalPath(MatchState state, int player, bool ignorePawn = true) =>
            new BoardGraph(state).Path(state.players[player].position,
                c => IsGoal(c, player, state.config.goal), ignorePawn ? -1 : state.players[1 - player].position.GetHashCode());

        public static bool HasGoalPath(MatchState state, int player) => GoalPath(state, player) != null;

        public static string ValidateWall(MatchState state, WallState candidate)
        {
            if (!System.Enum.IsDefined(typeof(WallOrientation), candidate.orientation)) return "جهت دیوار نامعتبر است";
            if (candidate.x < 0 || candidate.y < 0 || candidate.x > 7 || candidate.y > 7) return "دیوار باید داخل صفحه باشد";
            foreach (var wall in state.walls)
            {
                if (!wall.Alive || wall.id == candidate.id) continue;
                if (wall.orientation != candidate.orientation)
                { if (wall.x == candidate.x && wall.y == candidate.y) return "دیوارها نمی‌توانند یکدیگر را قطع کنند"; }
                else if (wall.orientation == WallOrientation.Horizontal
                    ? wall.y == candidate.y && System.Math.Abs(wall.x - candidate.x) <= 1
                    : wall.x == candidate.x && System.Math.Abs(wall.y - candidate.y) <= 1)
                    return "این محل با دیوار دیگری هم‌پوشانی دارد";
            }
            // Temporarily append the candidate; validation never consumes or mutates inventory.
            state.walls.Add(candidate);
            bool connected;
            try { connected = state.config.IsCampaign ? CampaignRules.HasPermanentPaths(state) : HasGoalPath(state, 0) && HasGoalPath(state, 1); }
            finally { state.walls.RemoveAt(state.walls.Count - 1); }
            return connected ? "" : "باید حداقل یک مسیر برای هر دو بازیکن باز بماند";
        }
    }
}
