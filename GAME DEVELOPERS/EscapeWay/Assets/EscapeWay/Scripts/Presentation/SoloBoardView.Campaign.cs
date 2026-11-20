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
                    TileAccent(new Cell(4, 4), "CenterGoal", new Color(1f, .65f, .1f), .94f);
                }

                var ring = pawns[0].transform.Find("PlayerIdentityRing")?.GetComponent<LineRenderer>();
                if (ring != null && state.config.campaignTier > 1)
                {
                    ring.widthMultiplier = state.config.campaignTier == 3 ? .075f : .05f;
                    if (state.config.campaignTier == 3) ring.sharedMaterial = catalog.gold;
                }
            }

            if (terrainTurn == state.turn) return;
            terrainTurn = state.turn;
            foreach (var marker in terrainMarkers) Destroy(marker);
            terrainMarkers.Clear();
            var stage = state.config.campaign;
            foreach (var tile in CampaignRules.BlockedTiles(state))
                terrainMarkers.Add(TileAccent(tile, "BlockedTile", stage.environment == CampaignEnvironment.Volcano
                    ? new Color(1, .19f, .06f) : stage.environment == CampaignEnvironment.Ice
                        ? new Color(.25f, .67f, 1) : new Color(.42f, .42f, .42f), .88f));

            if (stage.environment == CampaignEnvironment.Shadow)
            {
                terrainMarkers.Add(TileAccent(CampaignRules.PortalEntrance(state), "PortalEntrance", new Color(.75f, .14f, 1), .78f));
                terrainMarkers.Add(TileAccent(CampaignRules.PortalExit(state), "PortalExit", new Color(.1f, .8f, 1), .66f));
            }
            else if (stage.environment == CampaignEnvironment.Neon)
                foreach (var tile in stage.tiles)
                    terrainMarkers.Add(TileAccent(tile, "ElectricTrap", new Color(1, .27f, .04f), .70f));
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
            Mark(Position(target), legal);
            if (teleport.HasValue) Mark(Position(teleport.Value));
        }
    }
}
