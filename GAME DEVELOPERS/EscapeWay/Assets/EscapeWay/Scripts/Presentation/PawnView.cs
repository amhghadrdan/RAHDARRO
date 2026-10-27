using EscapeWay.Infrastructure;
using UnityEngine;

namespace EscapeWay.Presentation
{
    public sealed class PawnView : MonoBehaviour
    {
        private Transform model;
        public void Configure(CharacterDefinition character, int player, Material halo, BoardPresentationSettings presentation = null)
        {
            var visual = Instantiate(character.model, transform); visual.name = "CharacterModel";
            // Uniform scaling preserves hats and facial proportions; cap the width to one cell.
            var renderers = visual.GetComponentsInChildren<Renderer>(); var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            float height=presentation==null?1.45f:presentation.pawnHeight, width=presentation==null?1.02f:presentation.pawnWidth;
            float scale = Mathf.Min(height / bounds.size.y, width / Mathf.Max(bounds.size.x, bounds.size.z));
            visual.transform.localScale *= scale;
            bounds = renderers[0].bounds; foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            visual.transform.localPosition -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) - transform.position;
            visual.transform.localEulerAngles = character.modelEuler; model = visual.transform;
            var line = new GameObject("PlayerRing").AddComponent<LineRenderer>(); line.transform.SetParent(transform, false);
            line.useWorldSpace = false; line.loop = true; line.positionCount = player == 0 ? 48 : 4; line.widthMultiplier = .045f; line.sharedMaterial = halo;
            for (int i = 0; i < line.positionCount; i++)
            {
                float a = i * Mathf.PI * 2 / line.positionCount + (player == 1 ? Mathf.PI / 4 : 0);
                float radius = player == 0 ? .41f : .53f;
                line.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, .015f, Mathf.Sin(a) * radius));
            }
            var bead = BoardView.Cube(transform, "PlayerMarker", new Vector3(0, height+.25f, 0), Vector3.one * .085f, halo);
            bead.transform.localRotation = Quaternion.Euler(45, 45, 45);
        }
        public void Face(Vector3 direction)
        { if (model != null) model.localRotation = Quaternion.LookRotation(direction, Vector3.up); }
    }
}
