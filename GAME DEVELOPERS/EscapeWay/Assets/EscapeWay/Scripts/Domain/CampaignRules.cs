using System;
using System.Collections.Generic;

namespace EscapeWay.Domain
{
    public enum CampaignEnvironment { Forest, Volcano, Ice, Shadow, Neon }
    public enum CampaignItem { Shield = 6, Portal, Repair, Shock }

    [Serializable]
    public sealed class CampaignStage
    {
        public int number;
        public CampaignEnvironment environment;
        public WallKind wallKind;
        public int wallHealth;
        public GoalRule goal;
        public int[] characters;
        public Cell[] tiles;
        public Cell[] alternateTiles;

        public CampaignStage Copy() => new CampaignStage
        {
            number = number, environment = environment, wallKind = wallKind, wallHealth = wallHealth, goal = goal,
            characters = (int[])characters.Clone(), tiles = (Cell[])tiles.Clone(), alternateTiles = (Cell[])alternateTiles.Clone()
        };
    }

    public static class CampaignRules
    {
        public const int StageCount = 10, WallCount = 12, StockSize = 10, BombTypes = 6, StockLimit = 999;
        private static readonly Cell[] Directions = { new Cell(0, 1), new Cell(1, 0), new Cell(0, -1), new Cell(-1, 0) };
        private static readonly int[] Prices = { 5, 8, 11, 17, 20, 14, 12, 15, 15, 20 };
        private static readonly int[] Percentages = { 30, 40, 50, 70, 80, 60 };
        private static readonly int[] ShopOrder = { 0, 1, 2, 5, 3, 4, 6, 7, 8, 9 };
        public static int Price(int sku) => Prices[sku];
        public static int ShopSku(int index) => ShopOrder[index];
        public static int DamagePercent(BombKind kind) => Percentages[(int)kind];
        public static int ExperienceForTier(int tier) => tier >= 3 ? 500 : tier == 2 ? 200 : 0;
        public static int Tier(int xp) => xp >= ExperienceForTier(3) ? 3 : xp >= ExperienceForTier(2) ? 2 : 1;

        public static int RemainingWalls(MatchState state, int player)
        {
            int count = state.players[player].wallsLeft;
            foreach (var wall in state.walls)
                if (wall.owner == player && wall.Alive) count++;
            return count;
        }

        public static int BombDamage(MatchState state, WallState wall, BombKind kind)
        {
            if (HasShield(wall, state.turn)) return 0;
            return Math.Min(wall.health, state.config.campaign.wallHealth * DamagePercent(kind) / 100);
        }

        public static CampaignStage DefaultStage(int number)
        {
            if (number < 1 || number > StageCount) throw new ArgumentOutOfRangeException(nameof(number));
            var environment = (CampaignEnvironment)((number - 1) / 2);
            bool second = number % 2 == 0;
            int[] health = { 100, 110, 120, 130, 110, 120, 120, 130, 130, 140 };
            WallKind[] wallKinds = { WallKind.Standard, WallKind.Iron, WallKind.Standard, WallKind.Magic, WallKind.Diamond };
            var primary = new List<Cell> { new Cell(2, 3), new Cell(6, 5) };
            var alternate = new List<Cell> { new Cell(2, 5), new Cell(6, 3) };
            if (second)
            {
                primary.Add(new Cell(3, 5)); primary.Add(new Cell(5, 3));
                alternate.Add(new Cell(3, 3)); alternate.Add(new Cell(5, 5));
            }
            return new CampaignStage
            {
                number = number, environment = environment, wallKind = wallKinds[(int)environment], wallHealth = health[number - 1],
                goal = number <= 5 ? GoalRule.CrossBoard : GoalRule.Center,
                characters = number <= 4 ? new[] { 0, 1, 2 } : number <= 8 ? new[] { 1, 2, 3 } : new[] { 0, 2, 3 },
                tiles = primary.ToArray(), alternateTiles = alternate.ToArray()
            };
        }

        public static MatchConfig CreateMatch(CampaignStage stage, int character, int seconds, int seed, int[] stock, int tier)
        {
            if (!ValidStage(stage) || Array.IndexOf(stage.characters, character) < 0)
                throw new ArgumentException("Invalid campaign stage or character.");
            int bot = stage.characters[(Array.IndexOf(stage.characters, character) + 1) % 3];
            return new MatchConfig
            {
                rulesVersion = 4, solo = true, mode = MatchMode.Arcade, useOpeningBombQuota = true,
                progressionLevel = stage.number, goal = stage.goal, initialWalls = WallCount,
                totalSeconds = seconds, firstPlayer = 0, characters = new[] { character, bot },
                campaign = stage.Copy(), campaignSeed = seed, campaignStock = (int[])stock.Clone(), campaignTier = tier
            };
        }

        public static bool ValidStock(int[] stock) =>
            stock != null && stock.Length == StockSize && Array.TrueForAll(stock, value => value >= 0 && value <= StockLimit);

        public static bool ValidStage(CampaignStage stage)
        {
            if (stage == null || stage.number < 1 || stage.number > StageCount ||
                stage.environment != (CampaignEnvironment)((stage.number - 1) / 2) ||
                stage.goal != (stage.number <= 5 ? GoalRule.CrossBoard : GoalRule.Center) ||
                !Enum.IsDefined(typeof(WallKind), stage.wallKind) || stage.wallHealth < 10 || stage.wallHealth > 1000 ||
                stage.characters == null || stage.characters.Length != 3 || new HashSet<int>(stage.characters).Count != 3 ||
                !Array.TrueForAll(stage.characters, value => value >= 0 && value < 4))
                return false;
            return ValidTiles(stage.tiles, stage.goal) && ValidTiles(stage.alternateTiles, stage.goal);
        }

        private static bool ValidTiles(Cell[] tiles, GoalRule goal) =>
            tiles != null && tiles.Length >= 2 && tiles.Length <= 8 && new HashSet<Cell>(tiles).Count == tiles.Length &&
            Array.TrueForAll(tiles, cell => cell.IsValid && cell != new Cell(4, 0) && cell != new Cell(4, 8) &&
                !BoardRules.IsGoal(cell, 0, goal) && !BoardRules.IsGoal(cell, 1, goal));

        public static Cell[] BlockedTiles(MatchState state, int round = 0)
        {
            var stage = state.config.campaign;
            if (!state.config.IsCampaign || stage == null) return Array.Empty<Cell>();
            if (round == 0) round = (state.turn + 1) / 2;
            switch (stage.environment)
            {
                case CampaignEnvironment.Forest: return stage.tiles;
                case CampaignEnvironment.Volcano: return round % 2 == 0 ? stage.tiles : Array.Empty<Cell>();
                case CampaignEnvironment.Ice: return round >= 3 ? stage.alternateTiles : stage.tiles;
                default: return Array.Empty<Cell>();
            }
        }

        public static bool IsBlocked(MatchState state, Cell cell) => Array.IndexOf(BlockedTiles(state), cell) >= 0;

        public static bool HasPermanentPaths(MatchState state) =>
            CanLand(state, state.players[0].position, 0) && CanLand(state, state.players[1].position, 1);

        public static bool CanLand(MatchState state, Cell cell, int player)
        {
            if (BoardRules.IsGoal(cell, player, state.config.goal)) return true;
            int phases = state.config.campaign.environment == CampaignEnvironment.Ice ? 3 : 2;
            for (int phase = 1; phase <= phases; phase++)
            {
                var graph = new BoardGraph(state, BlockedTiles(state, phase));
                if (graph.Path(cell, next => BoardRules.IsGoal(next, player, state.config.goal)) == null)
                    return false;
            }
            return true;
        }

        private static uint RandomKey(MatchState state, int salt)
        {
            unchecked
            {
                uint value = (uint)state.config.campaignSeed ^ (uint)state.turn * 0x9E3779B9u ^ (uint)salt * 0x85EBCA6Bu;
                value ^= value >> 16;
                value *= 0x7FEB352Du;
                value ^= value >> 15;
                return value;
            }
        }

        public static Cell PortalEntrance(MatchState state) =>
            state.config.campaign.tiles[RandomKey(state, 13) % state.config.campaign.tiles.Length];

        public static Cell PortalExit(MatchState state) =>
            state.config.campaign.alternateTiles[RandomKey(state, 29) % state.config.campaign.alternateTiles.Length];

        public static bool HasShield(PlayerState player, int turn) => player.shieldUntil > turn;
        public static bool HasShield(WallState wall, int turn) => wall.shieldUntil > turn;
        public static bool IsTrap(MatchState state, Cell cell) =>
            state.config.campaign.environment == CampaignEnvironment.Neon &&
            Array.IndexOf(state.config.campaign.tiles, cell) >= 0;

        public static bool TriggersTrap(MatchState state, Cell cell) =>
            IsTrap(state, cell) && (RandomKey(state, 71 + cell.GetHashCode()) & 1u) == 0;

        public static IEnumerable<Cell> LegalMoves(MatchState state)
        {
            var from = state.players[state.activePlayer].position;
            foreach (var direction in Directions)
            {
                var target = new Cell(from.x + direction.x, from.y + direction.y);
                if (CanMove(state, target, out _)) yield return target;
            }
        }

        public static bool CanMove(MatchState state, Cell target, out Cell? teleport)
        {
            teleport = null;
            if (state.phase != MatchPhase.Acting || state.IsOpeningBombRoll || state.handoverPending) return false;
            int player = state.activePlayer;
            var pawn = state.players[player];
            if (!BoardRules.CanStep(state, pawn.position, target)) return false;
            if (BoardRules.IsGoal(target, player, state.config.goal)) return true;

            if (state.config.campaign.environment == CampaignEnvironment.Shadow &&
                !HasShield(pawn, state.turn) && target == PortalEntrance(state))
            {
                var exit = PortalExit(state);
                if (exit != state.players[1 - player].position && !IsBlocked(state, exit) && CanLand(state, exit, player))
                {
                    teleport = exit;
                    return true;
                }
            }
            return CanLand(state, target, player);
        }
    }
}
