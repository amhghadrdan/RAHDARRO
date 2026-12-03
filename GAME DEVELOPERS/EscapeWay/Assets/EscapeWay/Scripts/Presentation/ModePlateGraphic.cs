using UnityEngine;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class ModePlateGraphic : MaskableGraphic, ICanvasRaycastFilter
    {
        public Color crest = new Color(.28f, .86f, 1);
        public bool primary;

        private static float Corner(Rect r) => Mathf.Min(32, Mathf.Min(r.width, r.height) * .23f);

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            if (rect.width <= 0 || rect.height <= 0) return;
            float cut = Corner(rect);
            float unit = cut / 32;
            var face = Outline(rect, cut, 0);
            var shadow = Outline(rect, cut, 0);
            for (int i = 0; i < shadow.Length; i++) shadow[i].y -= 7 * unit;
            Fill(mesh, shadow, new Color(.012f, .047f, .09f, .47f), new Color(.012f, .06f, .11f, .36f));

            var ridge = Outline(rect, cut, 3 * unit);
            var shoulder = Outline(rect, cut, 13 * unit);
            var rim = Outline(rect, cut, 19 * unit);
            var inset = Outline(rect, cut, 23 * unit);
            Ring(mesh, face, ridge, new Color(.025f, .083f, .17f), new Color(.13f, .31f, .49f));
            Ring(mesh, ridge, shoulder, new Color(.045f, .29f, .58f), new Color(.33f, .69f, .86f));
            Ring(mesh, shoulder, rim, new Color(.055f, .17f, .33f), new Color(.045f, .19f, .35f));
            Ring(mesh, rim, inset, new Color(.12f, .45f, .66f), new Color(.19f, .57f, .73f));
            Color deep = primary ? new Color(.065f, .30f, .22f) : new Color(.034f, .132f, .27f);
            Color light = primary ? new Color(.25f, .62f, .30f) : new Color(.10f, .273f, .46f);
            Fill(mesh, inset, deep, light);

            Inlay(mesh, ridge, shoulder, 3, 0, 1, Color.Lerp(crest, Color.white, .26f));
            Inlay(mesh, ridge, shoulder, 5, 0, 1, Color.Lerp(crest, Color.white, .48f));
            Inlay(mesh, ridge, shoulder, 4, .71f, 1, Color.Lerp(crest, Color.white, .30f));
            Inlay(mesh, ridge, shoulder, 1, .10f, .90f, crest * .88f);
            Inlay(mesh, ridge, shoulder, 0, .63f, .94f, crest * .79f);
        }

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
            foreach (var vertex in outline)
                mesh.AddVert(vertex, Color.Lerp(bottom, top, Mathf.InverseLerp(outline[0].y, outline[4].y, vertex.y)), Vector2.zero);
            for (int i = 1; i < outline.Length - 1; i++) mesh.AddTriangle(first, first + i, first + i + 1);
        }

        private static void Ring(VertexHelper mesh, Vector2[] outer, Vector2[] inner, Color dark, Color light)
        {
            float[] facets = { .18f, .30f, .45f, .80f, 1f, .92f, .52f, .36f };
            for (int i = 0; i < outer.Length; i++)
                Inlay(mesh, outer, inner, i, 0, 1, Color.Lerp(dark, light, facets[i]));
        }

        private static void Inlay(VertexHelper mesh, Vector2[] outer, Vector2[] inner, int edge, float from, float to, Color color)
        {
            int next = (edge + 1) % outer.Length;
            int start = mesh.currentVertCount;
            mesh.AddVert(Vector2.Lerp(outer[edge], outer[next], from), color, Vector2.zero);
            mesh.AddVert(Vector2.Lerp(outer[edge], outer[next], to), color, Vector2.zero);
            mesh.AddVert(Vector2.Lerp(inner[edge], inner[next], to), color * new Color(.73f, .82f, .94f, 1), Vector2.zero);
            mesh.AddVert(Vector2.Lerp(inner[edge], inner[next], from), color * new Color(.73f, .82f, .94f, 1), Vector2.zero);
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
}
