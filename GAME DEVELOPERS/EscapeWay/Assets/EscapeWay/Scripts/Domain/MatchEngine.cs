using System;
using System.Collections.Generic;

namespace EscapeWay.Domain
{
    public sealed class MatchEngine
    {
        public MatchState State { get; private set; }
        private readonly IDiceSource dice;
        public MatchEngine(MatchConfig config, IDiceSource dice = null)
        {
            if (!ValidConfig(config)) throw new ArgumentException("Invalid match configuration");
            this.dice = dice ?? new RandomDice(); config = config.Copy();
            State = new MatchState { config = config, activePlayer = config.firstPlayer,
                phase = config.mode == MatchMode.Competitive ? MatchPhase.Acting : MatchPhase.AwaitRoll,
                stepsLeft = config.mode == MatchMode.Competitive ? 1 : 0,
                players = new[] {
                    new PlayerState { position = new Cell(4, 0), wallsLeft = config.initialWalls, wallInventory = Inventory(config), secondsLeft = config.totalSeconds / 2.0 },
                    new PlayerState { position = new Cell(4, 8), wallsLeft = config.initialWalls, wallInventory = Inventory(config), secondsLeft = config.totalSeconds / 2.0 }
                } };
        }
        private MatchEngine(MatchState trusted, bool _) { State=trusted; dice=new RandomDice(1); }
        internal static MatchEngine Search(MatchState snapshot) => new MatchEngine(snapshot,true);
        public MatchEngine(MatchState saved, IDiceSource dice = null)
        {
            if (!IsValidSnapshot(saved)) throw new ArgumentException("Invalid saved match");
            State = saved; this.dice = dice ?? new RandomDice();
        }
        private static int[] Inventory(MatchConfig c) => c.rulesVersion==3 && c.mode==MatchMode.Arcade ? new[]{c.balanceVersion==1?3:6,1,1,1} : new[]{9,0,0,0};
        public static bool ValidConfig(MatchConfig c) => c != null && (c.rulesVersion == 2 || c.rulesVersion == 3) && Enum.IsDefined(typeof(MatchMode), c.mode) &&
            c.goal == GoalRule.CrossBoard && c.scoringVersion >= 0 && c.scoringVersion <= 1 && c.totalSeconds >= 2 && c.totalSeconds <= 7200 && c.firstPlayer >= 0 && c.firstPlayer <= 1 &&
            (c.balanceVersion == 0 && c.initialWalls == 9 || c.balanceVersion == 1 && c.rulesVersion == 3 && c.mode == MatchMode.Arcade && c.initialWalls == 6) && c.characters != null && c.characters.Length == 2 &&
            c.characters[0] >= 0 && c.characters[0] <= 3 && c.characters[1] >= 0 && c.characters[1] <= 3 &&
            (c.mode == MatchMode.Competitive || (c.chargeLow >= 1 && c.chargeHigh >= c.chargeLow && c.chargeHigh <= 20 && c.chargeHighThreshold >= 2 && c.chargeHighThreshold <= 12 &&
            c.maxCharge >= 1 && c.maxCharge <= 20 && c.bombCost >= 1 && c.bombCost <= c.maxCharge && c.arcadeBombDamage >= 1 && c.arcadeBombDamage <= 100));

        public static bool IsValidSnapshot(MatchState s)
        {
            if (s == null || !Guid.TryParseExact(s.matchId, "N", out _) || !ValidConfig(s.config) || s.players == null || s.players.Length != 2 || s.walls == null || s.telemetry == null ||
                s.activePlayer < 0 || s.activePlayer > 1 || s.turn < 1 || s.activePlayer != (s.config.firstPlayer + s.turn - 1) % 2 || s.lastCommandId < 0 || s.scores == null || s.scores.Length != 2 ||
                (s.phase != MatchPhase.Acting && s.phase != MatchPhase.AwaitRoll && s.phase != MatchPhase.Finished) ||
                (s.config.mode == MatchMode.Competitive && s.phase == MatchPhase.AwaitRoll) || s.walls.Count > s.config.initialWalls * 2) return false;
            for (int i = 0; i < 2; i++)
            {
                var p = s.players[i];
                if (p == null || !p.position.IsValid || p.wallsLeft < 0 || p.wallsLeft > s.config.initialWalls || p.coins != 0 || p.maintenanceUsed ||
                    double.IsNaN(p.secondsLeft) || double.IsInfinity(p.secondsLeft) || p.secondsLeft < 0 || p.secondsLeft > s.config.totalSeconds / 2.0 ||
                    (s.config.mode == MatchMode.Arcade && (p.charge < 0 || p.charge > s.config.maxCharge)) || (s.config.mode == MatchMode.Competitive && p.charge != 0)) return false;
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
            if (s.config.mode == MatchMode.Arcade && s.phase == MatchPhase.Acting && (s.die1 < 1 || s.die1 > 6 || s.die2 < 1 || s.die2 > 6)) return false;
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
        public bool AdvanceClock(double seconds)
        {
            if (State.phase == MatchPhase.Finished || State.handoverPending || seconds <= 0 || double.IsNaN(seconds) || double.IsInfinity(seconds)) return false;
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
                case CommandKind.Resign: error = ""; Finish(1 - State.activePlayer, "resign"); break;
                default: error = "در این نسخه فقط حرکت، دیوار و بمب آرکید مجاز است"; break;
            }
            if (error != "") return Reject(error);
            State.lastCommandId = command.id; result.accepted = true;
            if (command.kind == CommandKind.Move || command.kind == CommandKind.PlaceWall || command.kind == CommandKind.Bomb) State.telemetry.actions++;
            if (State.phase == MatchPhase.Finished) result.events.Add(new MatchEvent { kind = "finish", player = State.winner });
            return result;
        }
        private string Roll(CommandResult result)
        {
            if (State.config.mode != MatchMode.Arcade) return "در حالت رقابتی تاس وجود ندارد";
            if (State.phase != MatchPhase.AwaitRoll) return "شارژ این نوبت قبلاً دریافت شده است";
            int a = dice.Next(), b = dice.Next();
            if (a < 1 || a > 6 || b < 1 || b > 6) throw new InvalidOperationException("Invalid dice source");
            State.die1 = a; State.die2 = b;
            var p = State.players[State.activePlayer]; var c = State.config;
            p.charge = Math.Min(c.maxCharge, p.charge + (a + b >= c.chargeHighThreshold ? c.chargeHigh : c.chargeLow));
            State.phase = MatchPhase.Acting; State.stepsLeft = 1; State.telemetry.rolls++;
            result.events.Add(new MatchEvent { kind = "roll", player = State.activePlayer }); return "";
        }
        private string Move(Cell target, CommandResult result)
        {
            if (State.phase != MatchPhase.Acting) return "ابتدا تاس شارژ را بریزید";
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
            if (State.phase != MatchPhase.Acting) return "ابتدا تاس شارژ را بریزید";
            if (State.players[State.activePlayer].wallsLeft == 0) return "دیوار دیگری باقی نمانده است";
            if(!Enum.IsDefined(typeof(WallKind),kind))return "نوع دیوار نامعتبر است";
            if(State.config.rulesVersion==3 && (State.config.mode==MatchMode.Competitive&&kind!=WallKind.Standard||State.players[State.activePlayer].wallInventory[(int)kind]<=0)) return "این نوع دیوار باقی نمانده است";
            return BoardRules.ValidateWall(State, new WallState { id = NextWallId(), owner = State.activePlayer, x = x, y = y, orientation = orientation });
        }
        private int NextWallId() { int id = 1; foreach (var w in State.walls) id = Math.Max(id, w.id + 1); return id; }
        private string Place(MatchCommand command, CommandResult result)
        {
            string error = CanPlace(command.target.x, command.target.y, command.orientation, command.wallKind); if (error != "") return error;
            var w = new WallState { id = NextWallId(), owner = State.activePlayer, x = command.target.x, y = command.target.y, orientation = command.orientation };
            if(State.config.rulesVersion==3){w.kind=command.wallKind;var definition=WallDefinition.Get(w.kind);w.health=definition.health;w.shield=definition.shield;State.players[State.activePlayer].wallInventory[(int)w.kind]--;}
            State.walls.Add(w); State.players[State.activePlayer].wallsLeft--; State.telemetry.wallsPlaced++;
            result.events.Add(new MatchEvent { kind = "wall", player = State.activePlayer, wallId = w.id }); EndTurn(result); return "";
        }
        public bool CanMove
        {
            get
            {
                if (State.handoverPending || State.phase != MatchPhase.Acting) return false;
                var p = State.players[State.activePlayer].position;
                return BoardRules.CanStep(State, p, new Cell(p.x, p.y + 1)) || BoardRules.CanStep(State, p, new Cell(p.x + 1, p.y)) ||
                       BoardRules.CanStep(State, p, new Cell(p.x, p.y - 1)) || BoardRules.CanStep(State, p, new Cell(p.x - 1, p.y));
            }
        }
        public bool CanBomb => CanUseBomb(BombKind.Standard) || (State.config.rulesVersion==3 && CanUseBomb(BombKind.Plant));
        public bool CanUseBomb(BombKind kind) => Enum.IsDefined(typeof(BombKind),kind) && State.config.mode==MatchMode.Arcade && !State.handoverPending && State.phase==MatchPhase.Acting &&
            State.players[State.activePlayer].charge >= (State.config.rulesVersion==3?BombDefinition.Get(kind,State.config.balanceVersion).cost:State.config.bombCost) && State.walls.Exists(w=>w.Alive);
        private string Bomb(int id, BombKind kind, CommandResult result)
        {
            if(!CanUseBomb(kind))return "شارژ کافی یا هدف معتبر برای این بمب وجود ندارد";
            var targets=BombDefinition.Targets(State,id,State.config.rulesVersion==3?kind:BombKind.Standard);
            if(targets.Count==0)return "یک دیوار زنده انتخاب کنید";
            var definition=BombDefinition.Get(kind,State.config.balanceVersion);
            State.players[State.activePlayer].charge-=State.config.rulesVersion==3?definition.cost:State.config.bombCost;
            State.telemetry.bombs++;
            result.events.Add(new MatchEvent {kind="bomb",player=State.activePlayer,wallId=id,bombKind=kind});
            foreach(var wall in targets)
            {
                Hit(wall,State.config.rulesVersion==3?definition.damage:State.config.arcadeBombDamage,State.config.rulesVersion==3&&definition.piercing,result);
                if(State.config.rulesVersion==3&&kind==BombKind.Plant&&wall.Alive){wall.plantTicks=2;wall.plantAppliedTurn=State.turn;}
            }
            EndTurn(result);return "";
        }
        private void Hit(WallState wall,int damage,bool piercing,CommandResult result)
        {
            var e=new MatchEvent {kind="damage",player=State.activePlayer,wallId=wall.id,healthBefore=wall.health,shieldBefore=wall.shield};
            int amount=piercing?damage:Math.Max(0,damage-(State.config.rulesVersion==3?WallDefinition.Get(wall.kind).resistance:0));
            if(!piercing){int absorbed=Math.Min(wall.shield,amount);wall.shield-=absorbed;amount-=absorbed;}
            wall.health=Math.Max(0,wall.health-amount);if(!wall.Alive)wall.plantTicks=0;
            e.healthAfter=wall.health;e.shieldAfter=wall.shield;e.damage=e.healthBefore-wall.health+e.shieldBefore-wall.shield;result.events.Add(e);
        }
        private void EndTurn(CommandResult result)
        {
            if(State.config.rulesVersion==3) foreach(var wall in State.walls)
                if(wall.Alive&&wall.plantTicks>0&&wall.plantAppliedTurn<State.turn){wall.plantTicks--;Hit(wall,BombDefinition.Get(BombKind.Plant,State.config.balanceVersion).tickDamage,false,result);}
            State.activePlayer = 1 - State.activePlayer; State.turn++; State.handoverPending = true;
            State.phase = State.config.mode == MatchMode.Competitive ? MatchPhase.Acting : MatchPhase.AwaitRoll;
            State.stepsLeft = State.config.mode == MatchMode.Competitive ? 1 : 0; State.moved = false;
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
