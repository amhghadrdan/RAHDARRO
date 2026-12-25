using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EscapeWay.Tests
{
    public sealed class CampaignTests
    {
        private sealed class FixedDice : IDiceSource
        {
            private readonly int[] faces;
            private int index;
            public FixedDice(params int[] faces) => this.faces = faces.Length == 0 ? new[] { 6, 1 } : faces;
            public int Next() => faces[index++ % faces.Length];
        }

        [Serializable]
        private sealed class LegacyEnvelope
        {
            public string data, checksum;
        }

        private static MatchEngine Engine(int stageNumber, int[] stock = null, IDiceSource dice = null)
        {
            var stage = CampaignRules.DefaultStage(stageNumber);
            return new MatchEngine(CampaignRules.CreateMatch(stage, stage.characters[0], 240, 12345,
                stock ?? new int[CampaignRules.StockSize], 1), dice ?? new FixedDice());
        }

        private static CommandResult Send(MatchEngine engine, CommandKind kind, Cell target = default, int wallId = -1,
            WallKind wall = WallKind.Standard, BombKind bomb = BombKind.Standard, CampaignItem item = CampaignItem.Shield)
        {
            var state = engine.State;
            return engine.Execute(new MatchCommand
            {
                kind = kind, target = target, wallId = wallId, wallKind = wall, orientation = WallOrientation.Horizontal,
                bombKind = bomb, item = item, id = state.lastCommandId + 1, turn = state.turn, player = state.activePlayer
            });
        }

        private static void Roll(MatchEngine engine)
        {
            Ready(engine);
            Assert.That(Send(engine, CommandKind.Roll).accepted, Is.True);
        }

        private static void Ready(MatchEngine engine)
        {
            if (engine.State.handoverPending) Assert.That(Send(engine, CommandKind.Ready).accepted, Is.True);
        }

        private static void Opening(MatchEngine engine)
        {
            Roll(engine);
            Roll(engine);
            Assert.That(engine.State.turn, Is.EqualTo(1));
            Assert.That(engine.State.phase, Is.EqualTo(MatchPhase.Acting));
            Assert.That(engine.State.stepsLeft, Is.EqualTo(1));
            Assert.That(engine.State.telemetry.rolls, Is.EqualTo(2));
            Assert.That(engine.State.players[0].bombsRemaining, Is.EqualTo(5));
            Assert.That(engine.State.players[1].bombsRemaining, Is.EqualTo(5));
        }

        [Test]
        public void CatalogHasTenPlayableStagesAndFiveImportedArenas()
        {
            var assets = AssetDatabase.LoadAssetAtPath<CampaignCatalog>("Assets/EscapeWay/Settings/CampaignCatalog.asset");
            string[] models = { "Forest", "Volcano", "Ice", "Shadow", "Neon" };
            for (int i = 1; i <= 10; i++)
            {
                var stage = assets.Stage(i);
                Assert.That(stage.environment, Is.EqualTo((CampaignEnvironment)((i - 1) / 2)));
                Assert.That(stage.goal, Is.EqualTo(i <= 5 ? GoalRule.CrossBoard : GoalRule.Center));
                Assert.That(stage.characters.Distinct().Count(), Is.EqualTo(3));
                Assert.That(MatchEngine.IsValidSnapshot(Engine(i).State), Is.True, $"Stage {i}");
                var name = models[(int)stage.environment];
                Assert.That(Resources.Load<GameObject>($"ProgressionArenas/{name}/{name}"), Is.Not.Null);
            }
        }

        [Test]
        public void CampaignRejectsLongMovesAndAllowsOnlyOneAdjacentMovePerTurn()
        {
            var engine = Engine(1);
            var state = engine.State;
            Ready(engine);
            Assert.That(Send(engine, CommandKind.Move, new Cell(4, 1)).accepted, Is.False);
            Opening(engine);
            Ready(engine);
            state.players[1].position = new Cell(5, 8);
            state.die1 = state.die2 = 6;
            state.stepsLeft = 12;
            Assert.That(Send(engine, CommandKind.Move, new Cell(4, 8)).accepted, Is.False);
            Assert.That(Send(engine, CommandKind.Move, new Cell(5, 1)).accepted, Is.False);
            Assert.That(Send(engine, CommandKind.Move, new Cell(4, 0)).accepted, Is.False);
            Assert.That(Send(engine, CommandKind.Roll).accepted, Is.False);
            Assert.That(state.players[0].position, Is.EqualTo(new Cell(4, 0)));
            Assert.That(state.turn, Is.EqualTo(1));
            Assert.That(state.telemetry.moves, Is.Zero);
            Assert.That(state.telemetry.rolls, Is.EqualTo(2));

            state.die1 = state.die2 = 0;
            state.stepsLeft = 1;
            state.players[1].position = new Cell(4, 1);
            Assert.That(Send(engine, CommandKind.Move, new Cell(4, 1)).accepted, Is.False);
            state.players[1].position = new Cell(5, 8);
            state.walls.Add(new WallState { x = 3, y = 0, orientation = WallOrientation.Horizontal, health = 30 });
            Assert.That(Send(engine, CommandKind.Move, new Cell(4, 1)).accepted, Is.False);
            state.walls.Clear();
            var result = Send(engine, CommandKind.Move, new Cell(4, 1));
            Assert.That(result.accepted, Is.True);
            Assert.That(result.events[0].path, Is.EqualTo(new[] { new Cell(4, 1) }));
            Assert.That(state.players[0].position, Is.EqualTo(new Cell(4, 1)));
            Assert.That(state.players[0].bombsRemaining, Is.EqualTo(5));
            Assert.That(state.activePlayer, Is.EqualTo(1));
            Assert.That(state.turn, Is.EqualTo(2));
            Ready(engine);
            Assert.That(engine.Execute(new MatchCommand { kind = CommandKind.Move, player = 0, turn = 1,
                id = state.lastCommandId + 1, target = new Cell(4, 2) }).accepted, Is.False);
            Assert.That(state.phase, Is.EqualTo(MatchPhase.Acting));
            Assert.That(MatchEngine.IsValidSnapshot(state), Is.True);
        }

        [Test]
        public void CenterGoalRequiresAnAdjacentMoveAndUsesTimeScore()
        {
            var engine = Engine(6);
            Opening(engine);
            Ready(engine);
            engine.State.players[0].position = new Cell(4, 2);
            Assert.That(Send(engine, CommandKind.Move, new Cell(4, 4)).accepted, Is.False);
            engine.State.players[0].position = new Cell(4, 3);
            var result = Send(engine, CommandKind.Move, new Cell(4, 4));
            Assert.That(result.events[0].path, Is.EqualTo(new[] { new Cell(4, 4) }));
            Assert.That(engine.State.phase, Is.EqualTo(MatchPhase.Finished));
            Assert.That(engine.State.scores[0], Is.EqualTo(1100));
        }

        [Test]
        public void EnvironmentalRulesAreScheduledAndDeterministic()
        {
            var forest = Engine(2).State;
            Assert.That(CampaignRules.BlockedTiles(forest), Has.Length.EqualTo(4));
            Assert.That(BoardRules.CanStep(forest, new Cell(2, 2), new Cell(2, 3)), Is.False);
            var volcano = Engine(4).State;
            Assert.That(CampaignRules.BlockedTiles(volcano, 1), Is.Empty);
            Assert.That(CampaignRules.BlockedTiles(volcano, 2), Has.Length.EqualTo(4));
            Assert.That(CampaignRules.BlockedTiles(volcano, 3), Is.Empty);
            var ice = Engine(5).State;
            Assert.That(CampaignRules.BlockedTiles(ice, 2), Is.Not.EqualTo(CampaignRules.BlockedTiles(ice, 3)));
            var shadow = Engine(8);
            Opening(shadow);
            Ready(shadow);
            var portal = CampaignRules.PortalEntrance(shadow.State);
            var exit = CampaignRules.PortalExit(shadow.State);
            shadow.State.players[0].position = new Cell(portal.x, portal.y - 1);
            var result = Send(shadow, CommandKind.Move, portal);
            Assert.That(result.events[0].path, Is.EqualTo(new[] { portal }));
            Assert.That(result.events.Single(e => e.kind == "teleport").path, Is.EqualTo(new[] { exit }));
            Assert.That(shadow.State.players[0].position, Is.EqualTo(exit));

            var neon = Engine(10);
            Opening(neon);
            Ready(neon);
            var trap = neon.State.config.campaign.tiles.First(tile => CampaignRules.TriggersTrap(neon.State, tile));
            neon.State.players[0].position = new Cell(trap.x, trap.y - 1);
            result = Send(neon, CommandKind.Move, trap);
            Assert.That(result.events.Any(e => e.kind == "trap"), Is.True);
            Assert.That(neon.State.players[0].skipTurn, Is.True);
            var restored = JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(neon.State));
            Assert.That(restored.players[0].skipTurn, Is.True);
        }

        [TestCase(MatchPhase.AwaitRoll, 1, 1)]
        [TestCase(MatchPhase.AwaitRoll, 1, 0)]
        [TestCase(MatchPhase.AwaitRoll, 2, 0)]
        [TestCase(MatchPhase.Acting, 2, 0)]
        public void OlderCampaignSavesResumeWithTheCorrectPhase(MatchPhase legacyPhase, int turn, int openingRollsRemaining)
        {
            string directory = Path.Combine(Path.GetTempPath(), "EscapeWayCampaign-" + Guid.NewGuid().ToString("N"));
            try
            {
                var profile = new CampaignProfile { coins = 20 };
                profile.experience[0] = 100;
                profile.stock[0] = 1;
                var engine = Engine(1, profile.stock);
                if (openingRollsRemaining == 1) Roll(engine);
                else Opening(engine);
                if (turn == 2)
                {
                    Ready(engine);
                    Assert.That(engine.AdvanceClock(4), Is.False);
                    Assert.That(Send(engine, CommandKind.Move, new Cell(4, 1)).accepted, Is.True);
                }

                var old = engine.State;
                old.phase = legacyPhase;
                old.stepsLeft = legacyPhase == MatchPhase.Acting ? 12 : 0;
                if (legacyPhase == MatchPhase.Acting)
                {
                    Ready(engine);
                    old.die1 = old.die2 = 6;
                    old.telemetry.rolls++;
                }
                else if (turn == 1)
                {
                    old.die1 = 6;
                    old.die2 = 1;
                }

                profile.activeMatch = JsonUtility.ToJson(old);
                var envelope = new LegacyEnvelope { data = JsonUtility.ToJson(profile) };
                using (var sha = SHA256.Create())
                    envelope.checksum = Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(envelope.data)));
                Directory.CreateDirectory(directory);
                File.WriteAllText(Path.Combine(directory, "campaign-v1.json"), JsonUtility.ToJson(envelope));

                var store = new CampaignStore(directory);
                var resumed = store.ActiveMatch();
                Assert.That(MatchEngine.IsValidSnapshot(resumed), Is.True);
                Assert.That(resumed.matchId, Is.EqualTo(old.matchId));
                Assert.That(resumed.turn, Is.EqualTo(turn));
                Assert.That(resumed.activePlayer, Is.EqualTo(old.activePlayer));
                Assert.That(resumed.handoverPending, Is.EqualTo(old.handoverPending));
                Assert.That(resumed.openingBombRollsRemaining, Is.EqualTo(openingRollsRemaining));
                Assert.That(resumed.phase, Is.EqualTo(openingRollsRemaining > 0 ? MatchPhase.AwaitRoll : MatchPhase.Acting));
                Assert.That(resumed.stepsLeft, Is.EqualTo(openingRollsRemaining > 0 ? 0 : 1));
                Assert.That(resumed.die1, Is.EqualTo(openingRollsRemaining > 0 ? 6 : 0));
                Assert.That(resumed.die2, Is.EqualTo(openingRollsRemaining > 0 ? 1 : 0));
                Assert.That(resumed.players[0].position, Is.EqualTo(old.players[0].position));
                Assert.That(resumed.players[0].secondsLeft, Is.EqualTo(old.players[0].secondsLeft));
                Assert.That(resumed.players[0].bombsRemaining, Is.EqualTo(old.players[0].bombsRemaining));
                Assert.That(resumed.players[0].stock, Is.EqualTo(old.players[0].stock));
                Assert.That(store.Profile.coins, Is.EqualTo(profile.coins));
                Assert.That(store.Profile.experience, Is.EqualTo(profile.experience));
                Assert.That(store.Save(resumed), Is.True);
                Assert.That(new CampaignStore(directory).ActiveMatch().stepsLeft, Is.EqualTo(resumed.stepsLeft));
            }
            finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
        }

        [Test]
        public void BombRequiresBothPurchasedStockAndOpeningQuota()
        {
            var stock = new int[CampaignRules.StockSize];
            stock[0] = 1;
            var engine = Engine(1, stock, new FixedDice(6, 6, 1, 4));
            var state = engine.State;
            Roll(engine);
            Assert.That(state.players[0].bombsRemaining, Is.Zero);
            Assert.That(MatchEngine.IsValidSnapshot(state), Is.True);
            Roll(engine);
            Assert.That(state.players[1].bombsRemaining, Is.EqualTo(3));
            Ready(engine);
            Assert.That(Send(engine, CommandKind.PlaceWall, new Cell(2, 1)).accepted, Is.True);
            Ready(engine);
            Assert.That(Send(engine, CommandKind.Bomb, wallId: 1, bomb: BombKind.Golden).accepted, Is.False);
            Assert.That(Send(engine, CommandKind.Bomb, wallId: 2).accepted, Is.False);
            Assert.That(state.players[1].bombsRemaining, Is.EqualTo(3));
            Assert.That(state.players[1].stock[0], Is.EqualTo(1));
            Assert.That(Send(engine, CommandKind.Bomb, wallId: 1).accepted, Is.True);
            Assert.That(state.players[1].bombsRemaining, Is.EqualTo(2));
            Assert.That(state.players[1].stock[0], Is.Zero);
            Ready(engine);
            Assert.That(Send(engine, CommandKind.Bomb, wallId: 1).accepted, Is.False);
            Assert.That(state.players[0].stock[0], Is.EqualTo(1));
            Assert.That(state.walls[0].health, Is.EqualTo(70));
            Assert.That(state.telemetry.rolls, Is.EqualTo(2));
        }

        [TestCase(BombKind.Standard, 30)]
        [TestCase(BombKind.Brick, 40)]
        [TestCase(BombKind.Plant, 50)]
        [TestCase(BombKind.Piercing, 60)]
        [TestCase(BombKind.Magic, 70)]
        [TestCase(BombKind.Golden, 80)]
        public void CampaignBombDamagesOneSelectedWallUsingItsInitialHealth(BombKind kind, int percent)
        {
            var stock = new int[CampaignRules.StockSize];
            stock[(int)kind] = 1;
            var engine = Engine(3, stock);
            Opening(engine);
            Ready(engine);
            Assert.That(Send(engine, CommandKind.PlaceWall, new Cell(2, 1), wall: WallKind.Iron).accepted, Is.True);
            Ready(engine);
            Assert.That(Send(engine, CommandKind.PlaceWall, new Cell(2, 2), wall: WallKind.Iron).accepted, Is.True);
            Ready(engine);
            var state = engine.State;
            var target = state.walls[0];
            target.health = 95;
            int expectedDamage = Math.Min(95, 120 * percent / 100);
            Assert.That(CampaignRules.BombDamage(state, target, kind), Is.EqualTo(expectedDamage));
            var result = Send(engine, CommandKind.Bomb, wallId: target.id, bomb: kind);
            Assert.That(result.accepted, Is.True);
            Assert.That(result.events.Single(item => item.kind == "damage").damage, Is.EqualTo(expectedDamage));
            Assert.That(target.health, Is.EqualTo(95 - expectedDamage));
            Assert.That(state.walls[1].health, Is.EqualTo(120));
            Assert.That(target.plantTicks, Is.Zero);
            Assert.That(state.activePlayer, Is.EqualTo(1));
            Assert.That(state.phase, Is.EqualTo(MatchPhase.Acting));
            Assert.That(MatchEngine.IsValidSnapshot(state), Is.True);
        }

        [Test]
        public void CampaignWallCannotSealTheLastRoute()
        {
            var engine = Engine(1);
            Opening(engine);
            Ready(engine);
            var state = engine.State;
            state.players[0].position = new Cell(0, 0);
            state.players[1].wallsLeft--;
            state.players[1].wallInventory[0]--;
            state.walls.Add(new WallState { id = 1, owner = 1, x = 0, y = 0, orientation = WallOrientation.Vertical });
            var result = Send(engine, CommandKind.PlaceWall, new Cell(0, 1));
            Assert.That(result.accepted, Is.False);
            Assert.That(result.error, Does.Contain("مسیر"));
            Assert.That(CampaignRules.HasPermanentPaths(state), Is.True);
            Assert.That(state.walls, Has.Count.EqualTo(1));
            Assert.That(state.players[0].wallsLeft, Is.EqualTo(12));
            Assert.That(state.turn, Is.EqualTo(1));
        }

        [Test]
        public void DestroyRepairAndShockUseTheSharedInventoryRules()
        {
            var stock = new int[CampaignRules.StockSize];
            stock[(int)BombKind.Golden] = 2;
            stock[(int)CampaignItem.Repair] = 1;
            stock[(int)CampaignItem.Shock] = 1;
            var engine = Engine(3, stock);
            Opening(engine);
            Ready(engine);
            Assert.That(Send(engine, CommandKind.PlaceWall, new Cell(2, 1), wall: WallKind.Iron).accepted, Is.True);
            Assert.That(CampaignRules.RemainingWalls(engine.State, 0), Is.EqualTo(12));
            Ready(engine);
            Assert.That(Send(engine, CommandKind.Bomb, wallId: 1, bomb: BombKind.Golden).accepted, Is.True);
            Assert.That(engine.State.walls[0].health, Is.EqualTo(24));
            Ready(engine);
            Assert.That(Send(engine, CommandKind.Bomb, wallId: 1, bomb: BombKind.Golden).accepted, Is.True);
            Assert.That(engine.State.walls[0].Alive, Is.False);
            Assert.That(CampaignRules.RemainingWalls(engine.State, 0), Is.EqualTo(11));
            Assert.That(engine.State.phase, Is.EqualTo(MatchPhase.Acting));
            Ready(engine);
            Assert.That(Send(engine, CommandKind.UseItem, wallId: 1, item: CampaignItem.Repair).accepted, Is.False);
            Assert.That(engine.State.players[1].stock[(int)CampaignItem.Repair], Is.EqualTo(1));
            Assert.That(Send(engine, CommandKind.Move, new Cell(4, 7)).accepted, Is.True);
            Ready(engine);
            Assert.That(Send(engine, CommandKind.UseItem, wallId: 1, item: CampaignItem.Repair).accepted, Is.True);
            Assert.That(engine.State.walls[0].health, Is.EqualTo(120));
            Assert.That(CampaignRules.RemainingWalls(engine.State, 0), Is.EqualTo(12));
            Assert.That(engine.State.players[0].wallsLeft, Is.EqualTo(11));
            Ready(engine);
            var shock = Send(engine, CommandKind.UseItem, item: CampaignItem.Shock);
            Assert.That(shock.events.Any(e => e.kind == "skip" && e.player == 0), Is.True);
            Assert.That(engine.State.activePlayer, Is.EqualTo(1));
            Assert.That(MatchEngine.IsValidSnapshot(engine.State), Is.True);
        }

        [Test]
        public void ProfileReloadsConsumptionAndPaysOnlyOnceWhileAllStagesUnlock()
        {
            string path = Path.Combine(Path.GetTempPath(), "EscapeWayCampaign-" + Guid.NewGuid().ToString("N"));
            try
            {
                var store = new CampaignStore(path);
                Assert.That(store.Buy(0), Is.False);
                Assert.That(store.Profile.IsUnlocked(2), Is.False);
                for (int number = 1; number <= 10; number++)
                {
                    var engine = Engine(number, store.Profile.stock);
                    Assert.That(store.Start(engine.State), Is.True);
                    Opening(engine);
                    Ready(engine);
                    if (number == 2)
                    {
                        var pawn = engine.State.players[0];
                        Assert.That(pawn.stock[0], Is.EqualTo(1));
                        Assert.That(Send(engine, CommandKind.PlaceWall, new Cell(1, 1), wall: engine.State.config.campaign.wallKind).accepted, Is.True);
                        Ready(engine);
                        Assert.That(Send(engine, CommandKind.PlaceWall, new Cell(6, 6), wall: engine.State.config.campaign.wallKind).accepted, Is.True);
                        Ready(engine);
                        Assert.That(Send(engine, CommandKind.Bomb, wallId: 2).accepted, Is.True);
                        Assert.That(store.Save(engine.State), Is.True);
                        store = new CampaignStore(path);
                        Assert.That(store.Profile.stock[0], Is.Zero);
                        Assert.That(store.ActiveMatch().players[0].stock[0], Is.Zero);
                        engine = new MatchEngine(store.ActiveMatch(), new FixedDice());
                        Ready(engine);
                        Assert.That(Send(engine, CommandKind.Move, new Cell(4, 7)).accepted, Is.True);
                        Ready(engine);
                    }
                    var goal = number <= 5 ? new Cell(4, 8) : new Cell(4, 4);
                    engine.State.players[1].position = new Cell(5, 8);
                    engine.State.players[0].position = new Cell(goal.x, goal.y - 1);
                    Assert.That(Send(engine, CommandKind.Move, goal).accepted, Is.True);
                    Assert.That(store.Save(engine.State), Is.True);
                    int coins = store.Profile.coins;
                    store = new CampaignStore(path);
                    Assert.That(store.Save(engine.State), Is.True);
                    Assert.That(store.Profile.coins, Is.EqualTo(coins));
                    Assert.That(store.Profile.completed[number - 1], Is.True);
                    Assert.That(store.Profile.lastReward.completedCampaign, Is.EqualTo(number == 10));
                    if (number == 1) Assert.That(store.Buy(0), Is.True);
                }
                Assert.That(store.Profile.coins, Is.EqualTo(295));
                Assert.That(CampaignRules.Tier(199), Is.EqualTo(1));
                Assert.That(CampaignRules.Tier(200), Is.EqualTo(2));
                Assert.That(CampaignRules.Tier(500), Is.EqualTo(3));
                var abandoned = Engine(1);
                Assert.That(store.Start(abandoned.State), Is.True);
                Assert.That(store.Abandon(), Is.True);
                Assert.That(new CampaignStore(path).Profile.coins, Is.EqualTo(295));
            }
            finally { if (Directory.Exists(path)) Directory.Delete(path, true); }
        }

        [Test]
        public void LivePurchaseCommitsProfileAndRunningSnapshotTogether()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            try
            {
                var store = new CampaignStore(path);
                var first = Engine(1);
                Assert.True(store.Start(first.State));
                Opening(first);
                Ready(first);
                first.State.players[0].position = new Cell(3, 7);
                Assert.True(Send(first, CommandKind.Move, new Cell(3, 8)).accepted);
                Assert.True(store.Save(first.State));
                Assert.AreEqual(100, store.Profile.AccountExperience);
                Assert.AreEqual(first.State.scores[0], store.Profile.bestScore);

                var game = Engine(2);
                Assert.True(store.Start(game.State));
                Opening(game);
                Assert.True(store.Save(game.State));
                int sku = (int)CampaignItem.Shield;
                double clock = game.State.players[0].secondsLeft;
                var stale = MatchSnapshots.Copy(game.State);
                Assert.False(store.Buy(-1, game.State));
                Assert.False(store.Buy(CampaignRules.StockSize, game.State));
                Assert.False(store.Buy(sku, first.State));
                Assert.True(store.Buy(sku, game.State));
                Assert.False(store.Buy(sku, stale));
                Assert.AreEqual(clock, game.State.players[0].secondsLeft);
                Assert.AreEqual(1, game.State.players[0].stock[sku]);
                var reloaded = new CampaignStore(path);
                Assert.AreEqual(30 - CampaignRules.Price(sku), reloaded.Profile.coins);
                Assert.AreEqual(1, reloaded.ActiveMatch().players[0].stock[sku]);
                Assert.False(reloaded.Buy((int)CampaignItem.Shock, game.State));
                Ready(game);
                Assert.True(Send(game, CommandKind.UseItem, item: CampaignItem.Shield).accepted);
                Assert.True(reloaded.Save(game.State));
                Assert.AreEqual(0, new CampaignStore(path).Profile.stock[sku]);
                Assert.True(reloaded.Buy(0));
                var resumed = new CampaignStore(path);
                Assert.AreEqual(1, resumed.Profile.stock[0]);
                Assert.AreEqual(1, resumed.ActiveMatch().players[0].stock[0]);
            }
            finally { if (Directory.Exists(path)) Directory.Delete(path, true); }
        }

        [Test]
        public void ShieldBlocksShockAndPortalCanReachTheGoal()
        {
            var stock = new int[CampaignRules.StockSize];
            stock[(int)CampaignItem.Shield] = 1;
            stock[(int)CampaignItem.Shock] = 1;
            stock[(int)CampaignItem.Portal] = 1;
            var engine = Engine(6, stock);
            Opening(engine);
            Ready(engine);
            Assert.That(Send(engine, CommandKind.UseItem, item: CampaignItem.Shield).accepted, Is.True);
            Ready(engine);
            Assert.That(Send(engine, CommandKind.UseItem, item: CampaignItem.Shock).accepted, Is.False);
            Assert.That(engine.State.players[1].stock[(int)CampaignItem.Shock], Is.EqualTo(1));
            Assert.That(Send(engine, CommandKind.Move, new Cell(4, 7)).accepted, Is.True);
            Ready(engine);
            engine.State.players[0].position = new Cell(4, 2);
            Assert.That(Send(engine, CommandKind.UseItem, new Cell(4, 4), item: CampaignItem.Portal).accepted, Is.True);
            Assert.That(engine.State.winner, Is.EqualTo(0));
        }

        [Test]
        public void FinalDestroyedWallEndsTheMatch()
        {
            var stock = new int[CampaignRules.StockSize];
            stock[0] = 1;
            var engine = Engine(1, stock);
            Opening(engine);
            Ready(engine);
            var enemy = engine.State.players[1];
            enemy.wallsLeft = 0;
            enemy.wallInventory[0] = 0;
            for (int id = 1; id <= 12; id++)
                engine.State.walls.Add(new WallState { id = id, owner = 1, x = 1, y = 6, health = id == 12 ? 30 : 0 });
            Assert.That(Send(engine, CommandKind.Bomb, wallId: 12).accepted, Is.True);
            Assert.That(engine.State.finishReason, Is.EqualTo("walls"));
            Assert.That(engine.State.winner, Is.EqualTo(0));
            Assert.That(CampaignRules.RemainingWalls(engine.State, 1), Is.Zero);
            Assert.That(MatchEngine.IsValidSnapshot(engine.State), Is.True);
        }

        [Test]
        public void ACompletedLossPaysTheSelectedCharacterWithoutUnlockingAStage()
        {
            string path = Path.Combine(Path.GetTempPath(), "EscapeWayCampaign-" + Guid.NewGuid().ToString("N"));
            try
            {
                var engine = Engine(1);
                var store = new CampaignStore(path);
                Assert.That(store.Start(engine.State), Is.True);
                Opening(engine);
                Assert.That(Send(engine, CommandKind.Ready).accepted, Is.True);
                Assert.That(engine.AdvanceClock(120), Is.True);
                Assert.That(store.Save(engine.State), Is.True);
                var reloaded = new CampaignStore(path).Profile;
                Assert.That(reloaded.coins, Is.EqualTo(10));
                Assert.That(reloaded.experience[0], Is.EqualTo(40));
                Assert.That(reloaded.IsUnlocked(2), Is.False);
            }
            finally { if (Directory.Exists(path)) Directory.Delete(path, true); }
        }

        [Test]
        public void BotCommandsAreLegalInEveryCampaignArena()
        {
            for (int number = 1; number <= 10; number++)
            {
                var engine = Engine(number);
                Opening(engine);
                Ready(engine);
                var humanMove = CampaignRules.LegalMoves(engine.State).First();
                Assert.That(Send(engine, CommandKind.Move, humanMove).accepted, Is.True);
                Ready(engine);
                var state = engine.State;
                Assert.That(state.activePlayer, Is.EqualTo(1));
                var decision = new OfflineBot().Decide(MatchSnapshots.Copy(state), 50, CancellationToken.None);
                Assert.That(decision.command, Is.Not.Null);
                Assert.That(decision.command.kind, Is.Not.EqualTo(CommandKind.Roll));
                if (decision.command.kind == CommandKind.Move)
                {
                    var from = state.players[1].position;
                    var target = decision.command.target;
                    Assert.That(Math.Abs(from.x - target.x) + Math.Abs(from.y - target.y), Is.EqualTo(1));
                }
                decision.command.id = state.lastCommandId + 1;
                decision.command.turn = state.turn;
                decision.command.player = state.activePlayer;
                Assert.That(engine.Execute(decision.command).accepted, Is.True, $"Stage {number}");
            }
        }
    }
}
