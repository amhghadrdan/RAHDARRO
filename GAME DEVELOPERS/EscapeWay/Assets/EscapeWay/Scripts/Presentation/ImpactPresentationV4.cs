using System.Collections.Generic;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using UnityEngine;

namespace EscapeWay.Presentation
{
    public sealed class ImpactPresentationV4 : MonoBehaviour
    {
        private struct BlastStyle
        {
            public readonly Color Light, Debris;
            public readonly Vector3 Shape;
            public readonly float Spread, Lift;
            public readonly int Count;

            public BlastStyle(Color light, Color debris, Vector3 shape, float spread, float lift, int count)
            {
                Light = light;
                Debris = debris;
                Shape = shape;
                Spread = spread;
                Lift = lift;
                Count = count;
            }
        }

        private static readonly BlastStyle[] Styles =
        {
            new BlastStyle(new Color(1f, .66f, .24f), new Color(.90f, .43f, .17f), new Vector3(.10f, .15f, .085f), .62f, .43f, 11),
            new BlastStyle(new Color(1f, .39f, .18f), new Color(.59f, .26f, .18f), new Vector3(.19f, .072f, .13f), .77f, .28f, 10),
            new BlastStyle(new Color(.54f, 1f, .42f), new Color(.35f, .84f, .26f), new Vector3(.12f, .24f, .035f), .47f, .48f, 7),
            new BlastStyle(new Color(.70f, .39f, 1f), new Color(.58f, .80f, 1f), new Vector3(.073f, .22f, .055f), .52f, .63f, 12),
            new BlastStyle(new Color(1f, .81f, .26f), new Color(1f, .58f, .13f), new Vector3(.065f, .34f, .065f), .73f, .70f, 9),
            new BlastStyle(new Color(.37f, .85f, 1f), new Color(.63f, .93f, 1f), new Vector3(.047f, .36f, .046f), .85f, .31f, 8)
        };

        public float effectRadius = .70f;
        private readonly MeshRenderer[] debris = new MeshRenderer[12];
        private readonly List<MeshRenderer> contacts = new List<MeshRenderer>();
        private readonly List<LineRenderer> links = new List<LineRenderer>();
        private MeshRenderer flash, corona;
        private VisualAssetCatalog catalog;
        private BombKind kind;
        private BlastStyle style;
        private Vector3 direction = Vector3.forward;
        private bool suppliedImpacts;

        public static Color BlastColor(BombKind kind) => Styles[(int)kind].Light;

        public void Build(VisualAssetCatalog assets)
        {
            catalog = assets;
            flash = MatchActionVfx.Plate(transform, "Timed ignition");
            flash.transform.localRotation = Quaternion.Euler(90, 0, 0);
            corona = MatchActionVfx.Plate(transform, "Impact crown");
            for (int i = 0; i < debris.Length; i++)
                debris[i] = MatchActionVfx.Shard(transform, "Impact debris", i % 3 == 0 ? assets.gold : assets.damage);
            SetStyle(BombKind.Standard);
        }

        public void SetStyle(BombKind bombKind)
        {
            kind = bombKind;
            style = Styles[(int)kind];
            for (int i = 0; i < debris.Length; i++)
            {
                debris[i].gameObject.SetActive(i < style.Count);
                MatchActionVfx.Paint(debris[i], i % 3 == 0 ? style.Light : style.Debris);
            }
        }

        public void SetDirection(Vector3 trajectory)
        {
            trajectory.y = 0;
            if (trajectory.sqrMagnitude > .0001f) direction = trajectory.normalized;
        }

        public void SetImpacts(IReadOnlyList<Vector3> worldTargets)
        {
            suppliedImpacts = true;
            foreach (var target in worldTargets)
            {
                var contact = MatchActionVfx.Plate(transform, "Damaged wall footprint");
                contact.transform.localRotation = Quaternion.Euler(90, 0, 0);
                contact.transform.position = target + Vector3.up * .048f;
                contacts.Add(contact);
                var toward = contact.transform.localPosition;
                toward.y = 0;
                if (kind != BombKind.Magic || toward.sqrMagnitude < .04f) continue;
                var arc = MatchActionVfx.Line(transform, "Magic chain arc", catalog.cyan, 9);
                SetArc(arc, contact.transform.localPosition + Vector3.up * .30f);
                MatchActionVfx.Paint(arc, style.Light);
                links.Add(arc);
            }
        }

        private static void SetArc(LineRenderer line, Vector3 target)
        {
            for (int i = 0; i < line.positionCount; i++)
            {
                float t = i / (line.positionCount - 1f);
                float bend = Mathf.Sin(t * Mathf.PI);
                var local = target * t + Vector3.up * (.25f * bend);
                local += Vector3.right * (Mathf.Sin(i * 6.3f) * bend * .10f);
                line.SetPosition(i, local);
            }
        }

        public void Sample(float time)
        {
            float t = Mathf.Clamp01(time / .7f);
            float pulse = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(0, .38f, t));
            flash.transform.localScale = Vector3.one * Mathf.Lerp(.15f, suppliedImpacts ? .56f : effectRadius, t);
            MatchActionVfx.Paint(flash, Fade(style.Light, pulse * .85f), style.Debris, t, 1);
            SampleCorona(t, pulse);
            SampleDebris(t);

            for (int i = 0; i < contacts.Count; i++)
            {
                var contact = contacts[i];
                float p = Mathf.InverseLerp(i * .025f, 1, t);
                contact.transform.localScale = new Vector3(.58f, .42f, 1) * Mathf.Lerp(.33f, 1.15f, p);
                var glow = Fade(style.Light, Mathf.Sin(p * Mathf.PI) * .78f);
                MatchActionVfx.Paint(contact, glow, style.Debris, p, 1);
            }
            foreach (var arc in links)
                arc.widthMultiplier = Mathf.Sin(Mathf.InverseLerp(0, .67f, t) * Mathf.PI) * .069f;
        }

        private void SampleCorona(float t, float pulse)
        {
            float extent = Mathf.Lerp(.22f, .66f, t);
            var rotation = Quaternion.Euler(90, 0, 0);
            if (kind == BombKind.Piercing)
            {
                float heading = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
                rotation = Quaternion.Euler(90, heading, 0);
                corona.transform.localScale = new Vector3(.20f, .91f, 1) * extent;
            }
            else
            {
                if (kind == BombKind.Magic || kind == BombKind.Golden) rotation = Quaternion.Euler(61, 0, t * 70);
                corona.transform.localScale = Vector3.one * extent;
            }
            corona.transform.localRotation = rotation;
            corona.transform.localPosition = Vector3.up * (kind == BombKind.Plant ? -.14f : .03f);
            float amplitude = kind == BombKind.Magic ? .81f : .53f;
            int figure = kind switch
            {
                BombKind.Brick => 3, BombKind.Plant => 4, BombKind.Magic => 0,
                BombKind.Golden => 5, BombKind.Piercing => 6, _ => 1
            };
            MatchActionVfx.Paint(corona, Fade(style.Light, amplitude * Mathf.Max(pulse, Mathf.Sin(t * Mathf.PI) * .56f)),
                style.Debris, t, figure);
        }

        private void SampleDebris(float t)
        {
            var lateral = Vector3.Cross(Vector3.up, direction);
            float life = (1 - Mathf.SmoothStep(0, 1, t)) * Mathf.SmoothStep(0, 1, t * 12);
            for (int i = 0; i < style.Count; i++)
            {
                float angle = i * 2.39996f + (kind == BombKind.Plant ? t * 4f : 0);
                var bearing = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                if (kind == BombKind.Piercing)
                    bearing = (direction * (i % 3 == 0 ? -.38f : 1.1f) + lateral * Mathf.Sin(angle) * .23f);
                float distance = t * style.Spread * (.62f + (i % 4) * .17f);
                float lift = Mathf.Sin(t * Mathf.PI) * style.Lift * (.66f + (i % 5) * .14f);
                var node = debris[i].transform;
                node.localPosition = bearing * distance + Vector3.up * (lift - .35f * t * t);
                node.localScale = style.Shape * (life * (.79f + i % 3 * .19f));
                if (kind == BombKind.Piercing) node.localRotation = Quaternion.FromToRotation(Vector3.up, bearing.normalized);
                else node.localRotation = Quaternion.Euler(i * 33 + t * 150, angle * Mathf.Rad2Deg, i * 13 + t * 130);
            }
        }

        private static Color Fade(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
