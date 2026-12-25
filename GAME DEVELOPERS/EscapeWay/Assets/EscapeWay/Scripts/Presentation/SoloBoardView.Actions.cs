using System;
using System.Collections;
using System.Collections.Generic;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using UnityEngine;

namespace EscapeWay.Presentation
{
    public sealed partial class SoloBoardView
    {
        private readonly HashSet<GameObject> actionEffects = new HashSet<GameObject>();
        private readonly MeshRenderer[] pawnShields = new MeshRenderer[2];
        private readonly float[] shieldRelease = new float[2];
        private static readonly Color PortalCyan = new Color(.21f, .92f, 1f);
        private static readonly Color PortalViolet = new Color(.55f, .23f, 1f);
        private static readonly Color RepairGreen = new Color(.48f, 1f, .66f);
        private const float PortalDuration = .48f;

        private IEnumerator Passage(MatchEvent action)
        {
            var pawn = pawns[action.player];
            var from = pawn.transform.position;
            var to = Position(action.path[0]);
            var departure = new PassageGate(NewActionEffect("PortalDeparture", from), catalog.gold);
            var arrival = new PassageGate(NewActionEffect("PortalArrival", to), catalog.cyan);
            var linkRoot = NewActionEffect("PortalTransitLink", from);
            var link = MatchActionVfx.Line(linkRoot.transform, "Shared energy", catalog.cyan, 9);
            var actor = pawn.model;
            BeginPawnAction(action.player);
            cameraRig?.FocusAction(Vector3.Lerp(from, to, .6f), .38f);
            GameAudio.Instance?.Play("portal-in");
            bool playedArrival = false;
            yield return Wait(PortalDuration, t =>
            {
                var b = t < .47f ? from : to;
                pawn.transform.position = b;
                SamplePawnAction(action.player, "Interact", t, t * PortalDuration);
                actor.SetActive(t <= .38f || t >= .54f);
                float drop = Mathf.InverseLerp(.54f, .75f, t);
                float settle = Mathf.InverseLerp(.75f, 1, t);
                if (t <= .38f) pawn.ShiftWeight(-.12f * Mathf.InverseLerp(.18f, .38f, t));
                if (t >= .54f) pawn.ShiftWeight(.18f * (1 - drop) - .055f * Mathf.Sin(settle * Mathf.PI));
                if (t >= .47f && !playedArrival)
                {
                    playedArrival = true;
                    GameAudio.Instance?.Play("portal-out");
                    if (action.player == 0) cameraRig?.TrackHuman(to);
                }

                departure.Sample(boardCamera, Mathf.InverseLerp(0, .87f, t), false);
                arrival.Sample(boardCamera, Mathf.InverseLerp(.12f, 1, t), true);
                float transit = Mathf.InverseLerp(.28f, .7f, t);
                link.widthMultiplier = Mathf.Sin(transit * Mathf.PI) * .045f;
                for (int i = 0; i < link.positionCount; i++)
                {
                    float travel = Mathf.Clamp01(transit * 1.36f - .36f + .36f * i / (link.positionCount - 1));
                    link.SetPosition(i, (to - from) * travel + Vector3.up * (.09f + .24f * Mathf.Sin(travel * Mathf.PI)));
                }
            });
            actor.SetActive(true);
            pawn.transform.position = to;
            EndPawnAction(action.player);
            ReleaseActionEffect(departure.Root);
            ReleaseActionEffect(arrival.Root);
            ReleaseActionEffect(linkRoot);
        }

        private sealed class PassageGate
        {
            public readonly GameObject Root;
            private readonly MeshRenderer face, footing;
            private readonly Transform[] splinters = new Transform[7];

            public PassageGate(GameObject root, Material material)
            {
                Root = root;
                face = MatchActionVfx.Plate(root.transform, "Spiral aperture");
                face.transform.localPosition = Vector3.up * .5f;
                footing = MatchActionVfx.Plate(root.transform, "Carved ground seal");
                footing.transform.localPosition = Vector3.up * .045f;
                footing.transform.localRotation = Quaternion.Euler(90, 0, 0);
                for (int i = 0; i < splinters.Length; i++)
                    splinters[i] = MatchActionVfx.Shard(root.transform, "Energy splinter", material).transform;
            }

            public void Sample(Camera view, float t, bool exit)
            {
                float envelope = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .21f, t)) *
                    (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.64f, 1, t)));
                var rotation = Quaternion.Slerp(Quaternion.Euler(90, 0, 0), view.transform.rotation, .8f);
                face.transform.rotation = rotation;
                face.transform.localScale = new Vector3(.43f, .61f, 1) * Mathf.Lerp(.32f, 1.05f, envelope);
                footing.transform.localScale = Vector3.one * Mathf.Lerp(.21f, .63f, envelope);
                var color = exit ? PortalCyan : PortalViolet;
                color.a = envelope;
                MatchActionVfx.Paint(face, color, exit ? PortalViolet : PortalCyan, exit ? -t : t, 0);
                MatchActionVfx.Paint(footing, color, color, t, 1);
                for (int i = 0; i < splinters.Length; i++)
                {
                    float angle = i * 2.39996f + t * (exit ? -5 : 5);
                    float radius = Mathf.Lerp(.49f, .28f, exit ? 1 - t : t);
                    splinters[i].localPosition = new Vector3(Mathf.Cos(angle) * radius,
                        .14f + Mathf.Repeat(i * .139f + t * (exit ? .85f : 1.15f), 1) * .83f,
                        Mathf.Sin(angle) * radius);
                    splinters[i].localRotation = Quaternion.Euler(t * 85, angle * Mathf.Rad2Deg, 23);
                    splinters[i].localScale = new Vector3(.037f, .125f, .037f) * envelope;
                }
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
            const float anticipation = .13f;
            yield return Wait(anticipation, t =>
            {
                Turn(pawn, facing, direction, t * anticipation);
                SamplePawnAction(action.player, "Interact", t * .45f, t * anticipation);
            });

            var view = EnsureWall(state, wall);
            string cue = repair ? "repair" : WallCue(wall.kind, arenaWorld);
            GameAudio.Instance?.Play(cue);
            const float install = .23f;
            const float mend = .29f;
            float duration = repair ? mend : install;
            var effectRoot = NewActionEffect(repair ? "MendingEnergy" : "WallContact", anchor);
            effectRoot.transform.rotation = view.transform.rotation;
            var seal = MatchActionVfx.Plate(effectRoot.transform, "Assembly wave");
            seal.transform.localPosition = Vector3.up * .045f;
            seal.transform.localRotation = Quaternion.Euler(90, 0, 0);
            var fragments = new Transform[7];
            var dust = repair ? RepairGreen :
                WallPresentationV4.SurfaceColor(arenaWorld);
            for (int i = 0; i < fragments.Length; i++)
            {
                var particle = MatchActionVfx.Shard(effectRoot.transform, repair ? "Returning fragment" : "Contact chips", catalog.gold);
                MatchActionVfx.Paint(particle, dust);
                fragments[i] = particle.transform;
            }
            yield return Wait(duration, t =>
            {
                SamplePawnAction(action.player, "Interact", .45f + .55f * t, anticipation + duration * t);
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

                var color = dust;
                color.a = Mathf.Sin(t * Mathf.PI) * (repair ? .85f : .52f);
                seal.transform.localScale = new Vector3(.97f, .38f, 1) * Mathf.Lerp(.32f, 1.18f, t);
                MatchActionVfx.Paint(seal, color, color, t, 1);
                float spread = repair ? 1 - t : t;
                for (int i = 0; i < fragments.Length; i++)
                {
                    float angle = i * 2.39996f;
                    fragments[i].localPosition = new Vector3(Mathf.Cos(angle) * (.25f + spread * .68f),
                        .055f + Mathf.Sin(t * Mathf.PI) * (.09f + i * .058f), Mathf.Sin(angle) * spread * .40f);
                    fragments[i].localRotation = Quaternion.Euler(i * 35 + 180 * t, i * 63, i * 19);
                    fragments[i].localScale = Vector3.one * (.055f + (i % 3) * .012f) * Mathf.Sin(t * Mathf.PI);
                }
            });
            ReleaseActionEffect(effectRoot);
            EndPawnAction(action.player);
        }

        private static string WallCue(WallKind kind, CampaignEnvironment world)
        {
            if (world == CampaignEnvironment.Ice || kind == WallKind.Magic || kind == WallKind.Diamond)
                return "wall-glass";
            if (kind == WallKind.Iron || world == CampaignEnvironment.Neon) return "wall-metal";
            return world == CampaignEnvironment.Forest ? "wall-wood" : "wall-stone";
        }

        private IEnumerator PlayBomb(MatchEvent action, IReadOnlyList<MatchEvent> hits)
        {
            var pawn = pawns[action.player];
            var to = WallAimPoint(action.wallId);
            var facing = pawn.transform.rotation;
            var direction = to - pawn.transform.position;
            BeginPawnAction(action.player);
            cameraRig?.FocusAction(to, .55f);
            yield return Wait(MatchPacing.ThrowWindup, t =>
            {
                Turn(pawn, facing, direction, t * MatchPacing.ThrowWindup);
                SamplePawnAction(action.player, "Throw", t * .4f, t * MatchPacing.ThrowWindup);
            });
            var bombRoot = NewActionEffect("BombFlight", pawn.ThrowOrigin());
            var bomb = Instantiate(catalog.bombs[(int)action.bombKind], transform);
            bomb.name = "FlyingBomb";
            bomb.transform.localScale = Vector3.one * .96f;
            actionEffects.Add(bomb);
            var trail = MatchActionVfx.Line(bombRoot.transform, "Fuse trail", catalog.gold, 6);
            var color = ImpactPresentationV4.BlastColor(action.bombKind);
            MatchActionVfx.Paint(trail, color);
            trail.numCapVertices = 4;
            trail.widthCurve = AnimationCurve.EaseInOut(0, 1, 1, 0);
            var spark = MatchActionVfx.Plate(bombRoot.transform, "Fuse glow");
            spark.transform.rotation = boardCamera.transform.rotation;
            MatchActionVfx.Paint(spark, color, Color.white, 0, 0);
            var from = bombRoot.transform.position;
            GameAudio.Instance?.Play("bomb-flight");
            yield return Wait(MatchPacing.BombFlight, t =>
            {
                SamplePawnAction(action.player, "Throw", .4f + .6f * t, MatchPacing.ThrowWindup + t * MatchPacing.BombFlight);
                bomb.transform.position = BombPosition(from, to, t);
                bomb.transform.rotation = Quaternion.Euler(t * 330, 20 + t * 80, t * 150);
                spark.transform.position = bomb.transform.position + boardCamera.transform.up * .19f;
                spark.transform.localScale = Vector3.one * (.13f + .035f * Mathf.Sin(t * 40));
                trail.widthMultiplier = .083f * Mathf.Sin(t * Mathf.PI);
                for (int i = 0; i < trail.positionCount; i++)
                    trail.SetPosition(i, BombPosition(from, to, Mathf.Max(0, t - (trail.positionCount - 1 - i) * .028f)) - from);
            });
            ReleaseActionEffect(bomb);
            ReleaseActionEffect(bombRoot);
            EndPawnAction(action.player);

            var impactRoot = NewActionEffect("BombImpact_" + action.bombKind, to);
            var impact = impactRoot.AddComponent<ImpactPresentationV4>();
            impact.Build(catalog);
            impact.SetStyle(action.bombKind);
            impact.SetDirection(to - from);
            if (hits != null)
            {
                var targets = new List<Vector3>(hits.Count);
                foreach (var hit in hits)
                    if (hit.damage > 0 && walls.TryGetValue(hit.wallId, out var damaged))
                        targets.Add(damaged.transform.position);
                impact.SetImpacts(targets);
            }
            GameAudio.Instance?.Play(ImpactCue(action.bombKind));
            yield return Wait(MatchPacing.ImpactLead, t => impact.Sample(t * .07f));
            StartCoroutine(PlayActionTail(impactRoot, .34f, t => impact.Sample(.07f + .63f * t)));
        }

        private static Vector3 BombPosition(Vector3 from, Vector3 to, float t) =>
            Vector3.Lerp(from, to, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 1.06f);

        private static string ImpactCue(BombKind kind)
        {
            switch (kind)
            {
                case BombKind.Brick: return "impact-brick";
                case BombKind.Plant: return "impact-plant";
                case BombKind.Magic: return "impact-magic";
                case BombKind.Golden: return "impact-golden";
                case BombKind.Piercing: return "impact-piercing";
                default: return "impact";
            }
        }

        private IEnumerator CastShield(MatchEvent action, MatchState state)
        {
            var point = action.wallId < 0 ? pawns[action.player].transform.position :
                Anchor(state.walls.Find(w => w.id == action.wallId));
            SyncCampaignDefense(state);
            GameAudio.Instance?.Play("shield");
            var root = NewActionEffect("ShieldPulse", point);
            var crest = MatchActionVfx.Plate(root.transform, "Protector crest", true);
            crest.transform.localPosition = Vector3.up * .63f;
            yield return Wait(.24f, t =>
            {
                crest.transform.rotation = boardCamera.transform.rotation;
                crest.transform.localScale = Vector3.one * Mathf.Lerp(.30f, .67f, Mathf.SmoothStep(0, 1, t));
                var color = PortalCyan;
                color.a = Mathf.Sin(t * Mathf.PI) * .85f;
                MatchActionVfx.Paint(crest, color, new Color(.22f, .43f, 1), t, 2);
            });
            ReleaseActionEffect(root);
        }

        private IEnumerator ElectricStrike(MatchEvent action)
        {
            int player = action.player;
            var pawn = pawns[player];
            var center = pawn.transform.position;
            bool trap = action.kind == "trap";
            var root = NewActionEffect(trap ? "TrapArc" : "ShockArc", center);
            var origin = trap ? Vector3.up * .03f : pawns[1 - player].ThrowOrigin() - center;
            var material = trap ? catalog.gold : catalog.cyan;
            var bolts = new LineRenderer[3];
            Color energy = trap ? new Color(1f, .52f, .13f) : new Color(.46f, .87f, 1f);
            for (int i = 0; i < bolts.Length; i++)
            {
                bolts[i] = MatchActionVfx.Line(root.transform, i == 0 ? "Discharge" : "Discharge branch", material, i == 0 ? 13 : 7);
                MatchActionVfx.Paint(bolts[i], i == 0 ? Color.Lerp(energy, Color.white, .34f) : energy);
            }
            var seal = MatchActionVfx.Plate(root.transform, trap ? "Trap overload" : "Grounding pulse");
            seal.transform.localRotation = Quaternion.Euler(90, 0, 0);
            seal.transform.localPosition = Vector3.up * .066f;
            BeginPawnAction(player);
            const float duration = .32f;
            bool cuePlayed = false;
            yield return Wait(duration, t =>
            {
                float warning = trap ? .23f : 0;
                float strike = Mathf.InverseLerp(warning, 1, t);
                bool struck = t >= warning;
                if (struck && !cuePlayed)
                {
                    cuePlayed = true;
                    GameAudio.Instance?.Play(trap ? "trap" : "shock");
                }
                var pulse = energy;
                pulse.a = struck ? .9f * (1 - strike) : .45f + t * 1.4f;
                seal.transform.localScale = Vector3.one * Mathf.Lerp(trap ? .33f : .2f, .65f, t);
                MatchActionVfx.Paint(seal, pulse, pulse, t, 1);
                for (int i = 0; i < bolts.Length; i++)
                {
                    var bolt = bolts[i];
                    float tick = Mathf.Floor(strike * 13);
                    bolt.widthMultiplier = struck ? (1 - strike) * (i == 0 ? .062f : .032f) : 0;
                    var start = i == 0 ? origin : Vector3.Lerp(origin, Vector3.up * .72f, .32f + i * .19f);
                    var end = i == 0 ? Vector3.up * .72f :
                        new Vector3(i == 1 ? -.34f : .34f, trap ? .07f : .40f, i == 1 ? .24f : -.31f);
                    for (int j = 0; j < bolt.positionCount; j++)
                    {
                        float phase = j / (bolt.positionCount - 1f);
                        float fork = Mathf.Sin(phase * Mathf.PI) * (i == 0 ? .18f : .12f);
                        bolt.SetPosition(j, Vector3.Lerp(start, end, phase) + fork *
                            new Vector3(Mathf.Sin(j * 4.7f + tick + i), Mathf.Cos(j * 1.8f - tick), Mathf.Sin(j * 3.1f - tick + i)));
                    }
                }
                SamplePawnAction(player, "Lose", strike * .52f, t * duration);
                if (struck) pawn.ShiftWeight(.06f * Mathf.Sin(strike * 22) * (1 - strike));
            });
            ReleaseActionEffect(root);
            EndPawnAction(player);
        }

        private IEnumerator Echo(string name, Vector3 center, float duration, Material material)
        {
            var root = NewActionEffect(name, center);
            var seal = MatchActionVfx.Plate(root.transform, "Ground seal");
            seal.transform.localRotation = Quaternion.Euler(90, 0, 0);
            seal.transform.localPosition = Vector3.up * .065f;
            var color = material.color;
            yield return PlayActionTail(root, duration, t =>
            {
                seal.transform.localScale = Vector3.one * Mathf.Lerp(.24f, .74f, Mathf.SmoothStep(0, 1, t));
                color.a = (1 - t) * .82f;
                MatchActionVfx.Paint(seal, color, color, t, 1);
            });
        }

        private void SyncCampaignDefense(MatchState state)
        {
            for (int i = 0; i < pawns.Length; i++)
            {
                bool active = CampaignRules.HasShield(state.players[i], state.turn);
                var shield = pawnShields[i];
                if (!active && shield == null) continue;
                if (shield == null)
                {
                    shield = MatchActionVfx.Plate(pawns[i].transform, "PawnShield", true);
                    shield.transform.localPosition = new Vector3(0, .59f, -.40f);
                    shield.transform.localScale = new Vector3(.46f, .61f, 1);
                    var color = PortalCyan;
                    color.a = .53f;
                    MatchActionVfx.Paint(shield, color, PortalViolet, .76f, 2);
                    pawnShields[i] = shield;
                }
                if (!active && shield.gameObject.activeSelf && shieldRelease[i] <= 0)
                {
                    shieldRelease[i] = .21f;
                    GameAudio.Instance?.Play("shield-end");
                }
                if (active)
                {
                    shieldRelease[i] = 0;
                    shield.gameObject.SetActive(true);
                    var color = PortalCyan;
                    color.a = .53f;
                    MatchActionVfx.Paint(shield,color,PortalViolet,.76f,2);
                }
            }
        }

        private void SampleShieldRelease(float dt)
        {
            for (int i = 0; i < pawnShields.Length; i++)
            {
                if (shieldRelease[i] <= 0 || pawnShields[i] == null) continue;
                shieldRelease[i] = Mathf.Max(0,shieldRelease[i]-dt);
                float remaining = shieldRelease[i] / .21f;
                var color = PortalCyan;
                color.a = remaining * .53f;
                MatchActionVfx.Paint(pawnShields[i], color, PortalViolet, 1 - remaining * .45f, 2);
                if (remaining <= 0) pawnShields[i].gameObject.SetActive(false);
            }
        }

        private GameObject NewActionEffect(string name, Vector3 position)
        {
            var root = new GameObject(name);
            root.transform.SetParent(transform, false);
            root.transform.position = position;
            actionEffects.Add(root);
            return root;
        }

        private IEnumerator PlayActionTail(GameObject root, float duration, Action<float> sample)
        {
            yield return Wait(duration, t => { if (root != null && actionEffects.Contains(root)) sample(t); });
            ReleaseActionEffect(root);
        }

        private void ReleaseActionEffect(GameObject root)
        {
            if (root == null || !actionEffects.Remove(root)) return;
            root.SetActive(false);
            Destroy(root);
        }

        private void ClearActionEffects()
        {
            foreach (var effect in actionEffects)
                if (effect != null)
                {
                    effect.SetActive(false);
                    Destroy(effect);
                }
            actionEffects.Clear();
            foreach (var pawn in pawns)
                if (pawn != null && pawn.model != null) pawn.model.SetActive(true);
        }

        private void ApplyWallPreviewLook(MatchState state, bool legal)
        {
            if (ghost == null)
            {
                var shader = Resources.Load<Shader>("PortalTheme/ActionWallGhost");
                if (shader != null) ghost = new Material(shader);
            }
            var world = state != null ? ArenaEnvironment(state.config) : arenaWorld;
            WallPresentationV4.PaintPreview(preview, ghost, legal ? valid : invalid, world, legal);
        }
    }
}
