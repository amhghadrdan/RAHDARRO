using System;
using System.Collections.Generic;

namespace EscapeWay.Domain
{
    public enum MatchMode { Competitive, Arcade }
    public enum GoalRule { CrossBoard, Center }
    public enum MatchPhase { AwaitRoll, Acting, Bomb, Finished }
    public enum CommandKind { Roll, Move, PlaceWall, Bomb, Repair, Rebuild, EndTurn, Resign, Ready, UseItem }
    public enum WallOrientation { Horizontal, Vertical }

    public static class PlayerProgression
    {
        public const int ExperiencePerWin = 25;
        public const int ExperiencePerLevel = 100;
        public const int MaxLevel = 10;

        public static int LevelForExperience(int experience) =>
            Math.Min(MaxLevel, 1 + Math.Max(0, experience) / ExperiencePerLevel);

        public static int RequiredLevel(int environment) => 1 + environment * 2;

        public static bool CanEnterDuel(int environment, int level) =>
            environment >= 0 && environment <= EnvironmentForLevel(MaxLevel) && level >= RequiredLevel(environment);

        public static int EnvironmentForLevel(int level) =>
            (Math.Max(1, Math.Min(MaxLevel, level)) - 1) / 2;
    }

    [Serializable]
    public struct Cell : IEquatable<Cell>
    {
        public int x, y;
        public Cell(int x, int y) { this.x = x; this.y = y; }
        public bool IsValid => x >= 0 && x < 9 && y >= 0 && y < 9;
        public bool Equals(Cell other) => x == other.x && y == other.y;
        public override bool Equals(object other) => other is Cell && Equals((Cell)other);
        public override int GetHashCode() => x + y * 9;
        public static bool operator ==(Cell a, Cell b) => a.Equals(b);
        public static bool operator !=(Cell a, Cell b) => !a.Equals(b);
        public override string ToString() => x + "," + y;
    }
    [Serializable]
    public sealed class MatchConfig
    {
        public int rulesVersion = 2;
        public bool solo;
        public MatchMode mode = MatchMode.Competitive;
        public GoalRule goal = GoalRule.CrossBoard;
        public int totalSeconds = 240;
        public int[] characters = { 0, 0 };
        public int initialWalls = 9;
        // Zero keeps the original economy for existing saves; one is the faster Arcade economy.
        public int balanceVersion;
        // Zero preserves saved matches; one uses the illustrated time/wall/win score breakdown.
        public int scoringVersion;
        public int firstPlayer;
        // Zero marks matches started before progression was introduced.
        public int progressionLevel;
        // One-based so pre-selection saves (zero) keep their original level-based arena.
        public int arenaId;
        public bool useOpeningBombQuota;
        public CampaignStage campaign;
        public int campaignSeed, campaignTier;
        public int[] campaignStock;
        public bool IsCampaign => rulesVersion == 4;
        // Experimental Arcade values, identical for both players.
        public int chargeLow = 1, chargeHigh = 2, chargeHighThreshold = 9;
        public int maxCharge = 5, bombCost = 5, arcadeBombDamage = 50;
        // Legacy fields deliberately inactive in both new rulesets.
        public int initialCoins, repairCost = 20, rebuildCost = 30;
        public int[] bombDamage = { 50, 50, 50, 50 };
        public MatchConfig Copy() => new MatchConfig { rulesVersion = rulesVersion, solo = solo, mode = mode, goal = goal,
            totalSeconds = totalSeconds, characters = (int[])characters.Clone(), initialWalls = initialWalls, balanceVersion = balanceVersion, scoringVersion = scoringVersion, firstPlayer = firstPlayer,
            progressionLevel = progressionLevel, arenaId = arenaId, useOpeningBombQuota = useOpeningBombQuota, chargeLow = chargeLow, chargeHigh = chargeHigh, chargeHighThreshold = chargeHighThreshold,
            maxCharge = maxCharge, bombCost = bombCost, arcadeBombDamage = arcadeBombDamage,
            campaign = IsCampaign ? campaign.Copy() : null, campaignSeed = campaignSeed, campaignTier = campaignTier,
            campaignStock = campaignStock == null ? null : (int[])campaignStock.Clone() };
        public MatchConfig Rematch() { var c = Copy(); c.firstPlayer = 1 - firstPlayer; return c; }
    }
    [Serializable]
    public sealed class PlayerState
    {
        public Cell position;
        public int wallsLeft, charge, coins;
        public int bombsRemaining;
        public int[] stock;
        public int shieldUntil;
        public bool skipTurn;
        public int[] wallInventory;
        public List<Cell> recentPositions = new List<Cell>();
        public bool maintenanceUsed;
        public double secondsLeft;
    }
    [Serializable]
    public sealed class WallState
    {
        public int id, owner, x, y, health = 100;
        public WallKind kind;
        public int shield, plantTicks, plantAppliedTurn;
        public int shieldUntil;
        public WallOrientation orientation;
        public bool Alive => health > 0;
    }
    [Serializable]
    public sealed class MatchTelemetry
    {
        public string source = "local";
        public int actions, moves, wallsPlaced, bombs, rolls, rejectedActions, previewRejections;
        public double decisionSeconds;
    }
    [Serializable]
    public sealed class MatchState
    {
        public string matchId = Guid.NewGuid().ToString("N");
        public MatchConfig config;
        public PlayerState[] players;
        public List<WallState> walls = new List<WallState>();
        public MatchPhase phase;
        public int activePlayer, turn = 1, die1, die2, stepsLeft;
        public int openingBombRollsRemaining;
        public bool IsOpeningBombRoll => openingBombRollsRemaining > 0;
        public bool moved, handoverPending = true;
        public long lastCommandId;
        public int winner = -1;
        public string finishReason = "";
        public int[] scores = new int[2];
        public MatchTelemetry telemetry = new MatchTelemetry();
    }
    [Serializable]
    public sealed class MatchCommand
    {
        public long id;
        public int player, turn;
        public CommandKind kind;
        public Cell target;
        public int wallId = -1;
        public WallOrientation orientation;
        public WallKind wallKind;
        public BombKind bombKind;
        public CampaignItem item;
    }
    public sealed class MatchEvent
    {
        public string kind;
        public int player, wallId = -1;
        public int die1, die2;
        public List<Cell> path;
        public BombKind bombKind;
        public int healthBefore, healthAfter, shieldBefore, shieldAfter, damage;
        public CampaignItem? item;
        // A bomb is immediately followed by its own damage events. Turn-end
        // effects can append additional damage to the same command result.
        public int followingImpactCount;
    }
    public sealed class CommandResult
    {
        public bool accepted;
        public string error = "";
        public List<MatchEvent> events = new List<MatchEvent>();
        public static CommandResult Rejected(string error) => new CommandResult { error = error };
    }
    public interface IDiceSource { int Next(); }
    public sealed class RandomDice : IDiceSource
    {
        private readonly Random random;
        public RandomDice() { random = new Random(); }
        public RandomDice(int seed) { random = new Random(seed); }
        public int Next() => random.Next(1, 7);
    }
}
