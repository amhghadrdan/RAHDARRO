using System.Collections.Generic;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using TMPro;
using UnityEngine;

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
        private float wallLight;
        private readonly List<Transform> fragments=new List<Transform>();
        private readonly List<Vector3> directions=new List<Vector3>();
        private readonly List<LineRenderer> cracks=new List<LineRenderer>();
        private readonly List<Mesh> ownedMeshes=new List<Mesh>();
        private VisualAssetCatalog catalog;
        public void Build(VisualAssetCatalog assets,int kind)
        {
            catalog=assets;intact=Instantiate(assets.walls[kind],transform);intact.name="IntactWall";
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
                numbers.textWrappingMode = TextWrappingModes.NoWrap;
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
        public void SetWorldStyle(CampaignEnvironment world)
        {
            switch (world)
            {
                case CampaignEnvironment.Forest: worldTint = new Color(.86f, .94f, .77f); break;
                case CampaignEnvironment.Volcano: worldTint = new Color(1f, .56f, .36f); wallLight = .10f; break;
                case CampaignEnvironment.Ice: worldTint = new Color(.43f, .83f, 1f); wallLight = .19f; break;
                case CampaignEnvironment.Shadow: worldTint = new Color(.74f, .57f, 1f); wallLight = .15f; break;
                case CampaignEnvironment.Neon: worldTint = new Color(.32f, 1f, .99f); wallLight = .18f; break;
            }
        }
        public void SetDefense(int shield,int ticks)
        {
            if (shieldBar == null)
                shieldBar = BoardView.Cube(status, "MagicShield", new Vector3(0, .13f, -.026f), new Vector3(.62f, .050f, .025f), catalog.gold);
            shieldBar.SetActive(shield > 0);
            shieldBar.transform.localScale = new Vector3(.62f * shield / 40f, .05f, .025f);
            if (displayedShield != shield)
            {
                displayedShield = shield;
                PaintValues();
            }
            if(plantMarker==null)plantMarker=BoardView.Cube(transform,"PlantEffect",new Vector3(0,.88f,0),new Vector3(.12f,.07f,.12f),catalog.cyan);
            plantMarker.SetActive(ticks>0);var block=new MaterialPropertyBlock();block.SetColor("_Color",new Color(.2f,1,.3f));block.SetColor("_EmissionColor",new Color(.15f,.6f,.2f));plantMarker.GetComponent<Renderer>().SetPropertyBlock(block);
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
            var block=new MaterialPropertyBlock();
            foreach(var renderer in intact.GetComponentsInChildren<Renderer>())
            {
                // Preserve each supplied material's color; a white property override erased the purple/crystal identity.
                renderer.SetPropertyBlock(null);
                var materials=renderer.sharedMaterials;
                for(int i=0;i<materials.Length;i++)
                {
                    if(remaining>=.999f && worldTint == Color.white){renderer.SetPropertyBlock(null,i);continue;}
                    block.Clear();var material=materials[i];
                    var original=material.HasProperty("_Color")?material.color:Color.white;
                    block.SetColor("_Color",original*worldTint*Color.Lerp(new Color(.65f,.40f,.30f),Color.white,remaining));
                    if (wallLight > 0) block.SetColor("_EmissionColor", worldTint * wallLight * remaining);
                    renderer.SetPropertyBlock(block,i);
                }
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
            intact.transform.localPosition = Vector3.up * (-.60f * (1 - t));
            intact.transform.localScale = new Vector3(Mathf.Lerp(.91f, 1, t), Mathf.Lerp(.28f, 1, t), Mathf.Lerp(.91f, 1, t));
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
        private void Fracture()
        {
            // Divide the actual supplied geometry into eight pieces, retaining its UVs and materials.
            var groups=new Dictionary<int,List<CombineInstance>>();var materials=new Dictionary<int,List<Material>>();
            foreach(var filter in intact.GetComponentsInChildren<MeshFilter>())
            {
                var source=filter.sharedMesh;var renderer=filter.GetComponent<MeshRenderer>();if(source==null||renderer==null) continue;
                var verts=source.vertices;var uv=source.uv;var normals=source.normals;
                Matrix4x4 matrix=transform.worldToLocalMatrix*filter.transform.localToWorldMatrix;
                for(int sub=0;sub<source.subMeshCount;sub++)
                {
                    var triangles=source.GetTriangles(sub);var buckets=new Dictionary<int,List<int>>();
                    for(int i=0;i<triangles.Length;i+=3)
                    {
                        var center=matrix.MultiplyPoint3x4((verts[triangles[i]]+verts[triangles[i+1]]+verts[triangles[i+2]])/3);
                        int key=Mathf.Clamp(Mathf.FloorToInt((center.x+.95f)/.475f),0,3)+4*(center.y>.425f?1:0);
                        if(!buckets.ContainsKey(key)) buckets[key]=new List<int>();buckets[key].AddRange(new[]{triangles[i],triangles[i+1],triangles[i+2]});
                    }
                    foreach(var bucket in buckets)
                    {
                        var piece=new Mesh {name="WallFragmentSource",vertices=verts,uv=uv,normals=normals,triangles=bucket.Value.ToArray()};ownedMeshes.Add(piece);
                        if(!groups.ContainsKey(bucket.Key)) {groups[bucket.Key]=new List<CombineInstance>();materials[bucket.Key]=new List<Material>();}
                        groups[bucket.Key].Add(new CombineInstance {mesh=piece,transform=matrix});
                        materials[bucket.Key].Add(renderer.sharedMaterials[Mathf.Min(sub,renderer.sharedMaterials.Length-1)]);
                    }
                }
            }
            foreach(var group in groups)
            {
                var mesh=new Mesh {name="WallFragment_"+group.Key};mesh.CombineMeshes(group.Value.ToArray(),false,true);ownedMeshes.Add(mesh);
                var obj=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));obj.transform.SetParent(transform,false);
                obj.GetComponent<MeshFilter>().sharedMesh=mesh;obj.GetComponent<MeshRenderer>().sharedMaterials=materials[group.Key].ToArray();
                fragments.Add(obj.transform);directions.Add(new Vector3((group.Key%4-1.5f)*.7f,1.2f+(group.Key/4)*.5f,group.Key%2==0?.8f:-.8f));
            }
        }
        public void SampleDestruction(float time)
        {
            if (numbers != null) numbers.enabled = false;
            if(shieldBar!=null)shieldBar.SetActive(false);if(plantMarker!=null)plantMarker.SetActive(false);
            if(fragments.Count==0) Fracture();intact.SetActive(false);healthTrack.SetActive(false);health.SetActive(false);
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
        private void OnDestroy(){foreach(var mesh in ownedMeshes) if(mesh!=null) DestroyImmediate(mesh);}
    }
}
