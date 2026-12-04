using EscapeWay.Domain;
using UnityEngine;

namespace EscapeWay.Presentation
{
    public sealed partial class SoloBoardView
    {
        private static readonly int ContactTint = Shader.PropertyToID("_Tint");
        private static readonly int ContactProgress = Shader.PropertyToID("_Progress");
        private static readonly int ContactSurface = Shader.PropertyToID("_Surface");
        private MaterialPropertyBlock contactProperties;
        private readonly MeshRenderer[] footContacts = new MeshRenderer[2];
        private readonly LineRenderer[] travelDirections = new LineRenderer[2];
        private readonly float[] footProgress = new float[2];
        private Material groundContactMaterial;

        private void BuildGroundContact()
        {
            if (groundContactMaterial != null) return;
            var shader = Resources.Load<Shader>("PortalTheme/MatchContact");
            if (shader == null) return;
            groundContactMaterial = new Material(shader) { name = "Pawn contact and surface response" };
            for (int i = 0; i < pawns.Length; i++)
            {
                var shadow = MatchActionVfx.Plate(pawns[i].transform, "PawnContactShadow");
                shadow.sharedMaterial = groundContactMaterial;
                shadow.transform.localPosition = new Vector3(0, .022f, .036f);
                shadow.transform.localRotation = Quaternion.Euler(90, 0, 0);
                shadow.transform.localScale = new Vector3(.42f, .39f, 1);
                PaintContact(shadow, new Color(.015f, .028f, .037f, .72f), 0, 0);

                var footprint = MatchActionVfx.Plate(transform, "FootContact");
                footprint.sharedMaterial = groundContactMaterial;
                footprint.gameObject.SetActive(false);
                footContacts[i] = footprint;
                travelDirections[i] = MatchActionVfx.Line(transform, "StepDirection", i == 0 ? valid : catalog.gold, 3);
                travelDirections[i].SetPositions(new[] { new Vector3(-.12f, 0, -.10f), new Vector3(0, 0, .02f),
                    new Vector3(.12f, 0, -.10f) });
                travelDirections[i].gameObject.SetActive(false);
            }
        }

        private void PaintContact(Renderer renderer, Color tint, float progress, int surface)
        {
            contactProperties ??= new MaterialPropertyBlock();
            contactProperties.Clear();
            contactProperties.SetColor(ContactTint, tint);
            contactProperties.SetFloat(ContactProgress, progress);
            contactProperties.SetFloat(ContactSurface, surface);
            renderer.SetPropertyBlock(contactProperties);
        }

        private void LandFoot(int side, Vector3 position, Vector3 direction, float phase)
        {
            var mark = footContacts[side];
            if (mark == null) return;
            var right = Vector3.Cross(Vector3.up, direction).normalized;
            mark.transform.position = position - direction * .11f + right * (phase < .5f ? -.11f : .11f) + Vector3.up * .030f;
            mark.transform.rotation = Quaternion.LookRotation(direction, Vector3.up) * Quaternion.Euler(90, 0, 0);
            mark.transform.localScale = new Vector3(.23f, .31f, 1);
            footProgress[side] = 0;
            SampleFootContact(side, 0);
            mark.gameObject.SetActive(true);
        }

        private void SampleFootContacts(float dt)
        {
            for (int i = 0; i < footContacts.Length; i++)
            {
                var trail = footContacts[i];
                if (trail == null || !trail.gameObject.activeSelf) continue;
                footProgress[i] += dt;
                float t = Mathf.Clamp01(footProgress[i] / .10f);
                SampleFootContact(i, t);
                if (t >= 1) trail.gameObject.SetActive(false);
            }
        }

        private void SampleFootContact(int side, float t)
        {
            Color color;
            int surface;
            switch (arenaWorld)
            {
                case CampaignEnvironment.Ice: color = new Color(.69f, .91f, 1f, .8f); surface = 2; break;
                case CampaignEnvironment.Neon: color = new Color(.25f, .94f, 1f, .88f); surface = 3; break;
                case CampaignEnvironment.Volcano: color = new Color(1f, .57f, .29f, .68f); surface = 1; break;
                case CampaignEnvironment.Shadow: color = new Color(.77f, .68f, .91f, .68f); surface = 1; break;
                default: color = new Color(.84f, .75f, .51f, .66f); surface = 1; break;
            }
            PaintContact(footContacts[side], color, t, surface);
        }

        private void ShowTravelDirection(int side, Vector3 from, Vector3 to, float stride)
        {
            var arrow = travelDirections[side];
            if (arrow == null) return;
            bool visible = stride < .84f;
            if (arrow.gameObject.activeSelf != visible) arrow.gameObject.SetActive(visible);
            if (!visible) return;
            arrow.transform.SetPositionAndRotation(Vector3.Lerp(from,to,.62f + stride * .26f) + Vector3.up * .047f,
                Quaternion.LookRotation(to-from,Vector3.up));
            arrow.widthMultiplier = .037f * (1 - stride);
        }

        private void HideTravelDirection(int side)
        {
            if (travelDirections[side] != null) travelDirections[side].gameObject.SetActive(false);
        }

        private void ClearFootContacts()
        {
            for (int i = 0; i < footContacts.Length; i++)
            {
                if (footContacts[i] != null) footContacts[i].gameObject.SetActive(false);
                HideTravelDirection(i);
            }
        }

        private void MarkMoveDirection(Cell from, Cell target)
        {
            var direction = Position(target) - Position(from);
            if (direction.sqrMagnitude < .0001f) return;
            var arrow = MatchActionVfx.Line(transform, "MoveDirection", valid, 3);
            arrow.transform.SetPositionAndRotation(Vector3.Lerp(Position(from),Position(target),.69f) + Vector3.up * .052f,
                Quaternion.LookRotation(direction,Vector3.up));
            arrow.widthMultiplier = .040f;
            arrow.SetPosition(0, new Vector3(-.13f,0,-.10f));
            arrow.SetPosition(1, new Vector3(0,0,.03f));
            arrow.SetPosition(2, new Vector3(.13f,0,-.10f));
            markers.Add(arrow.gameObject);
        }
    }
}
