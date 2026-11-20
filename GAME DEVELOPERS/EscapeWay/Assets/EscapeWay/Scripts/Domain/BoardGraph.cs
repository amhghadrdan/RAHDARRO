using System;
using System.Collections.Generic;

namespace EscapeWay.Domain
{
    // An undirected graph of permanent edges. Pawn occupancy is a separate query filter.
    public sealed class BoardGraph
    {
        private readonly byte[] edges = new byte[81];
        private readonly bool[] blocked = new bool[81];
        private static readonly int[] Delta = { 9, 1, -9, -1 };
        public BoardGraph(MatchState state, Cell[] blockedTiles = null)
        {
            blockedTiles = blockedTiles ?? CampaignRules.BlockedTiles(state);
            foreach (var tile in blockedTiles) blocked[tile.GetHashCode()] = true;
            for (int y = 0; y < 9; y++) for (int x = 0; x < 9; x++)
                edges[x + 9 * y] = (byte)((y < 8 ? 1 : 0) | (x < 8 ? 2 : 0) | (y > 0 ? 4 : 0) | (x > 0 ? 8 : 0));
            foreach (var w in state.walls)
            {
                if (!w.Alive) continue;
                int a = w.x + 9 * w.y;
                if (w.orientation == WallOrientation.Horizontal) { Remove(a, 0); Remove(a + 1, 0); }
                else { Remove(a, 1); Remove(a + 9, 1); }
            }
        }
        private void Remove(int a, int direction)
        {
            int b = a + Delta[direction];
            edges[a] &= (byte)~(1 << direction); edges[b] &= (byte)~(1 << ((direction + 2) % 4));
        }
        public IEnumerable<Cell> Reachable(Cell start, int occupied, int maxSteps)
        {
            var queue = new int[81];
            var distance = new int[81];
            int origin = start.GetHashCode();
            int read = 0, write = 1;
            queue[0] = origin;
            distance[origin] = 1;
            while (read < write)
            {
                int current = queue[read++];
                if (current != origin) yield return new Cell(current % 9, current / 9);
                if (distance[current] > maxSteps) continue;
                for (int d = 0; d < 4; d++)
                {
                    if ((edges[current] & (1 << d)) == 0) continue;
                    int next = current + Delta[d];
                    if (next == occupied || blocked[next] || distance[next] != 0) continue;
                    distance[next] = distance[current] + 1;
                    queue[write++] = next;
                }
            }
        }

        public List<Cell> Path(Cell start, Func<Cell, bool> goal, int blocked = -1, int maxSteps = 81)
        {
            if (!start.IsValid) return null;
            var previous = new int[81]; var distance = new int[81]; var queue = new int[81];
            for (int i = 0; i < 81; i++) previous[i] = -2;
            int origin = start.GetHashCode(), read = 0, write = 1; queue[0] = origin; previous[origin] = -1;
            while (read < write)
            {
                int current = queue[read++]; var cell = new Cell(current % 9, current / 9);
                if (goal(cell))
                {
                    var result = new List<Cell>();
                    while (current != origin) { result.Add(new Cell(current % 9, current / 9)); current = previous[current]; }
                    result.Reverse(); return result;
                }
                if (distance[current] >= maxSteps) continue;
                for (int d = 0; d < 4; d++)
                {
                    if ((edges[current] & (1 << d)) == 0) continue;
                    int next = current + Delta[d];
                    if (next == blocked || this.blocked[next] || previous[next] != -2) continue;
                    previous[next] = current; distance[next] = distance[current] + 1; queue[write++] = next;
                }
            }
            return null;
        }
    }
}
