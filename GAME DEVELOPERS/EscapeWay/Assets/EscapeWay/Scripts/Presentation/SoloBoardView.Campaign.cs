using System.Collections.Generic;
using EscapeWay.Domain;
using UnityEngine;

namespace EscapeWay.Presentation
{
    public sealed partial class SoloBoardView
    {
        private sealed class TerrainTile
        {
            public Cell Cell;
            public ArenaLight Shape;
            public MeshRenderer Sigil;
            public Transform Obstacle;
            public float Previous, Current, Target;
            public Color Quiet, Active;
        }

        private readonly List<TerrainTile> terrainTiles = new List<TerrainTile>();
        private CampaignStage terrainStage;
        private Transform terrainRoot, portalLink, goalRoot;
        private Transform[] portalStitches;
        private int terrainTurn;
        private float terrainBlend = 1;
        private GoalRule? visibleGoal;

        private static int InitialHealth(MatchState state, WallState wall) =>
            state.config.IsCampaign ? state.config.campaign.wallHealth : WallDefinition.Get(wall.kind).health;

        private void SyncCampaignBoard(MatchState state)
        {
            SyncCampaignDefense(state);
            SyncGoal(state.config.goal);
            var stage = state.config.campaign;
            if (terrainStage != stage)
            {
                ClearTerrainTiles();
                terrainStage = stage;
                BuildTerrainTiles(stage);
            }
            if (terrainTurn == state.turn) return;

            var world = stage.environment;
            Cell entry = world == CampaignEnvironment.Shadow ? CampaignRules.PortalEntrance(state) : default;
            Cell exit = world == CampaignEnvironment.Shadow ? CampaignRules.PortalExit(state) : default;
            bool first = terrainTurn == 0;
            bool changes = false;
            foreach (var tile in terrainTiles)
            {
                bool active;
                if (world == CampaignEnvironment.Shadow)
                    active = tile.Shape == ArenaLight.Entrance ? tile.Cell == entry : tile.Cell == exit;
                else if (world == CampaignEnvironment.Neon)
                    active = CampaignRules.TriggersTrap(state, tile.Cell);
                else
                    active = CampaignRules.IsBlocked(state, tile.Cell);
                tile.Previous = tile.Current;
                changes |= tile.Target != (active ? 1 : 0);
                tile.Target = active ? 1 : 0;
                if (first) ApplyTerrainTile(tile, tile.Target);
            }
            if (!first && changes) terrainBlend = 0;
            terrainTurn = state.turn;
            if (portalLink != null) SetPortalLink(entry, exit);
        }

        private void BuildTerrainTiles(CampaignStage stage)
        {
            terrainRoot = ArenaGroup("CampaignTerrain", transform, Vector3.zero);
            switch (stage.environment)
            {
                case CampaignEnvironment.Forest:
                    foreach (var cell in stage.tiles) BuildObstruction(cell, false);
                    break;
                case CampaignEnvironment.Volcano:
                    foreach (var cell in stage.tiles)
                        TerrainSigil(cell, "LavaTile", ArenaLight.Fissure, .88f,
                            new Color(.32f,.22f,.22f,.55f), new Color(1f,.35f,.078f,.94f));
                    break;
                case CampaignEnvironment.Ice:
                    foreach (var cell in stage.tiles) BuildObstruction(cell, true);
                    foreach (var cell in stage.alternateTiles)
                        if (!System.Array.Exists(stage.tiles, existing=>existing==cell)) BuildObstruction(cell, true);
                    break;
                case CampaignEnvironment.Shadow:
                    foreach (var cell in stage.tiles)
                        TerrainSigil(cell, "PortalEntrance", ArenaLight.Entrance, .88f,
                            Color.clear, new Color(.82f,.47f,1f,.93f));
                    foreach (var cell in stage.alternateTiles)
                        TerrainSigil(cell, "PortalExit", ArenaLight.Relic, .83f,
                            Color.clear, new Color(.26f,.96f,.99f,.91f));
                    portalLink = ArenaGroup("PortalLink", terrainRoot, Vector3.zero);
                    portalStitches = new Transform[7];
                    for (int i = 0; i < portalStitches.Length; i++)
                        portalStitches[i] = ProjectArenaLight(portalLink, "Portal route inlay", Vector3.zero,
                            Vector2.one * .21f, ArenaLight.Relic, new Color(.55f,.80f,.99f,.52f)).transform;
                    break;
                case CampaignEnvironment.Neon:
                    foreach (var cell in stage.tiles)
                        TerrainSigil(cell, "ElectricTrap", ArenaLight.Circuit, .89f,
                            new Color(.51f,.35f,.80f,.39f), new Color(1f,.51f,.22f,.96f));
                    break;
            }
        }

        private TerrainTile TerrainSigil(Cell cell, string name, ArenaLight shape, float size, Color quiet, Color active)
        {
            var tile = new TerrainTile
            {
                Cell = cell, Shape = shape, Quiet = quiet, Active = active,
                Sigil = ProjectArenaLight(terrainRoot, name, Position(cell) + Vector3.up * .016f,
                    Vector2.one * size, shape, quiet)
            };
            terrainTiles.Add(tile);
            return tile;
        }

        private void BuildObstruction(Cell cell, bool ice)
        {
            var tile = TerrainSigil(cell, "BlockedTile", ArenaLight.Obstruction, .90f, Color.clear,
                ice ? new Color(.25f,.76f,.99f,.87f) : new Color(.32f,.54f,.41f,.84f));
            var group = ArenaGroup(ice ? "IceBlock" : "ForestBlock", terrainRoot, Position(cell));
            for (int i = 0; i < 3; i++)
            {
                var point = new Vector3(.21f * (i - 1), .018f, (i % 2 - .5f) * .19f);
                var scale = ice ? new Vector3(.26f,.29f + .065f * i,.22f) : new Vector3(.31f,.19f + .035f * i,.30f);
                ArenaShard(group, ice ? "IceSpire" : "StoneBlock", point, scale, i * 51, ice);
            }
            tile.Obstacle = group;
        }

        private void SetPortalLink(Cell entry, Cell exit)
        {
            var from = Position(entry);
            var to = Position(exit);
            for (int i = 0; i < portalStitches.Length; i++)
                portalStitches[i].localPosition = Vector3.Lerp(from,to,(i+1f)/(portalStitches.Length+1)) + Vector3.up * .013f;
        }

        private void SampleTerrainTransition(float seconds)
        {
            if (terrainBlend >= 1) return;
            terrainBlend = Mathf.Min(1, terrainBlend + seconds / .23f);
            float blend = Mathf.SmoothStep(0,1,terrainBlend);
            foreach (var tile in terrainTiles)
                if (tile.Current != tile.Target) ApplyTerrainTile(tile, Mathf.Lerp(tile.Previous,tile.Target,blend));
        }

        private void ApplyTerrainTile(TerrainTile tile, float strength)
        {
            tile.Current = strength;
            var tint = Color.Lerp(tile.Quiet,tile.Active,strength);
            bool luminous = tint.a > .01f;
            if (tile.Sigil.gameObject.activeSelf != luminous) tile.Sigil.gameObject.SetActive(luminous);
            if (luminous) SetArenaLight(tile.Sigil,tint,tile.Shape,strength);
            if (tile.Obstacle == null) return;
            bool visible = strength > .02f;
            if (tile.Obstacle.gameObject.activeSelf != visible) tile.Obstacle.gameObject.SetActive(visible);
            if (visible) tile.Obstacle.localScale = new Vector3(.75f + .25f * strength,strength,.75f + .25f * strength);
        }

        private void SyncGoal(GoalRule goal)
        {
            if (visibleGoal == goal) return;
            visibleGoal = goal;
            bool center = goal == GoalRule.Center;
            foreach (Transform child in transform)
                if (child.name == "HumanGoal" || child.name == "RobotGoal") child.gameObject.SetActive(!center);
            if (center && goalRoot == null)
            {
                goalRoot = ArenaGroup("CenterGoal", transform, Position(new Cell(4,4)));
                ProjectArenaLight(goalRoot, "CenterGoalCore", Vector3.up * .018f, Vector2.one * .95f,
                    ArenaLight.Goal, new Color(1f, .84f, .37f, .99f));
            }
            if (goalRoot != null) goalRoot.gameObject.SetActive(center);
        }

        private void ClearTerrainTiles()
        {
            DisposeArenaObject(terrainRoot?.gameObject);
            terrainRoot = portalLink = null;
            portalStitches = null;
            terrainTiles.Clear();
            terrainStage = null;
            terrainTurn = 0;
            terrainBlend = 1;
        }

        private void ClearTerrainPresentation()
        {
            ClearTerrainTiles();
            DisposeArenaObject(goalRoot?.gameObject);
            goalRoot = null;
            visibleGoal = null;
        }

        public void PreviewCampaignMove(Cell target, bool legal, Cell? teleport) =>
            PreviewCampaignMove(pawns[0] != null ? new Cell(Mathf.RoundToInt(pawns[0].transform.position.x + 4),
                Mathf.RoundToInt(pawns[0].transform.position.z + 4)) : target, target, legal, teleport);

        public void PreviewCampaignMove(Cell from, Cell target, bool legal, Cell? teleport)
        {
            ClearPreview();
            if (target.IsValid) Mark(Position(target), legal);
            if (legal && target.IsValid) MarkMoveDirection(from,target);
            if (teleport.HasValue) MarkEffect(Position(teleport.Value), true, true);
        }
    }
}
