using System.Collections.Generic;
using EscapeWay.Domain;
using UnityEngine;

namespace EscapeWay.Presentation
{
    public sealed partial class SoloBoardView
    {
        private readonly List<GameObject> terrainMarkers = new List<GameObject>();
        private int terrainTurn;
        private bool campaignGoalDrawn;

        private static int InitialHealth(MatchState state, WallState wall) =>
            state.config.IsCampaign ? state.config.campaign.wallHealth : WallDefinition.Get(wall.kind).health;

        private void SyncCampaignBoard(MatchState state)
        {
            SyncCampaignDefense(state);
            if (!campaignGoalDrawn)
            {
                campaignGoalDrawn = true;
                if (state.config.goal == GoalRule.Center)
                {
                    foreach (Transform child in transform)
                        if (child.name == "HumanGoal" || child.name == "RobotGoal") child.gameObject.SetActive(false);
                    var center = Position(new Cell(4, 4));
                    Outline("CenterGoal", center + Vector3.up * .045f, 24, .38f, .085f, catalog.gold);
                    Outline("CenterGoalCore", center + Vector3.up * .05f, 4, .22f, .08f, catalog.cyan);
                }
            }

            if (terrainTurn == state.turn) return;
            terrainTurn = state.turn;
            foreach (var marker in terrainMarkers) { marker.SetActive(false); Destroy(marker); }
            terrainMarkers.Clear();
            var stage = state.config.campaign;
            foreach (var tile in CampaignRules.BlockedTiles(state))
                DrawBlock(tile, stage.environment);

            if (stage.environment == CampaignEnvironment.Volcano)
            {
                foreach (var tile in stage.tiles)
                    if (!CampaignRules.IsBlocked(state, tile))
                        terrainMarkers.Add(TileAccent(tile, "CooledLava", new Color(.38f, .19f, .13f), .30f));
            }
            else if (stage.environment == CampaignEnvironment.Shadow)
            {
                var entry = Position(CampaignRules.PortalEntrance(state)) + Vector3.up * .036f;
                var exit = Position(CampaignRules.PortalExit(state)) + Vector3.up * .025f;
                var gate = Outline("PortalEntrance", entry, 6, .31f, .065f, catalog.cyan);
                gate.GetComponent<LineRenderer>().SetPropertyBlock(ColorBlock(new Color(.65f, .21f, 1)));
                terrainMarkers.Add(gate);
                terrainMarkers.Add(Outline("PortalExit", exit, 24, .26f, .09f, catalog.cyan));
                terrainMarkers.Add(Outline("PortalExitCore", exit, 4, .105f, .05f, catalog.cyan));
                for (int mark = 1; mark < 8; mark++)
                {
                    var point = Vector3.Lerp(entry, exit, mark / 8f) + Vector3.up * .009f;
                    terrainMarkers.Add(Outline("PortalLink", point, 4, .036f, .021f, catalog.cyan));
                }
            }
            else if (stage.environment == CampaignEnvironment.Neon)
                foreach (var tile in stage.tiles)
                {
                    bool triggers = CampaignRules.TriggersTrap(state, tile);
                    var glow = triggers ? new Color(1f, .33f, .13f) : new Color(.61f, .36f, .79f);
                    var shape = Outline("ElectricTrap", Position(tile) + Vector3.up * .035f, 4, .243f,
                        triggers ? .069f : .039f, catalog.gold);
                    shape.GetComponent<LineRenderer>().SetPropertyBlock(ColorBlock(glow));
                    terrainMarkers.Add(shape);
                    terrainMarkers.Add(TileAccent(tile, "TrapCore", glow * .51f, .15f));
                }
        }

        private void DrawBlock(Cell tile, CampaignEnvironment environment)
        {
            var color = environment == CampaignEnvironment.Ice ? new Color(.29f, .77f, 1) :
                environment == CampaignEnvironment.Volcano ? new Color(1, .26f, .084f) : new Color(.39f, .44f, .42f);
            var fill = TileAccent(tile, "BlockedTile", color * .67f, .83f);
            terrainMarkers.Add(fill);
            var edge = Outline("TerrainEdge", Position(tile) + Vector3.up * .024f, 4, .59f, .047f,
                environment == CampaignEnvironment.Volcano ? catalog.gold : catalog.cyan, Mathf.PI / 4);
            edge.GetComponent<LineRenderer>().SetPropertyBlock(ColorBlock(color));
            terrainMarkers.Add(edge);
            if (environment == CampaignEnvironment.Volcano) return;
            for (int stone = 0; stone < 3; stone++)
            {
                bool ice = environment == CampaignEnvironment.Ice;
                var point = Position(tile) + new Vector3(.21f * (stone - 1), ice ? .15f : .079f, .16f * (stone % 2 - .5f));
                var shard = BoardView.Cube(transform, ice ? "IceSpire" : "StoneBlock", point,
                    ice ? new Vector3(.18f, .36f - stone * .07f, .16f) :
                        new Vector3(.28f, .20f + (stone % 2) * .06f, .32f), catalog.cyan);
                shard.transform.localRotation = Quaternion.Euler(ice ? 22 : 14, stone * 44, -15 + stone * 17);
                shard.GetComponent<Renderer>().SetPropertyBlock(ColorBlock(color));
                terrainMarkers.Add(shard);
            }
        }

        private GameObject TileAccent(Cell tile, string label, Color color, float size)
        {
            var marker = BoardView.Cube(transform, label, Position(tile) - Vector3.up * .008f,
                new Vector3(size, .015f, size), catalog.cyan);
            marker.GetComponent<Renderer>().SetPropertyBlock(ColorBlock(color));
            return marker;
        }

        private static MaterialPropertyBlock ColorBlock(Color color)
        {
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_Color", color);
            properties.SetColor("_EmissionColor", color * .46f);
            return properties;
        }

        public void PreviewCampaignMove(Cell target, bool legal, Cell? teleport)
        {
            ClearPreview();
            if (target.IsValid) Mark(Position(target), legal);
            if (teleport.HasValue) MarkEffect(Position(teleport.Value), true, true);
        }
    }
}
