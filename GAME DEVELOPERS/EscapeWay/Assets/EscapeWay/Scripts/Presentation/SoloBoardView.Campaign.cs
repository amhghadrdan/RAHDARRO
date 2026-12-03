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
                terrainMarkers.Add(TileAccent(tile, "BlockedTile", stage.environment == CampaignEnvironment.Volcano
                    ? new Color(1, .19f, .06f) : stage.environment == CampaignEnvironment.Ice
                        ? new Color(.25f, .67f, 1) : new Color(.42f, .42f, .42f), .88f));

            if (stage.environment == CampaignEnvironment.Shadow)
            {
                terrainMarkers.Add(TileAccent(CampaignRules.PortalEntrance(state), "PortalEntrance", new Color(.75f, .14f, 1), .48f));
                var exit = Position(CampaignRules.PortalExit(state)) + Vector3.up * .025f;
                terrainMarkers.Add(Outline("PortalExit", exit, 24, .26f, .09f, catalog.cyan));
                terrainMarkers.Add(Outline("PortalExitCore", exit, 4, .105f, .05f, catalog.cyan));
            }
            else if (stage.environment == CampaignEnvironment.Neon)
                foreach (var tile in stage.tiles)
                    terrainMarkers.Add(TileAccent(tile, "ElectricTrap", new Color(1, .27f, .04f), .46f));
        }

        private GameObject TileAccent(Cell tile, string label, Color color, float size)
        {
            var marker = BoardView.Cube(transform, label, Position(tile) - Vector3.up * .008f,
                new Vector3(size, .015f, size), catalog.cyan);
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_Color", color);
            properties.SetColor("_EmissionColor", color * .75f);
            marker.GetComponent<Renderer>().SetPropertyBlock(properties);
            return marker;
        }

        public void PreviewCampaignMove(Cell target, bool legal, Cell? teleport)
        {
            ClearPreview();
            if (target.IsValid) Mark(Position(target), legal);
            if (teleport.HasValue) MarkEffect(Position(teleport.Value), true, true);
        }
    }
}
