using UnityEngine;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PlayTriangleGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;
            vh.AddVert(new Vector3(r.xMin,r.yMin,0),color,Vector2.zero);vh.AddVert(new Vector3(r.xMin,r.yMax,0),color,Vector2.zero);vh.AddVert(new Vector3(r.xMax,r.center.y,0),color,Vector2.zero);vh.AddTriangle(0,2,1);
        }
    }
}
