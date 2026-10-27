using UnityEngine;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    // Mesh-native, resolution-independent bevels echo the supplied neon wall panels.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MetalFrameGraphic : MaskableGraphic
    {
        public Color accent=new Color(.18f,.84f,1);
        public void SetAccent(Color value) { if(accent!=value) { accent=value; SetVerticesDirty(); } }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); Rect r=rectTransform.rect; float cut=Mathf.Min(22,Mathf.Min(r.width,r.height)*.18f);
            Vector2[] outer={new Vector2(r.xMin+cut,r.yMin),new Vector2(r.xMax-cut,r.yMin),new Vector2(r.xMax,r.yMin+cut),new Vector2(r.xMax,r.yMax-cut),new Vector2(r.xMax-cut,r.yMax),new Vector2(r.xMin+cut,r.yMax),new Vector2(r.xMin,r.yMax-cut),new Vector2(r.xMin,r.yMin+cut)};
            var center=r.center;
            for(int i=0;i<8;i++)
            {
                int next=(i+1)%8;
                Vector2 a=outer[i],b=outer[next],c=Vector2.MoveTowards(b,center,10),d=Vector2.MoveTowards(a,center,10);
                Color metal=i>=3&&i<=5?new Color(.55f,.67f,.76f):new Color(.10f,.18f,.28f);
                Quad(vh,a,b,c,d,metal);
                Vector2 e=Vector2.MoveTowards(a,center,11),f=Vector2.MoveTowards(b,center,11);
                Quad(vh,e,f,Vector2.MoveTowards(f,center,2),Vector2.MoveTowards(e,center,2),accent*.75f);
            }
            float segment=Mathf.Min(r.width*.18f,90);
            Quad(vh,new Vector2(r.xMin+cut,r.yMax-6),new Vector2(r.xMin+cut+segment,r.yMax-6),new Vector2(r.xMin+cut+segment-8,r.yMax-12),new Vector2(r.xMin+cut,r.yMax-12),accent);
            Quad(vh,new Vector2(r.xMax-cut-segment,r.yMin+6),new Vector2(r.xMax-cut,r.yMin+6),new Vector2(r.xMax-cut,r.yMin+12),new Vector2(r.xMax-cut-segment+8,r.yMin+12),accent);
        }
        private static void Quad(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color color)
        {
            int start=vh.currentVertCount; vh.AddVert(a,color,Vector2.zero); vh.AddVert(b,color,Vector2.zero); vh.AddVert(c,color,Vector2.zero); vh.AddVert(d,color,Vector2.zero);
            vh.AddTriangle(start,start+1,start+2); vh.AddTriangle(start,start+2,start+3);
        }
    }
}
