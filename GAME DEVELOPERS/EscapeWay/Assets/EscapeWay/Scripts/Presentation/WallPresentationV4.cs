using System.Collections.Generic;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using TMPro;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;

namespace EscapeWay.Presentation
{
    public sealed class WallPresentationV4 : MonoBehaviour
    {
        private GameObject intact;
        private GameObject health, healthTrack, shieldBar, plantMarker;
        private Transform status;
        private TMP_Text numbers;
        private int displayedHealth = -1, displayedShield;
        private Color worldTint = Color.white;
        private Color worldGlow;
        private float polish = .32f;
        private float paintedHealth = -1;
        private Surface[] surfaces;
        private MaterialPropertyBlock paint;
        private static readonly ProfilerMarker FractureMesh = new ProfilerMarker("EscapeWay.WallFracture");
        private readonly List<Transform> fragments=new List<Transform>();
        private readonly List<Vector3> directions=new List<Vector3>();
        private readonly List<LineRenderer> cracks=new List<LineRenderer>();
        private readonly List<Mesh> ownedMeshes=new List<Mesh>();
        private VisualAssetCatalog catalog;

        private readonly struct Surface
        {
            public readonly Renderer Renderer;
            public readonly Material[] Materials;
            public Surface(Renderer renderer)
            {
                Renderer = renderer;
                Materials = renderer.sharedMaterials;
            }
        }

        public void Build(VisualAssetCatalog assets,int kind)
        {
            catalog=assets;intact=Instantiate(assets.walls[kind],transform);intact.name="IntactWall";
            var renderers = intact.GetComponentsInChildren<Renderer>(true);
            surfaces = new Surface[renderers.Length];
            for (int i = 0; i < renderers.Length; i++) surfaces[i] = new Surface(renderers[i]);
            status = new GameObject("WallStatus").transform;
            status.SetParent(transform, false);
            status.localPosition = Vector3.up * 1.06f;
            healthTrack = BoardView.Cube(status, "HealthTrack", Vector3.zero, new Vector3(.70f, .079f, .033f), assets.damage);
            health = BoardView.Cube(status, "HealthFill", new Vector3(0, 0, -.025f), new Vector3(.65f, .047f, .025f), assets.cyan);
            if (assets.ui != null && assets.ui.font != null)
            {
                var label = new GameObject("WallValues", typeof(RectTransform), typeof(TextMeshPro));
                label.transform.SetParent(status, false);
                label.transform.localPosition = new Vector3(0, .217f, -.06f);
                label.transform.localScale = Vector3.one * .074f;
                numbers = label.GetComponent<TextMeshPro>();
                numbers.font = assets.ui.font; numbers.fontSize = 4.8f;
                numbers.rectTransform.sizeDelta = new Vector2(18, 5);
                numbers.alignment = TextAlignmentOptions.Center;
#if UNITY_6000_0_OR_NEWER
                numbers.textWrappingMode = TextWrappingModes.NoWrap;
#else
                numbers.enableWordWrapping = false;
#endif
                numbers.color = PortalTheme.Mist;
                numbers.enabled = false;
            }
            for(int side=-1;side<=1;side+=2)
            {
                var line=new GameObject("DamageCrack").AddComponent<LineRenderer>();line.transform.SetParent(transform,false);
                line.useWorldSpace=false;line.positionCount=6;line.widthMultiplier=.018f;line.sharedMaterial=assets.damage;
                var points=new[]{new Vector3(-.3f,.75f,side*.205f),new Vector3(-.12f,.58f,side*.205f),new Vector3(-.22f,.48f,side*.205f),new Vector3(.05f,.38f,side*.205f),new Vector3(-.02f,.25f,side*.205f),new Vector3(.20f,.12f,side*.205f)};
                line.SetPositions(points);line.gameObject.SetActive(false);cracks.Add(line);
            }
        }
        public static Color SurfaceColor(CampaignEnvironment world)
        {
            switch (world)
            {
                case CampaignEnvironment.Forest: return new Color(.90f,.92f,.72f);
                case CampaignEnvironment.Volcano: return new Color(.87f,.49f,.31f);
                case CampaignEnvironment.Ice: return new Color(.57f,.87f,1f);
                case CampaignEnvironment.Shadow: return new Color(.75f,.63f,.99f);
                default: return new Color(.45f,.94f,.99f);
            }
        }

        public void SetWorldStyle(CampaignEnvironment world)
        {
            worldTint = SurfaceColor(world);
            switch (world)
            {
                case CampaignEnvironment.Forest: polish=.31f; worldGlow=Color.black; break;
                case CampaignEnvironment.Volcano: polish=.27f; worldGlow = new Color(.24f,.050f,.018f); break;
                case CampaignEnvironment.Ice: polish=.63f; worldGlow = new Color(.033f,.13f,.24f); break;
                case CampaignEnvironment.Shadow: polish=.40f; worldGlow = new Color(.12f,.050f,.24f); break;
                default: polish=.59f; worldGlow=new Color(.030f,.18f,.24f); break;
            }
            if (paintedHealth >= 0)
                foreach (var surface in surfaces) PaintSurface(surface,paintedHealth);
        }

        public static void PaintPreview(GameObject preview, Material shaderMaterial, Material fallback, CampaignEnvironment world, bool legal)
        {
            var block = new MaterialPropertyBlock();
            var tint = legal ? new Color(.28f,.99f,.79f,.76f) : new Color(1f,.28f,.24f,.71f);
            var stone = SurfaceColor(world);
            foreach (var renderer in preview.GetComponentsInChildren<Renderer>())
            {
                var source = renderer.sharedMaterials;
                var destination = new Material[source.Length];
                for (int i=0; i<destination.Length; i++) destination[i]=shaderMaterial != null ? shaderMaterial : fallback;
                renderer.sharedMaterials=destination;
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.receiveShadows=false;
                for (int i=0; i<source.Length; i++)
                {
                    var original=source[i];
                    block.Clear();
                    block.SetColor("_Color",tint);
                    if (original!=null && original.HasProperty("_Color")) block.SetColor("_SurfaceColor",original.color*stone);
                    if (original!=null && original.HasProperty("_MainTex") && original.mainTexture!=null)
                    {
                        block.SetTexture("_MainTex",original.mainTexture);
                        var scale=original.mainTextureScale;
                        var offset=original.mainTextureOffset;
                        block.SetVector("_MainTex_ST",new Vector4(scale.x,scale.y,offset.x,offset.y));
                    }
                    renderer.SetPropertyBlock(block,i);
                }
            }
        }

        public void SetDefense(int shield,int ticks)
        {
            if (shieldBar == null && shield > 0)
                shieldBar = BoardView.Cube(status, "MagicShield", new Vector3(0, .13f, -.026f), new Vector3(.62f, .05f, .025f), catalog.gold);
            if (shieldBar != null)
            {
                shieldBar.SetActive(shield > 0);
                shieldBar.transform.localScale = new Vector3(.62f * shield / 40f, .05f, .025f);
            }
            if (displayedShield != shield)
            {
                displayedShield = shield;
                PaintValues();
            }
            if (plantMarker == null && ticks > 0)
            {
                plantMarker=BoardView.Cube(transform,"PlantEffect",new Vector3(0,.88f,0),new Vector3(.12f,.07f,.12f),catalog.cyan);
                MatchActionVfx.Paint(plantMarker.GetComponent<Renderer>(),new Color(.25f,.96f,.37f));
            }
            if (plantMarker != null) plantMarker.SetActive(ticks>0);
        }
        public void SetDamage(float remaining, int hitPoints = -1)
        {
            remaining = Mathf.Clamp01(remaining);
            if (hitPoints != displayedHealth)
            {
                displayedHealth = hitPoints;
                PaintValues();
            }
            health.transform.localScale = new Vector3(.65f * remaining, .047f, .025f);
            health.transform.localPosition = new Vector3(-.325f * (1 - remaining), 0, -.025f);
            foreach(var line in cracks) line.gameObject.SetActive(remaining<.99f&&remaining>0);
            if (Mathf.Abs(remaining-paintedHealth)<.002f) return;
            paintedHealth=remaining;
            foreach(var surface in surfaces) PaintSurface(surface,remaining);
        }

        private void PaintSurface(Surface surface,float remaining)
        {
            paint ??= new MaterialPropertyBlock();
            var wear = Color.Lerp(new Color(.54f,.34f,.27f),Color.white,remaining);
            for (int i=0; i<surface.Materials.Length; i++)
            {
                var material=surface.Materials[i];
                if (material==null) continue;
                paint.Clear();
                var original=material.HasProperty("_Color")?material.color:Color.white;
                paint.SetColor("_Color",original*worldTint*wear);
                if (worldGlow.maxColorComponent>0) paint.SetColor("_EmissionColor",worldGlow*(.38f+.62f*remaining));
                if (material.HasProperty("_Glossiness")) paint.SetFloat("_Glossiness",Mathf.Lerp(.14f,polish,remaining));
                surface.Renderer.SetPropertyBlock(paint,i);
            }
        }

        private void PaintValues()
        {
            if (numbers == null) return;
            numbers.enabled = displayedHealth > 0;
            numbers.text = displayedShield > 0 ? $"<color=#8AF6F0>{displayedHealth}</color>  <color=#FFCC63>+{displayedShield}</color>" :
                displayedHealth.ToString();
        }

        public void SamplePlacement(float time)
        {
            float t = Mathf.SmoothStep(0, 1, time);
            float seat = t < .76f ? Mathf.Lerp(.48f,1.04f,t/.76f) : Mathf.Lerp(1.04f,1f,(t-.76f)/.24f);
            intact.transform.localPosition = Vector3.up * (.24f * (1 - t));
            intact.transform.localScale = new Vector3(Mathf.Lerp(.90f,1,t),seat,Mathf.Lerp(.90f,1,t));
            status.gameObject.SetActive(time > .72f);
        }

        public void RestoreIntact()
        {
            foreach (var piece in fragments) piece.gameObject.SetActive(false);
            intact.SetActive(true);
            healthTrack.SetActive(true);
            health.SetActive(true);
            PaintValues();
        }

        private sealed class WallPiece
        {
            public readonly List<Vector3> Vertices = new List<Vector3>();
            public readonly List<Vector3> Normals = new List<Vector3>();
            public readonly List<Vector2> Uv = new List<Vector2>();
            public readonly Dictionary<Material,List<int>> Triangles = new Dictionary<Material,List<int>>();

            public void AddTriangle(Material material, Matrix4x4 toWall, Vector3[] vertices, Vector3[] normals,
                Vector2[] uv, int a, int b, int c)
            {
                if (!Triangles.TryGetValue(material,out var indices))
                {
                    indices=new List<int>();
                    Triangles.Add(material,indices);
                }
                AddVertex(a); AddVertex(b); AddVertex(c);

                void AddVertex(int index)
                {
                    indices.Add(Vertices.Count);
                    Vertices.Add(toWall.MultiplyPoint3x4(vertices[index]));
                    Normals.Add(index < normals.Length ? toWall.MultiplyVector(normals[index]).normalized : Vector3.up);
                    Uv.Add(index < uv.Length ? uv[index] : Vector2.zero);
                }
            }
        }

        private void Fracture()
        {
            // Partition the actual wall, retaining each material and its UVs.
            var groups=new WallPiece[8];
            foreach (var filter in intact.GetComponentsInChildren<MeshFilter>(true))
            {
                var source=filter.sharedMesh;
                var renderer=filter.GetComponent<MeshRenderer>();
                if (source==null || renderer==null) continue;
                var materials=renderer.sharedMaterials;
                var vertices=source.vertices;
                var uv=source.uv;
                var normals=source.normals;
                var matrix=transform.worldToLocalMatrix*filter.transform.localToWorldMatrix;
                for (int sub=0;sub<source.subMeshCount;sub++)
                {
                    var triangles=source.GetTriangles(sub);
                    var material=materials.Length>0?materials[Mathf.Min(sub,materials.Length-1)]:null;
                    if (material==null) material=catalog.damage;
                    for (int i=0;i<triangles.Length;i+=3)
                    {
                        int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
                        var center=matrix.MultiplyPoint3x4((vertices[a]+vertices[b]+vertices[c])/3);
                        int key=Mathf.Clamp(Mathf.FloorToInt((center.x+.95f)/.475f),0,3)+4*(center.y>.425f?1:0);
                        var piece=groups[key]??(groups[key]=new WallPiece());
                        piece.AddTriangle(material,matrix,vertices,normals,uv,a,b,c);
                    }
                }
            }
            for (int key=0; key<groups.Length; key++)
            {
                var group=groups[key];
                if (group==null) continue;
                var mesh=new Mesh {name="WallFragment_"+key};
                if (group.Vertices.Count>65535) mesh.indexFormat=IndexFormat.UInt32;
                mesh.SetVertices(group.Vertices);
                mesh.SetNormals(group.Normals);
                mesh.SetUVs(0,group.Uv);
                mesh.subMeshCount=group.Triangles.Count;
                var materials=new Material[group.Triangles.Count];
                int slot=0;
                foreach (var submesh in group.Triangles)
                {
                    mesh.SetTriangles(submesh.Value,slot,false);
                    materials[slot++]=submesh.Key;
                }
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                ownedMeshes.Add(mesh);
                var obj=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));
                obj.transform.SetParent(transform,false);
                obj.GetComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=obj.GetComponent<MeshRenderer>();
                renderer.sharedMaterials=materials;
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                PaintSurface(new Surface(renderer),.39f);
                fragments.Add(obj.transform);
                directions.Add(new Vector3((key%4-1.5f)*.74f,1.15f+(key/4)*.54f,key%2==0?.8f:-.8f));
            }
        }
        public void SampleDestruction(float time)
        {
            if (numbers != null) numbers.enabled = false;
            if(shieldBar!=null)shieldBar.SetActive(false);if(plantMarker!=null)plantMarker.SetActive(false);
            if(fragments.Count==0){using (FractureMesh.Auto()) Fracture();}
            intact.SetActive(false);healthTrack.SetActive(false);health.SetActive(false);
            foreach(var line in cracks) line.gameObject.SetActive(false);
            for(int i=0;i<fragments.Count;i++)
            {
                var f=fragments[i];f.localPosition=directions[i]*time-Vector3.up*1.2f*time*time;
                f.gameObject.SetActive(true);
                f.localRotation=Quaternion.Euler(time*90*(i%2==0?1:-1),time*50,time*70);
                f.localScale=Vector3.one*Mathf.Clamp01(1-time/.9f);
            }
        }
        private Camera view;
        private void LateUpdate()
        {
            if (status == null) return;
            if (view == null) view = Camera.main;
            if (view != null) status.rotation = view.transform.rotation;
        }
        private void OnDestroy()
        {
            foreach (var mesh in ownedMeshes)
                if (mesh!=null)
                {
                    if (UnityEngine.Application.isPlaying) Destroy(mesh);
                    else DestroyImmediate(mesh);
                }
        }
    }
}
