using UnityEngine;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class ModePlateGraphic : MaskableGraphic, ICanvasRaycastFilter
    {
        internal enum Face { Heading, Card, Utility, Panel }

        public Color crest = new Color(.40f, .83f, .83f);
        public bool primary;
        public Face face;
        private bool focused;
        private bool pressed;
        private bool disabled;

        public void SetFeedback(bool focus, bool press, bool inactive)
        {
            focused = focus;
            pressed = press;
            disabled = inactive;
            SetVerticesDirty();
        }

        private float Corner(Rect rect)
        {
            float scale = face == Face.Card ? .18f : face == Face.Heading ? .34f : .23f;
            float limit = face == Face.Card || face == Face.Heading ? 42f : 30f;
            return Mathf.Min(limit, Mathf.Min(rect.width, rect.height) * scale);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            if (rect.width <= 0 || rect.height <= 0) return;

            float cut = Corner(rect);
            float unit = cut / 30;
            bool card = face == Face.Card;
            Color trim = disabled ? new Color(.46f, .53f, .54f) : crest;
            Color stone = new Color(.050f, .100f, .125f);
            Color lip = new Color(.230f, .318f, .325f);
            Color obsidian = new Color(.018f, .040f, .060f);
            Color glass = primary ? new Color(.085f, .327f, .206f) : new Color(.065f, .142f, .183f);
            if (card) glass = Color.Lerp(glass, trim, .135f);
            if (face == Face.Panel) glass *= .78f;
            if (focused && !pressed) glass = Color.Lerp(glass, trim, .20f);
            if (pressed || disabled) glass *= .70f;

            var outer = Outline(rect, cut, 0);
            var contact = Outline(rect, cut, unit);
            for (int i = 0; i < contact.Length; i++) contact[i].y -= (pressed ? 3f : 8f) * unit;
            Fill(mesh, contact, new Color(.008f, .016f, .026f, .76f), new Color(.010f, .021f, .029f, .26f));

            var rim = Outline(rect, cut, 2 * unit);
            var shoulder = Outline(rect, cut, (card || primary ? 10f : 7f) * unit);
            var seam = Outline(rect, cut, (card || primary ? 13f : 10f) * unit);
            var bed = Outline(rect, cut, (card || primary ? 16f : 12f) * unit);
            Ring(mesh, outer, rim, obsidian, stone);
            Ring(mesh, rim, shoulder, stone, focused ? Color.Lerp(lip, trim, .40f) : lip);
            Ring(mesh, shoulder, seam, obsidian, stone);
            Ring(mesh, seam, bed, stone, Color.Lerp(stone, trim, .53f));
            Fill(mesh, bed, Color.Lerp(obsidian, glass, .39f), glass);

            float strength = disabled ? .25f : pressed ? .47f : focused ? 1f : .74f;
            Inlay(mesh, rim, shoulder, 3, 0, 1, Color.Lerp(stone, trim, strength));
            Inlay(mesh, rim, shoulder, 5, 0, 1, Color.Lerp(stone, trim, strength * .70f));
            Inlay(mesh, seam, bed, 4, .04f, .96f, Color.Lerp(stone, trim, strength * .62f));
            Inlay(mesh, seam, bed, 0, .04f, .96f, Color.Lerp(stone, trim, strength * .32f));
            if (face == Face.Heading)
            {
                float sealSize = cut * .19f;
                Fill(mesh, Diamond(rect.center + Vector2.left * (rect.width * .5f - cut), sealSize), stone, trim);
                Fill(mesh, Diamond(rect.center + Vector2.right * (rect.width * .5f - cut), sealSize), stone, trim);
            }
            if (focused || pressed)
                Ring(mesh, shoulder, seam, Color.Lerp(stone, trim, strength * .48f), Color.Lerp(trim, Color.white, .18f));
        }

        private static Vector2[] Diamond(Vector2 center, float size) => new[]
        {
            center + Vector2.down * size, center + Vector2.right * size * .72f,
            center + Vector2.up * size, center + Vector2.left * size * .72f
        };

        private static Vector2[] Outline(Rect r, float cut, float inset)
        {
            float left = r.xMin + inset, right = r.xMax - inset;
            float bottom = r.yMin + inset, top = r.yMax - inset;
            float chamfer = Mathf.Max(cut * .55f, cut - inset * .44f);
            return new[]
            {
                new Vector2(left + chamfer, bottom), new Vector2(right - chamfer, bottom),
                new Vector2(right, bottom + chamfer), new Vector2(right, top - chamfer),
                new Vector2(right - chamfer, top), new Vector2(left + chamfer, top),
                new Vector2(left, top - chamfer), new Vector2(left, bottom + chamfer)
            };
        }

        private static void Fill(VertexHelper mesh, Vector2[] outline, Color bottom, Color top)
        {
            int first = mesh.currentVertCount;
            float baseY = outline[0].y;
            float crownY = outline[outline.Length / 2].y;
            foreach (var vertex in outline)
                mesh.AddVert(vertex, Color.Lerp(bottom, top, Mathf.InverseLerp(baseY, crownY, vertex.y)), Vector2.zero);
            for (int i = 1; i < outline.Length - 1; i++) mesh.AddTriangle(first, first + i, first + i + 1);
        }

        private static readonly float[] FacetLighting = { .18f, .30f, .45f, .80f, 1f, .92f, .52f, .36f };

        private static void Ring(VertexHelper mesh, Vector2[] outer, Vector2[] inner, Color dark, Color light)
        {
            for (int i = 0; i < outer.Length; i++)
                Inlay(mesh, outer, inner, i, 0, 1, Color.Lerp(dark, light, FacetLighting[i]));
        }

        private static void Inlay(VertexHelper mesh, Vector2[] outer, Vector2[] inner, int edge, float from, float to, Color color)
        {
            int next = (edge + 1) % outer.Length;
            int start = mesh.currentVertCount;
            Color bevel = color * new Color(.73f, .82f, .94f, 1);
            mesh.AddVert(Vector2.Lerp(outer[edge], outer[next], from), color, Vector2.zero);
            mesh.AddVert(Vector2.Lerp(outer[edge], outer[next], to), color, Vector2.zero);
            mesh.AddVert(Vector2.Lerp(inner[edge], inner[next], to), bevel, Vector2.zero);
            mesh.AddVert(Vector2.Lerp(inner[edge], inner[next], from), bevel, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }

        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera camera)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, camera, out var point))
                return false;
            var r = rectTransform.rect;
            float x = Mathf.Min(point.x - r.xMin, r.xMax - point.x);
            float y = Mathf.Min(point.y - r.yMin, r.yMax - point.y);
            return x >= 0 && y >= 0 && x + y >= Corner(r);
        }
    }

    internal sealed class ModeButton : Button
    {
        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            if (targetGraphic is ModePlateGraphic plate)
                plate.SetFeedback(state == SelectionState.Highlighted || state == SelectionState.Selected,
                    state == SelectionState.Pressed, state == SelectionState.Disabled);
        }
    }
}
