using UnityEngine;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ReferenceIconGraphic : MaskableGraphic
    {
        public enum Kind {Gear,Back,Home,Play,Star,Arrow,Pause,Dice,Sound,Mute,Diamond,Bars,Bag,Exit,Lock}
        public Kind kind;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var rect=rectTransform.rect;float size=Mathf.Min(rect.width,rect.height);var center=rect.center;
            Vector2 Point(float x,float y)=>center+new Vector2(x,y)*size;
            void Triangle(Vector2 a,Vector2 b,Vector2 c){int n=vh.currentVertCount;vh.AddVert(a,color,Vector2.zero);vh.AddVert(b,color,Vector2.zero);vh.AddVert(c,color,Vector2.zero);vh.AddTriangle(n,n+1,n+2);}
            void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d){Triangle(a,b,c);Triangle(a,c,d);}
            if(kind==Kind.Play){Triangle(Point(-.3f,-.44f),Point(.4f,0),Point(-.3f,.44f));return;}
            if (kind == Kind.Exit)
            {
                Quad(Point(-.42f, -.44f), Point(-.30f, -.44f), Point(-.30f, .44f), Point(-.42f, .44f));
                Quad(Point(-.42f, .32f), Point(.12f, .32f), Point(.12f, .44f), Point(-.42f, .44f));
                Quad(Point(-.42f, -.44f), Point(.12f, -.44f), Point(.12f, -.32f), Point(-.42f, -.32f));
                Quad(Point(-.20f, -.09f), Point(.22f, -.09f), Point(.22f, .09f), Point(-.20f, .09f));
                Triangle(Point(.16f, -.27f), Point(.48f, 0), Point(.16f, .27f));
                return;
            }
            if (kind == Kind.Lock)
            {
                Quad(Point(-.37f, -.45f), Point(.37f, -.45f), Point(.37f, .06f), Point(-.37f, .06f));
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.PI / 12, b = (i + 1) * Mathf.PI / 12;
                    Vector2 Arc(float angle, float radius) => Point(Mathf.Cos(angle) * radius, .06f + Mathf.Sin(angle) * radius);
                    Quad(Arc(a, .16f), Arc(b, .16f), Arc(b, .30f), Arc(a, .30f));
                }
                return;
            }
            if (kind == Kind.Bars)
            {
                for (int i = 0; i < 3; i++)
                {
                    float x = -.43f + i * .30f, top = .02f + .19f * i;
                    Quad(Point(x, -.36f), Point(x + .22f, -.36f), Point(x + .22f, top), Point(x, top));
                }
                return;
            }
            if (kind == Kind.Bag)
            {
                Quad(Point(-.47f, -.43f), Point(.47f, -.43f), Point(.35f, .22f), Point(-.35f, .22f));
                Quad(Point(-.20f, .22f), Point(-.11f, .22f), Point(-.11f, .44f), Point(-.20f, .44f));
                Quad(Point(.11f, .22f), Point(.20f, .22f), Point(.20f, .44f), Point(.11f, .44f));
                Quad(Point(-.20f, .35f), Point(.20f, .35f), Point(.20f, .44f), Point(-.20f, .44f));
                return;
            }
            if (kind == Kind.Diamond)
            {
                Quad(Point(-.45f,0),Point(0,.45f),Point(.45f,0),Point(0,-.45f));
                return;
            }
            if (kind == Kind.Arrow)
            {
                Triangle(Point(.44f,0),Point(-.08f,.42f),Point(-.08f,-.42f));
                Quad(Point(-.43f,-.15f),Point(-.08f,-.15f),Point(-.08f,.15f),Point(-.43f,.15f));
                return;
            }
            if (kind == Kind.Pause)
            {
                Quad(Point(-.34f,-.38f),Point(-.10f,-.38f),Point(-.10f,.38f),Point(-.34f,.38f));
                Quad(Point(.10f,-.38f),Point(.34f,-.38f),Point(.34f,.38f),Point(.10f,.38f));
                return;
            }
            if (kind == Kind.Dice)
            {
                Quad(Point(-.35f,-.47f),Point(.35f,-.47f),Point(.47f,.35f),Point(-.35f,.47f));
                var ink = new Color(.05f,.16f,.25f);
                foreach (var pip in new[] { new Vector2(-.18f,-.23f), new Vector2(.04f,0), new Vector2(.24f,.21f) })
                {
                    var p = Point(pip.x,pip.y);
                    int n = vh.currentVertCount;
                    vh.AddVert(p+Vector2.left*size*.075f,ink,Vector2.zero);
                    vh.AddVert(p+Vector2.up*size*.075f,ink,Vector2.zero);
                    vh.AddVert(p+Vector2.right*size*.075f,ink,Vector2.zero);
                    vh.AddVert(p+Vector2.down*size*.075f,ink,Vector2.zero);
                    vh.AddTriangle(n,n+1,n+2); vh.AddTriangle(n,n+2,n+3);
                }
                return;
            }
            if (kind == Kind.Sound || kind == Kind.Mute)
            {
                Quad(Point(-.47f,-.14f),Point(-.24f,-.14f),Point(-.24f,.14f),Point(-.47f,.14f));
                Quad(Point(-.29f,-.15f),Point(.03f,-.38f),Point(.03f,.38f),Point(-.29f,.15f));
                if (kind == Kind.Mute)
                {
                    Quad(Point(.18f,-.22f),Point(.40f,.17f),Point(.48f,.12f),Point(.26f,-.27f));
                    Quad(Point(.18f,.17f),Point(.26f,.22f),Point(.48f,-.17f),Point(.40f,-.22f));
                }
                else
                {
                    Quad(Point(.16f,-.26f),Point(.26f,-.24f),Point(.37f,0),Point(.27f,0));
                    Quad(Point(.16f,.26f),Point(.27f,0),Point(.37f,0),Point(.26f,.24f));
                }
                return;
            }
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

        public static ReferenceIconGraphic Add(Transform parent, string name, Kind kind, float x0, float y0, float x1, float y1, float rotation = 0)
        {
            var rect = UiKit.Rect(parent, name, x0, y0, x1, y1);
            rect.localRotation = Quaternion.Euler(0, 0, rotation);
            var icon = rect.gameObject.AddComponent<ReferenceIconGraphic>();
            icon.kind = kind;
            icon.color = UiKit.Cyan;
            icon.raycastTarget = false;
            return icon;
        }
    }
}
