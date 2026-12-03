using System.Collections.Generic;
using EscapeWay.Infrastructure;
using EscapeWay.Domain;
using UnityEngine;

namespace EscapeWay.Presentation
{
    public sealed class ImpactPresentationV4 : MonoBehaviour
    {
        public float effectRadius = .70f;
        private readonly List<Transform> sparks=new List<Transform>();
        private Transform flash;
        private LineRenderer shock;
        private readonly List<Transform> clouds=new List<Transform>();
        private readonly List<Transform> flames=new List<Transform>();
        private static Mesh sphere;
        private Material smoke;
        private Transform Orb(string name,Material material)
        {
            if(sphere==null)
            {
                var vertices=new Vector3[17*13];var normals=new Vector3[vertices.Length];var triangles=new List<int>();
                for(int y=0;y<=12;y++)for(int x=0;x<=16;x++)
                {
                    float a=x*Mathf.PI*2/16,b=y*Mathf.PI/12;int i=y*17+x;normals[i]=new Vector3(Mathf.Sin(b)*Mathf.Cos(a),Mathf.Cos(b),Mathf.Sin(b)*Mathf.Sin(a));vertices[i]=normals[i]*.5f;
                    if(x<16&&y<12){triangles.AddRange(new[]{i,i+1,i+17,i+1,i+18,i+17});}
                }
                sphere=new Mesh {name="SharedEffectSphere",vertices=vertices,normals=normals,triangles=triangles.ToArray()};sphere.RecalculateBounds();
            }
            var obj=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));obj.transform.SetParent(transform,false);
            obj.GetComponent<MeshFilter>().sharedMesh=sphere;var renderer=obj.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;return obj.transform;
        }
        public void Build(VisualAssetCatalog assets)
        {
            flash=Orb("ImpactFlash",assets.gold);
            for(int i=0;i<18;i++) sparks.Add(BoardView.Cube(transform,"ImpactSpark",Vector3.zero,Vector3.one*.08f,i%3==0?assets.cyan:assets.damage).transform);
            smoke=new Material(assets.smoke);
            for(int i=0;i<6;i++)clouds.Add(Orb("SmokeCloud",smoke));
            for(int i=0;i<6;i++)flames.Add(Orb("Flame",i%2==0?assets.gold:assets.damage));
            shock=new GameObject("Shockwave").AddComponent<LineRenderer>();shock.transform.SetParent(transform,false);
            shock.useWorldSpace=false;shock.loop=true;shock.positionCount=48;shock.widthMultiplier=.035f;shock.sharedMaterial=assets.gold;
        }
        public void SetStyle(BombKind kind)
        {
            var color=new[]{new Color(1,.65f,.2f),new Color(1,.3f,.1f),new Color(.25f,1,.35f),new Color(.7f,.3f,1),new Color(1,.85f,.15f),new Color(.3f,.85f,1)}[(int)kind];
            var block=new MaterialPropertyBlock();block.SetColor("_Color",color);block.SetColor("_EmissionColor",color*.6f);
            flash.GetComponent<Renderer>().SetPropertyBlock(block);foreach(var flame in flames)flame.GetComponent<Renderer>().SetPropertyBlock(block);foreach(var spark in sparks)spark.GetComponent<Renderer>().SetPropertyBlock(block);
            shock.SetPropertyBlock(block);
        }
        public void Sample(float time)
        {
            float t=Mathf.Clamp01(time/.7f);flash.localScale=Vector3.one*Mathf.Max(0,1.1f*(1-t));flash.localRotation=Quaternion.Euler(35,t*180,45);
            smoke.color=new Color(.15f,.18f,.23f,.5f*(1-t));
            for(int i=0;i<clouds.Count;i++)
            {
                float a=i*2.39996f;clouds[i].localPosition=new Vector3(Mathf.Sin(a)*time,.25f+time*(.8f+i*.13f),Mathf.Cos(a)*time);
                clouds[i].localScale=Vector3.one*(.3f+time*1.7f);
                flames[i].localPosition=new Vector3(Mathf.Cos(a)*time*.65f,time*(i%3)*.35f,Mathf.Sin(a)*time*.65f);flames[i].localScale=Vector3.one*(.65f+time)*(1-t);
            }
            for(int i=0;i<sparks.Count;i++)
            {
                float a=i*2.39996f;var direction=new Vector3(Mathf.Sin(a),.35f+(i%5)*.23f,Mathf.Cos(a));
                sparks[i].localPosition=direction*time*2.2f-Vector3.up*time*time;
                sparks[i].localScale=Vector3.one*.12f*(1-t);sparks[i].localRotation=Quaternion.Euler(i*30+time*120,i*40,time*170);
            }
            for(int i=0;i<48;i++) {float a=i*Mathf.PI*2/48;shock.SetPosition(i,new Vector3(Mathf.Sin(a),.015f,Mathf.Cos(a))*Mathf.Lerp(.12f,effectRadius,Mathf.SmoothStep(0,1,t)));}
            shock.widthMultiplier=.04f*(1-t);
        }
        private void OnDestroy(){if(smoke!=null){if(UnityEngine.Application.isPlaying)Destroy(smoke);else DestroyImmediate(smoke);}}
    }
}
