using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using UnityEngine;

namespace EscapeWay.Presentation
{
    public sealed class WallView : MonoBehaviour
    {
        private GameObject visual,selection,health;
        private Renderer[] renderers;
        private MaterialPropertyBlock properties;
        private Material selectionMaterial,healthMaterial;
        private Vector3 size;
        public Vector3 VisualSize => size;
        public void Build(GameCatalog catalog,bool alternate)
        {
            size=catalog.presentation.wallSize;
            var skins=new GameObject("SourceWallSkins"); skins.transform.SetParent(transform,false);
            for(int side=0;side<2;side++)
            {
                var face=new GameObject(side==0?"FrontFace":"BackFace"); face.transform.SetParent(skins.transform,false);
                var model=Instantiate(alternate?catalog.wallModelA:catalog.wallModelB,face.transform); model.name="SourceWall";
                BoardView.Fit(model,new Vector3(size.x,size.y,size.z/2));
                face.transform.localPosition=new Vector3(0,0,side==0?-size.z/4:size.z/4);
                face.transform.localRotation=Quaternion.Euler(0,side*180,0);
            }
            visual=skins; renderers=visual.GetComponentsInChildren<Renderer>(); properties=new MaterialPropertyBlock();
            selectionMaterial=BoardView.Flat("WallSelection",UiKit.Gold);
            selection=BoardView.Cube(transform,"Selection",new Vector3(0,.015f,0),new Vector3(2.02f,.018f,.36f),selectionMaterial); selection.SetActive(false);
            healthMaterial=BoardView.Flat("WallHealth",UiKit.Cyan);
            BoardView.Cube(transform,"HealthTrack",new Vector3(0,size.y+.035f,0),new Vector3(.55f,.025f,.08f),selectionMaterial);
            health=BoardView.Cube(transform,"HealthFill",new Vector3(0,size.y+.052f,0),new Vector3(.5f,.018f,.065f),healthMaterial);
        }
        public bool Pick(Ray ray,out float distance)
        {
            // Analytic oriented volume matches the visible model; no hidden tile hitboxes or physics dependency.
            var local=new Ray(transform.InverseTransformPoint(ray.origin),transform.InverseTransformDirection(ray.direction));
            return new Bounds(new Vector3(0,size.y/2,0),size).IntersectRay(local,out distance);
        }
        public void Render(WallState state)
        {
            gameObject.SetActive(state.Alive); transform.position=new Vector3(state.x-3.5f,.14f,state.y-3.5f);
            transform.rotation=Quaternion.Euler(0,state.orientation==WallOrientation.Horizontal?0:90,0); transform.localScale=Vector3.one;
            Color tint=state.health<=50?UiKit.Gold:state.owner==0?UiKit.Cyan:UiKit.Gold;
            properties.SetColor("_Color",Color.Lerp(Color.white,tint,.15f)); properties.SetColor("_EmissionColor",tint*.22f);
            foreach(var r in renderers) r.SetPropertyBlock(properties);
            health.transform.localScale=new Vector3(.5f*state.health/100,.018f,.065f); healthMaterial.color=tint;
        }
        public void Highlight(bool selected) { if(selection!=null) selection.SetActive(selected); }
        private void OnDestroy() { if(selectionMaterial!=null) Destroy(selectionMaterial); if(healthMaterial!=null) Destroy(healthMaterial); }
    }
}
