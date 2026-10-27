using UnityEngine;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ReferenceIconGraphic : MaskableGraphic
    {
        public enum Kind {Gear,Back,Home,Play,Star}
        public Kind kind;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var rect=rectTransform.rect;float size=Mathf.Min(rect.width,rect.height);var center=rect.center;
            Vector2 Point(float x,float y)=>center+new Vector2(x,y)*size;
            void Triangle(Vector2 a,Vector2 b,Vector2 c){int n=vh.currentVertCount;vh.AddVert(a,color,Vector2.zero);vh.AddVert(b,color,Vector2.zero);vh.AddVert(c,color,Vector2.zero);vh.AddTriangle(n,n+1,n+2);}
            void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d){Triangle(a,b,c);Triangle(a,c,d);}
            if(kind==Kind.Play){Triangle(Point(-.3f,-.44f),Point(.4f,0),Point(-.3f,.44f));return;}
            if(kind==Kind.Home){Triangle(Point(-.48f,.02f),Point(.48f,.02f),Point(0,.45f));Quad(Point(-.32f,-.4f),Point(-.08f,-.4f),Point(-.08f,.05f),Point(-.32f,.05f));Quad(Point(.08f,-.4f),Point(.32f,-.4f),Point(.32f,.05f),Point(.08f,.05f));Quad(Point(-.09f,-.05f),Point(.09f,-.05f),Point(.09f,.05f),Point(-.09f,.05f));return;}
            if(kind==Kind.Back){Triangle(Point(-.48f,.07f),Point(-.05f,-.26f),Point(-.05f,.40f));Quad(Point(-.08f,-.04f),Point(.26f,-.04f),Point(.26f,.19f),Point(-.08f,.19f));Quad(Point(.23f,-.30f),Point(.45f,-.30f),Point(.45f,.19f),Point(.23f,.19f));Quad(Point(-.05f,-.38f),Point(.45f,-.38f),Point(.45f,-.18f),Point(-.05f,-.18f));return;}
            int segments=kind==Kind.Star?10:64;
            for(int i=0;i<segments;i++) {
                float a=i*Mathf.PI*2/segments,b=(i+1)*Mathf.PI*2/segments;
                float radiusA=kind==Kind.Star?(i%2==0?.47f:.22f):.34f,radiusB=kind==Kind.Star?((i+1)%2==0?.47f:.22f):.34f;
                var pa=Point(Mathf.Sin(a)*radiusA,Mathf.Cos(a)*radiusA);var pb=Point(Mathf.Sin(b)*radiusB,Mathf.Cos(b)*radiusB);
                if(kind==Kind.Star)Triangle(center,pb,pa);
                else {var ia=Point(Mathf.Sin(a)*.18f,Mathf.Cos(a)*.18f);var ib=Point(Mathf.Sin(b)*.18f,Mathf.Cos(b)*.18f);Quad(ia,ib,pb,pa);}
            }
            if(kind==Kind.Gear)for(int i=0;i<8;i++) {
                float a=i*Mathf.PI/4;var normal=new Vector2(Mathf.Sin(a),Mathf.Cos(a));var tangent=new Vector2(normal.y,-normal.x);
                var p=center+normal*size*.34f;Quad(p-tangent*size*.11f,p+tangent*size*.11f,p+tangent*size*.11f+normal*size*.15f,p-tangent*size*.11f+normal*size*.15f);
            }
        }
    }
}
