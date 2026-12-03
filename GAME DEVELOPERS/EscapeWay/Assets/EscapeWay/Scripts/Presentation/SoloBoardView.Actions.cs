using System.Collections;
using EscapeWay.Application;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using UnityEngine;

namespace EscapeWay.Presentation
{
    public sealed partial class SoloBoardView
    {
        private IEnumerator Passage(MatchEvent action)
        {
            var pawn = pawns[action.player];
            var from = pawn.transform.position;
            var to = Position(action.path[0]);
            var departure = PortalRings("PortalDeparture", from, catalog.gold);
            var arrival = PortalRings("PortalArrival", to, catalog.cyan);
            var actor = pawn.model.transform;
            var scale = actor.localScale;
            BeginPawnAction(action.player);
            cameraRig?.FocusAction(Vector3.Lerp(from, to, .4f), .38f);
            GameAudio.Instance?.Play("repair");
            yield return Wait(.53f, t =>
            {
                float entering = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.08f, .43f, t));
                float exiting = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.50f, .90f, t));
                SamplePawnAction(action.player, "Interact", t, t * .53f);
                bool arrived = t >= .48f;
                actor.localScale = scale * Mathf.Lerp(.025f, 1, arrived ? exiting : 1 - entering);
                pawn.transform.position = arrived ? to : from;
                if (arrived && action.player == 0) cameraRig?.FollowHuman(to);
                if (arrived) pawn.ShiftWeight(.13f * Mathf.Sin(Mathf.PI * exiting));
                AnimatePortal(departure, t, 0);
                AnimatePortal(arrival, t, .19f);
            });
            actor.localScale = scale;
            pawn.transform.position = to;
            EndPawnAction(action.player);
            Destroy(departure.gameObject);
            Destroy(arrival.gameObject);
        }

        private Transform PortalRings(string name, Vector3 position, Material material)
        {
            var root = new GameObject(name).transform;
            root.SetParent(transform, false);
            root.position = position;
            for (int i = 0; i < 3; i++)
            {
                var ring = Outline("PortalRing", position + Vector3.up * (.048f + i * .12f), 32,
                    .41f - i * .065f, .045f, material);
                ring.transform.SetParent(root, true);
                ring.transform.localRotation = Quaternion.Euler(i == 2 ? 18 : 0, 0, i == 1 ? 8 : 0);
            }
            return root;
        }

        private static void AnimatePortal(Transform root, float time, float start)
        {
            float t = Mathf.InverseLerp(start, 1, time);
            float pulse = Mathf.Sin(t * Mathf.PI);
            root.localScale = Vector3.one * Mathf.Lerp(.44f, 1.65f, pulse);
            for (int i = 0; i < root.childCount; i++)
            {
                var ring = root.GetChild(i);
                ring.localRotation = Quaternion.Euler(i * 12f + t * 43, t * 190 + i * 7, -i * 13);
                ring.GetComponent<LineRenderer>().widthMultiplier = pulse * (.058f - i * .008f);
            }
        }

        private IEnumerator RaiseWall(MatchEvent action, MatchState state)
        {
            var wall = state.walls.Find(w => w.id == action.wallId);
            var pawn = pawns[action.player];
            var facing = pawn.transform.rotation;
            var anchor = Anchor(wall);
            var direction = anchor - pawn.transform.position;
            bool repair = action.item == CampaignItem.Repair;
            BeginPawnAction(action.player);
            cameraRig?.FocusAction(anchor, .43f);
            GameAudio.Instance?.Play(repair ? "repair" : "wall");
            yield return Wait(.21f, t =>
            {
                Turn(pawn, facing, direction, t * .21f);
                SamplePawnAction(action.player, "Interact", t * .7f, t * .21f);
            });

            var view = EnsureWall(state, wall);
            StartCoroutine(Echo(repair ? "MendingEnergy" : "WallContact", anchor, .42f, repair ? catalog.cyan : catalog.gold));
            yield return Wait(repair ? .36f : .22f, t =>
            {
                SamplePawnAction(action.player, "Interact", .7f + .3f * t, .21f + .22f * t);
                if (repair)
                {
                    if (action.healthBefore == 0)
                    {
                        if (t < 1) view.SampleDestruction((1 - t) * .68f);
                        else view.RestoreIntact();
                    }
                    float hp = Mathf.Lerp(action.healthBefore, action.healthAfter, t);
                    view.SetDamage(hp / InitialHealth(state, wall), Mathf.RoundToInt(hp));
                }
                else view.SamplePlacement(t);
            });
            EndPawnAction(action.player);
        }

        private IEnumerator CastShield(MatchEvent action, MatchState state)
        {
            SyncCampaignDefense(state);
            var point = action.wallId < 0 ? pawns[action.player].transform.position :
                Anchor(state.walls.Find(w => w.id == action.wallId));
            GameAudio.Instance?.Play("repair");
            yield return Echo("ShieldPulse", point, .36f, catalog.cyan);
        }

        private IEnumerator ElectricStrike(MatchEvent action)
        {
            int player = action.player;
            var pawn = pawns[player];
            var center = pawn.transform.position;
            bool trap = action.kind == "trap";
            var from = trap ? center + Vector3.up * .01f : pawns[1 - player].ThrowOrigin();
            var target = center + Vector3.up * .69f;
            var bolt = new GameObject(trap ? "TrapArc" : "ShockArc").AddComponent<LineRenderer>();
            bolt.transform.SetParent(transform, false);
            bolt.sharedMaterial = trap ? catalog.gold : catalog.cyan;
            bolt.useWorldSpace = true;
            bolt.positionCount = 13;
            BeginPawnAction(player);
            GameAudio.Instance?.Play("error");
            StartCoroutine(Echo(trap ? "TrapEnergy" : "ShockEnergy", center, .4f, bolt.sharedMaterial));
            yield return Wait(.38f, t =>
            {
                for (int i = 0; i < bolt.positionCount; i++)
                {
                    float phase = i / (bolt.positionCount - 1f);
                    bolt.SetPosition(i, Vector3.Lerp(from, target, phase) +
                        Vector3.right * Mathf.Sin(i * 4.7f + t * 88f) * .24f * Mathf.Sin(phase * Mathf.PI));
                }
                bolt.widthMultiplier = .068f * (1 - t);
                SamplePawnAction(player, "Lose", t * .39f, t * .38f);
            });
            Destroy(bolt.gameObject);
            EndPawnAction(player);
        }

        private IEnumerator Echo(string name, Vector3 center, float duration, Material material)
        {
            var effect = Outline(name, center + Vector3.up * .075f, 32, .51f, .047f, material);
            var line = effect.GetComponent<LineRenderer>();
            yield return Wait(duration, t =>
            {
                effect.transform.localScale = Vector3.one * Mathf.Lerp(.23f, 1.76f, Mathf.SmoothStep(0, 1, t));
                line.widthMultiplier = .076f * (1 - t);
            });
            Destroy(effect);
        }

        private readonly GameObject[] pawnShields = new GameObject[2];

        private void SyncCampaignDefense(MatchState state)
        {
            for (int i = 0; i < pawns.Length; i++)
            {
                if (!CampaignRules.HasShield(state.players[i], state.turn))
                {
                    if (pawnShields[i] != null) pawnShields[i].SetActive(false);
                    continue;
                }
                if (pawnShields[i] == null)
                {
                    var shield = Outline("PawnShield", pawns[i].transform.position + Vector3.up * .54f, 6, .615f, .065f, catalog.cyan);
                    shield.transform.SetParent(pawns[i].transform, true);
                    shield.transform.localRotation = Quaternion.Euler(82f, 0, 0);
                    pawnShields[i] = shield;
                }
                pawnShields[i].SetActive(true);
            }
        }
    }
}
