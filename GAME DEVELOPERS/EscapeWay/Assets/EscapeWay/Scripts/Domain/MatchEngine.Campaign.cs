using System;
using System.Collections.Generic;

namespace EscapeWay.Domain
{
    public sealed partial class MatchEngine
    {
        public void RestoreCampaign(MatchState snapshot)
        {
            if (snapshot?.config?.IsCampaign != true || snapshot.matchId != State.matchId || !ValidCampaignSnapshot(snapshot))
                throw new ArgumentException("Invalid campaign rollback snapshot.", nameof(snapshot));
            State = snapshot;
        }

        private static bool ValidCampaignConfig(MatchConfig config) =>
            config.solo && config.mode == MatchMode.Arcade && config.useOpeningBombQuota && config.scoringVersion == 0 &&
            CampaignRules.ValidStage(config.campaign) && CampaignRules.ValidStock(config.campaignStock) &&
            config.progressionLevel == config.campaign.number && config.goal == config.campaign.goal &&
            config.campaignTier >= 1 && config.campaignTier <= 3 && config.initialWalls == CampaignRules.WallCount &&
            (config.totalSeconds == 180 || config.totalSeconds == 240 || config.totalSeconds == 300) &&
            config.firstPlayer >= 0 && config.firstPlayer <= 1 && config.characters?.Length == 2 &&
            Array.TrueForAll(config.characters, id => Array.IndexOf(config.campaign.characters, id) >= 0);

        private static bool ValidCampaignSnapshot(MatchState state)
        {
            var config = state.config;
            if (!ValidCampaignConfig(config) || !Guid.TryParseExact(state.matchId, "N", out _) ||
                state.players?.Length != 2 || state.walls == null || state.telemetry == null ||
                state.scores?.Length != 2 || state.turn < 1 || state.lastCommandId < 0 ||
                state.activePlayer < 0 || state.activePlayer > 1 || state.openingBombRollsRemaining < 0 ||
                state.openingBombRollsRemaining > 2 ||
                (state.phase != MatchPhase.AwaitRoll && state.phase != MatchPhase.Acting && state.phase != MatchPhase.Finished))
                return false;

            bool finished = state.phase == MatchPhase.Finished;
            int expected = state.IsOpeningBombRoll && state.openingBombRollsRemaining == 1
                ? 1 - config.firstPlayer : (config.firstPlayer + state.turn - 1) & 1;
            if (state.activePlayer != expected || (finished ? state.winner < 0 || state.winner > 1 : state.winner != -1) ||
                (state.IsOpeningBombRoll
                    ? state.turn != 1 || state.phase == MatchPhase.Acting ||
                        state.telemetry.rolls != 2 - state.openingBombRollsRemaining
                    : state.telemetry.rolls < 2 || state.phase == MatchPhase.AwaitRoll) ||
                (state.phase == MatchPhase.Acting
                    ? state.stepsLeft != 1 || state.die1 != 0 || state.die2 != 0
                    : state.stepsLeft != 0))
                return false;

            var counts = new int[2];
            var ids = new HashSet<int>();
            foreach (var wall in state.walls)
            {
                if (wall == null || wall.id <= 0 || !ids.Add(wall.id) || wall.owner < 0 || wall.owner > 1 ||
                    wall.kind != config.campaign.wallKind || wall.x < 0 || wall.x > 7 || wall.y < 0 || wall.y > 7 ||
                    !Enum.IsDefined(typeof(WallOrientation), wall.orientation) ||
                    wall.health < 0 || wall.health > config.campaign.wallHealth || wall.shieldUntil < 0 || wall.shieldUntil > state.turn + 2)
                    return false;
                counts[wall.owner]++;
            }

            for (int i = 0; i < 2; i++)
            {
                var pawn = state.players[i];
                if (pawn == null || !pawn.position.IsValid || !CampaignRules.ValidStock(pawn.stock) ||
                    pawn.wallInventory?.Length != 4 || pawn.wallsLeft < 0 || pawn.wallsLeft + counts[i] != config.initialWalls ||
                    !ValidBombResources(state, i, pawn) || pawn.shieldUntil < 0 || pawn.shieldUntil > state.turn + 2 ||
                    double.IsNaN(pawn.secondsLeft) || pawn.secondsLeft < 0 || pawn.secondsLeft > config.totalSeconds / 2.0 ||
                    (!finished && (pawn.secondsLeft == 0 || BoardRules.IsGoal(pawn.position, i, config.goal))))
                    return false;
                for (int sku = 0; sku < pawn.stock.Length; sku++)
                    if (pawn.stock[sku] > config.campaignStock[sku]) return false;
                for (int kind = 0; kind < 4; kind++)
                    if (pawn.wallInventory[kind] != (kind == (int)config.campaign.wallKind ? pawn.wallsLeft : 0)) return false;
            }
            if (state.players[0].position == state.players[1].position) return false;
            // Validate the immutable board and wall geometry without applying environmental changes.
            var walls = state.walls.ToArray();
            foreach (var wall in walls)
                if (wall.Alive && BoardRules.ValidateWall(state, wall) != "") return false;
            return CampaignRules.HasPermanentPaths(state);
        }

        private string CampaignMove(Cell target, CommandResult result)
        {
            if (State.IsOpeningBombRoll) return "ابتدا تاس آغاز را بریزید";
            if (!CampaignRules.CanMove(State, target, out var teleport)) return "یک خانهٔ مجاورِ آزاد را انتخاب کنید";
            int player = State.activePlayer;
            var pawn = State.players[player];
            pawn.recentPositions.Add(pawn.position);
            if (pawn.recentPositions.Count > 12) pawn.recentPositions.RemoveAt(0);
            pawn.position = target;
            State.telemetry.moves++;
            result.events.Add(new MatchEvent { kind = "move", player = player, path = new List<Cell> { target } });
            if (teleport.HasValue)
            {
                pawn.position = teleport.Value;
                result.events.Add(new MatchEvent { kind = "teleport", player = player, path = new List<Cell> { teleport.Value } });
            }

            if (BoardRules.IsGoal(pawn.position, player, State.config.goal))
                Finish(player, "goal");
            else
            {
                if (!CampaignRules.HasShield(pawn, State.turn) && CampaignRules.TriggersTrap(State, target))
                {
                    pawn.skipTurn = true;
                    result.events.Add(new MatchEvent { kind = "trap", player = player });
                }
                EndTurn(result);
            }
            return "";
        }

        private string CampaignBomb(int id, BombKind kind, CommandResult result)
        {
            if (!CanUseBomb(kind)) return "بمب یا سهمیهٔ مصرف کافی نیست";
            var wall = State.walls.Find(candidate => candidate.id == id && candidate.Alive);
            if (wall == null) return "یک دیوار سالم انتخاب کنید";

            var pawn = State.players[State.activePlayer];
            pawn.bombsRemaining--;
            pawn.stock[(int)kind]--;
            State.telemetry.bombs++;
            int before = wall.health;
            int damage = CampaignRules.BombDamage(State, wall, kind);
            wall.health -= damage;
            result.events.Add(new MatchEvent
            {
                kind = "bomb", player = State.activePlayer, bombKind = kind, wallId = id, followingImpactCount = 1
            });
            result.events.Add(new MatchEvent { kind = "damage", player = State.activePlayer, wallId = id, healthBefore = before, healthAfter = wall.health, damage = damage });

            if (!wall.Alive && CampaignRules.RemainingWalls(State, wall.owner) == 0)
                Finish(1 - wall.owner, "walls");
            else
                EndTurn(result);
            return "";
        }

        public string CanUseItem(CampaignItem item, Cell target, int wallId = -1)
        {
            if (!State.config.IsCampaign || !Enum.IsDefined(typeof(CampaignItem), item) ||
                State.phase != MatchPhase.Acting || State.handoverPending)
                return "اکنون امکان استفاده از آیتم نیست";

            int player = State.activePlayer;
            var pawn = State.players[player];
            var enemy = State.players[1 - player];
            if (pawn.stock[(int)item] == 0) return "این آیتم در موجودی نیست";
            var wall = State.walls.Find(candidate => candidate.id == wallId && candidate.owner == player);
            switch (item)
            {
                case CampaignItem.Shield:
                    return wallId == -1 || wall?.Alive == true ? "" : "دیوار سالم خودتان را انتخاب کنید";
                case CampaignItem.Portal:
                    int distance = Math.Abs(target.x - pawn.position.x) + Math.Abs(target.y - pawn.position.y);
                    return target.IsValid && distance > 0 && distance <= 2 && target != enemy.position && !CampaignRules.IsBlocked(State, target) && CampaignRules.CanLand(State, target, player)
                        ? "" : "خانهٔ خالی و باز تا فاصلهٔ دو خانه را انتخاب کنید";
                case CampaignItem.Repair:
                    if (pawn.maintenanceUsed || wall == null || wall.Alive) return "فقط یک دیوار تخریب‌شدهٔ خودی در هر مسابقه";
                    var rebuilt = new WallState { id = wall.id, owner = player, x = wall.x, y = wall.y, orientation = wall.orientation };
                    return BoardRules.ValidateWall(State, rebuilt);
                case CampaignItem.Shock:
                    return CampaignRules.HasShield(enemy, State.turn) || enemy.skipTurn ? "حریف اکنون در برابر شوک محافظت شده است" : "";
                default: return "آیتم نامعتبر است";
            }
        }

        private string ApplyItem(MatchCommand command, CommandResult result)
        {
            string error = CanUseItem(command.item, command.target, command.wallId);
            if (error != "") return error;
            int player = State.activePlayer;
            var pawn = State.players[player];
            pawn.stock[(int)command.item]--;
            var wall = State.walls.Find(candidate => candidate.id == command.wallId);

            switch (command.item)
            {
                case CampaignItem.Shield:
                    if (wall != null) wall.shieldUntil = State.turn + 2;
                    else pawn.shieldUntil = State.turn + 2;
                    result.events.Add(new MatchEvent { kind = "shield", player = player, wallId = command.wallId });
                    break;
                case CampaignItem.Portal:
                    pawn.position = command.target;
                    result.events.Add(new MatchEvent { kind = "teleport", player = player, path = new List<Cell> { command.target } });
                    break;
                case CampaignItem.Repair:
                    pawn.maintenanceUsed = true;
                    int previousHealth = wall.health;
                    wall.health = State.config.campaign.wallHealth;
                    result.events.Add(new MatchEvent { kind = "wall", player = player, wallId = wall.id,
                        item = CampaignItem.Repair, healthBefore = previousHealth, healthAfter = wall.health });
                    break;
                case CampaignItem.Shock:
                    State.players[1 - player].skipTurn = true;
                    result.events.Add(new MatchEvent { kind = "shock", player = 1 - player });
                    break;
            }

            if (BoardRules.IsGoal(pawn.position, player, State.config.goal)) Finish(player, "goal");
            else EndTurn(result);
            return "";
        }

        private void EndCampaignTurn(CommandResult result)
        {
            do
            {
                State.activePlayer = 1 - State.activePlayer;
                State.turn++;
                var next = State.players[State.activePlayer];
                if (!next.skipTurn) break;
                next.skipTurn = false;
                result.events.Add(new MatchEvent { kind = "skip", player = State.activePlayer });
            } while (true);

            State.phase = MatchPhase.Acting;
            State.handoverPending = true;
            State.stepsLeft = 1;
            result.events.Add(new MatchEvent { kind = "turn", player = State.activePlayer });
        }
    }
}
