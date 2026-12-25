using System;
using System.Collections.Generic;

namespace EscapeWay.Domain
{
    public sealed partial class MatchEngine
    {
        public MatchState State { get; private set; }
        private readonly IDiceSource dice;
        public MatchEngine(MatchConfig config, IDiceSource dice = null)
        {
            if (!ValidConfig(config)) throw new ArgumentException("Invalid match configuration");
            this.dice = dice ?? new RandomDice(); config = config.Copy();
            State = new MatchState { config = config, activePlayer = config.firstPlayer,
                openingBombRollsRemaining = config.useOpeningBombQuota ? 2 : 0,
                phase = config.mode == MatchMode.Competitive ? MatchPhase.Acting : MatchPhase.AwaitRoll,
                stepsLeft = config.mode == MatchMode.Competitive ? 1 : 0,
                players = new[] {
                    new PlayerState { position = new Cell(4, 0), wallsLeft = config.initialWalls, wallInventory = Inventory(config), secondsLeft = config.totalSeconds / 2.0 },
                    new PlayerState { position = new Cell(4, 8), wallsLeft = config.initialWalls, wallInventory = Inventory(config), secondsLeft = config.totalSeconds / 2.0 }
                } };
            if (config.IsCampaign)
                foreach (var player in State.players)
                    player.stock = (int[])config.campaignStock.Clone();
        }
        private MatchEngine(MatchState trusted, bool _) { State=trusted; dice=new RandomDice(1); }
        internal static MatchEngine Search(MatchState snapshot) => new MatchEngine(snapshot,true);
        public MatchEngine(MatchState saved, IDiceSource dice = null)
        {
            UpgradeSavedOpeningBombRolls(saved);
            if (!IsValidSnapshot(saved)) throw new ArgumentException("Invalid saved match");
            State = saved; this.dice = dice ?? new RandomDice();
        }
        private static int[] Inventory(MatchConfig c)
        {
            if (!c.IsCampaign) return LegacyInventory(c);
            var stock = new int[4];
            stock[(int)c.campaign.wallKind] = CampaignRules.WallCount;
            return stock;
        }
        private static int[] LegacyInventory(MatchConfig c) => c.rulesVersion==3 && c.mode==MatchMode.Arcade ? new[]{c.balanceVersion==1?3:6,1,1,1} : new[]{9,0,0,0};
        public static bool ValidConfig(MatchConfig c) => c?.IsCampaign == true ? ValidCampaignConfig(c) : c != null && (c.rulesVersion == 2 || c.rulesVersion == 3) && Enum.IsDefined(typeof(MatchMode), c.mode) &&
            c.goal == GoalRule.CrossBoard && c.scoringVersion >= 0 && c.scoringVersion <= 1 && c.totalSeconds >= 2 && c.totalSeconds <= 7200 && c.firstPlayer >= 0 && c.firstPlayer <= 1 &&
            (c.arenaId == 0 || PlayerProgression.CanEnterDuel(c.arenaId - 1, c.progressionLevel)) &&
            c.progressionLevel >= 0 && c.progressionLevel <= PlayerProgression.MaxLevel &&
            (c.balanceVersion == 0 && c.initialWalls == 9 || c.balanceVersion == 1 && c.rulesVersion == 3 && c.mode == MatchMode.Arcade && c.initialWalls == 6) && c.characters != null && c.characters.Length == 2 &&
            c.characters[0] >= 0 && c.characters[0] <= 3 && c.characters[1] >= 0 && c.characters[1] <= 3 &&
            (!c.useOpeningBombQuota || c.mode == MatchMode.Arcade && c.rulesVersion == 3) &&
            (c.mode == MatchMode.Competitive || c.useOpeningBombQuota || (c.chargeLow >= 1 && c.chargeHigh >= c.chargeLow && c.chargeHigh <= 20 && c.chargeHighThreshold >= 2 && c.chargeHighThreshold <= 12 &&
            c.maxCharge >= 1 && c.maxCharge <= 20 && c.bombCost >= 1 && c.bombCost <= c.maxCharge && c.arcadeBombDamage >= 1 && c.arcadeBombDamage <= 100));

        public static bool IsValidSnapshot(MatchState s)
        {
            if (s?.config?.IsCampaign == true) return ValidCampaignSnapshot(s);
            if (s == null || !Guid.TryParseExact(s.matchId, "N", out _) || !ValidConfig(s.config) || s.players == null || s.players.Length != 2 || s.walls == null || s.telemetry == null ||
                s.activePlayer < 0 || s.activePlayer > 1 || s.turn < 1 || !ValidOpeningTurn(s) || s.lastCommandId < 0 || s.scores == null || s.scores.Length != 2 ||
                (s.phase != MatchPhase.Acting && s.phase != MatchPhase.AwaitRoll && s.phase != MatchPhase.Finished) ||
                (s.config.mode == MatchMode.Competitive && s.phase == MatchPhase.AwaitRoll) || s.walls.Count > s.config.initialWalls * 2) return false;
            for (int i = 0; i < 2; i++)
            {
                var p = s.players[i];
                if (p == null || !p.position.IsValid || p.wallsLeft < 0 || p.wallsLeft > s.config.initialWalls || p.coins != 0 || p.maintenanceUsed ||
                    double.IsNaN(p.secondsLeft) || double.IsInfinity(p.secondsLeft) || p.secondsLeft < 0 || p.secondsLeft > s.config.totalSeconds / 2.0 ||
                    !ValidBombResources(s, i, p)) return false;
                if (s.walls.FindAll(w => w != null && w.owner == i).Count + p.wallsLeft != s.config.initialWalls) return false;
                if(s.config.rulesVersion==3)
                {
                    if(p.wallInventory==null||p.wallInventory.Length!=4) return false;
                    var initial=Inventory(s.config); int total=0;
                    for(int k=0;k<4;k++){if(p.wallInventory[k]<0||p.wallInventory[k]+s.walls.FindAll(w=>w!=null&&w.owner==i&&(int)w.kind==k).Count!=initial[k])return false;total+=p.wallInventory[k];}
                    if(total!=p.wallsLeft)return false;
                }
            }
            if (s.players[0].position == s.players[1].position || (s.phase != MatchPhase.Finished &&
                (s.players[0].secondsLeft <= 0 || s.players[1].secondsLeft <= 0 || s.winner != -1 ||
                 BoardRules.IsGoal(s.players[0].position, 0, s.config.goal) || BoardRules.IsGoal(s.players[1].position, 1, s.config.goal)))) return false;
            if (s.phase == MatchPhase.Acting && s.stepsLeft != 1 || s.phase == MatchPhase.AwaitRoll && s.stepsLeft != 0) return false;
            if (s.config.mode == MatchMode.Arcade && !s.config.useOpeningBombQuota && s.phase == MatchPhase.Acting && !ValidDice(s.die1, s.die2)) return false;
            if(s.config.rulesVersion==3) foreach(var w in s.walls)
                if(w==null||!Enum.IsDefined(typeof(WallKind),w.kind)||w.shield<0||w.shield>WallDefinition.Get(w.kind).shield||w.plantTicks<0||w.plantTicks>2||w.plantAppliedTurn<0||w.plantAppliedTurn>s.turn||
                    (s.config.mode==MatchMode.Competitive&&(w.kind!=WallKind.Standard||w.shield!=0||w.plantTicks!=0)))return false;
            var ids = new HashSet<int>();
            foreach (var w in s.walls)
                if (w == null || !ids.Add(w.id) || w.id < 1 || w.owner < 0 || w.owner > 1 || w.x < 0 || w.x > 7 || w.y < 0 || w.y > 7 ||
                    w.health < 0 || w.health > (s.config.rulesVersion==3?WallDefinition.Get(w.kind).health:100) || !Enum.IsDefined(typeof(WallOrientation), w.orientation) ||
                    (s.config.mode == MatchMode.Competitive && w.health != 100)) return false;
            for (int i = 0; i < s.walls.Count; i++)
            {
                var candidate = s.walls[i]; if (!candidate.Alive) continue;
                if (BoardRules.ValidateWall(s, candidate) != "") return false;
            }
            return BoardRules.HasGoalPath(s, 0) && BoardRules.HasGoalPath(s, 1);
        }
        // Quota saves from before the opening stage have a zero value for the new field.
        // Keep quotas already earned and ask only for rolls that have not happened yet.
        public static void UpgradeSavedOpeningBombRolls(MatchState s)
        {
            if (s?.config?.useOpeningBombQuota != true || s.config.IsCampaign || s.telemetry == null || s.openingBombRollsRemaining != 0)
                return;

            if (s.turn == 1 && s.phase == MatchPhase.AwaitRoll && s.telemetry.rolls == 0)
                s.openingBombRollsRemaining = 2;
            else if (s.turn == 1 && s.phase == MatchPhase.Acting && s.telemetry.rolls == 1)
            {
                s.openingBombRollsRemaining = 1;
                s.activePlayer = 1 - s.config.firstPlayer;
                s.phase = MatchPhase.AwaitRoll;
                s.stepsLeft = 0;
                s.handoverPending = true;
            }
            else if (s.turn == 2 && s.phase == MatchPhase.AwaitRoll && s.telemetry.rolls == 1)
                s.openingBombRollsRemaining = 1;
            else if (s.turn > 2 && s.phase == MatchPhase.AwaitRoll && s.telemetry.rolls >= 2)
            {
                s.phase = MatchPhase.Acting;
                s.stepsLeft = 1;
            }
        }
        private static bool ValidOpeningTurn(MatchState s)
        {
            int expected = (s.config.firstPlayer + s.turn - 1) % 2;
            int remaining = s.openingBombRollsRemaining;
            if (!s.config.useOpeningBombQuota) return remaining == 0 && s.activePlayer == expected;
            if (remaining == 0)
                return s.phase != MatchPhase.AwaitRoll && s.telemetry.rolls >= 2 && s.activePlayer == expected;
            if (remaining < 1 || remaining > 2 || s.turn > 2 || (s.turn == 2 && remaining != 1) ||
                (s.phase != MatchPhase.AwaitRoll && s.phase != MatchPhase.Finished) || s.telemetry.rolls != 2 - remaining)
                return false;
            if (s.turn == 1 && remaining == 1) expected = 1 - expected;
            return s.activePlayer == expected;
        }
        private static bool ValidDice(int a, int b) => a >= 1 && a <= 6 && b >= 1 && b <= 6;

        private static bool ValidBombResources(MatchState s, int player, PlayerState state)
        {
            if (!s.config.useOpeningBombQuota)
                return state.bombsRemaining == 0 && (s.config.mode == MatchMode.Arcade
                    ? state.charge >= 0 && state.charge <= s.config.maxCharge
                    : state.charge == 0);

            if (state.charge != 0 || state.bombsRemaining < 0 || state.bombsRemaining > 5)
                return false;

            if (s.openingBombRollsRemaining == 2 || (s.IsOpeningBombRoll && player == s.activePlayer))
                return state.bombsRemaining == 0;
            if (s.IsOpeningBombRoll && s.turn == 1)
                return ValidDice(s.die1, s.die2) && state.bombsRemaining == Math.Abs(s.die1 - s.die2);
            return true;
        }
        public bool AdvanceClock(double seconds)
        {
            if (State.phase == MatchPhase.Finished || State.handoverPending || State.IsOpeningBombRoll || seconds <= 0 || double.IsNaN(seconds) || double.IsInfinity(seconds)) return false;
            var p = State.players[State.activePlayer]; double used = Math.Min(p.secondsLeft, seconds);
            p.secondsLeft -= used; State.telemetry.decisionSeconds += used;
            if (p.secondsLeft > 0) return false;
            Finish(1 - State.activePlayer, "timeout"); return true;
        }
        private CommandResult Reject(string error) { State.telemetry.rejectedActions++; return CommandResult.Rejected(error); }
        public CommandResult Execute(MatchCommand command)
        {
            if (command == null) return Reject("فرمان نامعتبر است");
            if (State.phase == MatchPhase.Finished) return Reject("مسابقه تمام شده است");
            if (command.id <= State.lastCommandId || command.turn != State.turn || command.player != State.activePlayer)
                return Reject("این فرمان متعلق به نوبت فعلی نیست");
            if (State.handoverPending && command.kind != CommandKind.Ready) return Reject("نوبت هنوز فعال نشده است");
            var result = new CommandResult(); string error;
            switch (command.kind)
            {
                case CommandKind.Ready:
                    error = State.handoverPending ? "" : "نوبت قبلاً آغاز شده است";
                    if (error == "") State.handoverPending = false; break;
                case CommandKind.Roll: error = Roll(result); break;
                case CommandKind.Move: error = Move(command.target, result); break;
                case CommandKind.PlaceWall: error = Place(command, result); break;
                case CommandKind.Bomb: error = Bomb(command.wallId, command.bombKind, result); break;
                case CommandKind.UseItem when State.config.IsCampaign: error = ApplyItem(command, result); break;
                case CommandKind.EndTurn when State.config.IsCampaign && State.phase == MatchPhase.Acting && !CanMove:
                    error = ""; EndTurn(result); break;
                case CommandKind.Resign: error = ""; Finish(1 - State.activePlayer, "resign"); break;
                default: error = "در این نسخه فقط حرکت، دیوار و بمب آرکید مجاز است"; break;
            }
            if (error != "") return Reject(error);
            State.lastCommandId = command.id; result.accepted = true;
            if (command.kind == CommandKind.Move || command.kind == CommandKind.PlaceWall || command.kind == CommandKind.Bomb || command.kind == CommandKind.UseItem) State.telemetry.actions++;
            if (State.phase == MatchPhase.Finished) result.events.Add(new MatchEvent { kind = "finish", player = State.winner });
            return result;
        }
        private string Roll(CommandResult result)
        {
            if (State.config.mode != MatchMode.Arcade) return "در حالت رقابتی تاس وجود ندارد";
            if (State.phase != MatchPhase.AwaitRoll || (State.config.useOpeningBombQuota && !State.IsOpeningBombRoll))
                return State.config.useOpeningBombQuota
                    ? "تاس فقط در آغاز مسابقه ریخته می‌شود" : "شارژ این نوبت قبلاً دریافت شده است";
            int roller = State.activePlayer;
            int a = dice.Next(), b = dice.Next();
            if (!ValidDice(a, b)) throw new InvalidOperationException("Invalid dice source");
            ApplyRoll(a, b);
            State.telemetry.rolls++;
            result.events.Add(new MatchEvent { kind = "roll", player = roller, die1 = a, die2 = b }); return "";
        }
        internal void ApplyRoll(int a, int b)
        {
            State.die1 = a; State.die2 = b;
            var p = State.players[State.activePlayer]; var c = State.config;
            if (c.useOpeningBombQuota)
            {
                p.bombsRemaining = Math.Abs(a - b);
                State.openingBombRollsRemaining--;
                State.handoverPending = true;
                if (State.IsOpeningBombRoll)
                {
                    State.activePlayer = 1 - State.activePlayer;
                    return;
                }
                if (State.turn == 1) State.activePlayer = c.firstPlayer;
                if (c.IsCampaign) State.die1 = State.die2 = 0;
            }
            else
                p.charge = Math.Min(c.maxCharge, p.charge + (a + b >= c.chargeHighThreshold ? c.chargeHigh : c.chargeLow));
            State.phase = MatchPhase.Acting; State.stepsLeft = 1;
        }
        private string Move(Cell target, CommandResult result)
        {
            if (State.config.IsCampaign) return CampaignMove(target, result);
            if (State.phase != MatchPhase.Acting) return State.config.useOpeningBombQuota
                ? "ابتدا تاس را بریزید" : "ابتدا تاس شارژ را بریزید";
            int player = State.activePlayer; var start = State.players[player].position;
            if (!BoardRules.CanStep(State, start, target)) return "فقط یک خانهٔ مجاورِ آزاد؛ پرش از حریف مجاز نیست";
            var moving=State.players[player];if(moving.recentPositions==null)moving.recentPositions=new List<Cell>();
            moving.recentPositions.Add(start);if(moving.recentPositions.Count>12)moving.recentPositions.RemoveAt(0);
            State.players[player].position = target; State.telemetry.moves++;
            result.events.Add(new MatchEvent { kind = "move", player = player, path = new List<Cell> { target } });
            if (BoardRules.IsGoal(target, player, State.config.goal)) Finish(player, "goal"); else EndTurn(result);
            return "";
        }
        public string CanPlace(int x, int y, WallOrientation orientation, WallKind kind = WallKind.Standard)
        {
            if (State.handoverPending) return "ابتدا تحویل نوبت را تأیید کنید";
            if (State.phase != MatchPhase.Acting) return State.config.useOpeningBombQuota
                ? "ابتدا تاس را بریزید" : "ابتدا تاس شارژ را بریزید";
            if (State.players[State.activePlayer].wallsLeft == 0) return "دیوار دیگری باقی نمانده است";
            if(!Enum.IsDefined(typeof(WallKind),kind))return "نوع دیوار نامعتبر است";
            if(State.config.IsCampaign && kind!=State.config.campaign.wallKind) return "نوع دیوار این مرحله ثابت است";
            if(State.config.rulesVersion==3 && (State.config.mode==MatchMode.Competitive&&kind!=WallKind.Standard||State.players[State.activePlayer].wallInventory[(int)kind]<=0)) return "این نوع دیوار باقی نمانده است";
            return BoardRules.ValidateWall(State, new WallState { id = NextWallId(), owner = State.activePlayer, x = x, y = y, orientation = orientation });
        }
        private int NextWallId() { int id = 1; foreach (var w in State.walls) id = Math.Max(id, w.id + 1); return id; }
        private string Place(MatchCommand command, CommandResult result)
        {
            string error = CanPlace(command.target.x, command.target.y, command.orientation, command.wallKind); if (error != "") return error;
            var w = new WallState { id = NextWallId(), owner = State.activePlayer, x = command.target.x, y = command.target.y, orientation = command.orientation };
            if(State.config.rulesVersion==3){w.kind=command.wallKind;var definition=WallDefinition.Get(w.kind);w.health=definition.health;w.shield=definition.shield;State.players[State.activePlayer].wallInventory[(int)w.kind]--;}
            if (State.config.IsCampaign)
            {
                w.kind = State.config.campaign.wallKind;
                w.health = State.config.campaign.wallHealth;
                State.players[State.activePlayer].wallInventory[(int)w.kind]--;
            }
            State.walls.Add(w); State.players[State.activePlayer].wallsLeft--; State.telemetry.wallsPlaced++;
            result.events.Add(new MatchEvent { kind = "wall", player = State.activePlayer, wallId = w.id }); EndTurn(result); return "";
        }
        public bool CanMove
        {
            get
            {
                if (State.handoverPending || State.phase != MatchPhase.Acting) return false;
                var p = State.players[State.activePlayer].position;
                if (State.config.IsCampaign)
                {
                    using (var moves = CampaignRules.LegalMoves(State).GetEnumerator())
                        return moves.MoveNext();
                }
                return BoardRules.CanStep(State, p, new Cell(p.x, p.y + 1)) || BoardRules.CanStep(State, p, new Cell(p.x + 1, p.y)) ||
                       BoardRules.CanStep(State, p, new Cell(p.x, p.y - 1)) || BoardRules.CanStep(State, p, new Cell(p.x - 1, p.y));
            }
        }
        public bool CanBomb
        {
            get
            {
                if (!State.config.IsCampaign) return CanUseBomb(BombKind.Standard) || (State.config.rulesVersion == 3 && CanUseBomb(BombKind.Plant));
                for (int i = 0; i < CampaignRules.BombTypes; i++) if (CanUseBomb((BombKind)i)) return true;
                return false;
            }
        }
        public bool CanUseBomb(BombKind kind) => BombUnavailable(kind).Length == 0;

        public string BombUnavailable(BombKind kind)
        {
            if (!Enum.IsDefined(typeof(BombKind), kind) || State.config.mode != MatchMode.Arcade)
                return "بمب در این حالت فعال نیست";
            if (State.handoverPending || State.phase != MatchPhase.Acting) return "هنوز نوبت اکشن نیست";
            var player = State.players[State.activePlayer];
            if (State.config.useOpeningBombQuota && player.bombsRemaining == 0) return "سهمیهٔ بمب تمام شده";
            if (State.config.IsCampaign && player.stock[(int)kind] == 0) return "از این نوع بمب ندارید";
            if (!HasBombResource(kind)) return "شارژ این بمب کافی نیست";
            return State.walls.Exists(wall => wall.Alive) ? "" : "دیوار سالمی برای هدف نیست";
        }
        private int BombChargeCost(BombKind kind) => State.config.rulesVersion == 3
            ? BombDefinition.Get(kind, State.config.balanceVersion).cost : State.config.bombCost;
        private bool HasBombResource(BombKind kind)
        {
            var player = State.players[State.activePlayer];
            if (State.config.IsCampaign) return player.bombsRemaining > 0 && player.stock[(int)kind] > 0;
            return State.config.useOpeningBombQuota ? player.bombsRemaining > 0 : player.charge >= BombChargeCost(kind);
        }
        private string Bomb(int id, BombKind kind, CommandResult result)
        {
            if (State.config.IsCampaign) return CampaignBomb(id, kind, result);
            if (!CanUseBomb(kind)) return State.config.useOpeningBombQuota
                ? "بمب باقی نمانده یا هدف معتبر وجود ندارد"
                : "شارژ کافی یا هدف معتبر برای این بمب وجود ندارد";
            var targets=BombDefinition.Targets(State,id,State.config.rulesVersion==3?kind:BombKind.Standard);
            if(targets.Count==0)return "یک دیوار زنده انتخاب کنید";
            var definition=BombDefinition.Get(kind,State.config.balanceVersion);
            var player = State.players[State.activePlayer];
            if (State.config.useOpeningBombQuota) player.bombsRemaining--;
            else player.charge -= State.config.rulesVersion == 3 ? definition.cost : State.config.bombCost;
            State.telemetry.bombs++;
            result.events.Add(new MatchEvent
            {
                kind = "bomb", player = State.activePlayer, wallId = id, bombKind = kind,
                followingImpactCount = targets.Count
            });
            foreach(var wall in targets)
            {
                Hit(wall,State.config.rulesVersion==3?definition.damage:State.config.arcadeBombDamage,State.config.rulesVersion==3&&definition.piercing,result);
                if(State.config.rulesVersion==3&&kind==BombKind.Plant&&wall.Alive){wall.plantTicks=2;wall.plantAppliedTurn=State.turn;}
            }
            EndTurn(result);return "";
        }
        private void Hit(WallState wall,int damage,bool piercing,CommandResult result)
        {
            var hit = DescribeHit(wall, damage, piercing);
            wall.health = hit.healthAfter;
            wall.shield = hit.shieldAfter;
            if (!wall.Alive) wall.plantTicks = 0;
            result.events.Add(hit);
        }

        private MatchEvent DescribeHit(WallState wall, int damage, bool piercing)
        {
            int amount = piercing ? damage : Math.Max(0, damage - (State.config.rulesVersion == 3 ? WallDefinition.Get(wall.kind).resistance : 0));
            int absorbed = piercing ? 0 : Math.Min(wall.shield, amount);
            int health = Math.Max(0, wall.health - (amount - absorbed));
            return new MatchEvent
            {
                kind = "damage", player = State.activePlayer, wallId = wall.id, healthBefore = wall.health,
                shieldBefore = wall.shield, healthAfter = health, shieldAfter = wall.shield - absorbed,
                damage = wall.health - health + absorbed
            };
        }

        public List<MatchEvent> PreviewBomb(int wallId, BombKind kind)
        {
            var impacts = new List<MatchEvent>();
            if (!CanUseBomb(kind)) return impacts;
            if (State.config.IsCampaign)
            {
                var wall = State.walls.Find(candidate => candidate.id == wallId && candidate.Alive);
                if (wall == null) return impacts;
                int damage = CampaignRules.BombDamage(State, wall, kind);
                int shield = CampaignRules.HasShield(wall, State.turn) ? 1 : 0;
                impacts.Add(new MatchEvent
                {
                    wallId = wall.id, healthBefore = wall.health, healthAfter = wall.health - damage,
                    shieldBefore = shield, shieldAfter = shield, damage = damage
                });
                return impacts;
            }
            bool equipment = State.config.rulesVersion == 3;
            var definition = BombDefinition.Get(kind, State.config.balanceVersion);
            foreach (var wall in BombDefinition.Targets(State, wallId, equipment ? kind : BombKind.Standard))
                impacts.Add(DescribeHit(wall, equipment ? definition.damage : State.config.arcadeBombDamage,
                    equipment && definition.piercing));
            return impacts;
        }
        private void EndTurn(CommandResult result)
        {
            if (State.config.IsCampaign) { EndCampaignTurn(result); return; }
            if(State.config.rulesVersion==3) foreach(var wall in State.walls)
                if(wall.Alive&&wall.plantTicks>0&&wall.plantAppliedTurn<State.turn){wall.plantTicks--;Hit(wall,BombDefinition.Get(BombKind.Plant,State.config.balanceVersion).tickDamage,false,result);}
            State.activePlayer = 1 - State.activePlayer; State.turn++; State.handoverPending = true;
            bool rollsEachTurn = State.config.mode == MatchMode.Arcade && !State.config.useOpeningBombQuota;
            State.phase = rollsEachTurn ? MatchPhase.AwaitRoll : MatchPhase.Acting;
            State.stepsLeft = rollsEachTurn ? 0 : 1; State.moved = false;
            State.die1 = State.die2 = 0;
            result.events.Add(new MatchEvent { kind = "turn", player = State.activePlayer });
        }
        private void Finish(int winner, string reason)
        {
            State.phase = MatchPhase.Finished; State.winner = winner; State.finishReason = reason; State.handoverPending = false;
            State.stepsLeft = 0;
            for (int i = 0; i < 2; i++) State.scores[i] = MatchScoring.Breakdown(State,i).Total;
        }
    }
}
