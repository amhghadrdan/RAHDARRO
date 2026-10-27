using UnityEngine;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    public sealed class StarGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); var bounds = rectTransform.rect;
            var random = new System.Random(4417);
            for (int i = 0; i < 110; i++)
            {
                float x = bounds.xMin + (float)random.NextDouble() * bounds.width;
                float y = bounds.yMin + (float)random.NextDouble() * bounds.height;
                float radius = i % 9 == 0 ? 2.6f : 1.1f;
                var color = i % 7 == 0 ? new Color(1, .72f, .34f, .38f) : new Color(.3f, .75f, .98f, .27f);
                int start = vh.currentVertCount;
                vh.AddVert(new Vector3(x - radius, y), color, Vector2.zero);
                vh.AddVert(new Vector3(x, y + radius * 1.8f), color, Vector2.zero);
                vh.AddVert(new Vector3(x + radius, y), color, Vector2.zero);
                vh.AddVert(new Vector3(x, y - radius * 1.8f), color, Vector2.zero);
                vh.AddTriangle(start, start + 1, start + 2); vh.AddTriangle(start, start + 2, start + 3);
            }
        }
    }
}
